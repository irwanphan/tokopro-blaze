# Input faktur jual

Layar `/penjualan/faktur/baru`, mesin simpan `LegacyMySqlSalesWriter`. Meniru `SIMPAN` di `Transaksi/frmFakturJual.vb`.

## Cakupan tahap 1

Faktur kredit baru, mata uang utama, barang dikirim bersama faktur, pajak di luar harga.

Belum didukung (simpan lewat TokoPro lama): pesanan jual, promo, paket, bayar langsung, biaya kirim,
diskon faktur persen, harga termasuk pajak, nomor seri, campuran barang kena dan tidak kena pajak, ubah dan hapus.

## Tabel yang ditulis

`tbfakturjual`, `tbfakturjual_item`, `tbqty` (Qty dan QtyReady berkurang), `tbversiform`, `tblog`.
Faktur kredit tidak mengubah HPP dan belum dijurnal saat simpan.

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

Layar diuji pada salinan: isian bawaan, diskon bawaan, peringatan jatuh tempo, simpan tanpa dan dengan password.
Penolakan stok kurang diuji lewat mesin.

## Belum diverifikasi

- Satuan besar (konversi ke satuan terkecil), diskon faktur, diskon bertingkat, faktur tanpa pajak.
- Persetujuan hanya menerima password; PIN sekali pakai TokoPro lama belum didukung.
- Harga khusus per pelanggan (`tbhargaperpelanggan`, kosong di data contoh) belum dibaca.
- Promo tidak diterapkan otomatis, jadi barang yang sedang promo harus lewat TokoPro lama.
