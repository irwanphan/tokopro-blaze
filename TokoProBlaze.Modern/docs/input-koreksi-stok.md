# Input Koreksi Stok

Layar: `/inventori/koreksi`. API: `/api/adjustments`. Mesin: `LegacyMySqlAdjustmentWriter`.

## Aturan
- Qty positif menambah stok, negatif mengurangi. Stok tidak boleh menjadi minus.
- Harga satuan = HPP sampai tanggal formulir (dibulatkan), tidak bisa diisi manual. Saat diubah, baris dengan barang dan
  satuan yang sama mempertahankan harga tersimpan.
- Selisih diposting ke Harga Pokok Penjualan, atau ke akun pendapatan/biaya yang dipilih.
- Jurnal tidak ditulis saat simpan; TokoPro membuatnya saat reposting, jadi tanggal reposting dimundurkan.
- Periode yang sudah ditutup ditolak.
- Belum didukung: barang paket dan jasa, nomor seri, tanggal kedaluwarsa, koreksi dari stok opname, approval, dan
  pembatasan cabang atau divisi.
- Belum ditiru: TokoPro juga mengisi harga stok awal dan harga beli barang yang belum pernah punya transaksi.
  Di TokoPro Blaze harga barang seperti itu nol.

## Verifikasi
- `K/26/12/000001` (BB001 -1, BB003 +3, gudang 1) sama dengan TokoPro lama, kecuali jam di log.
- Ubah, hapus, dan penolakan (stok kurang, akun salah, qty nol, versi basi) diuji pada salinan; simpan dan buka-ubah
  lewat layar.
- Ubah qty BB001 -1 menjadi -2 sama dengan TokoPro lama, kecuali jam di log. Hapus belum dibandingkan.
