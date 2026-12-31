# Sampel Produk

Meniru `frmSampelProduk.vb`. Menu: Penjualan > Sampel, dan Daftar > Daftar Sampel Produk (`/penjualan/sampel`).

## Yang dilakukan saat simpan

- Nomor `SP/yy/MM/000001`; isi `tbsampelproduk` dan `tbsampelproduk_item`.
- Stok (`tbqty`) berkurang sebesar qty dalam satuan terkecil.
- Biaya = HPP terakhir sebelum tanggal formulir (`JumlahHargaNET`, `TotalBiaya`).
- `HargaSatuan` = harga per pelanggan bila fitur itu aktif dan ada barisnya, selain itu 1; `JumlahHarga` 0.
- Catatan item terisi kode mata uang harga jual barang (boleh dihapus), seperti desktop.
- Tidak membuat jurnal. Jurnal `SP/...` dibuat saat posting (mesin posting sudah mencakup Sampel).
- Akun biaya wajib dipilih, atau "Harga Pokok Penjualan".
- Tercatat di log sebagai "Sampel Produk"; tanggal reposting dimundurkan bila perlu.

Ubah dan hapus mengembalikan stok lebih dulu.

## Belum didukung

Barang paket, nomor seri, batch number, gudang per baris, nomor berprefix, cetak. Sampel yang memakainya ditolak saat
diubah atau dihapus di web.

## Hasil uji

Di `dbnjalocal_baru`: simpan, ubah, hapus lewat kode dan browser. Stok kembali persis setelah hapus; qty melebihi stok,
pelanggan kosong, dan versi lama ditolak.

Dibandingkan dengan desktop (build 2026.12.06r06): `SP/26/12/000001`, TOKO SANTI, BB010 1 PCS, biaya ke Harga Pokok
Penjualan. Header, item, log, stok, dan jurnal (tidak ada) di `_baru` sama persis dengan `_lama`. Ubah dan hapus belum
dibandingkan dengan desktop.

Kotak Salesman disembunyikan di desktop, jadi web juga tidak menampilkannya.
