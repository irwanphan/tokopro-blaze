# Preferensi

Meniru `frmPreferensi.vb`, dikerjakan bertahap. Menu: ikon perisai > Preferensi (`/pengaturan/preferensi`), perlu hak `PREFER`.

| Tahap | Tab | Status |
|---|---|---|
| 1 | Posting GL (39 akun) | Jadi |
| 2 | Setting Default (15 isian) | Jadi |
| 3 | Kontrol yang dibaca TokoProBlaze (15 bisa diubah), Fitur hanya lihat | Jadi |

Tab lain, dan pengaktifan fitur yang mengubah struktur database (mis. Proyek), tetap di desktop.

## Posting GL
- Menulis hanya kolom akun yang berubah di `tbumum`; setelan lain dibiarkan (desktop menulis ulang semuanya).
- Seperti desktop: hanya akun anak (`bMaster='0'`), penanda `bGiro`, `bOverpay`, `bDownPayment` di `tbakun` disusun ulang, log
  "Preferensi" / "PERSIAPAN".
- Beda: akun yang sudah terisi tidak bisa dikosongkan.
- Perubahan berlaku untuk transaksi berikutnya; jurnal lama tidak diubah.
- Akun PPN terutang, mutasi gudang, dan afiliasi cabang tidak ada di tab ini pada build desktop, jadi tidak disentuh.

Catatan: tag kolom di `frmPreferensi.Designer.vb` salah untuk beberapa isian; yang benar di-set ulang di `frmPreferensi.vb`.

## Status uji (30/12/2026, `dbnjalocal_baru`)
Simpan tanpa perubahan: `tbumum` dan penanda akun identik. Ganti akun giro lalu kembalikan, penolakan, dan simpan dari browser: jalan.

Dibandingkan dengan Simpan desktop tanpa perubahan (30/12/2026 22:13): seluruh kolom `tbumum` termasuk `SettingLain`, `tbakun`, dan
bentuk log sama dengan data sebelum disimpan. Simpan dengan akun diganti belum dibandingkan dengan desktop.

## Setting Default
- Tiga isian disimpan di dalam `tbumum.SettingLain`: `FormatItemSJ`, `TipeKirimFJ`, `TipeKirimFB`. Hanya pasangan itu yang diganti.
- Seperti desktop: Tingkatan Satuan tidak bisa diturunkan kalau masih ada barang yang memakai satuan di atasnya.
- Pemisah Satuan tidak di-trim (data sekarang berisi spasi).
- Beda: Format Currency, Format Kuantitas, dan Pemisah Decimal tidak bisa dikosongkan; gudang yang ditawarkan hanya yang aktif.
- Kotak centang pajak inclusive dan gudang produksi tidak tampil di build desktop ini, jadi tidak disentuh.

Uji (`dbnjalocal_baru`): simpan tanpa ubah, ubah tujuh isian lalu kembalikan (identik), penolakan, simpan dari browser.
Dibandingkan dengan desktop (30/12/2026 22:25, Faktur Penjualan = Delivery Later dan Format Kuantitas `#####0.##`): setelah
perubahan yang sama lewat web, seluruh kolom `tbumum` identik, termasuk `SettingLain`.

## Kontrol & Lainnya, Fitur
- Penanda disimpan sebagai `|Kunci|` di `SettingLain`; hanya penanda itu yang ditambah atau dibuang. Penanda yang ditambahkan lewat
  web berada di akhir teks (desktop menyusun ulang urutannya; artinya sama).
- **Belum didukung TokoProBlaze** (ditampilkan saja; bila aktif, transaksi terkait ditolak di web): `TBStatus`,
  `FJLTidakKurangiQtyReady`, `HPPMinus`, `HargaFBNolTidakDihitung`, `CNHarusPilihFJ`, `DNHarusPilihFB`, `bDPPPPNDesimal`.
- Kontrol yang tidak dibaca TokoProBlaze (mis. "Bila barang di gudang tidak cukup") tidak ditampilkan; atur dari desktop.
- Fitur dan modul hanya dilihat.

Uji (`dbnjalocal_baru`): nilai yang terbaca cocok dengan screenshot desktop, ubah semua isian lalu kembalikan, penolakan, tampilan
di browser. Dibandingkan dengan desktop (30/12/2026 22:34, Cek Stok dilepas dan FPM berdasarkan Tgl Pemasok dicentang): setelah perubahan yang
sama lewat web, semua kolom dan semua penanda sama; hanya urutan teks `SettingLain` yang berbeda.
