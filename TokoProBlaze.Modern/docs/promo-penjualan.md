# Promo Penjualan

Meniru `frmDaftarPromosiPenjualan.vb` dan `fInput_Promosi.vb`. Menu: Penjualan > Promo (`/penjualan/promo`). Aturannya disimpan
di `tbbatasanpromosi` dan dipakai tombol Promosi di Faktur Penjualan (`LegacySalesPromo.cs`).

## Yang diikuti dari desktop

- Daftar memakai query desktop yang sama (`PromoList.sql`), jadi kalimat keterangannya sama.
- Pilihan "kepada" dan "untuk penjualan" tersimpan sebagai `; A; B;`.
- Sampai 5 tingkat syarat dan bonus. Isian yang tersembunyi di desktop disimpan kosong.
- Ganti kode ikut mengubah `KodePromo` di baris faktur.
- Validasi dan log "Promosi Penjualan" seperti desktop.

## Belum didukung

Bonus berkuota ("terbatas"), poin, harga tebus, kolom diskon tambahan, field custom, syarat tambahan `[2]`, dan cetak.
Promo yang memakainya ditolak diubah atau dihapus di web.

## Hasil uji

Di `dbnjalocal_baru`: ke-40 promo disimpan ulang tanpa perubahan dan seluruh isi tabel tetap sama persis. Buat, ganti kode,
dan hapus berhasil; kode ganda, tanpa bonus, dan versi lama ditolak. Halaman daftar dan ubah dicek di browser. 
Dibandingkan dengan desktop (build 2026.12.06r06): promo `UJI1` (LK/105, Merk BUMBU BUNDA, Kuantitas 1-1000 Satuan 1,
`<DISC %>` 10). Ke-74 kolom dan log di `_baru` sama persis dengan `_lama`, dan promo lain tetap sama. Ubah dan hapus
belum dibandingkan dengan desktop.
