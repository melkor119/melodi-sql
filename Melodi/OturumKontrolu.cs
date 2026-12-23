using System.Security.Claims;
using Melodi.Veri;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Npgsql;

namespace Melodi;

// Giriş çerezinin davranışını belirler.
public class OturumKontrolu : CookieAuthenticationEvents
{
    private readonly KullaniciDeposu _kullanicilar;

    public OturumKontrolu(KullaniciDeposu kullanicilar)
    {
        _kullanicilar = kullanicilar;
    }

    // Her istekte çerezdeki rol veritabanıyla karşılaştırılır. Böylece rolü değişen
    // kullanıcı, eski çereziyle eski yetkisini kullanamaz; yeniden giriş yapar.
    public override async Task ValidatePrincipal(CookieValidatePrincipalContext context)
    {
        try
        {
            var id = int.Parse(context.Principal!.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var cerezdekiRol = context.Principal!.FindFirstValue(ClaimTypes.Role);

            if (_kullanicilar.RolGetir(id) != cerezdekiRol)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync();
            }
        }
        catch (NpgsqlException)
        {
            // Rol doğrulanamıyorsa bu istek giriş yapılmamış sayılır.
            context.RejectPrincipal();
        }
    }

    // Yetkisiz istekte yönlendirme yerine 403 döner; mesajı HataController gösterir.
    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        return Task.CompletedTask;
    }
}
