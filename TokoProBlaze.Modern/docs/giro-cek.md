# Giro / Cek

Menu **Keuangan → Giro / Cek** (`/keuangan/giro`). Mengikuti `frmDaftarBG` dan `fInput_BG`.

## Jurnal

| Keadaan | Nomor jurnal | Debet | Kredit |
|---|---|---|---|
| Terbit sendiri (ada rekening asal) | `BG/BG/n` | akun Giro | Kewajiban Giro |
| Cair, sisi asal | `BG/BG/DT/n` | Kewajiban Giro | rekening asal |
| Cair, sisi tujuan | `BG/BG/KT/n` | rekening tujuan | akun Giro |
| Ditolak | `BG/BG/DT/n` | dibalik sesuai asal giro (piutang, uang muka, atau Kewajiban Giro) | |

Kliring hanya dicatat, tanpa jurnal. Giro yang sudah dilunasi terkunci. Giro yang cair atau dipakai transaksi tidak bisa dihapus.

## Beda dengan desktop

- Web menolak menulis atau mengubah jurnal di periode yang sudah ditutup. Desktop tidak memeriksanya di layar ini.
- Customer manual tanpa rekening asal tidak bisa ditandai Ditolak (akunnya tidak bisa ditentukan).

## Belum ada

Mata uang asing, cabang, Giro Awal, cetak giro dan cetak daftar.

## Daftar

Seperti TokoPro: dikelompokkan menurut Status, dan giro yang sudah cair disembunyikan sampai "Tampilkan yang sudah cair" dicentang.

## Sudah diuji

Di `dbnjalocal_baru`: terbit, cair, ditolak, batal cair, hapus, giro dari pelunasan (memakai baris buatan yang lalu dihapus), dan penolakannya.

Dibandingkan dengan desktop (29/12/2026, giro TEST001, terbit lalu cair): `tbbg`, `tbju`, `tbju_item` sama persis; `tblog` hanya beda komputer dan jam.
Ditolak, hapus, dan giro dari pelunasan **belum** dibandingkan.

TokoPro tidak mencatat versi giro, jadi web mengenali perubahan user lain dari isi barisnya.
