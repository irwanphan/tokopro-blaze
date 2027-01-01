# Beberapa database dan tingkat tampilan

## Memilih database

User memilih database di halaman login. Setelah login, nama database aktif tampil di kanan bawah; tombol
**Ganti** membuka daftar database terdaftar dan mengharuskan login lagi, karena user TokoPro ada di
masing-masing database. Pilihan terakhir diingat per browser. Kalau `tbumum.PindahDB_Tuju` terisi, muncul
peringatan bahwa database sudah ditandai pindah.

Database permintaan ditentukan dari token login. Header `X-Database` hanya dipakai saat belum login.

## Mendaftarkan database (tim pemasang)

1. Isi `TOKOPRO_SETUP_KEY` (minimal 12 karakter) di server API, misalnya di `.env`. Tanpa kunci, setup mati.
2. Buka `/setup` (tidak ada di menu), masukkan kunci.
3. Isi server MySQL, cari database TokoPro (dikenali dari tabel `mkv696969ptu`), beri nama, **Tambah**.

**Cabut** menghapus database dari daftar (databasenya tidak disentuh) dan menggugurkan sesi yang memakainya.
Aplikasi web tidak bisa membuat atau menghapus database. TokoPro desktop tetap bisa, kalau user MySQL-nya
punya hak `CREATE`.

Database dari `TOKOPRO_LEGACY_MYSQL` tetap ada sebagai database `default` dan tidak bisa dicabut dari halaman ini.

## File di server

Folder data diatur lewat konfigurasi `DataFolder` (environment variable `DataFolder`), bawaan `App_Data` di
masing-masing aplikasi. Saat deploy, arahkan ke luar folder program.

| Isi | Lokasi | Catatan |
|---|---|---|
| Daftar database | API `databases.json` | Password terenkripsi |
| Kunci enkripsi | API `keys/` | Hilang = database harus didaftarkan ulang. Ikutkan dalam backup server, jaga aksesnya |
| Jadwal harga, backup | API `XLSX/PriceList`, `backup` | Database selain default di subfolder id |
| Susunan grid, layout laporan | Web `grids`, `layouts` | Database selain default di subfolder id |

## Tingkat tampilan

Yang lebih khusus menang:

1. Bawaan program.
2. Standar toko (per database): menu Pengaturan → **Tampilan Standar Toko**, diisi dari tampilan yang sudah
   disimpan supervisor.
3. Milik user: **Simpan tampilan** di tiap grid; **Bawaan** menghapusnya dan kembali ke standar toko.

Layout laporan dari perancang web berlaku untuk semua user di database itu.

## Belum

- Layout cetak `.repx` di folder `Rancangan` masih satu untuk semua database.
- Rancangan laporan `.qry` milik klien belum dibaca web.
- Status koneksi di Beranda selalu memeriksa database default.
