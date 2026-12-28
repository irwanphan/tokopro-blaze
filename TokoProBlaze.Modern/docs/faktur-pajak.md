# Faktur Pajak Keluaran

Menu **Pajak → Faktur Pajak** (`/pajak/faktur-pajak`), mengikuti `frmFakturPajak` dan ekspor Coretax `frmExportFakturPajak`.

## Yang ada
- Daftar per bulan: faktur jual dan retur jual kena PPN, yang sudah maupun belum disimpan.
- Simpan baris yang dicentang ke `tbfakturpajak`; log "Faktur Pajak".
- Nomor faktur pajak bisa diketik. Nomor baru untuk faktur jual harus masuk Referensi Nomor Faktur, sama seperti desktop.
  Akibatnya nomor Coretax yang di luar rentang itu juga ditolak.
- "Hitung ulang DPP/PPN dari faktur" untuk baris yang berbeda dengan fakturnya (kolom Tersimpan = Selisih).
- Ekspor XML Coretax faktur keluaran. Hanya faktur yang sudah disimpan dan pelanggannya punya Nama Pajak.

## Berbeda dengan desktop
- Membuka daftar tidak mengubah database (desktop menghapus baris yatim dan menyamakan tanggal).
- Daftar tidak memuat servis (SVJ) dan debit note.
- Ekspor menolak faktur dengan kurs pajak selain 1.
- Daftar nama pemilik tanda tangan (`tbmru`) tidak diperbarui.

## Belum ada
Pajak masukan, ekspor retur, gunggungan, e-Faktur CSV, XLSX, cetak faktur pajak, tanggal/bulan pengganti saat ekspor.

## Pengujian (salinan `dbnjalocal_baru`, Desember 2026)
- Daftar 10 baris, sama dengan desktop.
- Simpan 10 baris, XML 9 faktur, nomor di luar rentang ditolak.
- Belum dibandingkan dengan Simpan dan XML dari desktop. Format XML juga belum dicoba diunggah ke Coretax.
