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

## Piutang
Menu **Laporan → Lap Penjualan**.

| Halaman | Asal di TokoPro | Isi |
|---|---|---|
| Daftar Piutang (`/penjualan/daftar-piutang`) | `Lap_DaftarPiutang2` | Dokumen yang belum lunas per tanggal: faktur, credit note, retur, servis, pelepasan aset, giro ditolak, giro belum cair |
| Aging Piutang (`/penjualan/aging-piutang`) | `Lap_AgingPiutang`, `Lap_AgingPiutangPerFaktur` | Sisa per umur dokumen (0–30 sampai lebih dari 180 hari), per pelanggan atau per faktur |
| Kartu Piutang (`/penjualan/kartu-piutang`) | `Lap_KartuPiutang` | Saldo awal, mutasi, dan saldo berjalan satu pelanggan, mata uang utama |

Umur dihitung dari **tanggal dokumen**, bukan jatuh tempo, seperti TokoPro. Klik baris di Daftar atau Aging membuka kartunya.

Berbeda dengan desktop: desktop lebih dulu memperbaiki penanda lunas (`bLunas`) saat membuka Daftar Piutang; versi web
hanya membaca. Opsi khusus `PAKAIAPPROVAL` (pelunasan yang belum disetujui tidak dihitung) belum didukung.

Pengujian: Daftar dan Aging sama dengan query asli per 31 Agustus 2025, 30 Juni 2026, dan 28 Desember 2026. Kartu
Piutang tujuh pelanggan untuk dua periode sama barisnya dan saldo akhirnya. Data uji hampir tidak punya giro ditolak,
servis, aset, maupun pelanggan pemungut PPN, jadi bagian itu belum teruji.

## Laba Rugi Penjualan
Menu **Laporan → Lap Penjualan**.

| Halaman | Asal di TokoPro | Isi |
|---|---|---|
| `/penjualan/laba-rugi` | `Lap_LRPerFaktur` | Per faktur dan retur |
| `/penjualan/laba-rugi?per=pelanggan` (`area`, `salesman`) | `Lap_LRPerPelanggan`, `Lap_LRPerArea`, `Lap_LRPerSalesman` | Rekap dari baris per faktur |
| `/penjualan/laba-rugi-item` | `Lap_LRPerItem2` | Satu baris per barang per dokumen |

Harga pokok = qty satuan kecil × (harga beli rata-rata + biaya kirim) dari sumber terakhir pada atau sebelum tanggal
jual: faktur beli, terima barang, repacking, konsinyasi, debit note, lalu nilai di kartu stok. Retur mengurangi angka;
retur atas pengiriman tidak ikut; piutang awal tidak ikut; biaya kirim ke pelanggan tidak dihitung sebagai nilai.

Dihitung di server, bukan dengan query desktop yang menggabungkan semua sumber harga pokok, sehingga sebulan penuh
selesai sekitar 1 detik (query asli sekitar 1 menit). Total per item bisa berbeda beberapa rupiah dari per faktur
karena pembulatan per baris, seperti di desktop.

Pengujian: Desember 2026, Maret 2026, dan beberapa hari di Maret 2026 serta Agustus 2025 sama dengan query asli untuk
per faktur, per item, per pelanggan, per area, dan per salesman. Paket, jasa, konsinyasi, debit note, dan mata uang
asing hampir tidak ada di data uji, jadi belum teruji.

## Belum ada
Detail Pesanan, Pengiriman, Retur, dan Penagihan; Daftar Piutang Master-Detail dan per Periode, Saldo Piutang,
Laba Rugi per Item Master-Detail dan per Serial Number, Laba Rugi Servis, kuantitas dan nilai, perbandingan, omzet,
komisi.
