# Input Pengiriman Barang

Menu **Penjualan → Pengiriman Barang**. Meniru `SIMPAN` di `frmKirimBarang.vb`. Layar tidak menampilkan harga satuan;
daftar menampilkan total nilai pengiriman.

## Cakupan

Pengiriman dari pesanan jual, boleh dari beberapa pesanan satu pelanggan dan sebagian qty. Harga, diskon, pajak,
salesman, jasa kirim, syarat bayar, dan alamat tujuan mengikuti pesanannya.

Belum didukung (pakai TokoPro lama): pengiriman tanpa pesanan, pengiriman dari faktur, pesanan dengan harga termasuk
pajak, mata uang asing atau diskon pesanan, barang paket, barang bernomor seri, biaya kirim, campuran pajak, dan database
hasil pindah periode.

## Yang ditulis

- `tbkirimbarang` (`TipePilih='PJ'`) dan `tbkirimbarang_item`.
- Stok `tbqty`: `Qty` dan `QtyReady` berkurang. Jurnal tidak dibuat.
- Qty terproses dan status pada pesanan jual.
- `tblog` (`Pengiriman Barang`) dan `tbversiform` (`KB`).
- Nomor usulan `KJ/yy/MM/000001` (`tbumum.t_KirimBarang` di database contoh). Pengaturan format nomor belum dibaca.

## Aturan

- Stok fisik tidak boleh minus.
- Faktur pelanggan yang jatuh tempo dan limit piutang diperiksa seperti di TokoPro lama. Kalau pengaturannya meminta
  persetujuan, isi password user yang berhak. Pengaturan "tanya dulu" langsung disimpan tanpa konfirmasi.
- Qty boleh melebihi sisa pesanan, seperti penerimaan barang di sisi beli.
- Pengiriman yang sudah difaktur, diretur, atau dibuatkan surat jalan tidak bisa diubah atau dihapus.
- Periode yang sudah ditutup ditolak.

## Uji (database salinan)

- Dari `PJ/26/12/000001` (CA001 20, CA002 10): total 940.048 sama dengan pesanannya, stok berkurang, pesanan menjadi
  Selesai. Sesudah dihapus, stok dan pesanan kembali persis; yang tersisa hanya log dan versi.
- Penolakan stok kurang, gudang kosong, sebelum awal periode, versi basi, dan ubah pesanan yang sudah dikirim.
- Baru, ubah, dan hapus lewat layar.
- **Belum dibandingkan** dengan TokoPro lama: belum ada contoh pengiriman di `dbnjalocal_lama`.
