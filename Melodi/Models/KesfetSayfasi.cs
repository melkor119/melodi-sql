namespace Melodi.Models;

// Keşfet sayfasında gösterilen her şey
public class KesfetSayfasi
{
    public List<Sarki> HaftaninSarkilari { get; set; } = new();
    public List<Sarki> Sarkilar { get; set; } = new();
    public List<Tur> Turler { get; set; } = new();
    public string Arama { get; set; } = "";
    public int TurID { get; set; }              // 0: bütün türler

    public bool FiltreVar => Arama != "" || TurID != 0;
}
