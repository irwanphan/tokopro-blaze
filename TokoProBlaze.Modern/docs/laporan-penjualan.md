# Laporan penjualan

## Detail Faktur Penjualan
Menu **Daftar → Penjualan → Detail Faktur Penjualan** (`/penjualan/detail-faktur`), mengikuti `Det_FJ` TokoPro.

Satu baris per barang di faktur jual pada rentang tanggal; isi paket tidak ikut; faktur berstatus PENDING ikut, seperti
desktop. Retur tidak mengurangi angka. Baris grup menampilkan jumlah baris, qty satuan kecil (bila satuannya sama), dan
total Net, sehingga bisa dibaca sebagai rekap per barang, pelanggan, salesman, atau area.

Berbeda dengan desktop: kolom yang disediakan lebih sedikit (belum ada Custom barang/pelanggan, Qty1–Qty4, diskon
bertingkat, pembayaran, serial number, RJ/CN), dan paling banyak 30.000 baris sekali tampil.

Pengujian: Desember 2026, Maret 2026, dan Juli–Agustus 2025 (20.902 baris) sama dengan query asli TokoPro untuk tanggal,
barang, pelanggan, salesman, area, qty, harga, diskon, DPP, PPN, biaya kirim, total, dan nomor faktur pajak.

## Belum ada
Detail Pesanan, Pengiriman, Retur, dan Penagihan; semua laporan di menu Lap Penjualan (piutang, kuantitas dan nilai,
perbandingan, omzet, komisi, laba rugi penjualan).
