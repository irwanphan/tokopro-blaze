// Menggambar barcode di lembar cetak. Butuh lib/bwip-js-min.js.
window.tokoPrint = {
    barcodes() {
        const types = { code11: 'code11', code128: 'code128', ean128: 'code128', code39: 'code39', code93: 'code93', ean13: 'ean13', ean8: 'ean8' };
        for (const box of document.querySelectorAll('[data-barcode]')) {
            if (box.dataset.done) continue;
            box.dataset.done = '1';
            const text = box.dataset.value;
            if (!text) continue;
            try {
                const bcid = types[(box.dataset.barcode || 'code128').toLowerCase()] || 'code128';
                box.innerHTML = bwipjs.toSVG({ bcid, text });
                // Batang direntangkan selebar kontrol; angkanya ditulis terpisah supaya tidak ikut gepeng.
                const bars = box.firstElementChild;
                bars.setAttribute('preserveAspectRatio', 'none');
                bars.setAttribute('style', 'display:block;width:100%;height:calc(100% - 3mm)');
                const caption = document.createElement('div');
                caption.textContent = text;
                caption.setAttribute('style', 'height:3mm;line-height:3mm;font:7pt Tahoma,sans-serif;text-align:center');
                box.appendChild(caption);
            } catch (error) {
                box.textContent = 'Barcode tidak bisa dibuat untuk tipe ini.';
                box.style.fontSize = '6pt';
            }
        }
    }
};
