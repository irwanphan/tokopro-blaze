# Cek Posting, Repair Stok, Rekalkulasi HPP

`/pengaturan/cek-posting`, dari ikon roda gigi. Query di `TokoProBlaze.Infrastructure/PostingCheck/*.sql` adalah isi
`Rancangan/Laporan/Lap_*.qry` (didekripsi 31/12/2026; sama persis dengan yang di `Default/`). Tag `[IF_ONLY_KODE1_NOT_NULL:...]` dibuang karena belum ada filter
gudang. Kalau query klien berubah, salin ulang ke folder ini.

| Pemeriksaan | Tanggal | Status |
|---|---|---|
| Invalid Calc | dari-sampai | Jalan |
| Invalid Stok | tidak ada | Jalan |
| Stok Minus | per hari, paling banyak 31 | Jalan |
| Dobel Posting | dari-sampai | Hanya bagian jurnal (GL) |
| Invalid Posting | tidak ada | Ditahan: query memakai tabel `tbhpp` yang tidak ada |

**Repair Stok** sama dengan `btnRepairStok`: semua `tbqty` dihitung ulang dengan `fQtyK`, lalu `TglReposting='9999-12-31'`.
Sekitar 48 detik untuk 20.856 baris. Ditolak bila pengaturan Approval aktif. Desktop tidak mencatat log, di sini juga tidak.

**Rekalkulasi HPP** sama dengan `btnRecalcHPP` (`PeriodPoster.RecalculateCost`): semua TB, FB, konsinyasi, repacking, DN,
koreksi stok, item used, dan tukar barang dihitung ulang dari awal, termasuk bulan yang sudah tutup buku, lalu
`tbbarang.HargaBeli_VI` diperbarui. Jurnal tidak diposting. 3.511 transaksi memakan 944 detik (sekitar 16 menit).

- Berjalan di latar belakang API (`CostRecalculationJob`, satu proses sekaligus). Halaman menampilkan langkah, persentase,
  Jeda, Lanjut, dan Tutup; kalau halaman dibuka lagi progresnya masih terlihat. Kalau API dimatikan, prosesnya putus.
- Selama berjalan atau dijeda, Posting tidak bisa jalan (memakai kunci yang sama).
- Langkah dihitung per transaksi yang mengubah HPP (3.511), bukan 41.634 seperti desktop yang ikut menghitung faktur jual.
- Tidak dalam satu transaksi database (sama dengan desktop). Kalau berhenti di tengah, jalankan lagi sampai selesai.

## Uji (31/12/2026, `dbnjalocal_baru`)
- Stok satu barang dirusak: tertangkap Invalid Stok, Repair Stok mengembalikan `tbqty` persis seperti semula.
- Jumlah harga satu baris faktur dirusak: tertangkap Invalid Calc.
- Dari browser: Invalid Stok dan pesan Invalid Posting. Tombol Repair Stok tidak diuji sampai selesai dari browser.
- Rekalkulasi HPP: selesai tanpa query gagal. `HargaBeli_VI` 1.180 dari 3.476 barang berbeda dari database asli, 100 di
  antaranya lebih dari Rp1, 1 menjadi nol. `_baru` juga berisi transaksi uji, jadi sebagian beda bisa berasal dari sana.

- Rekalkulasi HPP dibandingkan dengan desktop (dijalankan di `dbnjalocal_lama`): `HargaBeli_VI` 3.477 barang sama,
  begitu juga harga di 5.952 baris koreksi stok, 21.067 baris faktur beli, dan 2 baris item used (toleransi Rp1;
  harga beli 0,01).
- Dari browser: Jeda menahan di langkah yang sama, Lanjut meneruskan, Tutup menghentikan. Sesudahnya harga di `_baru` diperiksa lagi.
- **Invalid Calc, Invalid Stok, dan Stok Minus belum dibandingkan dengan hasil desktop.**
