# Setting Periode

Menu Setting Periode (`/pengaturan/periode`), mengikuti `frmSettingPeriod`.

- Menyimpan Starting Period, Periode Transaksi, dan opsi otomatis ke `tbumum`; dicatat di Log Events (`PERSIAPAN`).
- Ada transaksi sebelum Starting Period baru: ditanya dulu, seperti desktop.
- Starting Period berubah: tanggal jurnal saldo awal dipindah, tanda susut awal dan jurnal susut aset awal disusun
  ulang. Jurnal saldo awal (`--HISTBALANCE--`) disusun ulang setiap kali Simpan, seperti desktop.
- Beda dengan desktop: jurnal susut aset awal yang seluruhnya sudah sebelum Starting Period ikut dibuang
  (desktop membiarkannya, sehingga terhitung dua kali).
- Database hasil pindah database: Starting Period terkunci. Perusahaan bercabang belum didukung.
- Saat menyimpan, mengubah, atau menghapus transaksi, tanggalnya diperiksa (tutup buku, Starting Period,
  Periode Transaksi). Di luar Periode Transaksi muncul dialog "Lanjutkan?"; web hanya bisa dipakai supervisor,
  jadi tidak diminta password seperti user tanpa hak `SETPERIOD` di desktop.
- Beda dengan desktop: web menolak bila bulan itu **atau bulan sesudahnya** sudah tutup buku, tutup harian
  tidak diperiksa, dan jurnal umum serta pesanan ikut ditolak pada bulan tertutup.
- Lock Transaction tidak dibuat: di desktop menunya disembunyikan dan kosong.
