using Melodi.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Melodi.Controllers;

// Buradaki her adres sunucuda kontrol edilir: admin olmayan 403 alır.
[Authorize(Roles = "admin")]
public class YonetimController : Controller
{
    private readonly KullaniciDeposu _kullanicilar;

    public YonetimController(KullaniciDeposu kullanicilar)
    {
        _kullanicilar = kullanicilar;
    }

    [HttpGet]
    public IActionResult Kullanicilar()
    {
        return View(_kullanicilar.Listele());
    }

    [HttpPost]
    public IActionResult RolDegistir(int id, string rol)
    {
        if (rol != "admin" && rol != "uye")
            return BadRequest();

        try
        {
            if (_kullanicilar.RolDegistir(id, rol))
                TempData["Mesaj"] = "Kullanıcının rolü değiştirildi.";
            else
                TempData["Hata"] = "Kullanıcı bulunamadı.";
        }
        catch (PostgresException hata) when (hata.SqlState == PostgresErrorCodes.RaiseException)
        {
            // Tetikleyicideki RAISE EXCEPTION mesajı
            TempData["Hata"] = hata.MessageText;
        }
        return RedirectToAction(nameof(Kullanicilar));
    }

    [HttpPost]
    public IActionResult Sil(int id)
    {
        try
        {
            if (_kullanicilar.Sil(id))
                TempData["Mesaj"] = "Kullanıcı silindi.";
            else
                TempData["Hata"] = "Kullanıcı bulunamadı.";
        }
        catch (PostgresException hata) when (hata.SqlState == PostgresErrorCodes.RaiseException)
        {
            // Son admin silinmek istendi: mesaj trg_son_admin tetikleyicisinden gelir.
            TempData["Hata"] = hata.MessageText;
        }
        return RedirectToAction(nameof(Kullanicilar));
    }
}
