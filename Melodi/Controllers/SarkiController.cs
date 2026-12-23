using Melodi.Models;
using Melodi.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Melodi.Controllers;

// Şarkı yönetimi
[Authorize(Roles = "admin")]
public class SarkiController : Controller
{
    // 20 MB sınırını MuzikDosyalari kontrol eder ve mesaj verir.
    // Bu sınır daha yüksektir; yoksa istek mesaj gösterilemeden kesilir.
    private const long IstekSiniri = 100 * 1024 * 1024;

    private readonly SarkiDeposu _sarkilar;
    private readonly TurDeposu _turler;
    private readonly MuzikDosyalari _dosyalar;

    public SarkiController(SarkiDeposu sarkilar, TurDeposu turler, MuzikDosyalari dosyalar)
    {
        _sarkilar = sarkilar;
        _turler = turler;
        _dosyalar = dosyalar;
    }

    [HttpGet]
    public IActionResult Index()
    {
        return View(_sarkilar.Listele());
    }

    [HttpGet]
    public IActionResult Ekle()
    {
        return FormuGoster(new SarkiFormu());
    }

    [HttpPost]
    [RequestSizeLimit(IstekSiniri)]
    [RequestFormLimits(MultipartBodyLengthLimit = IstekSiniri)]
    public IActionResult Ekle(SarkiFormu form)
    {
        var dosyaHatasi = _dosyalar.Kontrol(form.Dosya, out int sure);
        if (dosyaHatasi != null)
            ModelState.AddModelError(nameof(form.Dosya), dosyaHatasi);
        if (!ModelState.IsValid)
            return FormuGoster(form);

        var dosyaYolu = _dosyalar.Kaydet(form.Dosya!);
        try
        {
            _sarkilar.Ekle(form, sure, dosyaYolu);
        }
        catch (Exception hata)
        {
            // Şarkı kaydedilemediyse dosyası da klasörde kalmasın.
            _dosyalar.Sil(dosyaYolu);
            if (!HatayiFormaYaz(hata))
                throw;
            return FormuGoster(form);
        }

        TempData["Mesaj"] = $"“{form.SarkiAdi}” eklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Duzenle(int id)
    {
        var sarki = _sarkilar.Getir(id);
        if (sarki == null)
            return NotFound();

        return FormuGoster(new SarkiFormu
        {
            SarkiAdi = sarki.SarkiAdi,
            SanatciAdi = sarki.SanatciAdi,
            AlbumAdi = sarki.AlbumAdi,
            TurID = sarki.TurID
        });
    }

    [HttpPost]
    public IActionResult Duzenle(int id, SarkiFormu form)
    {
        if (!ModelState.IsValid)
            return FormuGoster(form);

        try
        {
            _sarkilar.Guncelle(id, form);
        }
        catch (PostgresException hata) when (HatayiFormaYaz(hata))
        {
            return FormuGoster(form);
        }

        TempData["Mesaj"] = $"“{form.SarkiAdi}” güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public IActionResult Sil(int id)
    {
        var dosyaYolu = _sarkilar.Sil(id);
        if (dosyaYolu == null)
        {
            TempData["Hata"] = "Şarkı bulunamadı.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            _dosyalar.Sil(dosyaYolu);
            TempData["Mesaj"] = "Şarkı silindi.";
        }
        catch (IOException)
        {
            TempData["Hata"] = $"Şarkı silindi ama dosyası kullanımda olduğu için silinemedi: {dosyaYolu}";
        }
        return RedirectToAction(nameof(Index));
    }

    private IActionResult FormuGoster(SarkiFormu form)
    {
        ViewData["Turler"] = _turler.Listele();
        return View(form);
    }

    // Bilinen veritabanı hatalarını formda gösterir; bilinmeyen hatada false döner.
    private bool HatayiFormaYaz(Exception hata)
    {
        if (hata is not PostgresException pg)
            return false;

        if (pg.SqlState == PostgresErrorCodes.RaiseException)
            ModelState.AddModelError("", pg.MessageText);
        else if (pg.SqlState == PostgresErrorCodes.ForeignKeyViolation)
            ModelState.AddModelError("TurID", "Seçilen tür artık yok.");
        else
            return false;
        return true;
    }
}
