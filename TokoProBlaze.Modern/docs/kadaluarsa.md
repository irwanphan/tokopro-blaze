# Tanggal kadaluarsa

Kolom "Tgl kadaluarsa" tampil kalau Preferensi "Pakai Tanggal Kadaluarsa" (`tbumum.bPakaiTanggalKadaluarsa`) dicentang,
seperti TokoPro lama. Ada di Faktur Pembelian, Terima Barang, Koreksi Stok dan Retur Penjualan.
Tanpa tanggal disimpan `9999-12-31`. Tanggal yang sudah tersimpan tetap dipertahankan walau preferensinya dimatikan.

Stok tidak dipecah per tanggal (`tbqty` tetap satu baris per barang dan gudang).

## Laporan Barang Expired

Menu Laporan > Lap Inventori. Query mengikuti `Daftar/frmBarangExpired.vb`, bawaan 90 hari. Sifat yang ikut terbawa:

- Satu baris per barang, gudang dan batch, memakai tanggal **terjauh** dari semua barang masuk. Barang dengan stok lama yang
  hampir kadaluarsa bisa tidak tampil kalau ada penerimaan baru bertanggal lebih jauh.
- "Qty Sisa" dijumlah dari transaksi, bukan dari stok (`tbqty`), jadi bisa berbeda dengan stok; stok awal tanpa batch tidak ikut.

## Belum

- Stok Awal (tanggalnya disimpan bersama batch number, yang belum didukung web).
- Retur Pembelian, Mutasi dan barang keluar tidak memilih tanggal, sama seperti TokoPro lama tanpa batch number.
