using Melodi.Models;
using Npgsql;

namespace Melodi.Veri;

// Şarkılarla ilgili SQL sorguları burada durur.
public class SarkiDeposu
{
    private readonly NpgsqlDataSource _db;

    public SarkiDeposu(NpgsqlDataSource db)
    {
        _db = db;
    }

    public List<Sarki> Listele()
    {
        // LEFT JOIN: türü boş olan şarkı da listede kalır.
        // COLLATE: ç, ğ, ı, ö, ş, ü harfleri Türkçe alfabe sırasına göre dizilir.
        const string sql = """
            SELECT s.sarkiID, s.sarkiAdi, sn.sanatciAdi, a.albumAdi, t.turAdi,
                   s.sure, s.dosyaYolu, s.dinlenmeSayisi
            FROM Sarki s
            JOIN Album   a  ON a.albumID    = s.albumID
            JOIN Sanatci sn ON sn.sanatciID = a.sanatciID
            LEFT JOIN Tur t ON t.turID      = s.turID
            ORDER BY s.sarkiAdi COLLATE "tr-x-icu"
            """;

        using var komut = _db.CreateCommand(sql);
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
                TurAdi         = okuyucu.IsDBNull(4) ? null : okuyucu.GetString(4),
                Sure           = okuyucu.IsDBNull(5) ? null : okuyucu.GetInt32(5),
                DosyaYolu      = okuyucu.GetString(6),
                DinlenmeSayisi = okuyucu.GetInt32(7)
            });
        }
        return sarkilar;
    }
}
