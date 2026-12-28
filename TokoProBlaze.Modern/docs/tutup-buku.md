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

## Belum
Menjalankan atau membatalkan tutup buku dari versi web. Posting ulang HPP tidak bisa ditiru persis tanpa source
`clsKSP`.
