# Import Master from Excel

Menu Pengaturan > Extra Tools > Import Master Barang / Pelanggan / Pemasok. Meniru `btnMaster*_ItemClick` di `zMENU.vb`.

## Sama dengan desktop
- Kolom dikenali dari **urutan**, data mulai baris 3, berhenti di kode kosong. File `XLSX\\Barang.xlsx` dan kawan-kawan bisa dipakai apa adanya.
- Kode yang sudah ada tidak diubah.
- Induk yang belum ada dibuat otomatis: divisi, merk, grup, pemasok; tipe, area, rute pelanggan, salesman.
- Barang: harga jual ke kode harga pertama, saldo `tbqty` tiap gudang untuk tipe BRG, log `BARU`.
- Sesudah import barang ada tombol "Siapkan Faktur Pembelian".

## Beda dengan desktop
- File diunggah, bukan dibaca dari folder `XLSX` di komputer program. Ada pratinjau sebelum disimpan.
- "Buat file contoh" menghasilkan file kosong berjudul kolom.
- Angka yang tidak bisa dibaca (mis. `12.000,5`) membuat barisnya gagal. Desktop membacanya sebagian tanpa peringatan.
- Baris gagal tidak meninggalkan induk baru, dan induk tidak dibuat untuk kode yang sudah ada.
- Barang nonaktif tidak dimasukkan ke faktur pembelian; web memberi tahu kodenya.
- Maksimum 5 MB dan 20.000 baris per file.
