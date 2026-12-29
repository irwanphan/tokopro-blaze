# Down Payment

Menu **Keuangan → Down Payment** (`/keuangan/down-payment`). Mengikuti `frmDownPayment`.

## Jurnal `DP/<No Form>`

| Arah | Debet | Kredit |
|---|---|---|
| Dari pelanggan | rekening | akun uang muka pelanggan |
| Ke pemasok | akun uang muka pemasok | rekening |

DP yang sudah dipakai transaksi lain tidak bisa diubah atau dihapus. DP dari pesanan tidak bisa diganti pelanggan/pemasoknya.

## Belum ada

Pembayaran lewat giro (ubah dan hapus DP seperti itu harus lewat TokoPro), mata uang asing, proyek, cabang, prefix nomor, cetak, dan membuat DP langsung dari pesanan.

## Sudah diuji di `dbnjalocal_baru`

Simpan dari pelanggan, ubah jadi ke pemasok, hapus, dan penolakannya. Simpan dan hapus juga dicek di browser.
Dibandingkan dengan desktop (29/12/2026, DP/26/12/000001 dari pelanggan, baru): `tbdp`, `tbju`, `tbju_item`, `tbversiform` sama; `tblog` hanya beda komputer dan jam.
Ubah, hapus, dan DP ke pemasok **belum** dibandingkan.
