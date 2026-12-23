using System.ComponentModel.DataAnnotations;

namespace Melodi.Models;

public class GirisFormu
{
    [Required(ErrorMessage = "Kullanıcı adını yazın.")]
    public string KullaniciAdi { get; set; } = "";

    [Required(ErrorMessage = "Parolayı yazın.")]
    public string Parola { get; set; } = "";
}

public class KayitFormu
{
    [Required(ErrorMessage = "Kullanıcı adını yazın.")]
    [RegularExpression("^[a-z0-9_]{3,30}$",
        ErrorMessage = "3-30 karakter kullanın: küçük İngilizce harf, rakam veya alt çizgi.")]
    public string KullaniciAdi { get; set; } = "";

    [Required(ErrorMessage = "E-posta adresini yazın.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yazın.")]
    [StringLength(50, ErrorMessage = "E-posta en fazla 50 karakter olabilir.")]
    public string Eposta { get; set; } = "";

    [Required(ErrorMessage = "Parolayı yazın.")]
    [StringLength(64, MinimumLength = 8, ErrorMessage = "Parola 8-64 karakter olmalı.")]
    public string Parola { get; set; } = "";

    [Required(ErrorMessage = "Parolayı tekrar yazın.")]
    [Compare(nameof(Parola), ErrorMessage = "Parolalar aynı değil.")]
    public string ParolaTekrar { get; set; } = "";
}
