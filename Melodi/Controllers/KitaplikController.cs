using Melodi.Models;
using Melodi.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Melodi.Controllers;

// Kullanıcının kendi çalma listeleri ve beğendiği şarkılar
[Authorize]
public class KitaplikController : Controller
{
    private const string ListeYok = "Çalma listesi bulunamadı veya size ait değil.";

    private readonly ListeDeposu _listeler;
    private readonly SarkiDeposu _sarkilar;

    public KitaplikController(ListeDeposu listeler, SarkiDeposu sarkilar)
    {
        _listeler = listeler;
        _sarkilar = sarkilar;
    }

    private int KullaniciID => User.KullaniciID();

    [HttpGet]
    public IActionResult Index()
    {
        return View(new KitaplikSayfasi
        {
            Listeler = _listeler.Listele(KullaniciID),
            Begenilenler = _sarkilar.BegenilenSarkilar(KullaniciID)
        });
    }

    // Kalp düğmesi (begeni.js) çağırır.
    [HttpPost]
    public IActionResult Begen(int sarkiID, bool begen)
    {
        try
        {
            if (begen)
                _sarkilar.Begen(KullaniciID, sarkiID);
            else
                _sarkilar.BegeniyiKaldir(KullaniciID, sarkiID);
        }
        catch (PostgresException hata) when (hata.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return NotFound();   // şarkı bu arada silinmiş
        }
        return NoContent();
    }

    [HttpGet]
    public IActionResult Liste(int id)
    {
        var liste = _listeler.Getir(KullaniciID, id);
        if (liste == null)
            return ListeyeUlasilamadi();

        liste.Sarkilar = _sarkilar.ListedekiSarkilar(id);
        return View(liste);
    }

    [HttpGet]
    public IActionResult Ekle()
    {
        return View(new CalmaListesi());
    }

    [HttpPost]
    public IActionResult Ekle(CalmaListesi form)
    {
        if (!ModelState.IsValid)
            return View(form);

        _listeler.Ekle(KullaniciID, form.ListeAdi.Trim());
        TempData["Mesaj"] = $"“{form.ListeAdi}” oluşturuldu.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Duzenle(int id)
    {
        var liste = _listeler.Getir(KullaniciID, id);
        return liste == null ? ListeyeUlasilamadi() : View(liste);
    }

    [HttpPost]
    public IActionResult Duzenle(int id, CalmaListesi form)
    {
        if (!ModelState.IsValid)
            return View(form);
        if (!_listeler.YenidenAdlandir(KullaniciID, id, form.ListeAdi.Trim()))
            return ListeyeUlasilamadi();

        TempData["Mesaj"] = "Listenin adı değiştirildi.";
        return RedirectToAction(nameof(Liste), new { id });
    }

    [HttpPost]
    public IActionResult Sil(int id)
    {
        if (!_listeler.Sil(KullaniciID, id))
            return ListeyeUlasilamadi();

        TempData["Mesaj"] = "Liste silindi.";
        return RedirectToAction(nameof(Index));
    }

    // id: şarkı numarası. Şarkının ekleneceği liste bu sayfada seçilir.
    [HttpGet]
    public IActionResult ListeSec(int id)
    {
        var sarki = _sarkilar.Getir(id);
        if (sarki == null)
            return NotFound();

        ViewData["Sarki"] = sarki;
        return View(_listeler.Listele(KullaniciID));
    }

    [HttpPost]
    public IActionResult SarkiEkle(int listeID, int sarkiID)
    {
        try
        {
            _listeler.SarkiEkle(KullaniciID, listeID, sarkiID);
            TempData["Mesaj"] = "Şarkı listeye eklendi.";
        }
        catch (PostgresException hata) when (hata.SqlState == PostgresErrorCodes.RaiseException)
        {
            // sp_listeye_ekle içindeki RAISE EXCEPTION mesajı
            TempData["Hata"] = hata.MessageText;
            return RedirectToAction(nameof(Index));
        }
        return RedirectToAction(nameof(Liste), new { id = listeID });
    }

    [HttpPost]
    public IActionResult SarkiCikar(int listeID, int sarkiID)
    {
        if (_listeler.SarkiCikar(KullaniciID, listeID, sarkiID))
            TempData["Mesaj"] = "Şarkı listeden çıkarıldı.";
        else
            TempData["Hata"] = "Şarkı bu listede değil veya liste size ait değil.";
        return RedirectToAction(nameof(Liste), new { id = listeID });
    }

    private IActionResult ListeyeUlasilamadi()
    {
        TempData["Hata"] = ListeYok;
        return RedirectToAction(nameof(Index));
    }
}
