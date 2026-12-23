using Melodi.Models;
using Npgsql;

namespace Melodi.Veri;

// Çalma listeleri. Her sorguda kullaniciID koşulu vardır:
// başkasının listesi için hiçbir satır etkilenmez ve false/null döner.
public class ListeDeposu
{
    private readonly NpgsqlDataSource _db;

    public ListeDeposu(NpgsqlDataSource db)
    {
        _db = db;
    }

    public List<CalmaListesi> Listele(int kullaniciID)
    {
        const string sql = """
            SELECT l.listeID, l.listeAdi, COUNT(ls.sarkiID)
            FROM CalmaListesi l
            LEFT JOIN ListeSarki ls ON ls.listeID = l.listeID
            WHERE l.kullaniciID = @kullaniciID
            GROUP BY l.listeID
            ORDER BY l.listeAdi COLLATE "tr-x-icu"
            """;

        using var komut = _db.CreateCommand(sql);
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);
        using var okuyucu = komut.ExecuteReader();

        var listeler = new List<CalmaListesi>();
        while (okuyucu.Read())
        {
            listeler.Add(new CalmaListesi
            {
                ListeID     = okuyucu.GetInt32(0),
                ListeAdi    = okuyucu.GetString(1),
                SarkiSayisi = okuyucu.GetInt64(2)
            });
        }
        return listeler;
    }

    public CalmaListesi? Getir(int kullaniciID, int listeID)
    {
        using var komut = _db.CreateCommand(
            "SELECT listeAdi FROM CalmaListesi WHERE listeID = @listeID AND kullaniciID = @kullaniciID");
        komut.Parameters.AddWithValue("listeID", listeID);
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);
        return komut.ExecuteScalar() is string ad
            ? new CalmaListesi { ListeID = listeID, ListeAdi = ad }
            : null;
    }

    public void Ekle(int kullaniciID, string listeAdi)
    {
        using var komut = _db.CreateCommand(
            "INSERT INTO CalmaListesi (listeAdi, kullaniciID) VALUES (@listeAdi, @kullaniciID)");
        komut.Parameters.AddWithValue("listeAdi", listeAdi);
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);
        komut.ExecuteNonQuery();
    }

    public bool YenidenAdlandir(int kullaniciID, int listeID, string listeAdi)
    {
        using var komut = _db.CreateCommand("""
            UPDATE CalmaListesi SET listeAdi = @listeAdi
            WHERE listeID = @listeID AND kullaniciID = @kullaniciID
            """);
        komut.Parameters.AddWithValue("listeAdi", listeAdi);
        komut.Parameters.AddWithValue("listeID", listeID);
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);
        return komut.ExecuteNonQuery() == 1;
    }

    public bool Sil(int kullaniciID, int listeID)
    {
        using var komut = _db.CreateCommand(
            "DELETE FROM CalmaListesi WHERE listeID = @listeID AND kullaniciID = @kullaniciID");
        komut.Parameters.AddWithValue("listeID", listeID);
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);
        return komut.ExecuteNonQuery() == 1;
    }

    // Sahiplik ve tekrar kontrolünü prosedür yapar, gerekirse Türkçe hata verir.
    public void SarkiEkle(int kullaniciID, int listeID, int sarkiID)
    {
        using var komut = _db.CreateCommand("CALL sp_listeye_ekle(@kullaniciID, @listeID, @sarkiID)");
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);
        komut.Parameters.AddWithValue("listeID", listeID);
        komut.Parameters.AddWithValue("sarkiID", sarkiID);
        komut.ExecuteNonQuery();
    }

    public bool SarkiCikar(int kullaniciID, int listeID, int sarkiID)
    {
        // USING: satırın bağlı olduğu listenin sahibi de kontrol edilir.
        using var komut = _db.CreateCommand("""
            DELETE FROM ListeSarki ls
            USING CalmaListesi l
            WHERE l.listeID = ls.listeID
              AND l.kullaniciID = @kullaniciID
              AND ls.listeID = @listeID
              AND ls.sarkiID = @sarkiID
            """);
        komut.Parameters.AddWithValue("kullaniciID", kullaniciID);
        komut.Parameters.AddWithValue("listeID", listeID);
        komut.Parameters.AddWithValue("sarkiID", sarkiID);
        return komut.ExecuteNonQuery() == 1;
    }
}
