# Neraca Lajur

Laporan desktop Akuntansi > Neraca Lajur. Web: `/akuntansi/neraca-lajur`.

- Periode per akhir bulan, atau Per Tahun. Angka dalam ribuan, seperti desktop.
- Kolom: Saldo Awal, Mutasi, Neraca Saldo, Laba Rugi, Perubahan Modal, Neraca. Akun induk tebal, akun anak menjorok.
- Baris bawah (total, Laba Bersih, Modal Akhir, total penyeimbang) mengikuti skrip layout desktop.
- Memakai query desktop (`Lap_NeracaLajur.qry`, sama dengan bawaan) di `Worksheet.sql`, dengan satu perubahan:
  jurnal dijumlah per akun sebelum digabung. Query asli butuh sekitar 70 detik di data klien ini, versi ini sekitar 7 detik.
- Pemisahan cabang belum didukung.

## Hasil uji

Di `dbnjalocal_lama`, hasil query asli dan yang dipercepat identik untuk Desember 2026, tahun 2026, dan Juni 2025.
Saldo awal, mutasi, neraca saldo, dan neraca seimbang debet-kredit; laba sama dengan Laba Rugi.


Dibandingkan dengan desktop (build 2026.12.06r06) untuk Desember 2026 di `dbnjalocal_lama`: 39 baris akun dan semua
baris bawah sama. Nilai yang terpotong di kolom desktop hanya bisa dicocokkan sebagian.
