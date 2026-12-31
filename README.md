# Melodi

BMT-311 Veritabanı dersi için hazırlanmış, yerel bilgisayarda çalışan MP3 dinleme sitesi.

- **Uygulama:** ASP.NET Core MVC (.NET 10), C#, Razor, sade CSS ve JavaScript
- **Veritabanı:** PostgreSQL 17
- **Veri erişimi:** Npgsql ile parametreli SQL. Entity Framework kullanılmadı; bütün sorgular `Melodi/Veri` klasöründe görülebilir.

| Kullanıcı türü | Yapabildikleri |
|---|---|
| Ziyaretçi | Şarkıları listeler, arar, kayıt olur |
| Üye (`uye`) | Şarkı dinler, beğenir, kendi çalma listelerini yönetir |
| Yönetici (`admin`) | Üyenin yaptıklarına ek olarak şarkıları, türleri ve kullanıcıları (rol değiştirme, silme) yönetir |

## Başka bir bilgisayarda kurulum

Komutlar Windows PowerShell içindir ve projenin ana klasöründe çalıştırılır.

### 1. Gerekli programlar

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [PostgreSQL 17](https://www.postgresql.org/download/windows/) (kurulumda `postgres` kullanıcısı için belirlediğiniz parolayı unutmayın)
- [Git](https://git-scm.com/download/win)

### 2. Projeyi indirin

```powershell
git clone https://github.com/melkor119/melodi-sql.git
cd melodi-sql
```

### 3. Veritabanını oluşturun

PostgreSQL komutlarını bu pencerede kullanılabilir yapın:

```powershell
$env:Path += ";C:\Program Files\PostgreSQL\17\bin"
```

Boş veritabanını oluşturun ve betikleri **bu sırayla** çalıştırın. Her komut PostgreSQL parolasını sorar.

```powershell
createdb -U postgres -T template0 -E UTF8 muzik_mp3
psql -U postgres -d muzik_mp3 -v ON_ERROR_STOP=1 -f sql/melodi_temel.sql
psql -U postgres -d muzik_mp3 -v ON_ERROR_STOP=1 -f sql/melodi_ek.sql
psql -U postgres -d muzik_mp3 -v ON_ERROR_STOP=1 -f sql/melodi_ornek_veri.sql
```

| Betik | İçeriği |
|---|---|
| `melodi_temel.sql` | 7 temel tablo |
| `melodi_ek.sql` | Ek sütun ve tablolar, fonksiyonlar, prosedürler, tetikleyiciler |
| `melodi_ornek_veri.sql` | Tanıtım hesapları, 12 şarkı, listeler, dinlemeler (isteğe bağlı) |

Betikler var olan veriyi silmez. Bir betik ikinci kez çalıştırılırsa hata verir ve hiçbir şeyi değiştirmez.

### 4. Veritabanı parolasını kaydedin

Parola kaynak kodda durmaz; .NET user-secrets ile Windows kullanıcı klasörünüzde saklanır.

```powershell
$parola = Read-Host "PostgreSQL parolası"
dotnet user-secrets set VeritabaniParolasi $parola --project Melodi
```

Sunucu adresi, port veya kullanıcı adı farklıysa `Melodi/appsettings.json` içindeki `ConnectionStrings` satırını değiştirin.

### 5. Çalıştırın

```powershell
dotnet run --project Melodi
```

Tarayıcıda <http://localhost:5001> adresini açın. Durdurmak için `Ctrl+C` kullanın.

## Tanıtım hesapları

Bu hesaplar yalnızca yerel tanıtım içindir.

| Kullanıcı adı | Parola | Rol |
|---|---|---|
| `admin` | `Admin123!` | Yönetici |
| `ayse` | `Uye12345!` | Üye |
| `mehmet` | `Uye12345!` | Üye |

## MP3 dosyaları

MP3 dosyaları telif hakları nedeniyle depoya eklenmez. Şarkı bilgisi veritabanında, dosyanın kendisi `Melodi/wwwroot/muzikler` klasöründedir. Bir şarkının dosyası yoksa oynatıcı eksik dosyanın adını gösterir.

**Başka bilgisayara taşımak için** klasörü kopyalayın (`D:\yedek` örnek bir yoldur):

```powershell
# Eski bilgisayarda
Copy-Item Melodi\wwwroot\muzikler D:\yedek\muzikler -Recurse

# Yeni bilgisayarda
Copy-Item D:\yedek\muzikler\*.mp3 Melodi\wwwroot\muzikler
```

Örnek şarkılara ses eklemek için dosyaları şu adlarla koyun: `simarik.mp3`, `kuzu-kuzu.mp3`, `hadi-bakalim.mp3`, `gulumse.mp3`, `sari-cizmeli-mehmet-aga.mp3`, `gulpembe.mp3`, `her-seyi-yak.mp3`, `bir-kadin-cizeceksin.mp3`, `neyim-var-ki.mp3`, `bohemian-rhapsody.mp3`, `billie-jean.mp3`, `so-what.mp3`.

Yeni şarkılar **Yönetim → Şarkılar → Şarkı ekle** sayfasından yüklenir.

## Yedekleme ve geri yükleme

Tam yedek iki parçadır: **veritabanı** ve **`muzikler` klasörü**. Yalnızca biri taşınırsa şarkılar çalmaz veya listede görünmez.

**Yedek alma:**

```powershell
pg_dump -U postgres -F c -f muzik_mp3.backup muzik_mp3
```

**Geri yükleme:** Yedek, boş bir veritabanına yüklenir. Bu durumda 3. adımdaki betikler çalıştırılmaz; tablolar, fonksiyonlar ve veriler yedeğin içindedir.

```powershell
createdb -U postgres -T template0 -E UTF8 muzik_mp3
pg_restore -U postgres -d muzik_mp3 --exit-on-error muzik_mp3.backup
```

`muzik_mp3` adında bir veritabanı zaten varsa `createdb` hata verir ve ona dokunmaz. Yedeği denemek için iki komutta da farklı bir ad kullanabilirsiniz, örneğin `muzik_mp3_deneme`.

Yedek dosyası kullanıcı bilgilerini içerir; depoya eklemeyin.

## Ders gereksinimleri

| Gereksinim | Nerede karşılanıyor |
|---|---|
| C# ve PostgreSQL | `Melodi/` (ASP.NET Core MVC), `sql/`, bağlantı: `Melodi/Program.cs` |
| Giriş | `Controllers/HesapController.cs`, `Veri/KullaniciDeposu.cs` (pgcrypto `crypt()`) |
| En az 2 kullanıcı türü | `Kullanici.rol` (`admin` / `uye`), `[Authorize(Roles = "admin")]`, `OturumKontrolu.cs` |
| CRUD 1: Şarkı | `Controllers/SarkiController.cs`, `Veri/SarkiDeposu.cs` |
| CRUD 2: Tür | `Controllers/TurController.cs`, `Veri/TurDeposu.cs` |
| CRUD 3: Çalma listesi | `Controllers/KitaplikController.cs`, `Veri/ListeDeposu.cs` |
| Saklı prosedürler | `sp_sarki_ekle`, `sp_sarki_guncelle`, `sp_listeye_ekle` (`sql/melodi_ek.sql`) |
| Fonksiyonlar | `fn_haftanin_sarkilari`, `fn_album_bul_veya_ekle` (`sql/melodi_ek.sql`) |
| Tetikleyiciler | `trg_dinleme_sayac`, `trg_son_admin` (`sql/melodi_ek.sql`) |
| Normalizasyon | `sql/melodi_temel.sql`, aşağıdaki bölüm |

### Normalizasyon

Tasarım üçüncü normal formdadır (3NF); bilerek bırakılmış tek istisna `dinlenmeSayisi` sütunudur.

| Kural | Bu projede |
|---|---|
| **1NF:** Her alanda tek değer | Bir listenin şarkıları virgülle yazılmaz; `ListeSarki` tablosunda her şarkı ayrı satırdır. |
| **2NF:** Birleşik anahtarın tamamına bağlılık | `ListeSarki.eklenmeTarihi`, hem listeye hem şarkıya bağlıdır. Şarkının adı burada tekrarlanmaz. |
| **3NF:** Anahtar olmayan alana bağlılık yok | Sanatçı `Sarki` tablosunda tutulmaz; `Sarki → Album → Sanatci` yoluyla bulunur. |
| **Bilinçli istisna** | `Sarki.dinlenmeSayisi`, `DinlemeKaydi` satırları sayılarak bulunabilir. Her listelemede saymamak için saklanır; `trg_dinleme_sayac` güncel tutar. |

### Engellenen işlemler

| İşlem | Engelleyen |
|---|---|
| Aynı şarkıyı bir listeye iki kez eklemek | `ListeSarki` birincil anahtarı ve `sp_listeye_ekle` |
| Başkasının listesini değiştirmek | `sp_listeye_ekle` ve `ListeDeposu.cs` sorgularındaki `kullaniciID` koşulu |
| Son yöneticiyi silmek veya üye yapmak | `trg_son_admin` |
| Şarkısı olan bir türü silmek | `Sarki.turID` yabancı anahtarı |
| Üyenin yönetim adresini açması | `[Authorize(Roles = "admin")]` |

## Klasörler

```text
sql/                 Veritabanı betikleri
kontrol.sql          Veritabanında ne olduğunu listeler, hiçbir şeyi değiştirmez
Melodi/
  Program.cs         Ayarlar ve uygulamanın başlangıcı
  Controllers/       Adresleri karşılayan sınıflar
  Veri/              SQL sorguları ve MP3 dosya işlemleri
  Models/            Sayfaların kullandığı veri sınıfları
  Views/             Razor sayfaları
  wwwroot/           CSS, JavaScript ve MP3 dosyaları
```

## Sık karşılaşılan sorunlar

| Belirti | Çözüm |
|---|---|
| “Veritabanına bağlanılamadı” mesajı | PostgreSQL hizmetinin çalıştığını kontrol edin, 4. adımdaki parolayı yeniden kaydedin. |
| `psql` veya `createdb` tanınmıyor | 3. adımdaki `$env:Path` satırını aynı pencerede çalıştırın. |
| Şarkı için “MP3 dosyası bulunamadı veya bozuk” | Mesajdaki dosyayı `Melodi/wwwroot/muzikler` klasörüne koyun. |
| Haftalık liste boş | Liste yalnızca son 7 günü gösterir. Birkaç şarkı çalın. |
| 5001 numaralı port kullanımda | `Melodi/Properties/launchSettings.json` içindeki `applicationUrl` değerini değiştirin. |
