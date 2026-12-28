# Input Pengeluaran dan Penerimaan Lainnya (Kas Keluar/Masuk)

Layar: `/keuangan/kas-keluar`, `/keuangan/kas-masuk`. API: `/api/cash-out`, `/api/cash-in`. Mesin: `LegacyMySqlCashWriter`.

## Aturan
- Jumlah dari rekening kas (paling banyak dua) harus sama dengan total akun.
- Jurnal ditulis saat simpan, seperti TokoPro lama: `KK/nomor` atau `KM/nomor`.
- Periode yang sudah ditutup ditolak.

## Prorata (hanya kas keluar)
Untuk biaya yang dibayar sekaligus tapi manfaatnya beberapa bulan, misalnya sewa ruko setahun.
- Saat bayar: debet Biaya Dibayar di Muka, kredit kas.
- Tiap bulan, mulai tanggal formulir: debet akun biaya, kredit Biaya Dibayar di Muka, sebesar jumlah dibagi bulan.
  Sisa pembulatan masuk bulan terakhir.
- Semua jurnal bulanan (`KK/nomor/001`, dan seterusnya) dibuat sekaligus saat simpan.

Contoh: 12.000.000 dengan prorata 12 menjadi biaya 1.000.000 per bulan selama 12 bulan.

## Belum didukung
Giro, mata uang asing, saldo bayar ("Kembali"), aset, divisi, proyek, biaya untuk faktur pembelian atau terima barang,
approval, dan pembatasan cabang. Transaksi yang memakainya hanya bisa diubah di TokoPro lama.

## Verifikasi
- Kas keluar `KK/26/12/000001` (dua akun, Kas Tunai) sama dengan TokoPro lama, termasuk jurnal, kecuali jam di log.
- Ubah, hapus, prorata, dua rekening, kas masuk, dan penolakan diuji pada salinan; simpan dan buka-ubah lewat layar.
- Belum dibandingkan dengan TokoPro lama: ubah, hapus, prorata, dan kas masuk.
