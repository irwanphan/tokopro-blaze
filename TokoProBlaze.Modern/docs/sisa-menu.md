# Menu desktop yang belum ada di TokoProBlaze

Dipetakan 30/12/2026 dari menu web, `zMENU.Designer.vb` (lebih tua dari build desktop), dan tab Fitur klien ini.

## A. Dipakai sehari-hari atau jaring pengaman
| Kelompok | Menu |
|---|---|
| Posting & perbaikan | Invalid Posting (query memakai tabel `tbhpp` yang tidak ada di database ini) |

## B. Pengelolaan sistem
Berkas Perusahaan, Database (restore; backup sudah ada), Maintenance Data,
Setting Client-side, Extra Tools, Registrasi (ditunda).

## C. Tidak dipakai atau dicentang tanpa data
Tidak dicentang (31/12/2026): Proyek, Poin, Cabang (dan Export-Import cabang), Multi Currency.

Dicentang di Preferensi > Fitur, tetapi tabelnya kosong di dbnjalocal_lama: Penukaran Barang, Assembling, Konsinyasi, Memo.
Servis hanya berisi progres (8 baris), tanpa transaksi servis. Belum ada di web.

## C2. Fitur Preferensi yang belum didukung web
- Serial number: barang bernomor seri ditolak semua transaksi.
- Tanggal kadaluarsa: sudah ada di Faktur Beli, Terima Barang, Koreksi Stok, Retur Jual dan laporan Barang Expired (lihat kadaluarsa.md); Stok Awal belum.
- Batch number: tidak ada.
- Diskon persen di baris pembelian: web hanya rupiah.
- Harga per pelanggan: baru dipakai di Sampel Produk.
- Centang di tab Fitur hanya bisa dilihat, dan umumnya tidak menyembunyikan kolom di form web.

## D. Belum dipastikan dipakai atau tidak
Price Level, Batasan Barang, Batasan Komisi, Quick Edit, Tgl Kembali, Kas Kasir, Stok Selisih, SalesPro (rute, kota, alasan).
