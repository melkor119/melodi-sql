// Müzik kesilmesin diye bağlantılar ve formlar tam sayfa yüklemez:
// yeni sayfa arka planda istenir, yalnızca üst çubuk ve içerik değiştirilir.
// JavaScript çalışmazsa site normal bağlantılarla yine çalışır.

let sonIstek = 0;

async function sayfaAc(adres, secenekler, gecmiseEkle) {
    const istek = ++sonIstek;
    const yanit = await fetch(adres, secenekler);
    const belge = new DOMParser().parseFromString(await yanit.text(), "text/html");
    if (istek !== sonIstek) return;   // bu arada başka bir sayfaya tıklandı

    document.title = belge.title;
    document.querySelector(".ust-cubuk").replaceWith(belge.querySelector(".ust-cubuk"));
    document.getElementById("icerik").replaceWith(belge.getElementById("icerik"));

    // yanit.url, sunucunun yönlendirdiği son adrestir.
    if (gecmiseEkle) history.pushState(null, "", yanit.url);
    window.scrollTo(0, 0);
    document.getElementById("icerik").focus();
    document.dispatchEvent(new Event("sayfa-degisti"));
}

function baglantiHatasi() {
    const mesaj = document.createElement("p");
    mesaj.className = "mesaj mesaj-hata";
    mesaj.setAttribute("role", "alert");
    mesaj.textContent = "Sunucuya ulaşılamadı. Uygulamanın çalıştığını kontrol edip tekrar deneyin.";
    document.getElementById("icerik").prepend(mesaj);
}

document.addEventListener("click", function (olay) {
    const baglanti = olay.target.closest("a[href]");
    if (!baglanti || baglanti.origin !== location.origin) return;
    if (baglanti.getAttribute("href").startsWith("#")) return;
    if (olay.ctrlKey || olay.shiftKey || olay.metaKey || olay.altKey) return;   // yeni sekmede açma

    olay.preventDefault();
    sayfaAc(baglanti.href, {}, true).catch(baglantiHatasi);
});

document.addEventListener("submit", function (olay) {
    const form = olay.target;
    // data-tam-sayfa: giriş ve çıkışta sayfa bilerek baştan yüklenir, müzik durur.
    if (olay.defaultPrevented || form.hasAttribute("data-tam-sayfa")) return;

    olay.preventDefault();
    const veri = new FormData(form);

    // Arama formu GET kullanır: alanlar adrese yazılır.
    if (form.method === "get") {
        sayfaAc(form.action.split("?")[0] + "?" + new URLSearchParams(veri), {}, true).catch(baglantiHatasi);
        return;
    }

    const dugme = olay.submitter;
    if (dugme) dugme.disabled = true;   // çift tıklama iki kayıt oluşturmasın

    sayfaAc(form.action, { method: "POST", body: veri }, true).catch(function () {
        if (dugme) dugme.disabled = false;
        baglantiHatasi();
    });
});

// Tarayıcının geri ve ileri düğmeleri
window.addEventListener("popstate", function () {
    sayfaAc(location.href, {}, false).catch(baglantiHatasi);
});
