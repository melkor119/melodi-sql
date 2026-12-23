using Melodi.Models;
using Npgsql;

namespace Melodi.Veri;

// Şarkılarla ilgili SQL sorguları burada durur.
public class SarkiDeposu
{
    // Bütün şarkı listeleri aynı sütunları okur; sorgular bunun sonuna eklenir.
    // LEFT JOIN: türü boş olan şarkı da listede kalır.
    private const string SarkiSec = """
        SELECT s.sarkiID, s.sarkiAdi, sn.sanatciAdi, a.albumAdi, s.turID, t.turAdi,
               s.sure, s.dosyaYolu, s.dinlenmeSayisi
        FROM Sarki s
        JOIN Album   a  ON a.albumID    = s.albumID
        JOIN Sanatci sn ON sn.sanatciID = a.sanatciID
        LEFT JOIN Tur t ON t.turID      = s.turID

        """;

    private readonly NpgsqlDataSource _db;

    public SarkiDeposu(NpgsqlDataSource db)
    {
        _db = db;
    }

    // arama boşsa ve turID 0 ise bütün şarkılar gelir.
    public List<Sarki> Listele(string arama = "", int turID = 0)
    {
        // Aramada büyük/küçük harf ve Türkçe karakter farkı yok sayılır:
        // lower(...) Türkçe kurala göre küçültür, translate(...) ç->c, ğ->g, ı->i ... yapar.
        // strpos, aranan metnin yerini verir; bulunamazsa 0 döner.
        // COLLATE: sonuçlar Türkçe alfabe sırasına göre dizilir.
        using var komut = _db.CreateCommand(SarkiSec + """
            WHERE strpos(
                      translate(lower((s.sarkiAdi || ' ' || sn.sanatciAdi) COLLATE "tr-x-icu"), 'çğıöşü', 'cgiosu'),
                      translate(lower(@arama COLLATE "tr-x-icu"), 'çğıöşü', 'cgiosu')) > 0
              AND (@turID = 0 OR s.turID = @turID)
            ORDER BY s.sarkiAdi COLLATE "tr-x-icu"
            """);
        komut.Parameters.AddWithValue("arama", arama);
        komut.Parameters.AddWithValue("turID", turID);
        return HepsiniOku(komut);
    }

    // Son 7 günün ilk 5 şarkısı; hesabı veritabanındaki fonksiyon yapar.
    public List<Sarki> HaftaninSarkilari()
    {
        using var komut = _db.CreateCommand("""
            SELECT sarkiID, sarkiAdi, sanatciAdi, sure, dosyaYolu, haftalikDinlenme
            FROM fn_haftanin_sarkilari(5)
            """);
        using var okuyucu = komut.ExecuteReader();

        var sarkilar = new List<Sarki>();
        while (okuyucu.Read())
        {
            sarkilar.Add(new Sarki
            {
                SarkiID          = okuyucu.GetInt32(0),
                SarkiAdi         = okuyucu.GetString(1),
                SanatciAdi       = okuyucu.GetString(2),
                Sure             = okuyucu.IsDBNull(3) ? null : okuyucu.GetInt32(3),
                DosyaYolu        = okuyucu.GetString(4),
                HaftalikDinlenme = okuyucu.GetInt64(5)
            });
        }
        return sarkilar;
    }

    public List<Sarki> ListedekiSarkilar(int listeID)
    {
        using var komut = _db.CreateCommand(SarkiSec + """
            JOIN ListeSarki ls ON ls.sarkiID = s.sarkiID
            WHERE ls.listeID = @listeID
            ORDER BY ls.eklenmeTarihi, s.sarkiAdi COLLATE "tr-x-icu"
            """);
        komut.Parameters.AddWithValue("listeID", listeID);
        return HepsiniOku(komut);
    }

    public List<Sarki> BegenilenSarkilar(int kullaniciID)
    {
        using var komut = _db.CreateCommand(SarkiSec + """
            JOIN Begeni b ON b.sarkiID = s.sarkiID
            WHERE b.kullaniciID = @kullaniciID
            ORDER BY b.begenmeTarihi DESC, s.sarkiAdi COLLATE "tr-x-icu"
            """);
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);

