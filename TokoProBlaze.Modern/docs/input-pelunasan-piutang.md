# Input Pelunasan Piutang

Daftar di `/keuangan/pelunasan-piutang`, input di `.../baru` dan `.../ubah?no=`; mesin `LegacyMySqlReceiptWriter`, meniru `SIMPAN` di `Transaksi/frmLunasJual.vb`
dan jurnal `LJ` di `clsKSP.PostingGL`.

## Yang didukung

- Pelunasan baru untuk faktur jual (FJ) **satu pelanggan**; pelanggan dipilih dulu, seperti di TokoPro.
- Bayar penuh atau sebagian, beberapa faktur sekaligus.
- Satu akun kas atau bank (rekening kas, aktiva lancar).
- Mata uang utama.
- Diskon pelunasan dalam **nominal** per faktur.
- Ubah dan hapus pelunasan yang memenuhi batasan di atas. Pelanggan dan nomor tidak bisa diganti.

## Belum didukung (pakai TokoPro lama)

- Diskon persen (dialog diskon dengan dasar TotalNET/DPP) dan diskon pelunasan cepat (faktur yang masih berhak ditandai dan tidak bisa diisi).
- Giro/cek, uang muka, membayar dengan lebih bayar, mesin EDC, dua akun sekaligus, uang kembali dari kas.
- Retur, credit note, servis, aset, dan giro ditolak di dalam pelunasan.
- Pelanggan dengan pajak dipungut (tipe pajak 02/03).
- Pilih Daftar Tagihan (banyak pelanggan dalam satu pelunasan), termasuk mengubah atau menghapusnya.

## Yang ditulis saat simpan

| Tabel | Isi |
| --- | --- |
| `tblunasjual` | kepala: pelanggan, alamat tujuan, kolektor, akun, total; `TglEfektif` = tanggal setor |
| `tblunasjual_item` | satu baris per faktur, urut tanggal faktur; `JumlahPiutang` = sisa sebelum dibayar |
| `tbfakturjual` | `bLunas` = 1 kalau total dikurangi bayar tunai dan `FJ_JUMLUNAS` habis |
| `tbju`, `tbju_item` | `LJ/<nomor>`: kas/bank (debet, baris 1) pada piutang (kredit, baris 3) |
| `tbversiform`, `tblog` | versi 1, log `BARU` |

Baris jurnal nomor 2 di TokoPro dipakai laba rugi selisih kurs yang nilainya nol lalu dihapus, sehingga nomornya loncat.

## Ubah dan hapus

- Faktur yang sudah ada di pelunasan memakai sisa yang tersimpan, seperti TokoPro. Kalau ada pelunasan lain untuk
  faktur itu, jumlah bayar juga dibatasi total faktur dikurangi bayar yang lain.
- Saat ubah, faktur lama dikembalikan jadi belum lunas lalu `bLunas` dihitung ulang; jurnal ditulis ulang; versi naik;
  status sudah diperiksa dibatalkan.
- Saat hapus: `bLunas` dihitung tanpa pelunasan ini, jurnal dan pelunasan dihapus, versi jadi negatif, log `HAPUS`.
- Butuh hak ubah/hapus `LJ`; yang sudah dicetak atau diperiksa butuh `LL_UBAHCETAK`. Periode tutup buku ditolak.
- Faktur lain milik pelanggan yang belum lunas bisa ditambahkan saat ubah. Perilaku TokoPro untuk ini belum dicek.

## Diskon

- Centang "Lunas" seperti di TokoPro: kalau jumlah bayar sudah diisi, kekurangannya jadi diskon; kalau diskon yang
  diisi, bayar = sisa dikurangi diskon.
- Bayar ditambah diskon tidak boleh lebih dari sisa; faktur lunas kalau keduanya menutup sisa.
- Diskon yang lebih besar dari bayarnya butuh password user berhak `LL_PERIKSALUNAS`, dicatat sebagai `PERMIT`.
- Disimpan di `JumlahDiskon`, `JumlahDiskon0`, `DiskonPlus`, dan `TotalDiskon`.
- Jurnal: debet akun `KodeAkunDiskonLunasPiutang` (baris 2), piutang dikredit sebesar bayar + diskon (baris 4).

Sudah dibandingkan dengan TokoPro lama (`LJ/26/12/000002`): disimpan tanpa diskon lalu diubah dengan diskon 7.505
(lunas) dan 2.000 (tidak lunas). Semua tabel sama; beda hanya jam dan nama komputer di `tblog`.
Belum dibandingkan: diskon yang lebih besar dari bayar (password pemeriksa pelunasan).

## Penolakan

Sama seperti TokoPro: nomor sudah dipakai, pelunasan kosong, bayar lebih besar dari sisa, faktur bertanggal sesudah
pelunasan (kecuali pengaturan `PelunasanSebelumTglFormFaktur`), periode tutup buku, kolektor belum diisi
(kalau `bPakaiKolektor`), dan pelunasan yang terduplikasi.

## Verifikasi

Acuan `LJ/26/12/000001` (LK/108, BCA, satu faktur lunas dan satu dibayar sebagian) disimpan di TokoPro lama, lalu
ditiru pada salinan database. Semua tabel sama; hanya jam dan nama komputer di `tblog` yang beda.
Lewat layar: bayar sebagian dan pelunasan sisa faktur yang sudah pernah dicicil, diperiksa di salinan.

Ubah dan hapus dibandingkan dengan TokoPro lama: ubah `LJ/26/12/000001` (bayar satu faktur diturunkan), lalu simpan dan
hapus `LJ/26/12/000002`. Semua tabel sama, termasuk `tbversiform`; hanya jam dan nama komputer di `tblog` yang beda.
Menambah faktur saat ubah dan menolak pelunasan berfitur lain hanya diuji di salinan.

## Lebih bayar

**Total bayar** di atas jumlah yang dilunasi menjadi **lebih bayar** pelanggan (`Kembali: Overpay Penjualan` di TokoPro):

- `tblunasjual`: `JumlahVia1` = total diterima, `KodeAkunSaldo` = `tbumum.KodeAkunOverpayPelanggan`, `JumlahSaldo` = `JumlahOverpay` = selisihnya, `TotalNET` tetap jumlah yang dilunasi.
- Jurnal: baris `Saldo Bayar` (kredit akun lebih bayar) sesudah baris piutang.
- Pelunasan yang lebih bayarnya sudah direfund tidak bisa diubah atau dihapus.

Dibandingkan dengan desktop (29/12/2026, LJ/26/12/000003, lebih 50.000, baru): `tblunasjual`, item, `tbju`, `tbju_item`, `tblog`, `tbversiform`, status lunas faktur sama. Ubah dan hapus belum dibandingkan.

## Credit Note

Credit Note pelanggan yang belum dipakai (`bLunas='0'`, tidak ada di `tbfjcn`) muncul sebagai baris **minus**. Kas dan piutang di jurnal hanya selisihnya; barisnya disimpan dengan `TipeForm='CN'` dan jumlah minus.

- Boleh dipotong sebagian; tidak bisa diberi diskon.
- Total bayar harus di atas nol. Pelunasan yang habis dipotong tanpa uang masuk dibuat lewat TokoPro desktop.

Diuji dengan data desktop lama LJ/23/10/000019 (satu faktur, satu Credit Note): disimpan ulang lewat web di `_baru`, `tblunasjual`, item, `tbju`, `tbju_item`, dan status lunas sama. `tblog` tidak dibandingkan.

