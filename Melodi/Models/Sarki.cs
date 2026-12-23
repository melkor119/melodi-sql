namespace Melodi.Models;

// Listelerde gösterilen şarkı. Sanatçı, albüm ve tür adları JOIN ile gelir.
public class Sarki
{
    public int SarkiID { get; set; }
    public string SarkiAdi { get; set; } = "";
    public string SanatciAdi { get; set; } = "";
    public string AlbumAdi { get; set; } = "";
    public int? TurID { get; set; }
    public string? TurAdi { get; set; }
    public int? Sure { get; set; }              // saniye
    public string DosyaYolu { get; set; } = "";
    public int DinlenmeSayisi { get; set; }
    public long HaftalikDinlenme { get; set; }  // yalnızca haftalık listede dolu
    public bool Begenildi { get; set; }         // giriş yapan kullanıcı beğendi mi?

    // 235 saniye -> "3:55"
    public string SureMetni => Sure is int s ? $"{s / 60}:{s % 60:00}" : "–";
}
