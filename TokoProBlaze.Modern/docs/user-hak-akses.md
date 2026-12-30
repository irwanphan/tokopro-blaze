# User & Hak Akses

Meniru `frmPengguna.vb`. Menu: ikon perisai > User & Hak Akses (`/pengaturan/user`).

## Aturan (seperti desktop)
- Perlu hak `USERHAK`. User supervisor tidak bisa dibuat, diubah, atau dihapus. Admin hanya boleh diurus supervisor.
- Hanya bisa memberi hak yang dimiliki sendiri; hak yang sudah dimiliki user itu boleh tetap atau dilepas.
- Simpan ke `tbuser` dan `tbuser_aksesbatas`, log "User & Hak Akses".

## Beda dengan desktop
- Password disimpan sebagai `PasswdMD5` saja; kolom `Passwd` (terenkripsi, bisa dibaca balik) dikosongkan. Login desktop menerima
  salah satunya (dari source). Akibatnya form Pengguna desktop menampilkan password kosong untuk user yang password-nya diganti di web,
  dan minta diisi ulang saat disimpan di sana.
- Password dikosongkan saat ubah = password lama tetap. ID User tidak bisa diganti.
- Teks hak lama dipertahankan urutannya, termasuk kode yang tidak ada di source (build desktop lebih baru, mis. `LL_EMAILAPJ`, `MO`).
  Kode seperti itu tidak bisa dicentang baru, hanya ikut lewat "Salin jadi baru".
- Semua modul ditampilkan; desktop menyembunyikan modul yang tidak aktif.

Pohon hak: `TokoProBlaze.Infrastructure/HakAkses.json`, diambil dari `frmPengguna.Designer.vb`.

## Status uji (30/12/2026, `dbnjalocal_baru`)
- Simpan ulang 9 user non-supervisor tanpa perubahan: teks `tbuser` identik. Tambah, salin, ubah, ganti password, hapus, penolakan: jalan.
- Dibandingkan dengan desktop (UJIDESK: user, Info Perusahaan, Baru pada Barang & Jasa): semua kolom `tbuser`, `tbuser_aksesbatas`,
  dan log sama, kecuali `Passwd` yang memang dikosongkan. Ubah dan hapus belum dibandingkan.
- **Belum diuji**: login TokoPro desktop dengan user buatan web.
- Login TokoProBlaze sendiri masih hanya untuk supervisor, jadi user buatan di sini dipakai di TokoPro desktop.
