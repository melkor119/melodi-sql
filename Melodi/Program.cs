using System.Globalization;
using Melodi;
using Melodi.Veri;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Sunucu ve veritabanı adı appsettings.json'dan, parola user-secrets'tan gelir.
var baglanti = new NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Melodi"))
{
    Password = builder.Configuration["VeritabaniParolasi"]
};

builder.Services.AddSingleton(NpgsqlDataSource.Create(baglanti));
builder.Services.AddScoped<SarkiDeposu>();
builder.Services.AddScoped<KullaniciDeposu>();
builder.Services.AddScoped<TurDeposu>();
builder.Services.AddScoped<ListeDeposu>();
builder.Services.AddSingleton<MuzikDosyalari>();

// Çerezle giriş
builder.Services.AddScoped<OturumKontrolu>();
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(ayar =>
    {
        ayar.LoginPath = "/Hesap/Giris";
        ayar.ReturnUrlParameter = "donus";
        ayar.EventsType = typeof(OturumKontrolu);
    });

// Bütün POST formlarında CSRF belirteci aranır; başka bir site bizim adımıza form gönderemez.
builder.Services.AddControllersWithViews(ayar =>
    ayar.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// Sayılar ve tarihler Türkçe biçimde gösterilir.
CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("tr-TR");

var app = builder.Build();

app.UseExceptionHandler("/Hata");                  // beklenmeyen hatalar
app.UseStatusCodePagesWithReExecute("/Hata/{0}");  // 403, 404 gibi durum kodları
app.UseStaticFiles();                              // wwwroot klasörü

app.UseAuthentication();                           // kim olduğunu belirler
app.UseAuthorization();                            // yetkisi var mı bakar

app.MapControllerRoute("varsayilan", "{controller=Kesfet}/{action=Index}/{id?}");

app.Run();
