using System.Globalization;
using Melodi.Veri;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

// Sunucu ve veritabanı adı appsettings.json'dan, parola user-secrets'tan gelir.
var baglanti = new NpgsqlConnectionStringBuilder(builder.Configuration.GetConnectionString("Melodi"))
{
    Password = builder.Configuration["VeritabaniParolasi"]
};

builder.Services.AddSingleton(NpgsqlDataSource.Create(baglanti));
builder.Services.AddScoped<SarkiDeposu>();
builder.Services.AddControllersWithViews();

// Sayılar ve tarihler Türkçe biçimde gösterilir.
CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("tr-TR");

var app = builder.Build();

app.UseExceptionHandler("/Hata");                  // beklenmeyen hatalar
app.UseStatusCodePagesWithReExecute("/Hata/{0}");  // 404 gibi durum kodları
app.UseStaticFiles();                              // wwwroot klasörü

app.MapControllerRoute("varsayilan", "{controller=Kesfet}/{action=Index}/{id?}");

app.Run();
