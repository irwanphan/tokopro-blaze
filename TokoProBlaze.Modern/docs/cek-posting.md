# Cek Posting dan Repair Stok

`/pengaturan/cek-posting`, dari ikon roda gigi. Query di `TokoProBlaze.Infrastructure/PostingCheck/*.sql` adalah isi `Lap_*.qry`
desktop, disalin tanpa diubah.

| Pemeriksaan | Tanggal | Status |
|---|---|---|
| Invalid Calc | dari-sampai | Jalan |
| Invalid Stok | tidak ada | Jalan |
| Stok Minus | per hari, paling banyak 31 | Jalan |
| Dobel Posting | dari-sampai | Hanya bagian jurnal (GL) |
| Invalid Posting | tidak ada | Ditahan: query memakai tabel `tbhpp` yang tidak ada |

**Sumber query** dari salinan `Program Kecil/TokoProHelper` (tertanggal 2013-2020), bukan folder `Rancangan` komputer klien.
Perlu diganti dengan `Lap_*.qry` yang dipakai klien.

**Repair Stok** sama dengan `btnRepairStok`: semua `tbqty` dihitung ulang dengan `fQtyK`, lalu `TglReposting='9999-12-31'`.
Sekitar 48 detik untuk 20.856 baris. Ditolak bila pengaturan Approval aktif. Desktop tidak mencatat log, di sini juga tidak.

Belum ada: Rekalkulasi HPP.

## Uji (31/12/2026, `dbnjalocal_baru`)
- Stok satu barang dirusak: tertangkap Invalid Stok, Repair Stok mengembalikan `tbqty` persis seperti semula.
- Jumlah harga satu baris faktur dirusak: tertangkap Invalid Calc.
- Dari browser: Invalid Stok dan pesan Invalid Posting. Tombol Repair Stok tidak diuji sampai selesai dari browser.
- **Belum dibandingkan dengan hasil desktop.**
