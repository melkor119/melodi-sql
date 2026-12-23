using System.Security.Claims;
using Melodi.Models;
using Melodi.Veri;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Melodi.Controllers;

public class HesapController : Controller
{
    private readonly KullaniciDeposu _kullanicilar;

    public HesapController(KullaniciDeposu kullanicilar)
    {
        _kullanicilar = kullanicilar;
    }

    [HttpGet]
    public IActionResult Kayit()
    {
        return View(new KayitFormu());
    }

    [HttpPost]
    public IActionResult Kayit(KayitFormu form)
    {
        if (!ModelState.IsValid)
            return View(form);

        try
        {
            _kullanicilar.Ekle(form.KullaniciAdi, form.Eposta.Trim().ToLowerInvariant(), form.Parola);
        }
        catch (PostgresException hata) when (hata.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // Hangi UNIQUE kısıtının ihlal edildiğine göre mesaj ilgili alana yazılır.
            if (hata.ConstraintName == "kullanici_eposta_key")
                ModelState.AddModelError(nameof(form.Eposta), "Bu e-posta ile açılmış bir hesap var.");
            else
                ModelState.AddModelError(nameof(form.KullaniciAdi), "Bu kullanıcı adı alınmış.");
            return View(form);
        }

        TempData["Mesaj"] = "Hesabınız oluşturuldu. Şimdi giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Giris));
    }

    [HttpGet]
    public IActionResult Giris(string? donus)
    {
        ViewData["Donus"] = donus;
        return View(new GirisFormu());
    }

    [HttpPost]
    public async Task<IActionResult> Giris(GirisFormu form, string? donus)
    {
        ViewData["Donus"] = donus;
        if (!ModelState.IsValid)
            return View(form);

        var kullanici = _kullanicilar.GirisYap(form.KullaniciAdi.Trim().ToLowerInvariant(), form.Parola);
        if (kullanici == null)
        {
            // Hangisinin yanlış olduğu söylenmez; başkasının hesabı olup olmadığı anlaşılmasın.
            ModelState.AddModelError("", "Kullanıcı adı veya parola yanlış.");
            return View(form);
        }

        // Çereze yazılan bilgiler. Çerez şifrelidir, kullanıcı değiştiremez.
        var bilgiler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.KullaniciID.ToString()),
            new(ClaimTypes.Name, kullanici.KullaniciAdi),
            new(ClaimTypes.Role, kullanici.Rol)
        };
        var kimlik = new ClaimsIdentity(bilgiler, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(new ClaimsPrincipal(kimlik));

        // Yalnızca bu sitedeki bir adrese dönülür.
        if (Url.IsLocalUrl(donus))
            return LocalRedirect(donus);
        return RedirectToAction("Index", "Kesfet");
    }

    [HttpPost]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync();
        return RedirectToAction("Index", "Kesfet");
    }
}
