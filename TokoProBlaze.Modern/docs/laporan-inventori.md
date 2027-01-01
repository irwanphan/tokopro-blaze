# Laporan inventori

## Laporan → Lap Inventori
| Halaman | Asal di TokoPro | Isi |
|---|---|---|
| Kartu Stok (`/inventori/kartu-stok`) | `Lap_KartuStok` | Keluar masuk satu barang (tipe BRG) dengan sisa berjalan, semua atau satu gudang |
| Pergerakan Barang (`/inventori/pergerakan-barang`) | `Lap_PergerakanBarang` | Awal, masuk, keluar, koreksi, mutasi, akhir per barang |
| Barang Paling Laku (`/inventori/barang-laku`) | `Lap_PalingLaku*` | Per barang, atau 10 teratas per pelanggan, tipe pelanggan, area, grup |
| Barang Tidak Terjual (`/inventori/tidak-terjual`) | `Lap_TidakTerjual` | Barang berstok yang tidak terjual dalam rentang tanggal |
| Harga Pokok Penjualan (`/inventori/hpp`) | `Lap_HPP` | HPP terakhir per barang aktif, dibandingkan dengan harga beli |
| Tabel Perhitungan HPP (`/inventori/tabel-hpp`) | `Lap_HitungHPP` | Riwayat HPP satu barang per transaksi |
| Nilai Persediaan (`/inventori/nilai-persediaan`) | `Lap_NilaiPersediaan` | Stok dikali HPP, dengan opsi Sesuai Akun Persediaan |
| Nilai Persediaan #2 (`/inventori/nilai-persediaan-2`) | `frmNilaiPersediaan` | Semua barang beriwayat stok, dinilai HPP rata-rata |

## Daftar → Inventori
Detail Mutasi Gudang (`/inventori/detail-mutasi`) dan Detail Koreksi Stok (`/inventori/detail-koreksi`).

## Perbedaan dan batasan
- Barang Paling Laku mengikuti desktop: Kirim Barang yang belum difakturkan tidak ikut dihitung (di query desktop bagian itu
  selalu kosong).
- Barang Tidak Terjual: bila pembelian terakhir punya beberapa baris atau beberapa faktur di tanggal yang sama, desktop
  memilih secara acak. Web memilih nomor faktur dan baris terbesar, jadi Faktur Beli dan Qty Beli bisa berbeda.
- Pergerakan Barang: bila periode mencakup awal periode pembukuan, desktop hanya mengambil stok awal satu gudang di kolom
  Masuk. Web menjumlahkan semua gudang.
- Nilai Persediaan #2 mengikuti desktop: form lama lupa mengisi tanggal awal pembukuan, jadi pencarian HPP tidak
  dibatasi tanggal awal. Stok bernilai nol juga tetap ditampilkan.
- Nilai Persediaan: gudang dipilih satu atau semua gudang aktif (desktop bisa mencentang beberapa).
- Sesuai Akun Persediaan butuh Posting Tutup Buku bulan itu. Data uji belum ditutup, jadi baru pesan penolakannya yang
  dicoba; hasil penyesuaiannya belum dibandingkan dengan desktop.
- Tabel Perhitungan HPP: tombol Rekalkulasi HPP belum ada (tombol itu mengubah data).
- Filter Batch Number di Kartu Stok belum ada (data uji tidak memakai batch).

## Belum ada
Daftar/Detail Stock Opname, Daftar/Detail Item Used (modul Stock Opname dan Item Used belum dibuat).

## Total di bawah tabel
Total bawah tabel dihitung dari semua baris yang lolos filter, bukan hanya halaman yang tampil
(`Features/Umum/Services/GridTotals.cs`). Berlaku untuk semua laporan dan daftar yang punya total.

## Stock Opname

Mengikuti `frmStockOpname` desktop. Menu: ikon **Stock Opname** di ribbon Inventori, serta **Daftar Stock Opname** dan **Detail Stock Opname** di menu atas.

- Nomor `O/yy/MM/000001`. Opname hanya mencatat hasil hitung dan stok ready saat itu; stok tidak berubah.
- **Buat Koreksi Stok** mengisi koreksi dari selisihnya, dipecah per satuan. Satu opname hanya boleh punya satu koreksi, di gudang yang sama.
- Selama koreksinya masih ada, opname tidak bisa diubah atau dihapus.
- Koreksi yang berasal dari opname (termasuk yang dibuat di desktop) sekarang bisa diubah dan dihapus di web.
- Saat opname diubah, stok sistem yang sudah tercatat dipertahankan, kecuali gudangnya diganti.
- Belum didukung: barang paket, nomor seri, tanggal kedaluwarsa, dan cetak lembar opname.

