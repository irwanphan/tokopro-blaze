# Credit Note

Menu **Keuangan → Credit Note** (`/keuangan/credit-note`), mengikuti `frmCreditNote`. Di toko ini dipakai untuk cashback: satu baris barang non-stok `CASHBACK`, lalu dipotong saat Pelunasan Piutang.

## Yang disimpan

- `tbfakturjual` dengan `TipeForm='CN'`, belum lunas (`bLunas='0'`), dan barisnya di `tbfakturjual_item`.
- Jurnal `CN/<nomor>`: debit akun posting barang (`KodeAkunPenjualanServis` untuk non-stok/jasa), kredit piutang pelanggan.
- `tbversiform` `CN` dan `tblog` `Credit Note`. Salesman dikosongkan seperti di TokoPro.

## Batasan

- Hanya barang non-stok atau jasa, dan semua baris harus satu akun posting. Akun posting mengikuti data barang, tidak bisa diganti di layar.
- Belum didukung: barang stok, pajak, No Faktur, pembayaran langsung, mata uang asing, cabang, proyek, cetak.
- Tidak bisa diubah atau dihapus kalau sudah dipotong di pelunasan, masuk daftar penagihan, atau dipakai faktur.
- **Pelunasan Piutang di web belum bisa memotong Credit Note**; potong lewat TokoPro desktop.
- Debit Note belum dibuat (data toko tidak memakainya).

## Uji

Dibandingkan dengan desktop (29/12/2026, CN/26/12/000001, DK/002, CASHBACK 100.000, baru): `tbfakturjual`, baris barang, `tbju`, `tbju_item`, `tblog`, `tbversiform` sama.
Ubah dan hapus diuji di web saja, **belum** dibandingkan dengan desktop.
