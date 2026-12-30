# Stok Awal

Menu ikon perisai → Saldo Awal, dan tombol Stok Awal di ribbon Inventori. Halaman `/saldo-awal/stok`. Penulisan: `LegacyMySqlOpeningStockWriter.cs` (port `fStokAwal.SIMPAN`).

Simpan, per barang yang diubah: stok `tbqty` dihitung ulang dari stok awal ditambah semua transaksi, harga dan pajak berlaku di semua gudang, HPP rata-rata dihitung ulang, harga beli barang diperbarui bila barang belum pernah dibeli, lalu log. Terakhir tanggal kedaluwarsa kosong di gudang itu diisi 31/12/9999 dan jurnal saldo awal disusun ulang.

**Ditolak bila sudah ada periode Tutup Buku**, sama seperti source desktop.

Diuji pada `dbnjalocal_baru` dengan tutup buku dibuka sementara: simpan ulang 14 barang (jumlah stok dan jurnal saldo awal tidak berubah; yang berubah hanya harga+PPN di gudang lain dan tanggal kedaluwarsa), tambah barang berpajak PPN 12%, nolkan lagi, penolakan. Data dikembalikan sesudahnya.

Dibandingkan dengan desktop: penolakan simpan dan pesannya sama; pencarian `np005` menampilkan empat barang dan nilai yang sama. **Hasil simpan belum bisa dibandingkan**, karena data uji punya 22 periode tertutup.

Baris merah = HPP tak diisi; tulisan dicoret = barang nonaktif.

Belum didukung: nomor seri, batch number, cabang, mata uang asing, ubah tanggal kedaluwarsa. Rumus PPN mengikuti faktur di web (`harga × persen × faktor DPP`); source `fNilaiPajak` tidak tersedia.
