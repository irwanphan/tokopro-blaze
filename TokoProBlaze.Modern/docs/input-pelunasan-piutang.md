# Input Pelunasan Piutang

Layar `/keuangan/pelunasan-piutang`, mesin `LegacyMySqlReceiptWriter`, meniru `SIMPAN` di `Transaksi/frmLunasJual.vb`
dan jurnal `LJ` di `clsKSP.PostingGL`.

## Yang didukung

- Pelunasan baru untuk faktur jual (FJ) **satu pelanggan**; pelanggan dipilih dulu, seperti di TokoPro.
- Bayar penuh atau sebagian, beberapa faktur sekaligus.
- Satu akun kas atau bank (rekening kas, aktiva lancar).
- Mata uang utama.

## Belum didukung (pakai TokoPro lama)

- Diskon pelunasan, termasuk diskon pelunasan cepat (faktur yang masih berhak ditandai dan tidak bisa diisi).
- Giro/cek, uang muka, lebih bayar, mesin EDC, dua akun sekaligus, kembalian.
- Retur, credit note, servis, aset, dan giro ditolak di dalam pelunasan.
- Pelanggan dengan pajak dipungut (tipe pajak 02/03).
- Pilih Daftar Tagihan (banyak pelanggan dalam satu pelunasan).
- Ubah dan hapus pelunasan.

## Yang ditulis saat simpan

| Tabel | Isi |
| --- | --- |
| `tblunasjual` | kepala: pelanggan, alamat tujuan, kolektor, akun, total; `TglEfektif` = tanggal setor |
| `tblunasjual_item` | satu baris per faktur, urut tanggal faktur; `JumlahPiutang` = sisa sebelum dibayar |
| `tbfakturjual` | `bLunas` = 1 kalau total dikurangi bayar tunai dan `FJ_JUMLUNAS` habis |
| `tbju`, `tbju_item` | `LJ/<nomor>`: kas/bank (debet, baris 1) pada piutang (kredit, baris 3) |
| `tbversiform`, `tblog` | versi 1, log `BARU` |

Baris jurnal nomor 2 di TokoPro dipakai laba rugi selisih kurs yang nilainya nol lalu dihapus, sehingga nomornya loncat.

## Penolakan

Sama seperti TokoPro: nomor sudah dipakai, pelunasan kosong, bayar lebih besar dari sisa, faktur bertanggal sesudah
pelunasan (kecuali pengaturan `PelunasanSebelumTglFormFaktur`), periode tutup buku, kolektor belum diisi
(kalau `bPakaiKolektor`), dan pelunasan yang terduplikasi.

## Verifikasi

Acuan `LJ/26/12/000001` (LK/108, BCA, satu faktur lunas dan satu dibayar sebagian) disimpan di TokoPro lama, lalu
ditiru pada salinan database. Semua tabel sama; hanya jam dan nama komputer di `tblog` yang beda.
Lewat layar: bayar sebagian dan pelunasan sisa faktur yang sudah pernah dicicil, diperiksa di salinan.
