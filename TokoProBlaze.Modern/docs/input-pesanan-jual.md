# Input Pesanan Penjualan

Meniru `SIMPAN` dan hapus di `Transaksi/frmPesanJual.vb`.
Kode: `LegacyMySqlSalesOrderWriter`, `/api/sales-orders`, halaman `penjualan/pesanan`.

## Cakupan

Baru, ubah, hapus, dan daftar. Pesanan tidak menggerakkan stok dan tidak membuat jurnal.
Masih lewat TokoPro lama: paket, catatan per barang, diskon faktur persen, harga termasuk pajak,
mata uang asing, menutup/membuka pesanan, dan pesanan yang punya uang muka.

Diskon %, Diskon Harga, dan Diskon Jumlah per baris bekerja seperti di faktur (lihat "Diskon per baris" di input-faktur-jual.md) dan ikut terbawa saat pesanan diambil ke faktur.

## Yang ditulis

- `tbpesanjual` (Status `A`) dan `tbpesanjual_item`.
- `tblog` (`Pesanan Penjualan`) dan `tbversiform` (`PJ`).
- Nomor usulan `PJ/yy/MM/000001` seperti TokoPro desktop.
- No. PO kosong diisi No. Pesanan, dan tidak boleh kembar.

## Aturan

- Yang sudah dipakai Faktur atau Kirim Barang, sudah selesai atau ditutup, tidak bisa diubah/dihapus.
- Ubah/hapus butuh hak `PJ`; yang sudah dicetak atau diperiksa butuh `LL_UBAHCETAK`.
- Cek stok (`PJCekStok`): qty tidak boleh melebihi stok ready gudang bawaan dikurangi pesanan lain
  yang belum terproses (`ProteksiPJ`).

## Data yang ada tampaknya bukan dari TokoPro desktop

Sekitar 96% pesanan 2026 di data contoh punya nilai berdesimal, alamat satu baris, dan jumlah yang dibulatkan
berbeda dari desktop (kemungkinan dari aplikasi salesman). Menyimpan ulang pesanan seperti itu menghitung ulang
jumlahnya dengan cara desktop, sehingga total bisa bergeser beberapa rupiah.

## Sudah diuji (di salinan)

- Baru, ubah, hapus, dan penolakan (nomor kembar, stok kurang, tanpa salesman, versi lama), lewat mesin;
  baru dan hapus juga lewat layar.
- 13 pesanan terbuka disimpan ulang: 3 sama persis, 10 bergeser beberapa rupiah (sebab di atas).
- Dibandingkan dengan TokoPro lama: `PJ/26/12/000001` (LK/108, 2 barang, total 940.048). Semua tabel sama; beda hanya
  jam dan nama komputer di `tblog`. Ubah dan hapus belum dibandingkan.

## Pengaruh ke Faktur Jual

Dengan `ProteksiPJ`, baris faktur yang tidak diambil dari pesanan (termasuk bonus) hanya boleh memakai stok ready
dikurangi semua pesanan yang belum terproses. Baris yang diambil dari pesanan dicek terhadap stok ready saja.
