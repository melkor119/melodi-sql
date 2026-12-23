using System.ComponentModel.DataAnnotations;

namespace Melodi.Models;

public class Tur
{
    public int TurID { get; set; }

    [Required(ErrorMessage = "Tür adını yazın.")]
    [StringLength(30, ErrorMessage = "Tür adı en fazla 30 karakter olabilir.")]
    public string TurAdi { get; set; } = "";

    public long SarkiSayisi { get; set; }
}
