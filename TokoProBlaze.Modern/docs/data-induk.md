# Data induk (Informasi Pelengkap)

Menu ikon pertama di bar atas → **Informasi Pelengkap**, urutannya sama dengan TokoPro. Halaman `/data-induk/{nama}`: divisi, merk, grup, gudang, kode-harga, tipe-pelanggan, area-pelanggan, rute-pelanggan, salesman, kolektor, jasa-pengiriman, pajak, syarat-bayar, kartu-edc.

Aturan simpan dan hapus mengikuti form desktop (source 7 Maret), antara lain:

- Gudang baru mendapat baris stok kosong untuk semua barang. Gudang dengan Stok Awal atau transaksi tidak bisa dihapus.
- Kode Harga baru mendapat baris harga untuk semua barang. Nomor urut 0 hanya boleh satu.
- Ubah akun di Grup / Tipe Pelanggan ikut mengubah akun di barang / pelanggan terkait.
- Kode Syarat Bayar dibentuk dari isinya (`C.O.D`, `JT 30`, `2/7 n/30`).
- Tiap simpan dan hapus dicatat di `tblog`.

Status uji (28/12/2026, `dbnjalocal_baru`): tambah, kode kembar ditolak, ubah (termasuk ganti kode), hapus, dan hapus data terpakai ditolak, lolos untuk ke-14 halaman. **Belum dibandingkan dengan hasil simpan desktop.**

Belum ada / perlu dicek dengan source baru: Cabang, cetak daftar, dan form Pajak (kolom Tipe Pajak Keluaran ada di database tetapi tidak ada di source lama).
