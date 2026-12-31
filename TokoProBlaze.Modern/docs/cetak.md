# Menu Cetak (Extra Tools)

Cetak Kwitansi, Barcode, Label Harga, dan Alamat Kirim, mengikuti `frmCetak*` di TokoPro.

## Layout

- Web membaca langsung file `.repx` di `Rancangan/Lainnya` (layout klien), lalu `Default/` bila tidak ada.
  Posisi, ukuran, huruf, dan teks tetap mengikuti file itu, tanpa DevExpress.
- Folder diatur lewat konfigurasi API `Rancangan:Folder`; bila kosong dicari ke atas dari folder aplikasi.
- Yang dibaca hanya label, barcode, dan kotak. Script di dalam layout tidak dijalankan; tiga isian
  kwitansi dari script (terbilang, no. kwitansi, tanggal) dibuat ulang di web.
- Layout belum bisa diubah dari web.

## Catatan

- Cetak memakai dialog cetak browser: pilih ukuran kertas yang tertulis di layar, skala 100%, tanpa header/footer.
- Barcode digambar dengan bwip-js (MIT, `wwwroot/lib`).
- Kode harga dan tipe barcode terakhir disimpan di `tbumum`, seperti di desktop.
- Kwitansi 9 x 28,5 (FJ/26/12/000102) sudah dibandingkan dengan preview desktop: isi dan posisi cocok.
  Barcode, label harga, alamat kirim, dan dua ukuran kwitansi lain belum dibandingkan.
- Hasil cetak belum dicoba di printer.
