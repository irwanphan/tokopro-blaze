# Laporan akuntansi

Ikon **Laporan** di bar atas (susunan seperti TokoPro lama) atau tab **Akuntansi**: Buku Besar, Neraca Saldo, Laba Rugi,
Neraca (`/akuntansi/...`). Hanya membaca jurnal
(`tbju`, `tbju_item`); tidak menghitung ulang dan tidak mengubah data. Kodenya di
`LegacyMySqlAccountingReports.cs`.

## Rumus
Mengikuti query laporan TokoPro lama (`Lap_NeracaSaldo`, `Lap_Neraca`, `Lap_LabaRugi`, `Lap_BukuBesar` di
`Rancangan/Laporan`, tersimpan terenkripsi):

- Akun laba berjalan diambil dari `tbumum.KodeAkunLabaBerjalan`. Tidak ada jurnal penutup: laba dihitung saat
  laporan dibuka.
- Neraca Saldo: akun tipe 01–05 saldo kumulatif; pendapatan, biaya, dan prive hanya mutasi periode itu. Laba dan
  prive sebelum periode masuk ke akun laba berjalan.
- Neraca: saldo prive, hibah, dan historical balance digabung ke akun modal.
- Laba Rugi: dikelompokkan menurut `tbtipelr`, dengan subtotal Laba Kotor, Laba Operasional, Laba Bersih.
- Buku Besar: urutan per tanggal, jurnal yang menambah saldo dulu. Keterangan dari fungsi database `JU_KET`.

## Verifikasi
Dibandingkan dengan query TokoPro lama pada salinan: Neraca Saldo (10/2026, tahun 2026, 06/2022), Neraca (31/10 dan
28/12/2026, 30/06/2022), Laba Rugi (10/2026, tahun 2022), dan Buku Besar 10/2026 akun 1000, 2000, 4000, 6006 (nilai,
urutan, keterangan) sama. Laba Rugi 01/10–31/12/2026 juga sama dengan layar TokoPro lama.

## Belum ada
- Arus Kas, Perubahan Modal, pilihan Master / Master Detail, serta laporan inventori, penjualan, pembelian, aset,
  dan Rekapan.
- Baris rincian `-- ...` di bawah jurnal pelunasan dan kas pada Buku Besar.
- Keterangan khusus jurnal giro (`BG/`).
- Cabang, Neraca Lajur, laba rugi per periode, dan tampilan per akun induk (`_Master`).
- Ekspor Excel dan layout laporan yang bisa diubah. **Cetak** memakai cetak browser dan belum diuji ke PDF.
- Buku Besar dibatasi 5.000 baris per tampilan.
