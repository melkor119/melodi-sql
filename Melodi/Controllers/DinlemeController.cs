using Melodi.Veri;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Melodi.Controllers;

// Oynatıcı (oynatici.js) bir şarkının üçte biri dinlenince burayı çağırır.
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
        try
        {
            _sarkilar.DinlemeKaydet(User.KullaniciID(), sarkiID);
        }
        catch (PostgresException hata) when (hata.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            return NotFound();   // şarkı bu arada silinmiş
        }
        return NoContent();
    }
}
