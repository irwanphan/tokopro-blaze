# TokoProBlaze Modern - Sprint 1–3

Baseline migrasi bertahap dari legacy VB.NET ke Blazor dengan pola wrapper API.

## Struktur

- `TokoProBlaze.Domain`, `TokoProBlaze.Application`: entitas dan use case data master.
- `TokoProBlaze.Infrastructure`: akses database legacy.
- `TokoProBlaze.Api`: `Endpoints/` per modul, `Auth/` untuk token. UI tidak mengakses DB langsung.
- `TokoProBlaze.Blazor`:
  - `Components/`: kerangka aplikasi (App, Routes, layout, ribbon).
  - `Features/<Modul>/Pages`: halaman beralamat (`@page`).
  - `Features/<Modul>/Components`, `Services`, `Models`: bagian pendukung modul itu.

Alamat halaman ditentukan `@page`, bukan letak folder. Modul baru mengikuti pola yang sama.

## Modul Sprint 3

- Master Pemasok (read-only, pola sama dengan pelanggan).
- Endpoint API:
  - `GET /api/suppliers?q=...`
  - `GET /api/suppliers/page?page=1&pageSize=20&q=...`
  - `GET /api/suppliers/detail?code=...`
- Halaman Blazor: `/master-pemasok`.
- Data dari tabel legacy `tbpemasok (Kode, Nama, Kota, bNonAktif)`.

## Modul Sprint 2

- Master Barang (read-only, pola sama dengan pelanggan).
- Endpoint API:
  - `GET /api/products?q=...`
  - `GET /api/products/page?page=1&pageSize=20&q=...`
  - `GET /api/products/detail?code=...`
- Halaman Blazor: `/master-barang`.
- Data dari tabel legacy `tbbarang (Kode, Nama, Satuan1, bNonAktif)`.

## Modul Sprint 1

- Master Pelanggan (end-to-end).
- Endpoint API:
  - `GET /api/customers?q=...`
  - `GET /api/customers/page?page=1&pageSize=20&q=...`
  - `GET /api/customers/detail?code=...`
  - `GET /api/health/legacy-db`
- Halaman Blazor: `/master-pelanggan`.
- Repository pelanggan sudah membaca data nyata dari tabel legacy `tbpelanggan` (query yang sama dengan VB.NET), memakai `MySqlConnector`.
- Jika koneksi belum diisi/invalid, sistem fallback ke data sample agar UI tetap bisa dites.

## Konfigurasi DB Legacy

Isi konfigurasi koneksi legacy dengan environment variable:

- `TOKOPRO_LEGACY_MYSQL`
- contoh:
  - `Server=127.0.0.1;Port=3306;User Id=root;Password=...;Database=tokopro_nja;Allow User Variables=True;Allow Zero DateTime=No;SslMode=None`

Catatan:

- `appsettings.json` sengaja tidak menyimpan password database.
- Struktur tabel pelanggan: `tbpelanggan (Kode, Nama, Kota, bNonAktif)`.
- Struktur tabel barang: `tbbarang (Kode, Nama, Satuan1, bNonAktif)`.
- Struktur tabel pemasok: `tbpemasok (Kode, Nama, Kota, bNonAktif)`.

## Kebijakan skema database (legacy)

- **Struktur database** (tabel, kolom, index, constraint, migrasi) **diurus sepenuhnya oleh tim dev legacy** di luar repo modern ini.
- Proyek **TokoProBlaze.Modern** saat ini hanya melakukan **baca** (`SELECT`) ke tabel yang sudah ada; **tidak** ada Entity Framework migrations, `EnsureCreated`, skrip `CREATE`/`ALTER`/`DROP`, atau alat lain yang mengubah skema lewat kode di repo ini.
- Perubahan kebutuhan kolom/tabel baru: **koordinasi dengan tim legacy** dulu; di sisi modern cukup menyesuaikan query/DTO **setelah** skema resmi diubah di DB.

## Menjalankan

1. Jalankan API:
   - `dotnet run --project src/TokoProBlaze.Api`
   - atau `dotnet run --project src/TokoProBlaze.Api --launch-profile http`

2. Jalankan Blazor:
   - `dotnet run --project src/TokoProBlaze.Blazor`
   - atau `dotnet run --project src/TokoProBlaze.Blazor --launch-profile http`

Pastikan `ApiBaseUrl` di `src/TokoProBlaze.Blazor/appsettings.json` mengarah ke alamat API yang aktif (default profil `http` API di repo ini: `http://localhost:5252`).

## Perancang laporan (uji coba)

Halaman `/perancang/faktur-jual` dan `/perancang/faktur-beli` memakai pdfme (MIT). Build JavaScript-nya dulu, sebelum `dotnet build`:

    cd report-designer && bun install && bun run build

Layout disimpan di `src/TokoProBlaze.Blazor/App_Data/layouts/`. `./jalankan-data-asli.sh` menjalankannya dengan database asli.

Beberapa database sekaligus dan tingkat tampilan: lihat [docs/multi-database.md](docs/multi-database.md).

## Login dan hak akses

Masuk memakai ID user dan password TokoPro (`tbuser.PasswdMD5`, hanya dibaca). Akun yang belum
punya `PasswdMD5` perlu login sekali di TokoPro dulu.

| Hak | Pengaruh |
|---|---|
| `LL_HARGABELI` di `HakAkses` | melihat harga dan total faktur beli (disaring di API) |
| `Tingkat = supervisor` | menyimpan dan mengembalikan layout laporan |

Semua endpoint `/api` (kecuali login dan health) wajib membawa token.

## Tampilan grid per user

**Simpan tampilan** menyimpan urutan, kolom tersembunyi, grup, dan sort milik user yang login di
`src/TokoProBlaze.Blazor/App_Data/grids/`. Lebar kolom dan filter tidak disimpan. Untuk daftar baru,
pakai `GridLayoutState` + `GridLayoutStore` seperti di `DaftarFakturBeli.razor`; semua kolom harus
`PropertyColumn`.
