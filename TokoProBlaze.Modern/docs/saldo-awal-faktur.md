# Piutang Awal dan Hutang Awal

Menu ikon perisai → Saldo Awal, sama seperti desktop. Halaman `/saldo-awal/piutang` dan `/saldo-awal/hutang`: pilih pelanggan atau pemasok, lalu tambah, ubah, atau hapus faktur sebelum Starting Period. Tiap simpan menyusun ulang jurnal `--HISTBALANCE--` (`PostingSaldoAwal`) dan mencatat log. Penulisan: `LegacyMySqlOpeningInvoiceWriter.cs`.

Faktur terkunci kalau sudah dipakai pelunasan, retur, penagihan, CN/DN, atau sudah lunas.

Diuji pada `dbnjalocal_baru`: tambah, ubah, hapus, penolakan (terkunci, nomor dobel, tanggal setelah Starting Period), form di browser. Setelah dihapus, faktur awal dan jurnal saldo awal sama dengan `dbnjalocal_lama`.

Dibandingkan dengan desktop (FJA-UJI-1 untuk DK/003, FBA-UJI-1 untuk CCP; 01/11/2019, JT 30): baris faktur, header dan 7 baris jurnal saldo awal, serta log sama. Status kirim kosong di keduanya (`U` pada faktur lama berasal dari data lama). Ubah dan hapus belum dibandingkan dengan desktop.

Seperti desktop, tidak ada isian Termin: termin mengikuti Syarat Bayar.

Beda dari desktop: desktop menyimpan seluruh daftar pelanggan sekaligus (menghapus lalu menulis ulang faktur yang belum lunas), web per faktur. Belum didukung: cabang, mata uang asing, kode pajak per baris.
