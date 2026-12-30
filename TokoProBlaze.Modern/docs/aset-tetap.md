# Aset Tetap

Menu mengikuti desktop (grup Aset Tetap): Daftar Aset Tetap, Perolehan Aset, Pelepasan Aset, Daftar Penyusutan, Detail Penyusutan. Desktop tidak punya master kelompok atau lokasi aset; "Kelompok" adalah nama akun aset.

## Yang ada (hanya baca)

- **Daftar Aset Tetap** `/aset/daftar`: aset dengan tanggal perolehan sampai tanggal yang dipilih; nilai buku = nilai pengakuan dikurangi penyusutan sampai tanggal itu, 0 kalau sudah dilepas.
- **Daftar Penyusutan** `/aset/penyusutan`: semua penyusutan pada satu bulan. Query desktop tersimpan terenkripsi (`Daf_Susut.qry`), jadi query di web ditulis sendiri berdasar kolom laporannya.
- **Detail Penyusutan** `/aset/penyusutan/detail?kode=`: perolehan, jadwal penyusutan, pelepasan.

Diuji terhadap SQL langsung pada `dbnjalocal_baru`: 62 aset, total nilai pengakuan dan nilai buku per 30/12/2026, serta 28 penyusutan Desember 2026 sama. Belum dibandingkan dengan layar desktop.

## Belum ada

Perolehan Aset, Pelepasan Aset (keduanya membuat jadwal penyusutan dan jurnal), Aset Awal, cetak daftar.
