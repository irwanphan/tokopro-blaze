# Kode Akun

Menu Akuntansi → Kode Akun. Meniru `frmDaftarAkun` dan `fInput_Akun` TokoPro (source 20260307).

## Aturan yang diikuti

- Kode bertingkat dengan titik, paling banyak dua titik (`1001`, `1001.1`, `1001.1.1`).
- Akun anak hanya bisa dibuat kalau induknya ada, belum dipakai di jurnal, dan bukan posting akun bawaan (Preferensi). Induk ditandai `bMaster` 1 atau 2, dan kembali 0 kalau anaknya habis.
- Ganti kode: anak ikut berganti, transaksi ikut lewat foreign key, juga `tbextra` (akun ekspedisi) dan `tbuser_aksesbatas`.
- Hapus ditolak untuk akun induk dan akun yang sudah dipakai data lain.
- Sub Kelompok hanya untuk Pendapatan dan Biaya. Mesin EDC otomatis Rekening Kas. Akun Giro, Down Payment, dan Overpay tidak bisa jadi Rekening Kas.
- Hak `KODEAKUN` di Hak Baru, Ubah, dan Hapus. Dicatat di `tblog` dengan tipe `Kode Akun`.
- Saldo Awal, Total Debet, Total Kredit dihitung hanya dari jurnal saldo awal (`--HISTBALANCE--`, `--DBLAMA--`), sesuai source. Cocok dengan build 2026.12.06r06 untuk BCA (semua 0).

## Sub Kelompok Pendapatan & Biaya

Tombol di Daftar Akun (`frmTipeLR`, `fInput_TipeLR`). Kode, Nama, dan Label Jumlah wajib. Ganti kode ikut ke akunnya, yang sudah dipakai tidak bisa dihapus, dan seperti desktop tidak ada pemeriksaan hak khusus.

## Belum didukung

- Pemisahan cabang dan duplikasi data master ke database lain: simpan dan hapus ditolak.
- Cetak daftar akun dan daftar sub kelompok.

## Diuji

Di `_baru`: tambah tiga tingkat, ganti kode induk, hapus, semua penolakan di atas (kecuali akun posting bawaan yang belum terpakai, dan akun Giro/DP/Overpay), serta ganti kode BCA (6.750 baris jurnal ikut) lalu dikembalikan. Belum dibandingkan baris per baris dengan hasil simpan desktop.
