# Aset Tetap

Menu mengikuti desktop (grup Aset Tetap): Daftar Aset Tetap, Perolehan Aset, Pelepasan Aset, Daftar Penyusutan, Detail Penyusutan. Desktop tidak punya master kelompok atau lokasi aset; "Kelompok" adalah nama akun aset.

## Yang ada

- **Daftar Aset Tetap** `/aset/daftar`: aset dengan tanggal perolehan sampai tanggal yang dipilih; nilai buku = nilai pengakuan dikurangi penyusutan sampai tanggal itu, 0 kalau sudah dilepas.
- **Daftar Penyusutan** `/aset/penyusutan`: semua penyusutan pada satu bulan. Query desktop tersimpan terenkripsi (`Daf_Susut.qry`), jadi query di web ditulis sendiri berdasar kolom laporannya.
- **Detail Penyusutan** `/aset/penyusutan/detail?kode=`: perolehan, jadwal penyusutan, pelepasan.

Diuji terhadap SQL langsung pada `dbnjalocal_baru`: 62 aset, total nilai pengakuan dan nilai buku per 30/12/2026, serta 28 penyusutan Desember 2026 sama. Belum dibandingkan dengan layar desktop.

## Perolehan Aset

`/aset/perolehan`: simpan aset baru (data aset, jadwal penyusutan, jurnal `TA/kode` dan `SA/kode/nnn`, log) dan hapus. Jadwal (`AssetSchedule.cs`) adalah terjemahan `fDEPR`; jurnal mengikuti `clsKSP.PostingGL("TA")` untuk pembayaran kas/bank dan hutang.

Diuji pada `dbnjalocal_baru`:
- Jadwal hasil hitung ulang 62 aset yang ada sama sampai per baris.
- `TEST ASSET` (dibuat desktop; saldo menurun, ada nilai sisa, belum dibayar) dibuat ulang lewat web: aset, jadwal, jurnal sama persis, log setara.
- 062, 061, 0060, 0059 dihapus lalu dibuat ulang: sama, kecuali `T_bLunas` 0059 (data lama 0 walau sudah dibayar penuh; web menulis 1 sesuai rumus source).
- Simpan dan hapus lewat form di browser.

Belum didukung (ditolak atau tidak ada isiannya): ubah, pajak dan faktur pajak, mata uang asing, giro/DP/overpay, kembalian, retribusi, cabang. Kode aset tidak boleh memakai `/`.

Posting tahunan belum dibandingkan dengan desktop (tidak ada contohnya di data).

## Pelepasan Aset

`/aset/pelepasan`: status Dijual, Rusak, Hilang, Kadaluarsa, atau Jatuh Tempo. Menyimpan kolom `K_` pada aset, memotong jadwal penyusutan di tanggal pelepasan (`fDEPR`), menulis jurnal `KA/kode` (`clsKSP` "KA") dan log. Hapus mengembalikan jadwal penuh.

Sudah dibandingkan dengan desktop: aset 062 dijual 4.000.000 dengan 1.000.000 kas dan sisanya piutang. Aset, 18 baris jadwal, jurnal (`SA/` dan `KA/`), dan log sama persis. Status selain Dijual, serta hapus, belum dibandingkan dengan desktop.

Hal di desktop:
- Isian Catatan di form pelepasan tidak disimpan ke mana pun, jadi web tidak menyediakannya.
- Kalau Kode Aset berisi teks `062 (AC 1.5PK)` (Nama kosong, Nilai Buku 0), desktop tetap "menyimpan": hanya jurnal kosong `KA/062 (AC 1.5PK)` dan log, aset tidak berubah. Ketik kode lalu Enter.

Yang sudah diuji pada `dbnjalocal_baru`:
- Dijual dan Rusak pada 0002, 062, 0060, TEST ASSET: jurnal seimbang, tidak ada jurnal susut setelah tanggal pelepasan.
- Setelah dihapus, jadwal dan jurnal kembali sama dengan sebelumnya. Kolom `K_` yang di data awal `NULL` menjadi kosong dan kurs 1, sama seperti hapus di desktop.
- Simpan dan hapus lewat form di browser.

Belum didukung: ubah (hapus lalu simpan ulang), giro/DP/overpay, kartu EDC, kembalian, mata uang asing, cabang, cetak.

## Aset Awal

`/saldo-awal/aset` (menu ikon perisai → Saldo Awal → Aset Awal, sama seperti desktop). Aset yang dimiliki sebelum Starting Period: tambah, ubah, hapus per baris. Tiap simpan menulis jadwal (baris sebelum Starting Period ditandai susut awal, sisanya berjurnal `SA/`), menyusun ulang jurnal `--HISTBALANCE--` (`PostingSaldoAwal`), dan mencatat log.

Sudah dibandingkan dengan desktop (AW1: garis lurus 4 tahun, per bulan, saldo hutang 1.000.000): aset, 48 baris jadwal, jurnal `SA/`, jurnal saldo awal, dan log sama persis. Ubah dan hapus belum dibandingkan dengan desktop. Pada `dbnjalocal_baru`: tambah, ubah, hapus, dan penolakan sudah diuji; setelah dihapus, jurnal saldo awal hasil susun ulang web sama persis dengan buatan desktop.

Perbedaan dari desktop: desktop menyimpan seluruh grid sekaligus, web per baris. Di desktop, Harga Beli bernama Saldo Hutang. Belum didukung: cabang, mata uang asing, retribusi. Aset yang sudah dipakai Item Used tidak bisa diubah dari web.

## Belum ada

Cetak daftar.
