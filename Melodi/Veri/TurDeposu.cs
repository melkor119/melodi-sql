using Melodi.Models;
using Npgsql;

namespace Melodi.Veri;

public class TurDeposu
{
    private readonly NpgsqlDataSource _db;

    public TurDeposu(NpgsqlDataSource db)
    {
        _db = db;
    }

    public List<Tur> Listele()
    {
        // LEFT JOIN: hiç şarkısı olmayan tür de 0 ile listelenir.
        const string sql = """
            SELECT t.turID, t.turAdi, COUNT(s.sarkiID)
            FROM Tur t
            LEFT JOIN Sarki s ON s.turID = t.turID
            GROUP BY t.turID
            ORDER BY t.turAdi COLLATE "tr-x-icu"
            """;

        using var komut = _db.CreateCommand(sql);
        using var okuyucu = komut.ExecuteReader();

        var turler = new List<Tur>();
        while (okuyucu.Read())
        {
            turler.Add(new Tur
            {
                TurID       = okuyucu.GetInt32(0),
                TurAdi      = okuyucu.GetString(1),
                SarkiSayisi = okuyucu.GetInt64(2)
            });
        }
        return turler;
    }

    public void Ekle(string turAdi)
    {
        using var komut = _db.CreateCommand("INSERT INTO Tur (turAdi) VALUES (@turAdi)");
        komut.Parameters.AddWithValue("turAdi", turAdi);
        komut.ExecuteNonQuery();
    }

    public bool Guncelle(int turID, string turAdi)
    {
        using var komut = _db.CreateCommand("UPDATE Tur SET turAdi = @turAdi WHERE turID = @turID");
        komut.Parameters.AddWithValue("turAdi", turAdi);
        komut.Parameters.AddWithValue("turID", turID);
        return komut.ExecuteNonQuery() == 1;
    }

    // Türün şarkısı varsa yabancı anahtar silmeyi engeller (ForeignKeyViolation).
    public bool Sil(int turID)
    {
        using var komut = _db.CreateCommand("DELETE FROM Tur WHERE turID = @turID");
        komut.Parameters.AddWithValue("turID", turID);
        return komut.ExecuteNonQuery() == 1;
    }
}
