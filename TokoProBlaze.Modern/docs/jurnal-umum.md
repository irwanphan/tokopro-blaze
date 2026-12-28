# Jurnal Umum (`/akuntansi/jurnal`)

Jurnal manual seperti `frmJurnalUmum`: nomor `JU/yy/MM/000001` per bulan, `tbju.bAuto='0'`, baris di `tbju_item`,
log `Jurnal Umum` (BARU/UBAH/HAPUS), debet harus sama dengan kredit. Daftar bisa menampilkan jurnal otomatis, hanya
untuk dilihat.

Seperti desktop, hanya `DebetIDR`/`KreditIDR` yang diisi; `Debet`/`Kredit` dan `TotalDebet`/`TotalKredit` nol.

Sengaja berbeda dari desktop:
- Bulan yang sudah tutup buku ditolak (desktop mengizinkan dengan hak `LL_BUKABUKU`).
- Debet/kredit tidak boleh minus dan total harus lebih dari nol.
- Saat ubah, tanggal tidak bisa dipindah ke bulan lain (desktop menomori ulang).
- Awalan nomor, cabang, divisi, proyek, mata uang asing, dan cetak jurnal belum ada.

Diuji 2026-12-28 di `_baru` lewat layar: tolak tidak seimbang, baru, ubah, hapus. Jurnal baru yang sama di desktop
(`_lama`) hasilnya sama; web tambah mencatat `tbversiform` untuk mendeteksi ubah bersamaan. Ubah (250.000 → 275.000) juga sama,
termasuk baris log selain jam dan komputer. Hapus belum dibandingkan.
