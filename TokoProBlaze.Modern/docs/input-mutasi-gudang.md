# Mutasi antar Gudang

Menu Inventori → Mutasi antar Gudang. Stok fisik dan siap jual pindah dari gudang asal ke gudang tujuan.

## Yang ditulis
`tbmutasigudang` dan `tbmutasigudang_item`, `tbqty` kedua gudang, `tbversiform` (`TipeForm='M'`), dan `tblog`
("Mutasi antar Gudang"). Tidak ada jurnal baru dan harga pokok tidak berubah.

## Aturan
- Gudang asal dan tujuan harus berbeda. Stok gudang asal (fisik dan siap jual) harus cukup.
- Ubah atau hapus ditolak kalau membuat stok minus, misalnya barang di gudang tujuan sudah terpakai.
- Periode yang sudah ditutup ditolak.
- Belum didukung: barang paket dan jasa, nomor seri, tanggal kedaluwarsa, mutasi dari permintaan mutasi, approval, dan
  pembatasan cabang atau divisi.

## Verifikasi
- `M/26/12/000001` (BB001 2 PCS, gudang 1 ke 2) sama dengan TokoPro lama, kecuali jam di log.
- Ubah qty 2 menjadi 3 juga sama.
- Ubah, hapus, dan penolakan diuji pada salinan; simpan dan buka-ubah lewat layar.
- Hapus juga sama, kecuali teks log: TokoPro menulis nomor dan tanggal di depannya kalau mutasi dihapus langsung setelah
  disimpan (tanpa dibuka ulang). Mesin baru selalu menulisnya tanpa awalan, seperti modul lain.
- Penolakan stok minus belum dicek apakah TokoPro lama juga
  menolaknya.
