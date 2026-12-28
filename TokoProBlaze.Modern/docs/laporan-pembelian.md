# Laporan pembelian

## Hutang
Menu **Laporan → Lap Pembelian**.

| Halaman | Asal di TokoPro | Isi |
|---|---|---|
| Daftar Hutang (`/pembelian/daftar-hutang`) | `Lap_DaftarHutang2` | Dokumen yang belum lunas per tanggal: faktur beli, debit note, retur, servis, perolehan aset, giro ditolak |
| Aging Hutang (`/pembelian/aging-hutang`) | `Lap_AgingHutang`, `Lap_AgingHutangPerFaktur` | Sisa per umur dokumen, per pemasok atau per faktur |
| Kartu Hutang (`/pembelian/kartu-hutang`) | `Lap_KartuHutang` | Saldo awal, mutasi, dan saldo berjalan satu pemasok, mata uang utama |

Umur dihitung dari tanggal dokumen, seperti TokoPro. Desktop menulis "Saldo Piutang per …" di baris saldo awal Kartu
Hutang; di web ditulis "Saldo Hutang per …". Versi web hanya membaca (desktop memperbaiki penanda lunas saat membuka
Daftar Hutang).

Pengujian: Daftar dan Aging sama dengan query asli per 31 Agustus 2025, 30 Juni 2026, dan 28 Desember 2026. Kartu
beberapa pemasok untuk dua periode sama barisnya dan saldo akhirnya. Giro ditolak, servis, aset, dan mata uang asing
hampir tidak ada di data uji, jadi belum teruji.

## Belum ada
Daftar Hutang Master-Detail dan per Periode, Saldo Hutang, hutang ekspedisi, perbandingan dan rasio, serta laporan
pembelian lainnya.
