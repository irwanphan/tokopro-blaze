# Rekapan

Laporan desktop Laporan > Rekapan. Web: `/laporan/rekapan`.

- Jumlah dokumen dan total nilai per jenis transaksi untuk satu rentang tanggal, per mata uang. Bawaan: hari ini.
- Saringan tiap jenis mengikuti `frmRekapan` (misalnya Jurnal Umum hanya jurnal manual, Item Used tanpa yang dari servis).
- Pengiriman, Surat Jalan, Penagihan, Penukaran Poin, Penerimaan Barang, Mutasi, Koreksi Stok, dan Retur Konsinyasi
  hanya dihitung jumlahnya.
- Pemisahan cabang belum didukung.

## Hasil uji

Dijalankan pada `dbnjalocal_lama` untuk Desember 2026 dan dilihat di browser pada `_baru`. 
Dibandingkan dengan desktop (build 2026.12.06r06) untuk 31/12/2026 di `dbnjalocal_lama`: 35 jenis transaksi, urutan,
dan isinya sama (Sampel Produk 1 / 44.172 dan Surat Jalan 1, lainnya kosong).
