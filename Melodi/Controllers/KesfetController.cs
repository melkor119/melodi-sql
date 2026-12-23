using Melodi.Veri;
using Microsoft.AspNetCore.Mvc;

namespace Melodi.Controllers;

public class KesfetController : Controller
{
    private readonly SarkiDeposu _sarkilar;

    public KesfetController(SarkiDeposu sarkilar)
    {
        _sarkilar = sarkilar;
    }

    public IActionResult Index()
    {
        return View(_sarkilar.Listele());
    }
}
