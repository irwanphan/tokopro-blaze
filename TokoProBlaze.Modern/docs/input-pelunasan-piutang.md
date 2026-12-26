# Input Pelunasan Piutang

Daftar di `/keuangan/pelunasan-piutang`, input di `.../baru` dan `.../ubah?no=`; mesin `LegacyMySqlReceiptWriter`, meniru `SIMPAN` di `Transaksi/frmLunasJual.vb`
dan jurnal `LJ` di `clsKSP.PostingGL`.

## Yang didukung

- Pelunasan baru untuk faktur jual (FJ) **satu pelanggan**; pelanggan dipilih dulu, seperti di TokoPro.
- Bayar penuh atau sebagian, beberapa faktur sekaligus.
- Satu akun kas atau bank (rekening kas, aktiva lancar).
- Mata uang utama.
- Ubah dan hapus pelunasan yang memenuhi batasan di atas. Pelanggan dan nomor tidak bisa diganti.

## Belum didukung (pakai TokoPro lama)

- Diskon pelunasan, termasuk diskon pelunasan cepat (faktur yang masih berhak ditandai dan tidak bisa diisi).
- Giro/cek, uang muka, lebih bayar, mesin EDC, dua akun sekaligus, kembalian.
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
