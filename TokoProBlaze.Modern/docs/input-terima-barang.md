# Input Penerimaan Barang

Menu **Pembelian → Terima Barang**. Meniru `SIMPAN` di `frmTerimaBarang.vb`. Layar tidak menampilkan harga.

## Cakupan

Penerimaan dari pesanan beli, boleh dari beberapa pesanan satu pemasok dan sebagian qty. Harga, diskon, dan pajak
mengikuti baris pesanannya.

Belum didukung (pakai TokoPro lama): pesanan dengan
harga termasuk pajak, mata uang asing, diskon pesanan, barang bernomor seri, pengaturan `TBStatus`,
dan campuran pajak.

## Yang ditulis

- `tbterimabarang` (status `P`, `TipePilih='PB'`) dan `tbterimabarang_item`.
- Stok `tbqty`, harga pokok, harga beli barang, dan jurnal `TB/...`.
- Qty terproses dan status tutup pada pesanan beli.
- `tblog` (`Penerimaan Barang`) dan `tbversiform` (`TB`).
- Nomor usulan `TB/yy/MM/000001`.

## Aturan

- Qty boleh melebihi sisa pesanan. `SIMPAN` TokoPro lama untuk penerimaan dari pesanan hanya memeriksa kode barang,
  tidak membatasi qty (batas qty hanya ada untuk penerimaan dari faktur).
- Penerimaan yang sudah difaktur atau diretur tidak bisa diubah atau dihapus.
- Periode yang sudah ditutup ditolak.

## Faktur "terima nanti" dan penerimaan dari faktur

Di Faktur Pembelian centang **Diterima nanti**: stok belum berubah (`TipeKirim='L'`, `StatusKirim='A'`). Di Terima
Barang pilih sumber **Dari faktur**: boleh sebagian, harga, diskon dan pajak mengikuti faktur, stok bertambah saat itu.
Qty diterima dan status faktur (`A`/`U`/`P`) dihitung ulang, juga saat ubah dan hapus. Faktur yang sudah diterima tidak
bisa diubah atau dihapus; returnya masih lewat TokoPro lama. `FB/26/12/000005` (BB001 5 PCS) dan `TB/26/12/000002` (2 PCS darinya)
dari TokoPro lama ditiru mesin baru: semua tabel sama, kecuali jam di log dan harga pokok rata-rata di desimal ke-12.
Seperti TokoPro, `Diskon2` penerimaan dari faktur diisi `0,000000000000`. Penghapusan keduanya juga sama.
Ubah penerimaan (2 menjadi 3) juga sama, **kecuali satu hal yang sengaja tidak ditiru**: sesudah diubah, TokoPro lama
mengosongkan (0) `TB_HargaSatuan`, `TB_JumlahHarga` dan kolom cadangan sejenis, sedangkan mesin baru tetap mengisinya.
Kolom itu dipakai untuk mengembalikan harga penerimaan saat faktur yang dibuat darinya dihapus.

## Uji (database salinan)

- `TB/26/12/000001` (dari `PB/26/12/000002`, BB001 6 dan BB003 10) diulang lewat mesin baru: stok, harga pokok, harga
  barang, status pesanan, dan versi sama dengan TokoPro lama. Beda hanya jam dan nama komputer di log.
- Ubah, hapus, nomor kembar, dan versi basi lewat mesin; baru, ubah, dan hapus lewat layar.
- Ubah dan hapus **belum dibandingkan** dengan TokoPro lama.

## Tanpa pesanan

Pilih "Sumber barang: Tanpa pesanan".

- Pajak dan kirim via diisi dari pemasok dan boleh diganti.
- Harga dari `tbbarang.HargaBeli_I` (satuan terbesar; dibagi `Qty2`..`Qty4` untuk satuan kecil), tidak tampil di layar.
  Saat ubah, baris yang barang dan satuannya sama mempertahankan harga tersimpan.
- `TipePilih` dan `MemprosesPB` kosong, `PB_Terproses` NULL. Stok, harga pokok, dan harga beli dihitung seperti biasa.
- Ditolak: campur dengan barang pesanan, pemasok berdiskon faktur atau harga termasuk pajak, barang dengan diskon beli
  bawaan, nomor seri.

Diuji pada salinan: simpan, ubah, hapus (stok kembali), penolakan campur dan satuan salah, serta simpan lewat layar.
`TB/26/12/000002` (BB001 10 PCS) dibuat di TokoPro lama, lalu ditiru mesin baru: semua tabel
sama persis, termasuk harga beli barang, kecuali jam di log. Penghapusannya juga dibandingkan dan sama, sesudah
isi log hapus diperbaiki (TokoPro tidak menulis nomor dan tanggal di depannya). Ubah **belum dibandingkan**.

Diskon %, Diskon Harga, dan Diskon Jumlah per baris ikut dari pesanan atau faktur sumbernya (lihat "Diskon per baris" di input-faktur-beli.md / input-faktur-jual.md).
