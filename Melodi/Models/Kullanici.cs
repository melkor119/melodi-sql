namespace Melodi.Models;

// Parola özeti (sifre sütunu) bilerek burada yoktur: veritabanından dışarı çıkmaz.
public class Kullanici
{
    public int KullaniciID { get; set; }
    public string KullaniciAdi { get; set; } = "";
    public string Eposta { get; set; } = "";
    public string Rol { get; set; } = "";
}
