# Laporan Penjualan

Menu dan urutannya mengikuti submenu Lap Penjualan desktop. Halaman: `/penjualan/laporan/{jenis}`.
Query `Infrastructure/QueryReports/Lap_*.sql` adalah isi `Lap_*.qry` desktop; kolomnya di `LegacyMySqlSummaryReports.Sales.cs`.

## Yang diubah dari query desktop
- Daftar Piutang (Master-Detail): `UPDATE` penanda lunas dibuang; laporan tidak menulis ke database.
- Laba Rugi per Item (rincian) dan per Serial Number: variabel `@NoForm` diganti `@lrNoForm`, bentrok dengan parameter web.
- Komisi: `SET collation_connection` ke latin1, karena tabel sementaranya latin1. Query komisi membuat tabel sementara.
- Bagian cabang, proyek, dan "diperiksa oleh" dibuang.

## Perilaku lama yang ikut ditiru
- Kuantitas dan Nilai per Area / per Pelanggan: kolom DPP dijumlahkan, tetapi Jumlah Harga NET tidak (query mengambil satu
  baris per kelompok), jadi totalnya bisa berbeda dari laporan per Item.

## Belum
- Laporan Proyek (web belum punya proyek).
- Perbandingan: tanda naik/turun antarbulan belum ada.
- Rata-rata Penjualan: kolom centang Pesan dan Qty Pesan belum ada.
- Laporan komisi belum teruji dengan data: database uji tidak punya komisi.
- Belum dibandingkan dengan layar TokoPro lama.
