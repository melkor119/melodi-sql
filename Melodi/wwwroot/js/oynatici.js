// Alt çubuktaki müzik çalar.
const oynatici = document.getElementById("oynatici");
const ses = document.getElementById("ses");
const konum = document.getElementById("konum");
const mesajKutusu = document.getElementById("oynatici-mesaj");

let kuyruk = [];          // çalınacak şarkılar (tıklanan tablodaki bütün şarkılar)
let sira = -1;            // kuyrukta çalan şarkının yeri
let kaydedildi = false;   // bu başlatma için DinlemeKaydi yazıldı mı?

// ---------- Şarkı seçme ----------

// Sayfa içeriği değiştiği için tıklama tek tek düğmelerde değil, belgede dinlenir.
document.addEventListener("click", function (olay) {
    const dugme = olay.target.closest(".cal");
    if (!dugme) return;

    if (sira >= 0 && kuyruk[sira].id === dugme.dataset.id) {
        calDuraklat();
        return;
    }
    const dugmeler = [...dugme.closest("table").querySelectorAll(".cal")];
    kuyruk = dugmeler.map(d => ({ ...d.dataset }));   // id, ad, sanatci, dosya
    sarkiyiBaslat(dugmeler.indexOf(dugme));
});

function sarkiyiBaslat(yeniSira) {
    sira = yeniSira;
    kaydedildi = false;
    mesajGoster("");
    oynatici.hidden = false;

    const sarki = kuyruk[sira];
    document.getElementById("calan-ad").textContent = sarki.ad;
    document.getElementById("calan-sanatci").textContent = sarki.sanatci;
    document.getElementById("onceki").disabled = sira === 0;
    document.getElementById("sonraki").disabled = sira === kuyruk.length - 1;

    ses.src = "/" + sarki.dosya;
    oynat();
}

function calDuraklat() {
    if (ses.error) sarkiyiBaslat(sira);   // dosya açılamamıştı, yeniden dene
    else if (ses.paused) oynat();
    else ses.pause();
}

function oynat() {
    // Hata olursa aşağıdaki "error" olayı mesaj gösterir.
    ses.play().catch(function () { });
}

document.getElementById("cal-duraklat").addEventListener("click", calDuraklat);
document.getElementById("onceki").addEventListener("click", () => sarkiyiBaslat(sira - 1));
document.getElementById("sonraki").addEventListener("click", () => sarkiyiBaslat(sira + 1));

// ---------- Ses olayları ----------

// Şarkının üçte biri dinlenince bir kez kaydedilir. "timeupdate" çalarken sürekli oluşur.
ses.addEventListener("timeupdate", function () {
    if (!kaydedildi && dinlenenSure() >= ses.duration / 3) {
        kaydedildi = true;
        dinlemeKaydet(kuyruk[sira].id);
    }
});

// ses.played gerçekten çalınan aralıkları tutar; ileri sarılarak atlanan yerler içinde yoktur.
function dinlenenSure() {
    let toplam = 0;
    for (let i = 0; i < ses.played.length; i++)
        toplam += ses.played.end(i) - ses.played.start(i);
    return toplam;
}

ses.addEventListener("ended", function () {
    kaydedildi = false;   // aynı şarkı baştan çalınırsa yeni bir dinleme sayılır
    if (sira < kuyruk.length - 1) sarkiyiBaslat(sira + 1);
    else ses.load();      // son şarkı: dosyayı başa alır ve dinlenen süreyi sıfırlar
});

ses.addEventListener("error", function () {
    mesajGoster(`“${kuyruk[sira].ad}” çalınamadı: MP3 dosyası bulunamadı veya bozuk (${kuyruk[sira].dosya}).`);
    dugmeleriGuncelle();
});

ses.addEventListener("play", dugmeleriGuncelle);
ses.addEventListener("pause", dugmeleriGuncelle);
document.addEventListener("sayfa-degisti", dugmeleriGuncelle);

// ---------- Konum ve ses düzeyi ----------

ses.addEventListener("durationchange", konumuGuncelle);
ses.addEventListener("timeupdate", konumuGuncelle);
konum.addEventListener("input", () => ses.currentTime = konum.value);
document.getElementById("ses-duzeyi").addEventListener("input", olay => ses.volume = olay.target.value);

function konumuGuncelle() {
    const toplam = ses.duration || 0;   // dosya yüklenene kadar duration NaN'dır
    konum.max = Math.floor(toplam);
    konum.value = Math.floor(ses.currentTime);
    konum.setAttribute("aria-valuetext", `${sureYaz(ses.currentTime)} / ${sureYaz(toplam)}`);
    document.getElementById("gecen").textContent = sureYaz(ses.currentTime);
    document.getElementById("toplam").textContent = sureYaz(toplam);
}

function sureYaz(saniye) {
    const s = Math.floor(saniye);
    return Math.floor(s / 60) + ":" + String(s % 60).padStart(2, "0");
}

// ---------- Yardımcılar ----------

async function dinlemeKaydet(sarkiID) {
    try {
        await sunucuyaGonder("/Dinleme/Ekle", { sarkiID: sarkiID });
    } catch {
        mesajGoster("Şarkı çalıyor ama dinleme kaydedilemedi. Yeniden giriş yapmayı deneyin.");
    }
}

function mesajGoster(metin) {
    mesajKutusu.textContent = metin;
    mesajKutusu.hidden = metin === "";
}

// Çalan şarkının düğmelerinde duraklat, diğerlerinde çal simgesi görünür.
function dugmeleriGuncelle() {
    if (sira < 0) return;
    const caliyor = !ses.paused && !ses.error;

    for (const dugme of document.querySelectorAll(".cal")) {
        const buSarki = dugme.dataset.id === kuyruk[sira].id;
        dugme.classList.toggle("cal-secili", buSarki);
        simgeAyarla(dugme, buSarki && caliyor, dugme.dataset.ad + ": ");
    }
    simgeAyarla(document.getElementById("cal-duraklat"), caliyor, "");
}

function simgeAyarla(dugme, caliyor, onEk) {
    dugme.querySelector("use").setAttribute("href", caliyor ? "#ikon-duraklat" : "#ikon-cal");
    dugme.setAttribute("aria-label", onEk + (caliyor ? "duraklat" : "çal"));
}
