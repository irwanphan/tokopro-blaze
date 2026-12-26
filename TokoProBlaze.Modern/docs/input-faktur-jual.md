# Input faktur jual

Layar `/penjualan/faktur/baru`, mesin simpan `LegacyMySqlSalesWriter`. Meniru `SIMPAN` di `Transaksi/frmFakturJual.vb`.

## Cakupan

Faktur kredit baru, mata uang utama, barang dikirim bersama faktur, pajak di luar harga.

Bisa juga diambil dari pesanan jual, seluruhnya atau sebagian.

Belum didukung (simpan lewat TokoPro lama): promo, paket, bayar langsung, biaya kirim,
diskon faktur persen, harga termasuk pajak, nomor seri, campuran barang kena dan tidak kena pajak.

## Tabel yang ditulis

`tbfakturjual`, `tbfakturjual_item`, `tbqty` (Qty dan QtyReady berkurang), `tbversiform`, `tblog`.
Faktur kredit tidak mengubah HPP dan belum dijurnal saat simpan.

## Dari pesanan

- Yang ditawarkan: pesanan pelanggan berstatus `A` atau `U`, dengan sisa qty tiap barisnya. Pesanan termasuk pajak,
  berdiskon persen, atau berisi paket tidak ditawarkan.
- Salesman, kirim via, syarat bayar, pajak, dan catatan mengikuti pesanan pertama yang diambil. Alamat tetap dari pelanggan.
- Baris faktur mencatat `PJ_Terproses` dan `PJ_NoItem`; kepala faktur `TipePilih='PJ'` dan `MemprosesPO` (No. PO).
- Sesudah simpan, `QtyTerprosesK` dan `bClosed` tiap baris pesanan dihitung ulang (kirim barang + faktur), lalu
  status pesanan: `P` selesai, `U` sebagian, `A` belum.
- Qty melebihi sisa pesanan ditolak.

## Ubah dan hapus

Tombol ada di halaman detail faktur. Ubah membatalkan baris lama (stok kembali, pesanan dihitung ulang) lalu
menyimpan ulang dalam satu transaksi. Versi di `tbversiform` naik; hapus membuatnya negatif. No. Faktur tidak bisa diubah.

Ditolak:

- Faktur sudah dipakai kirim barang, penagihan, retur, pelunasan, credit note, atau lebih bayar.
- Faktur memakai fitur di luar layar ini (promo, paket, bayar langsung, diskon persen, dll.), supaya isinya tidak hilang.
- User tanpa hak ubah/hapus `FJ`, atau faktur sudah dicetak dan user tidak punya `LL_UBAHCETAK`.
- Periode sudah tutup buku, atau faktur sudah diubah user lain.

Saat ubah, password jatuh tempo hanya diminta lagi kalau pelanggan atau tanggal jatuh temponya berubah.

## Aturan

- Isian bawaan dari pelanggan: salesman, kirim via, syarat bayar, pajak.
- Harga dan diskon dari `tbhargajual` menurut `tbpelanggan.KodeHargaJual` dan satuan.
- Diskon baris boleh bertingkat (`20+5`). Potongan per satuan dibulatkan ke rupiah.
- DPP nilai lain: `DPP = sub total setelah diskon x FaktorNilaiLain`.
- Alamat tujuan: alamat, kota, dan ` / nomor HP`, masing-masing satu baris.
- Jatuh tempo: kalau pelanggan punya faktur lewat tempo dan `BilaOverduePiutang=2`, simpan butuh password user
  berhak `LL_OVERPAYPIUTANG`; dicatat di `tblog` sebagai `PERMIT`. Nilai 4 menolak.
- Stok tidak boleh minus, apa pun pengaturan TokoPro.
- Melebihi limit piutang ditolak.

## Verifikasi

FJ/26/12/000001 dibuat di TokoPro lama, lalu ditiru mesin baru pada salinan database: faktur, item, stok,
versi dan log sama persis, kecuali jam dan nama komputer.

FJ/26/12/000002 diambil sebagian dari PJ261015-0014 di TokoPro lama, lalu ditiru: faktur, item, pesanan, stok dan
versi sama persis.

Layar diuji pada salinan: isian bawaan, diskon bawaan, peringatan jatuh tempo, simpan tanpa dan dengan password.
Penolakan stok kurang diuji lewat mesin. Ambil dari pesanan sebagian dan penolakan qty melebihi sisa diuji di layar.

Ubah FJ/26/12/000002 (qty pesanan) dan hapus FJ/26/12/000001 ditiru dan sama persis, termasuk isi log.

## Belum diverifikasi

- Ubah dan hapus faktur yang sudah dicetak, dan ubah pelanggan atau tanggal pada faktur lama.
- Faktur dari dua pesanan sekaligus (penulisan `MemprosesPO`), dan pesanan yang sebagian sudah dikirim lewat kirim barang.
- Satuan besar (konversi ke satuan terkecil), diskon faktur, diskon bertingkat, faktur tanpa pajak.
- Persetujuan hanya menerima password; PIN sekali pakai TokoPro lama belum didukung.
- Harga khusus per pelanggan (`tbhargaperpelanggan`, kosong di data contoh) belum dibaca.
- Promo tidak diterapkan otomatis, jadi barang yang sedang promo harus lewat TokoPro lama.
