# Saldo Kas

Menu **Keuangan → Saldo Kas** (`/keuangan/saldo-kas`). Mengikuti `frmSaldoKas` dan query `Lap_SaldoKas`.

- Saldo awal: jurnal sebelum tanggal yang dipilih. Masuk dan keluar: hanya pada tanggal itu.
- Kolom bawaan: Kode, Nama, Saldo Akhir. Saldo Awal, Masuk, Keluar, dan Keterangan (rincian kartu EDC)
  bisa ditampilkan lewat tombol **Kolom**.
- Perlu fungsi database `DEC_FORMAT`, sama seperti TokoPro desktop.

## Belum ada

Cetak, kelompok per mata uang (hanya muncul di desktop kalau multi mata uang aktif), dan pembatasan akun per user.

## Sudah dicek

Di `_lama`, hasil web sama dengan query desktop pada 26 tanggal sampel (104 baris). Dibandingkan juga dengan
layar desktop per 29/12/2026: kolom bawaan, 4 rekening, dan total 2.931.378.283 sama.
