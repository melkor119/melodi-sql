using System.ComponentModel.DataAnnotations;

namespace Melodi.Models;

public class CalmaListesi
{
    public int ListeID { get; set; }

    [Required(ErrorMessage = "Liste adını yazın.")]
    [StringLength(50, ErrorMessage = "Liste adı en fazla 50 karakter olabilir.")]
    public string ListeAdi { get; set; } = "";

    public long SarkiSayisi { get; set; }

    // Yalnızca liste sayfasında doldurulur.
    public List<Sarki> Sarkilar { get; set; } = new();
}
