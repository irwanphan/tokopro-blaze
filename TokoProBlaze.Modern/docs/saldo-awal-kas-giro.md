# Kas Awal dan Giro Awal

Menu ikon perisai → Saldo Awal. Halaman `/saldo-awal/kas` dan `/saldo-awal/giro`. Penulisan: `LegacyMySqlOpeningCashWriter.cs`. Tiap simpan menyusun ulang jurnal `--HISTBALANCE--` dan mencatat log.

- Kas Awal (`fKasAwal`): mengisi `tbakun.Init_SaldoAwal` akun kas bukan induk. Hanya akun yang berubah yang ditulis.
- Giro Awal (`fBGAwal`): baris `tbbg` dengan `bGiroAwal='1'`, Tgl Terbit sebelum Starting Period. Giro yang sudah cair, ditolak, atau dipakai dokumen lain terkunci.

Diuji pada `dbnjalocal_baru`: isi dan nolkan saldo kas; tambah, ubah, hapus giro; penolakan; form giro di browser. Sesudahnya jurnal saldo awal, `tbakun`, dan `tbbg` sama dengan `dbnjalocal_lama`.

**Belum dibandingkan dengan simpanan desktop.**

Beda dari desktop: desktop menomori ulang semua giro awal (`0000000000000-0001` dst.) tiap simpan; web memberi nomor berikutnya untuk giro baru dan tidak menomori ulang. Belum didukung: cabang, mata uang asing.
