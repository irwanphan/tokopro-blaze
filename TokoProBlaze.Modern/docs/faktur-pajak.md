# Faktur Pajak

Menu **Pajak → Faktur Pajak** (`/pajak/faktur-pajak`), mengikuti `frmFakturPajak` dan ekspor Coretax `frmExportFakturPajak`.

## Yang ada
- Tab **Pajak Masukan**: faktur beli dan retur beli kena PPN; isi nomor faktur dari pemasok lalu Simpan.
  Nomor untuk faktur beli juga dicatat di `tbfakturbeli`. Tidak dicek ke Referensi Nomor Faktur.
  Tanggal mengikuti pengaturan perusahaan (tanggal faktur atau tanggal faktur pemasok).
- Daftar per bulan: faktur jual dan retur jual kena PPN, yang sudah maupun belum disimpan.
- Simpan baris yang dicentang ke `tbfakturpajak`; log "Faktur Pajak".
- Nomor faktur pajak bisa diketik. Nomor baru untuk faktur jual harus masuk Referensi Nomor Faktur, sama seperti desktop.
  Akibatnya nomor Coretax yang di luar rentang itu juga ditolak.
- "Hitung ulang DPP/PPN dari faktur" untuk baris yang berbeda dengan fakturnya (kolom Tersimpan = Selisih).
- Ekspor XML Coretax faktur keluaran. Hanya faktur yang sudah disimpan dan pelanggannya punya Nama Pajak.

## Berbeda dengan desktop
- Membuka daftar tidak mengubah database (desktop menghapus baris yatim dan menyamakan tanggal).
- Daftar tidak memuat servis, debit/credit note, dan pembelian aset.
- Ekspor menolak faktur dengan kurs pajak selain 1.
- Daftar nama pemilik tanda tangan (`tbmru`) tidak diperbarui.

## Belum ada
Ekspor retur, gunggungan, e-Faktur CSV, XLSX, cetak faktur pajak, tanggal/bulan pengganti saat ekspor.

## Pengujian (salinan, Desember 2026)
- Daftar 10 baris, sama dengan desktop.
- Baris `tbfakturpajak` faktur jual dan retur setelah Simpan sama persis dengan desktop.
- XML 9 faktur sama dengan XML desktop: 414 elemen, nilai dan urutan sama.
- Nomor di luar rentang Referensi Nomor Faktur ditolak.
- Belum dicoba diunggah ke Coretax. Ekspor "hanya yang dicentang", deskripsi panjang, huruf kapital,
  paspor, PPN dibebaskan, satuan yang perlu dikonversi, dan harga termasuk PPN belum dibandingkan.
- Pajak masukan: 8 baris (faktur beli dan retur beli) sama persis dengan desktop.
