using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Melodi.Controllers;

// Çökme sayfası yerine anlaşılır bir Türkçe mesaj gösterir.
// Ayrıntılı hata, geliştirici için konsola yazılır.
[IgnoreAntiforgeryToken]   // hatalı bir POST da bu sayfaya düşebilir
public class HataController : Controller
{
    [Route("/Hata/{kod:int?}")]
    public IActionResult Index(int? kod)
    {
        var hata = HttpContext.Features.Get<IExceptionHandlerFeature>()?.Error;
        string mesaj;

        if (hata != null && BaglantiHatasiMi(hata))
            mesaj = "Veritabanına bağlanılamadı. PostgreSQL'in çalıştığını ve veritabanı parolasının doğru olduğunu kontrol edin.";
        else if (kod == 400)
            mesaj = "Gönderilen form geçersiz. Sayfayı yenileyip tekrar deneyin.";
        else if (kod == 403)
            mesaj = "Bu sayfayı yalnızca yöneticiler açabilir.";
        else if (kod == 413)
            mesaj = "Gönderilen dosya çok büyük. En fazla 20 MB yükleyebilirsiniz.";
        else if (kod == 404)
            mesaj = "Aradığınız sayfa bulunamadı.";
        else
            mesaj = "Beklenmeyen bir hata oluştu. Lütfen tekrar deneyin.";

        return View("Index", mesaj);
    }

    private static bool BaglantiHatasiMi(Exception hata)
    {
        // PostgresException sunucudan gelen hatadır: 28P01 yanlış parola, 3D000 veritabanı yok.
        if (hata is PostgresException pg)
            return pg.SqlState is "28P01" or "3D000";

        // Diğer NpgsqlException'lar: sunucuya hiç ulaşılamadı veya parola girilmedi.
        return hata is NpgsqlException;
    }
}
