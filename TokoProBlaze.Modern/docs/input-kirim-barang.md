# Input Pengiriman Barang

Menu **Penjualan → Pengiriman Barang**. Meniru `SIMPAN` di `frmKirimBarang.vb`. Layar tidak menampilkan harga satuan;
daftar menampilkan total nilai pengiriman.

## Cakupan

Pengiriman dari pesanan jual, boleh dari beberapa pesanan satu pelanggan dan sebagian qty. Harga, diskon, pajak,
salesman, jasa kirim, syarat bayar, dan alamat tujuan mengikuti pesanannya (di TokoPro lama bisa diganti; di sini belum).

Bisa juga **tanpa pesanan** (pilihan "Sumber barang"):

- Salesman, kirim via, dan pajak diisi dari pelanggan dan boleh diganti; syarat bayar kosong.
- Harga dan diskon menurut kode harga pelanggan dan satuan; pajak baris menurut barang. Saat ubah, baris yang barang
  dan satuannya sama mempertahankan harga tersimpan.
- Stok diperiksa terhadap `QtyReady`. `TipePilih` dan `MemprosesPO` kosong, `PJ_Terproses` NULL.
- Tidak bisa dicampur dengan barang dari pesanan. Pelanggan berdiskon faktur atau harga termasuk pajak ditolak.

Belum didukung (pakai TokoPro lama): pesanan dengan harga termasuk
pajak, mata uang asing atau diskon pesanan, barang paket, barang bernomor seri, biaya kirim, campuran pajak, dan database
hasil pindah periode.

## Dari faktur "kirim nanti"

Pilih sumber **Dari faktur**: baris faktur pelanggan yang belum terkirim semua, boleh sebagian. Harga, diskon dan pajak
mengikuti faktur; limit piutang tidak diperiksa lagi. Stok fisik berkurang (`QtyT`), `QtyReady` tidak karena sudah
dipesan faktur. Qty terkirim dan status kirim faktur dihitung ulang, juga saat ubah dan hapus. `KJ/26/12/000001` (2 PCS dari faktur 5 PCS) dari
TokoPro lama ditiru mesin baru: semua tabel sama, kecuali jam di log. Penghapusannya juga sama, begitu pula ubah qty 2 menjadi 3.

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
- `KJ/26/12/000001` yang disimpan TokoPro lama (dengan password karena faktur jatuh tempo) diulang lewat mesin baru:
  kepala, baris, stok, pesanan, versi, dan log (termasuk `PERMIT`) sama. Beda hanya jam log.
- Hapus dibandingkan dengan TokoPro lama: stok, pesanan, versi, dan isi log sama; beda hanya jam log.
- Ubah **belum dibandingkan** dengan TokoPro lama.
- Tanpa pesanan: `KJ/26/12/000001` (BB011 30 PCS) dari TokoPro lama diulang lewat mesin baru; semua tabel sama,
  kecuali jam di log. Penolakan, ubah, dan hapus diuji lewat mesin; simpan lewat layar. Penghapusannya juga dibandingkan dengan TokoPro lama dan sama, termasuk daftar barang di log. Ubah tanpa pesanan **belum dibandingkan**.

## Salesman, jasa kirim dan alamat tujuan

Bisa diganti di ketiga cara (dari pesanan, dari faktur, tanpa pesanan). Kalau dikosongkan, mengikuti pesanan atau faktur,
lalu data pelanggan. Kode salesman dan jasa kirim yang tidak terdaftar ditolak. Diuji pada salinan lewat mesin dan layar.
`KJ/26/12/000002` (dari faktur, salesman, jasa kirim dan alamat diganti) tersimpan sama dengan TokoPro lama,
kecuali jam di log.

Format nomor masih tertulis tetap di kode (`KJ/yy/MM/000000`, urutan per bulan). Itu sama dengan pengaturan perusahaan
contoh (`t/y/M/n6`, rotasi bulanan), tetapi perusahaan dengan format lain belum terlayani.

Diskon %, Diskon Harga, dan Diskon Jumlah per baris ikut dari pesanan atau faktur sumbernya (lihat "Diskon per baris" di input-faktur-beli.md / input-faktur-jual.md).
