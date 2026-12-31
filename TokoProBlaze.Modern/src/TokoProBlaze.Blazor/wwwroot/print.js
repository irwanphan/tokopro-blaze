// Menggambar barcode di lembar cetak. Butuh lib/bwip-js-min.js.
window.tokoPrint = {
    // Perancang: geser, ubah ukuran, dan tombol panah. Hasilnya dikirim dalam milimeter.
    designer(sheet, page) {
        const mmPerPixel = () => parseFloat(sheet.style.width) / sheet.clientWidth;
        let drag = null, chosen = null;
        sheet.addEventListener('pointerdown', event => {
            const box = event.target.closest('[data-item]');
            if (!box) return;
            event.preventDefault();
            sheet.focus({ preventScroll: true });
            chosen = box.dataset.item;
            drag = {
                box, x: event.clientX, y: event.clientY, resize: event.target.hasAttribute('data-resize'),
                left: parseFloat(box.style.left), top: parseFloat(box.style.top),
                width: parseFloat(box.style.width), height: parseFloat(box.style.height), dx: 0, dy: 0
            };
            sheet.setPointerCapture(event.pointerId);
        });
        sheet.addEventListener('pointermove', event => {
            if (!drag) return;
            if (Math.abs(event.clientX - drag.x) + Math.abs(event.clientY - drag.y) < 3 && !drag.dx && !drag.dy) return;
            drag.dx = (event.clientX - drag.x) * mmPerPixel();
            drag.dy = (event.clientY - drag.y) * mmPerPixel();
            const style = drag.box.style;
            if (drag.resize) {
                style.width = Math.max(1, drag.width + drag.dx) + 'mm';
                style.height = Math.max(1, drag.height + drag.dy) + 'mm';
            } else {
                style.left = drag.left + drag.dx + 'mm';
                style.top = drag.top + drag.dy + 'mm';
            }
        });
        sheet.addEventListener('pointerup', () => {
            if (!drag) return;
            const { box, resize, dx, dy } = drag;
            drag = null;
            if (!dx && !dy) page.invokeMethodAsync('Selected', box.dataset.item);
            else page.invokeMethodAsync('Dragged', box.dataset.item, resize ? 0 : dx, resize ? 0 : dy, resize ? dx : 0, resize ? dy : 0);
        });
        sheet.addEventListener('keydown', event => {
            const step = { ArrowLeft: [-0.5, 0], ArrowRight: [0.5, 0], ArrowUp: [0, -0.5], ArrowDown: [0, 0.5] }[event.key];
            if (!step || !chosen) return;
            event.preventDefault();
            page.invokeMethodAsync('Dragged', chosen, step[0], step[1], 0, 0);
        });
    },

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
