# Kartu Transaksi Aset

Laporan desktop Lap Aset Tetap > Kartu Transaksi Aset. Web: menu Laporan (`/aset/kartu-transaksi`).

- Memakai query desktop (`Lap_KartuTransaksiAset.qry`, sama dengan bawaan) yang disalin ke `AssetCard.sql`.
- Pilih satu aset dan rentang tanggal. Kolom bawaan mengikuti desktop; harga, diskon, pajak, dan tipe form tersembunyi.
- Kolom Kode Proyek hanya terisi kalau modul Proyek aktif.
- Cetak belum ada.

## Hasil uji

Di `dbnjalocal_baru`, klien ini hanya punya dua baris transaksi beraset (Item Used `U/26/12/000001`); keduanya muncul pada
aset masing-masing.

Dibandingkan dengan desktop (build 2026.12.06r06) untuk aset `0016`: satu baris yang sama, dengan susunan kolom yang sama.
