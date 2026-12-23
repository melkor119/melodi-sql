using System.Security.Claims;
using Melodi.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Melodi.Controllers;

// Oynatıcı (oynatici.js) bir şarkı çalmaya başladığında burayı çağırır.
[Authorize]
public class DinlemeController : Controller
{
    private readonly SarkiDeposu _sarkilar;

    public DinlemeController(SarkiDeposu sarkilar)
    {
        _sarkilar = sarkilar;
    }

    [HttpPost]
    public IActionResult Ekle(int sarkiID)
    {
        var kullaniciID = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        try
        {
            _sarkilar.DinlemeKaydet(kullaniciID, sarkiID);
        }
        catch (PostgresException hata) when (hata.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return NotFound();   // şarkı bu arada silinmiş
        }
        return NoContent();
    }
}
