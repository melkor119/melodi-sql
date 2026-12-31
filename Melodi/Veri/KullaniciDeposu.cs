using Melodi.Models;
using Npgsql;

namespace Melodi.Veri;

// Hesaplarla ilgili SQL sorguları. Parola özetini PostgreSQL (pgcrypto) hesaplar.
public class KullaniciDeposu
{
    private readonly NpgsqlDataSource _db;

    public KullaniciDeposu(NpgsqlDataSource db)
    {
        _db = db;
    }

    public void Ekle(string kullaniciAdi, string eposta, string parola)
    {
        // rol yazılmaz: sütunun varsayılan değeri 'uye' kullanılır.
        const string sql = """
            INSERT INTO Kullanici (kullaniciAdi, eposta, sifre)
            VALUES (@kullaniciAdi, @eposta, crypt(@parola, gen_salt('bf', 10)))
            """;

        using var komut = _db.CreateCommand(sql);
        komut.Parameters.AddWithValue("kullaniciAdi", kullaniciAdi);
        komut.Parameters.AddWithValue("eposta", eposta);
        komut.Parameters.AddWithValue("parola", parola);
        komut.ExecuteNonQuery();
    }

    // Kullanıcı adı ve parola doğruysa kullanıcıyı, değilse null döndürür.
    public Kullanici? GirisYap(string kullaniciAdi, string parola)
    {
        // Saklanan özet aynı zamanda tuzu içerir; crypt() aynı tuzla yeniden hesaplar.
        const string sql = """
            SELECT kullaniciID, kullaniciAdi, eposta, rol
            FROM Kullanici
            WHERE kullaniciAdi = @kullaniciAdi AND sifre = crypt(@parola, sifre)
            """;

        using var komut = _db.CreateCommand(sql);
        komut.Parameters.AddWithValue("kullaniciAdi", kullaniciAdi);
        komut.Parameters.AddWithValue("parola", parola);
        using var okuyucu = komut.ExecuteReader();
        return okuyucu.Read() ? Oku(okuyucu) : null;
    }

    public string? RolGetir(int kullaniciID)
    {
        using var komut = _db.CreateCommand("SELECT rol FROM Kullanici WHERE kullaniciID = @id");
        komut.Parameters.AddWithValue("id", kullaniciID);
        return komut.ExecuteScalar() as string;
    }

    public List<Kullanici> Listele()
    {
        const string sql = """
            SELECT kullaniciID, kullaniciAdi, eposta, rol
            FROM Kullanici
            ORDER BY rol, kullaniciAdi
            """;

        using var komut = _db.CreateCommand(sql);
        using var okuyucu = komut.ExecuteReader();

        var kullanicilar = new List<Kullanici>();
        while (okuyucu.Read())
            kullanicilar.Add(Oku(okuyucu));
        return kullanicilar;
    }

    // Son admin üye yapılmak istenirse trg_son_admin tetikleyicisi hata verir.
    public bool RolDegistir(int kullaniciID, string rol)
    {
        using var komut = _db.CreateCommand("UPDATE Kullanici SET rol = @rol WHERE kullaniciID = @id");
        komut.Parameters.AddWithValue("rol", rol);
        komut.Parameters.AddWithValue("id", kullaniciID);
        return komut.ExecuteNonQuery() == 1;
    }

    // Beğeniler ve dinleme kayıtları ON DELETE CASCADE ile kendiliğinden silinir.
    // CalmaListesi'nde bu kural yoktur, bu yüzden listeler önce silinir.
    // İki silme tek işlemdir (transaction): kullanıcı silinemezse listeleri de geri gelir.
    // Son admin silinmek istenirse trg_son_admin tetikleyicisi hata verir.
    public bool Sil(int kullaniciID)
    {
        using var baglanti = _db.OpenConnection();
        using var islem = baglanti.BeginTransaction();

        using var listeleriSil = new NpgsqlCommand(
            "DELETE FROM CalmaListesi WHERE kullaniciID = @id", baglanti, islem);
        listeleriSil.Parameters.AddWithValue("id", kullaniciID);
        listeleriSil.ExecuteNonQuery();

        using var kullaniciyiSil = new NpgsqlCommand(
            "DELETE FROM Kullanici WHERE kullaniciID = @id", baglanti, islem);
        kullaniciyiSil.Parameters.AddWithValue("id", kullaniciID);
        var silindi = kullaniciyiSil.ExecuteNonQuery() == 1;

        islem.Commit();   // buraya gelinmezse yapılanlar geri alınır
        return silindi;
    }

    private static Kullanici Oku(NpgsqlDataReader okuyucu)
    {
        return new Kullanici
        {
            KullaniciID  = okuyucu.GetInt32(0),
            KullaniciAdi = okuyucu.GetString(1),
            Eposta       = okuyucu.GetString(2),
            Rol          = okuyucu.GetString(3)
        };
    }
}
