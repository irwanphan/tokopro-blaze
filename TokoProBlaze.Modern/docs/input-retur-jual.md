# Input Retur Penjualan

Meniru `SIMPAN` dan hapus di `Transaksi/frmReturJual.vb`.
Kode: `LegacyMySqlSalesReturnWriter`, `/api/sales-returns`, halaman `penjualan/retur`.

## Cakupan

Retur atas satu faktur penjualan, tanpa uang tunai (nilainya dipotong lewat Pelunasan Piutang).
Masih lewat TokoPro lama: retur tanpa faktur, retur Kirim Barang, barang paket, promo dengan Diskon Jumlah,
nomor seri, PPN dibebaskan, harga termasuk pajak, faktur mata uang asing, dan perusahaan yang memakai poin pelanggan.

## Yang ditulis

- `tbreturjual` dan `tbreturjual_item`; salesman dipilih user (bawaan dari faktur), alamat dan jasa kirim dari faktur.
- `tbqty`: stok bertambah di gudang yang dipilih, boleh beda dari gudang faktur.
- `tbfakturpajak` baris RJ, `tbversiform` (`RJ`), `tblog` (`Retur Penjualan`).
- Jurnal `RJ/…` dihapus; TokoPro membuatnya lagi saat posting.
- Saat ubah: status sudah diperiksa dibatalkan (`tbperiksa`, log PERIKSA).

## Aturan

- Qty tidak boleh melebihi qty faktur dikurangi retur lain.
- Diskon faktur retur: nominal atau persen. Data lama yang ditulis `2` (tanpa %) berarti 2 persen.
- Ubah/hapus butuh hak `RJ`; yang sudah dicetak atau diperiksa butuh `LL_UBAHCETAK`.
- Ditolak bila retur sudah dipakai di Pelunasan Piutang, Tagihan Penjualan, atau Faktur Penjualan (potong CN).
- Ditolak bila sudah diubah user lain sejak dibuka.

## Sudah diuji (di salinan)

- 25 retur buatan TokoPro (5 berdiskon) disimpan ulang tanpa perubahan: `tbreturjual`, `tbreturjual_item`
  dan stok sama persis. Yang berubah hanya log, versi, dan jurnal `RJ/…` yang dihapus.
- Baru, ubah, hapus, dan penolakan (qty lebih, tanpa salesman, versi lama), lewat mesin dan lewat layar.
- Dibandingkan dengan TokoPro lama: `RJ/26/12/000001` (FJ/26/10/000159, DK/005, 2 barang, total 1.630.541).
  Semua tabel sama; beda hanya jam dan nama komputer di `tblog`.
- Ubah dibandingkan: qty ME032 12 → 6 (total 1.434.464). Semua tabel sama, termasuk isi log `UBAH`.
  Di TokoPro lama qty retur hanya bisa diubah lewat tombol "…" di No Faktur.
- Hapus dibandingkan: semua tabel sama. Awalan nomor dan tanggal di log `HAPUS` sempat tertinggal, sudah diperbaiki
  (juga di Retur Beli).

## Diskon Jumlah

Diskon per satuan mengikuti faktur. Diskon Jumlah diisi bawaan sebesar potongan baris fakturnya secara utuh, seperti TokoPro lama, dan boleh diganti di layar (mis. saat retur sebagian). Tidak boleh melebihi jumlah baris retur. Diuji 31/12/2026 di database salinan: retur penuh sama dengan fakturnya; belum dibandingkan dengan retur buatan TokoPro lama.

Dibandingkan 01/01/2027 dengan RJ/27/01/000001 buatan TokoPro lama (satu baris ber-Diskon Harga, diskon faktur 10.000): header, baris, versi, dan log sama. Dibandingkan juga dengan RJ/27/01/000002 (dua baris ber-Diskon Jumlah, qty penuh): sama. Retur sebagian RJ/27/01/000001 (5 dari 10, 6 dari 10, 3 dari 5) juga sama: TokoPro lama mengisi Diskon Jumlah utuh.