"Daftar Stok Selisih" sengaja tidak dibuat: di kode TokoPro desktop tombolnya dideklarasikan tetapi tidak dipasang di menu dan tidak punya aksi.

Diuji di `dbnjalocal_baru`: simpan, ubah, buat koreksi (stok ready menjadi sama dengan hasil hitung), hapus koreksi (stok kembali), hapus opname. Data ujinya sudah dihapus. Dibandingkan dengan desktop (`O/26/12/000001` dan koreksinya `K/26/12/000002`, 3 barang satu satuan): isi tabel opname, koreksi, dan stok sama; yang beda hanya nomor versi (sisa uji sebelumnya), jam, dan nama komputer di log. Barang bersatuan bertingkat belum dibandingkan dengan desktop.

## Item Used

Mengikuti `frmItemUsed` desktop. Menu: ikon **Item Used** di ribbon Inventori, serta **Daftar Item Used** dan **Detail Item Used** di menu atas.

- Nomor `U/yy/MM/000001`. Qty positif mengurangi stok.
- Biaya = HPP pada tanggal formulir (dihitung ulang setiap simpan). Jurnalnya dibuat TokoPro saat reposting.
- Akun wajib dipilih (akun tipe 07 ke atas), atau Harga Pokok Penjualan. Aset tetap per baris opsional.
- Belum didukung: barang paket, nomor seri, batch number, gudang per baris, item dari servis, dan cetak.

Diuji di `dbnjalocal_baru`: simpan, ubah, hapus (stok berkurang lalu kembali). Data ujinya sudah dihapus. Dibandingkan dengan desktop (`U/26/12/000001`: 1 dus TEST DUS dan 5 PCS CA001 ke akun 6019): isi tabel, stok, dan nilai HPP sama; yang beda hanya nomor versi (sisa uji sebelumnya), jam, dan nama komputer di log. Ubah dengan aset tetap per baris (0018 dan 0016) juga sama. Di desktop, daftar aset muncul saat sel **Aset Tetap** diklik.

## Barang per Gudang

Halaman `/inventori/barang-per-gudang`: satu baris per barang (BRG dan PKT), satu kolom stok per gudang aktif, ditambah **Total Gudang**, **Qty Pesanan** (pesanan jual yang masih terbuka), dan **NET**. **Aktif** (bawaan: menyala) menyembunyikan barang non-aktif. Kolom rak, harga beli, HPP, harga jual, dan lainnya ada di pilihan **Kolom** (tersembunyi secara bawaan). Klik baris untuk mengubah rak, membuka Kartu Stok, atau Tabel HPP.

- Dibandingkan dengan query desktop di `dbnjalocal_lama` (3.476 barang, 6 gudang, Qty Ready): kode, nama, stok dan rak per gudang, Qty Ready, Qty minimal, pemasok, catatan, keterangan pajak, harga jual #1, dan harga beli #2/#K sama.
- Total Gudang, Qty Pesanan, NET, dan Aktif meniru tampilan build desktop 2026.12.06; source yang tersedia (7 Maret) belum memilikinya. Tombol **Ringkas** dan **Nama** belum ditiru. Ringkas menyala atau mati tidak mengubah tampilan yang terlihat di `_lama` (dicek 28/12/2026); tunggu source terbaru dari engineer untuk mengetahui fungsinya.
- Kolom Hrg Jual hanya terisi bila ada kode harga jual dengan urutan 0 (perilaku desktop). Di data `_lama` tidak ada, jadi kosong.
- Belum ada: Cetak, baru/ubah/hapus barang dari layar ini (lewat Master Barang), Detail PPN, filter divisi/cabang per user, gudang lebih dari 20, dan menu klik kanan lain (Histori Item, Harga Jual, Batch Number, Foto).

## Batch Number dan Serial Number (`/inventori/laporan/...`)
Enam laporan menjalankan query `Lap_*.qry` desktop apa adanya (folder `QueryReports`, mesin yang sama dengan laporan
pembelian): Batch Number, Serial Number Ready Stock (klik barang untuk nomornya), Masuk, Keluar, Tracing (serial number
wajib diisi), dan Invalid.

Desktop menyembunyikan menu serial number bila fiturnya mati, dan Batch Number bila `MRUBatchNum` tidak aktif; versi web
selalu menampilkannya. Batch Number desktop juga memuat stok tanpa nomor batch.

Diuji di database uji dengan data serial dan batch sementara (dihapus lagi). Belum dibandingkan dengan layar TokoPro lama.
