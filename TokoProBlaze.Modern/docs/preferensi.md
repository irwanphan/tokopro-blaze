# Preferensi

Meniru `frmPreferensi.vb`, dikerjakan bertahap. Menu: ikon perisai > Preferensi (`/pengaturan/preferensi`), perlu hak `PREFER`.

| Tahap | Tab | Status |
|---|---|---|
| 1 | Posting GL (39 akun) | Jadi |
| 2 | Setting Default (15 isian) | Jadi |
| 3 | Setelan Fitur dan Kontrol yang dibaca TokoProBlaze | Belum |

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
