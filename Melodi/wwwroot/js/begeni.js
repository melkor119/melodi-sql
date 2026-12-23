// Kalp düğmesi: sayfayı yenilemeden beğenir veya beğeniyi kaldırır.
document.addEventListener("click", async function (olay) {
    const dugme = olay.target.closest(".begen");
    if (!dugme) return;

    const begen = dugme.getAttribute("aria-pressed") !== "true";
    try {
        await sunucuyaGonder("/Kitaplik/Begen", { sarkiID: dugme.dataset.id, begen: begen });
        // Aynı şarkı sayfada birden çok yerde olabilir; hepsi güncellenir.
        for (const d of document.querySelectorAll(`.begen[data-id="${dugme.dataset.id}"]`)) {
            d.setAttribute("aria-pressed", begen);
        }
    } catch {
        const mesaj = document.createElement("p");
        mesaj.className = "mesaj mesaj-hata";
        mesaj.setAttribute("role", "alert");
        mesaj.textContent = "Beğeni kaydedilemedi. Sayfayı yenileyip tekrar deneyin.";
        document.getElementById("icerik").prepend(mesaj);
    }
});