        var sarkilar = HepsiniOku(komut);
        sarkilar.ForEach(s => s.Begenildi = true);
        return sarkilar;
    }

    // Listedeki şarkılardan kullanıcının beğendiklerini işaretler (dolu kalp için).
    public void BegenilenleriIsaretle(int kullaniciID, List<Sarki> sarkilar)
    {
        using var komut = _db.CreateCommand("SELECT sarkiID FROM Begeni WHERE kullaniciID = @kullaniciID");
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);
        using var okuyucu = komut.ExecuteReader();

        var begenilenler = new HashSet<int>();
        while (okuyucu.Read())
            begenilenler.Add(okuyucu.GetInt32(0));

        sarkilar.ForEach(s => s.Begenildi = begenilenler.Contains(s.SarkiID));
    }

    // ON CONFLICT: zaten beğenilmişse hata vermez, ikinci satır da eklemez.
    public void Begen(int kullaniciID, int sarkiID)
    {
        using var komut = _db.CreateCommand("""
            INSERT INTO Begeni (kullaniciID, sarkiID) VALUES (@kullaniciID, @sarkiID)
            ON CONFLICT DO NOTHING
            """);
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);
        komut.Parameters.AddWithValue("sarkiID", sarkiID);
        komut.ExecuteNonQuery();
    }

    public void BegeniyiKaldir(int kullaniciID, int sarkiID)
    {
        using var komut = _db.CreateCommand(
            "DELETE FROM Begeni WHERE kullaniciID = @kullaniciID AND sarkiID = @sarkiID");
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);
        komut.Parameters.AddWithValue("sarkiID", sarkiID);
        komut.ExecuteNonQuery();
    }

    public Sarki? Getir(int sarkiID)
    {
        using var komut = _db.CreateCommand(SarkiSec + "WHERE s.sarkiID = @sarkiID");
        komut.Parameters.AddWithValue("sarkiID", sarkiID);
        return HepsiniOku(komut).FirstOrDefault();
    }

    public void Ekle(SarkiFormu form, int sure, string dosyaYolu)
    {
        using var komut = _db.CreateCommand(
            "CALL sp_sarki_ekle(@sarkiAdi, @sanatciAdi, @albumAdi, @turID, @sure, @dosyaYolu)");
        komut.Parameters.AddWithValue("sarkiAdi", form.SarkiAdi);
        komut.Parameters.AddWithValue("sanatciAdi", form.SanatciAdi);
        komut.Parameters.AddWithValue("albumAdi", form.AlbumAdi);
        komut.Parameters.AddWithValue("turID", form.TurID!.Value);
        komut.Parameters.AddWithValue("sure", sure);
        komut.Parameters.AddWithValue("dosyaYolu", dosyaYolu);
        komut.ExecuteNonQuery();
    }

    public void Guncelle(int sarkiID, SarkiFormu form)
    {
        using var komut = _db.CreateCommand(
            "CALL sp_sarki_guncelle(@sarkiID, @sarkiAdi, @sanatciAdi, @albumAdi, @turID)");
        komut.Parameters.AddWithValue("sarkiID", sarkiID);
        komut.Parameters.AddWithValue("sarkiAdi", form.SarkiAdi);
        komut.Parameters.AddWithValue("sanatciAdi", form.SanatciAdi);
        komut.Parameters.AddWithValue("albumAdi", form.AlbumAdi);
        komut.Parameters.AddWithValue("turID", form.TurID!.Value);
        komut.ExecuteNonQuery();
    }

    // Silinen şarkının dosya yolunu döndürür; şarkı yoksa null.
    // Listelerdeki, beğenilerdeki ve dinleme kayıtlarındaki satırlar ON DELETE CASCADE ile silinir.
    public string? Sil(int sarkiID)
    {
        using var komut = _db.CreateCommand("DELETE FROM Sarki WHERE sarkiID = @sarkiID RETURNING dosyaYolu");
        komut.Parameters.AddWithValue("sarkiID", sarkiID);
        return komut.ExecuteScalar() as string;
    }

    // dinlenmeSayisi burada artırılmaz; onu trg_dinleme_sayac tetikleyicisi yapar.
    public void DinlemeKaydet(int kullaniciID, int sarkiID)
    {
        using var komut = _db.CreateCommand(
            "INSERT INTO DinlemeKaydi (kullaniciID, sarkiID) VALUES (@kullaniciID, @sarkiID)");
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);
        komut.Parameters.AddWithValue("sarkiID", sarkiID);
        komut.ExecuteNonQuery();
    }

    private static List<Sarki> HepsiniOku(NpgsqlCommand komut)
    {
        using var okuyucu = komut.ExecuteReader();
        var sarkilar = new List<Sarki>();
        while (okuyucu.Read())
        {
            sarkilar.Add(new Sarki
            {
                SarkiID        = okuyucu.GetInt32(0),
                SarkiAdi       = okuyucu.GetString(1),
                SanatciAdi     = okuyucu.GetString(2),
                AlbumAdi       = okuyucu.GetString(3),
                TurID          = okuyucu.IsDBNull(4) ? null : okuyucu.GetInt32(4),
                TurAdi         = okuyucu.IsDBNull(5) ? null : okuyucu.GetString(5),
                Sure           = okuyucu.IsDBNull(6) ? null : okuyucu.GetInt32(6),
                DosyaYolu      = okuyucu.GetString(7),
                DinlenmeSayisi = okuyucu.GetInt32(8)
            });
        }
        return sarkilar;
    }
}
