# Debit Note

Potongan dari pemasok (mis. cashback) yang mengurangi hutang, lalu dipotongkan lewat Pelunasan Hutang.
Meniru `frmDebetNote.vb` dan `PostingGL "DN"`. Menu: Keuangan > Debit Note (`/keuangan/debit-note`).

## Yang disimpan
- `tbfakturbeli` (`TipeForm='DN'`) dan `tbfakturbeli_item`; kode pajak mengikuti pemasok tanpa nilai pajak.
- Jurnal `DN/<No Form>`: debit hutang pemasok, kredit akun Debit Note (`tbumum.KodeAkunDN`).
- `tbversiform` dan `tblog` ("Debet Note").
- Selalu **Price Drop** (`TipePilih='PD'`; centang di desktop tidak bisa dilepas): `tbbarang.HargaBeli_NET` dan `HargaBeli_FBK`
  dihitung ulang = pembelian terakhir dikurangi Debit Note terakhir.
- Hapus tidak mengembalikan harga beli yang sudah turun (harga dihitung saat DN masih ada); sama di desktop.
- No Form `DN/yy/MM/000001`.

## Batas
- Hanya barang non-stok; tanpa pajak, No Faktur, pembayaran langsung, mata uang asing, cabang, proyek, price drop, cetak.
- Toko dengan pengaturan `DNHarusPilihFB` diarahkan ke TokoPro lama.
- Ubah/hapus butuh hak `DN`; ditolak kalau sudah dipakai Pelunasan Hutang atau Faktur Pembelian.

## Status uji (30/12/2026, `dbnjalocal_baru`)
- Tambah, ubah, hapus, penolakan, log, dan pelunasan bersama satu faktur: jalan; setelah dihapus jumlah baris kembali sama dengan `_lama`.
- Dibandingkan dengan TokoPro desktop (DN/26/12/000001, CCP, CB 1 × 100.000): simpan dan hapus menghasilkan faktur, item, jurnal,
  log, versi, dan harga barang yang sama. Ubah belum dibandingkan.
