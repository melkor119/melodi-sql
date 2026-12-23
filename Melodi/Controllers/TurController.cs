using Melodi.Models;
using Melodi.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Melodi.Controllers;

// Tür yönetimi
[Authorize(Roles = "admin")]
public class TurController : Controller
{
    private readonly TurDeposu _turler;

    public TurController(TurDeposu turler)
    {
        _turler = turler;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(_turler.Listele());
    }

    [HttpGet]
    public IActionResult Ekle()
    {
        return View(new Tur());
    }

    [HttpPost]
    public IActionResult Ekle(Tur form)
    {
        if (!ModelState.IsValid)
            return View(form);

        try
        {
            _turler.Ekle(form.TurAdi.Trim());
        }
        catch (PostgresException hata) when (hata.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError(nameof(form.TurAdi), "Bu tür zaten var.");
            return View(form);
        }

        TempData["Mesaj"] = $"“{form.TurAdi}” türü eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Duzenle(int id)
    {
        var tur = _turler.Listele().Find(t => t.TurID == id);
        return tur == null ? NotFound() : View(tur);
    }

    [HttpPost]
    public IActionResult Duzenle(int id, Tur form)
    {
        if (!ModelState.IsValid)
            return View(form);

        try
        {
            if (!_turler.Guncelle(id, form.TurAdi.Trim()))
                return NotFound();
        }
        catch (PostgresException hata) when (hata.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            ModelState.AddModelError(nameof(form.TurAdi), "Bu tür zaten var.");
            return View(form);
        }

        TempData["Mesaj"] = "Tür güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Sil(int id)
    {
        try
        {
            if (_turler.Sil(id))
                TempData["Mesaj"] = "Tür silindi.";
            else
                TempData["Hata"] = "Tür bulunamadı.";
        }
        catch (PostgresException hata) when (hata.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            TempData["Hata"] = "Bu türde şarkılar var. Önce şarkıları silin veya türlerini değiştirin.";
        }
        return RedirectToAction(nameof(Index));
    }
}
