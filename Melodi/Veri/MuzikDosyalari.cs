namespace Melodi.Veri;

// MP3 dosyalarını wwwroot/muzikler klasöründe saklar.
public class MuzikDosyalari
{
    private const string Klasor = "muzikler";
    private const long EnBuyukBoyut = 20 * 1024 * 1024;   // 20 MB

    private readonly string _klasorYolu;

    public MuzikDosyalari(IWebHostEnvironment ortam)
    {
        _klasorYolu = Path.Combine(ortam.WebRootPath, Klasor);
        Directory.CreateDirectory(_klasorYolu);
    }

    // Dosya uygunsa null, değilse kullanıcıya gösterilecek mesajı döndürür.
    public string? Kontrol(IFormFile? dosya, out int sure)
    {
        sure = 0;
        if (dosya == null || dosya.Length == 0)
            return "MP3 dosyası seçin.";
        if (dosya.Length > EnBuyukBoyut)
            return "Dosya 20 MB'tan büyük olamaz.";
        if (!Path.GetExtension(dosya.FileName).Equals(".mp3", StringComparison.OrdinalIgnoreCase))
            return "Yalnızca MP3 dosyası yükleyebilirsiniz.";

        // Uzantı değiştirilmiş olabilir; bu yüzden dosyanın içi de okunur.
        sure = SureOku(dosya);
        return sure > 0 ? null : "Bu dosya geçerli bir MP3 değil.";
    }

    // Dosyayı üretilen bir adla kaydeder, veritabanına yazılacak göreli yolu döndürür.
    public string Kaydet(IFormFile dosya)
    {
        var ad = Guid.NewGuid().ToString("N") + ".mp3";
        using var hedef = File.Create(Path.Combine(_klasorYolu, ad));
        dosya.CopyTo(hedef);
        return Klasor + "/" + ad;
    }

    // Örnek şarkıların dosyası olmayabilir; File.Delete olmayan dosyada hata vermez.
    public void Sil(string dosyaYolu)
    {
        File.Delete(Path.Combine(_klasorYolu, Path.GetFileName(dosyaYolu)));
    }

    // Süreyi saniye olarak okur; dosya MP3 (MPEG Layer 3) değilse 0 döner.
    private static int SureOku(IFormFile dosya)
    {
        try
        {
            using var akis = dosya.OpenReadStream();
            if (!Mp3GibiBasliyorMu(akis))
                return 0;

            using var mp3 = TagLib.File.Create(new YuklenenDosya(akis));
            var ses = mp3.Properties.Codecs.OfType<TagLib.Mpeg.AudioHeader>().FirstOrDefault();
            return ses.AudioLayer == 3 ? (int)Math.Round(ses.Duration.TotalSeconds) : 0;
        }
        catch (Exception)
        {
            // Bozuk dosyalarda TagLib farklı hatalar verebilir; hepsi "geçersiz dosya" demektir.
            return 0;
        }
    }

    // MP3 dosyası ya "ID3" etiketiyle ya da 11 tane 1 bitiyle (ses çerçevesi) başlar.
    private static bool Mp3GibiBasliyorMu(Stream akis)
    {
        int b0 = akis.ReadByte(), b1 = akis.ReadByte(), b2 = akis.ReadByte();
        akis.Position = 0;

        bool id3Etiketi = b0 == 'I' && b1 == 'D' && b2 == '3';
        bool sesCercevesi = b0 == 0xFF && b1 >= 0xE0;
        return id3Etiketi || sesCercevesi;
    }

    // TagLib normalde diskten okur; bu sınıf yüklenen dosyayı kaydetmeden okumasını sağlar.
    private class YuklenenDosya : TagLib.File.IFileAbstraction
    {
        public YuklenenDosya(Stream akis)
        {
            ReadStream = akis;
        }

        public string Name => "dosya.mp3";
        public Stream ReadStream { get; }
        public Stream WriteStream => ReadStream;
        public void CloseStream(Stream stream) { }   // akışı açan yer kapatır
    }
}
