# Refund Overpay

Menu **Keuangan → Refund** (`/keuangan/refund`). Mengikuti `frmRefundOverpay`: mengembalikan lebih bayar dari pelunasan atau faktur.

## Jurnal `ROV/<No Form>`

| Arah | Debet | Kredit |
|---|---|---|
| Ke pelanggan | akun lebih bayar pelanggan | rekening |
| Dari pemasok | rekening | akun lebih bayar pemasok |

Transaksi sumber ditandai sudah dipakai; dilepas lagi saat refund dihapus atau sumbernya diganti.
Jumlah terkunci sebesar lebih bayar sumbernya, seperti di desktop.

## Belum ada

Sumber dari servis dan aset, mata uang asing, cabang, prefix nomor, cetak.
Lebih bayar pelanggan bisa dibuat dari Pelunasan Piutang di web (lihat input-pelunasan-piutang.md). Lebih bayar pemasok masih dibuat di TokoPro desktop.

## Sudah diuji di `dbnjalocal_baru`

Dengan lebih bayar buatan (dikembalikan setelah uji): simpan, ubah, hapus, dan penolakannya; simpan dan hapus juga di browser.
Dibandingkan dengan desktop (29/12/2026, ROV/26/12/000001 dari LJ/26/12/000003, lebih bayar 50.000, baru): `tbrefundoverpay`, baris pelunasan sumber, `tbju`, `tbju_item`, `tblog`, `tbversiform` sama.
Ubah, hapus, dan sisi pemasok **belum** dibandingkan.
