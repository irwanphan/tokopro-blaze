# Penukaran Barang

Meniru `frmTukarBarang.vb`. Menu: Inventori → Penukaran Barang, daftarnya di Daftar → Inventori.

- Dua arah: dari pelanggan atau ke pemasok. Nomor `NB/yy/MM/000001`.
- Tiap baris masuk (menambah stok di gudang "Masuk ke") atau keluar (mengurangi di gudang "Keluar dari"). Kalau "gudang per item" aktif, gudang dipilih per baris.
- Harga satuan bawaan = HPP pada tanggal formulir, boleh diubah. Selisih = nilai masuk − nilai keluar, disimpan di `TotalBiaya`.
- Akun pendapatan/biaya wajib. Surplus ke akun biaya (atau defisit ke pendapatan) hanya diperingatkan.
- Jurnal tidak ditulis web: tanggal reposting dimundurkan, TokoPro yang membuatnya.

## Belum didukung (buka lewat TokoPro lama)

Barang paket, nomor seri, proyek, pemisahan cabang, dan cetak formulir.

## Sudah dicoba

Di `dbnjalocal_baru`, `NB/26/12/000001` yang disimpan web sama persis dengan yang disimpan TokoPro lama (`tbtukarbarang`, `_item`, `tbversiform`, dan stok). Ubah, hapus, per gudang, dan penolakan stok kurang juga dicoba.

Belum dicoba: membuka hasil simpanan web di TokoPro desktop, reposting jurnalnya, dan simpan lewat tombol di layar (yang diuji lewat API; layarnya hanya sampai harga dan selisih muncul).
