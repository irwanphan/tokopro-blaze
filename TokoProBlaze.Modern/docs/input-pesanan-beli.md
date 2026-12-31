# Input Pesanan Pembelian

Menu **Pembelian → Pesanan Pembelian**. Meniru `SIMPAN` di `frmPesanBeli.vb`. Hanya untuk user yang berhak melihat harga beli.

## Cakupan

Pesanan dalam mata uang utama, harga sebelum pajak, diskon per baris dan diskon pesanan dalam rupiah. Diskon %, Diskon Harga, dan Diskon Jumlah per baris bekerja seperti di faktur (lihat "Diskon per baris" di input-faktur-beli.md) dan ikut terbawa saat pesanan diambil ke faktur.

Belum didukung (pakai TokoPro lama): harga termasuk pajak, catatan per barang, nomor prefix,
proyek, uang muka, campuran barang kena dan tidak kena pajak.

## Yang ditulis

- `tbpesanbeli` dan `tbpesanbeli_item` (status `A`). Stok dan jurnal tidak tersentuh.
- `tblog` (`Pesanan Pembelian`) dan `tbversiform` (`PB`).
- Alamat kirim dari gudang, jasa kirim dari pemasok.
- Nomor usulan `PB/yy/MM/000001`.

## Aturan

- Ubah dan hapus butuh hak `PB`; pesanan yang sudah dicetak atau diperiksa butuh `LL_UBAHCETAK`.
- Ditolak kalau sudah dipakai faktur beli, terima barang, atau uang muka, atau statusnya bukan terbuka.

## Uji (database salinan)

- Dibandingkan dengan pesanan asli TokoPro lama `PB/26/12/000001`: kepala dan barisnya sama. Beda hanya status dan
  qty terproses, karena pesanan asli sudah diterima sebagian.
- 11 pesanan terbuka disimpan ulang tanpa perubahan: data tidak berubah (hanya log dan versi).
- Baru, ubah, hapus, nomor kembar, dan versi basi lewat mesin; baru, buka, dan hapus lewat layar.
- Ubah dan hapus **belum dibandingkan** dengan TokoPro lama.
