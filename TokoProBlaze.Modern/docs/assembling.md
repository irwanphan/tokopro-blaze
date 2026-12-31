# Assembling

Meniru `frmRepacking.vb`. Menu: Inventori → Assembling, daftarnya di Daftar → Inventori. Nomor `A/yy/MM/000001`.

- Tiap baris **terpakai** (stok berkurang) atau **terbentuk** (stok bertambah). Wajib ada keduanya. Satu barang tidak bisa dua-duanya, kecuali preferensinya mengizinkan.
- Harga barang stok terpakai = HPP pada tanggal formulir. Harga barang terbentuk = total nilai terpakai ÷ jumlah qty terbentuk. Angka yang diketik tidak dipakai, sama seperti TokoPro lama.
- Jasa/non-stok hanya bisa sebagai terpakai; harganya boleh diisi dan ikut jadi biaya.
- Selisih masuk Harga Pokok Penjualan atau akun pendapatan/biaya yang dipilih.
- HPP dan harga beli barang di master ikut diperbarui, dan dikembalikan saat dihapus.
- Jurnal dibuat TokoPro saat reposting.

## Belum didukung (buka lewat TokoPro lama)

Dokumen produksi (bets, tahap, mesin, petugas), formula, barang paket, nomor seri, fase, proyek, cabang, cetak.
Web hanya menulis baris `tbrepacking_doc` kosong seperti TokoPro. Dokumen yang berisi data produksi tidak bisa diubah dari web.

## Sudah dicoba

Di `dbnjalocal_baru`, `A/26/12/000001` hasil web sama persis dengan hasil TokoPro lama: header, baris, dokumen, versi, log, harga beli barang, dan `tbqty`. Ubah, hapus, dan penolakan (stok kurang, kode sama, akun salah) juga dicoba.

Belum dicoba: satuan selain PCS, jasa sebagai biaya, gudang per item, dokumen lewat tombol Simpan di layar, membuka hasil web di TokoPro desktop, dan reposting jurnalnya.

## Catatan TokoPro lama

Simpan Assembling gagal dengan `Incorrect time value: '00.00.00'` kalau pemisah waktu Windows adalah titik. Ubah format jam Windows ke `HH:mm:ss`, atau di source: `Format(tmJam.Time, "HH':'mm':'ss")`.
