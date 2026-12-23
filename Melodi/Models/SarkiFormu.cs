using System.ComponentModel.DataAnnotations;

namespace Melodi.Models;

public class SarkiFormu
{
    [Required(ErrorMessage = "Şarkı adını yazın.")]
    [StringLength(50, ErrorMessage = "Şarkı adı en fazla 50 karakter olabilir.")]
    public string SarkiAdi { get; set; } = "";

    [Required(ErrorMessage = "Sanatçı adını yazın.")]
    [StringLength(50, ErrorMessage = "Sanatçı adı en fazla 50 karakter olabilir.")]
    public string SanatciAdi { get; set; } = "";

    [Required(ErrorMessage = "Albüm adını yazın.")]
    [StringLength(50, ErrorMessage = "Albüm adı en fazla 50 karakter olabilir.")]
    public string AlbumAdi { get; set; } = "";

    [Required(ErrorMessage = "Tür seçin.")]
    public int? TurID { get; set; }

    // Yalnızca yeni şarkı eklenirken kullanılır.
    public IFormFile? Dosya { get; set; }
}
