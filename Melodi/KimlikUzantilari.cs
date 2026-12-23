using System.Security.Claims;

namespace Melodi;

public static class KimlikUzantilari
{
    // Giriş yapan kullanıcının numarası. Formdan değil, şifreli çerezden okunur.
    public static int KullaniciID(this ClaimsPrincipal kullanici)
    {
        return int.Parse(kullanici.FindFirstValue(ClaimTypes.NameIdentifier)!);
    }
}
