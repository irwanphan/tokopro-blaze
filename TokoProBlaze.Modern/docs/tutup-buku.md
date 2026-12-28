# Posting Tutup Buku

Ikon **Pengaturan** di bar atas > Posting Transaksi > Posting Tutup Buku (`/pengaturan/tutup-buku`), atau tombol
**Penutupan** di tab Akuntansi. Baru **melihat status**: bulan terbuka/tertutup, jumlah jurnal, dan Penerimaan Barang
yang masih Menunggu. Tidak mengubah data.

## Cara TokoPro lama (`frmTutupBuku.vb`)
1. Ditolak kalau ada bulan sebelumnya yang belum tutup, POS pending, atau Penerimaan Barang Menunggu.
2. Menghapus jurnal otomatis bulan itu, lalu memposting ulang transaksinya (HPP dan jurnal) lewat `clsKSP`
   (source tidak ada).
3. Menandai `tbtutupbuku` dan semua hari di `tbtutupharian`, lalu log `POSTING`.
4. Batal hanya bisa kalau tidak ada bulan sesudahnya yang tertutup.

## Hasil pembanding: September 2020 di `_lama`
Berubah: `tbju` (37 faktur jual), `tbju_item`, `tbfakturbeli_item` (12 baris), `tbtutupbuku`, `tbtutupharian`,
`tbumum.TglReposting` (= akhir bulan), `tblog` (2 baris `POSTING`: "Posting Bulanan per September 2020" dan
"September 2020"). Tabel stok dan faktur tidak berubah.

- **HPP** dihitung ulang: total 6006 turun Rp 8.681 dari sekitar Rp 31,1 juta. `HPPK` dan `AvgHargaBeliK` pada
  faktur beli ikut diperbarui (sebagian besar hanya pembulatan; satu barang 60.000 menjadi 59.922,62).
- **Faktur bernilai nol** (bonus, diskon 100%): 12 faktur, penjualan Rp 1.246.000 pindah dari 5000 ke 5010 (Laba Rugi
  Pembulatan). Saat disimpan, jurnalnya memakai 5000. Total pendapatan tidak berubah.
- Jurnal FB, LB, LJ, KK, RJ tidak berubah.

## Versi web
Layar yang sama punya tombol **Tutup Buku <bulan>** untuk bulan terbuka paling awal (`POST /api/accounting/closing`).
- `src/TokoProBlaze.Posting` (VB.NET): mesin `clsKSP` disalin dari `Program Kecil/_key/Module/clsKSP` (2026-02-24).
  `PeriodPoster.vb` adalah `frmTutupBuku.MulaiProses` + `ReCalcKURNB` tanpa layar.
- `LegacyMySqlClosingWriter`: pemeriksaan, posting ulang, kunci, log.

Beda yang disengaja:
- Cek registrasi desktop ditunda (keputusan 2026-12-28). Putuskan lagi sebelum dipakai klien.
- Query yang gagal menghentikan proses (desktop mengulang terus atau diam).
- `SET SESSION group_concat_max_len`, bukan `SET GLOBAL`, supaya server bersama tidak berubah.

Posting ulang tidak satu transaksi: kalau gagal di tengah, bulan tetap terbuka dan diulang.

## Pembuktian
Oktober 2020 ditutup lewat Blaze di `_baru` dan lewat TokoPro di `_lama` (2026-12-28). Semua tabel identik kecuali:
waktu/workstation di `tblog`, dan `HPPK`/`AvgHargaBeliK` di 11 baris faktur beli yang beda paling besar 0,000000000009
rupiah (pembulatan desimal terakhir). Jurnal identik. Tombol layar diuji dengan November 2020 di `_baru`.

Pembatalan Desember 2022 dijalankan lewat layar di `_baru` dan lewat TokoPro di `_lama`: identik, kecuali waktu dan
workstation di `tblog`.

Maret 2023, Oktober 2026, dan Desember 2026 (bulan di antaranya ditandai tutup sementara di kedua salinan): jurnal dan
semua tabel lain identik. Bedanya hanya `HPPK`/`AvgHargaBeliK` di faktur beli dan penerimaan barang (paling besar
0,00000000005 rupiah) dan waktu di `tblog`. Cakupan: faktur jual/beli, pelunasan, retur jual/beli, kas masuk/keluar,
koreksi stok, mutasi gudang, kirim dan terima barang.

Belum diuji (tidak ada datanya): repacking, konsinyasi, servis, pemakaian barang, tukar barang/poin, DP, cabang.

## Transaksi buatan Blaze lalu diposting ulang (2026-12-28, `_baru`)
18 dokumen dibuat lewat penulis Blaze (FB, FB terima nanti, TB, FJ, FJ kirim nanti, KB, SO, FJ dari KB, RJ, RB, LJ, LB,
KK, KM, M, K), lalu Desember 2026 ditutup. Tidak ada query gagal dan semua jurnal imbang.
- Jurnal saat simpan (KK, KM, LJ, LB) tidak berubah sesudah posting ulang.
- FB, TB, FJ, KB, RJ, RB, K baru berjurnal saat posting (sama dengan desktop). Sampai diposting, dokumen itu belum
  masuk Neraca/Laba Rugi.
- Satu-satunya angka yang berubah: `HPPK`/`AvgHargaBeliK` faktur beli BB001. Faktur disimpan sebelum TB hari yang
  sama, jadi HPP-nya belum memuat TB itu; posting ulang menyamakannya.

## Posting Transaksi Baru (`/pengaturan/posting`)
Sama dengan `frmPostingHarian`: dokumen di bulan terbuka yang belum berjurnal otomatis (atau berjurnal `Perlu
posting...`), LJ/LB/KK/KM tanpa jurnal, dan semua repacking; lalu log `Posting Transaksi Baru`. Mutasi gudang tidak
berjurnal sehingga selalu terhitung (desktop juga). Query daftarnya perlu `SET NAMES latin1`.
Diuji 2026-12-28 dengan dokumen yang sama di `_baru` (lewat layar) dan `_lama` (desktop): sama-sama 2388 menunggu,
jurnal identik; bedanya hanya desimal ke-12 `HPPK`/`AvgHargaBeliK` dan waktu di `tblog`.

## Pembatalan
**Batalkan Tutup Buku <bulan>** (`POST /api/accounting/closing/cancel`) hanya untuk bulan tutup yang terakhir, sama
dengan desktop. Mencabut kunci bulan dan semua hari sejak tanggal 1 bulan itu, lalu log `Batal (Tutup Buku)`. Jurnal dan
HPP tidak diubah. Desktop meminta hak `LL_BUKABUKU`; di web semua yang bisa login adalah supervisor.
