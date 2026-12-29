# Transfer Rekening

Menu **Keuangan → Transfer Rekening** (`/keuangan/transfer-rekening`). Mengikuti `frmTransferRek` di TokoPro.

## Yang disimpan

- `tbtransferrek`, nomor `TR/yy/MM/000001`.
- Jurnal otomatis `TR/<nomor>`: debet rekening tujuan, kredit rekening asal.
- Selisih jumlah transfer dan diterima masuk **akun selisih** (pemotongan, atau transfer lebih).
- Biaya transfer dan biaya di penerima: debet akun biaya, kredit rekening "bayar via".
- Log "Transfer Rekening" (BARU / UBAH / HAPUS). Mengubah transfer membatalkan tanda Diperiksa.

Rekening yang bisa dipilih: akun detail berciri rekening kas. Akun biaya dan selisih: akun detail tipe 06 ke atas.

## Belum didukung

- Mata uang asing (kurs) dan pemisahan cabang (jurnal afiliasi). Keduanya ditolak dengan pesan.
- Cetak bukti, Diperiksa, Belum Cetak, lihat foto, prefix nomor per cabang.
- Jumlah potongan dihitung otomatis dan tidak bisa diketik, seperti di desktop.

## Sudah diuji di `dbnjalocal_baru`

Simpan (dengan pemotongan dan dua biaya), muat ulang, ubah (diterima lebih), hapus, penolakan isian tidak lengkap,
nomor dobel, versi lama, dan tanggal sebelum awal periode. Halaman daftar, input, dan hapus dicek di browser.

## Dibandingkan dengan desktop

TR/26/12/000001 (KAS TUNAI → BCA 1.000.000, diterima 997.500, biaya pengirim 6.500 dan penerima 1.500) dibuat di
desktop pada `_lama`, lalu diulang di web pada `_baru`: `tbtransferrek`, `tbju`, dan 7 baris `tbju_item` sama persis;
log hanya beda jam dan nama komputer. Ubah dan hapus belum dibandingkan.
