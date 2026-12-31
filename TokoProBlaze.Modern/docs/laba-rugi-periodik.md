# Laba Rugi (Periodik)

Laporan desktop Akuntansi > Laba Rugi (Periodik). Web: `/akuntansi/laba-rugi-periodik`.

"Periodik" berarti harga pokok dihitung dengan metode periodik (persediaan awal + pembelian - persediaan akhir),
bukan kolom per bulan.

- Memakai query desktop (`Lap_LabaRugiPeriodik.qry`, sama dengan bawaan) yang disalin ke `PeriodicProfit.sql`.
- Susunan mengikuti layout desktop: kelompok per label, subtotal per sub-kelompok, laba berjalan di ujung label.
- Pemisahan cabang belum didukung.

## Hasil uji

Di `dbnjalocal_baru`, laba bersihnya sama dengan Laba Rugi biasa: Desember 2026 -7.443.718 dan tahun 2026
3.088.719.057.

Dibandingkan dengan desktop (build 2026.12.06r06) untuk Desember 2026 di `dbnjalocal_lama`: semua subtotal dan laba sama
(laba kotor 1.348.230, laba operasional -8.137.456, laba bersih -7.543.718). Angka `_lama` berbeda 100.000 dari `_baru`
karena ada Credit Note `CN/26/12/000001` (Biaya Marketing) yang hanya ada di `_lama`.
