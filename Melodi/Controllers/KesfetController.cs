using Melodi.Models;
using Melodi.Veri;
using Microsoft.AspNetCore.Mvc;

namespace Melodi.Controllers;

public class KesfetController : Controller
{
    private readonly SarkiDeposu _sarkilar;
    private readonly TurDeposu _turler;

    public KesfetController(SarkiDeposu sarkilar, TurDeposu turler)
    {
        _sarkilar = sarkilar;
        _turler = turler;
    }

    // Örnek adres: /?arama=tarkan&tur=1
    [HttpGet]
    public IActionResult Index(string? arama, int tur)
    {
        var sayfa = new KesfetSayfasi
        {
            // PostgreSQL metinleri "\0" karakterini kabul etmez, bu yüzden silinir.
            Arama = (arama ?? "").Replace("\0", "").Trim(),
            TurID = tur,
            Turler = _turler.Listele()
        };
        sayfa.Sarkilar = _sarkilar.Listele(sayfa.Arama, sayfa.TurID);

        // Arama yapılırken haftalık liste gösterilmez; sonuçlar üstte kalır.
        if (!sayfa.FiltreVar)
            sayfa.HaftaninSarkilari = _sarkilar.HaftaninSarkilari();

        if (User.Identity!.IsAuthenticated)
            _sarkilar.BegenilenleriIsaretle(User.KullaniciID(), sayfa.Sarkilar);

        return View(sayfa);
    }
}
