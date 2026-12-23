// data-onay özelliği olan formlar gönderilmeden önce kullanıcıya sorulur.
document.addEventListener("submit", function (olay) {
    const form = olay.target;
    if (!form.dataset.onay || form.dataset.onaylandi) return;

    olay.preventDefault();
    const pencere = document.getElementById("onay-penceresi");
    document.getElementById("onay-sorusu").textContent = form.dataset.onay;
    document.getElementById("onay-evet").onclick = function () {
        form.dataset.onaylandi = "evet";
        pencere.close();
        form.requestSubmit();
    };
    document.getElementById("onay-hayir").onclick = function () {
        pencere.close();
    };
    pencere.showModal();
});

// Çok büyük dosyayı göndermeden uyarır. Asıl kontrol sunucudadır (MuzikDosyalari.cs).
document.addEventListener("change", function (olay) {
    const girdi = olay.target;
    if (girdi.type !== "file" || girdi.files.length === 0) return;

    const mesaj = girdi.parentElement.querySelector("[data-valmsg-for]");
    const cokBuyuk = girdi.files[0].size > 20 * 1024 * 1024;
    mesaj.className = "field-validation-error";
    mesaj.textContent = cokBuyuk ? "Dosya 20 MB'tan büyük olamaz." : "";
    if (cokBuyuk) girdi.value = "";
});

// Sayfayı değiştirmeden sunucuya POST gönderir (beğeni ve dinleme kaydı için).
async function sunucuyaGonder(adres, alanlar) {
    const veri = new URLSearchParams(alanlar);
    veri.append("__RequestVerificationToken", document.querySelector("[name=__RequestVerificationToken]").value);
    const yanit = await fetch(adres, { method: "POST", body: veri });
    if (yanit.status !== 204) throw new Error("Beklenmeyen yanıt: " + yanit.status);
}
