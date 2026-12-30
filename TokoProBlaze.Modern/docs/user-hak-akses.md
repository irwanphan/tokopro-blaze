# User & Hak Akses

Meniru `frmPengguna.vb`. Menu: ikon perisai > User & Hak Akses (`/pengaturan/user`).

## Aturan (seperti desktop)
- Perlu hak `USERHAK`. User supervisor tidak bisa dibuat, diubah, atau dihapus. Admin hanya boleh diurus supervisor.
- Hanya bisa memberi hak yang dimiliki sendiri; hak yang sudah dimiliki user itu boleh tetap atau dilepas.
- Simpan ke `tbuser` dan `tbuser_aksesbatas`, log "User & Hak Akses".

## Password
Disimpan seperti desktop: `Passwd` (enkripsi lama, bisa dibaca balik) dan `PasswdMD5`. Kuncinya tidak ada di source; diisi di
environment API (untuk lokal: `.env` di root repo, diabaikan git, dibaca `jalankan-data-asli.sh`):

    TOKOPRO_PASSWD_PASSPHRASE=...
    TOKOPRO_PASSWD_SALT=...
    TOKOPRO_PASSWD_IV=...      (16 karakter)

Nilainya dari fungsi `Encrypt` di `Module/modMain.vb` TokoPro lama, dan harus diisi juga di setiap server pemasangan. Kalau kosong,
hanya `PasswdMD5` yang disimpan dan `Passwd` dikosongkan.

## Beda dengan desktop
- Password dikosongkan saat ubah = password lama tetap. ID User tidak bisa diganti.
- Teks hak lama dipertahankan urutannya, termasuk kode yang tidak ada di source (build desktop lebih baru, mis. `LL_EMAILAPJ`, `MO`).
  Kode seperti itu tidak bisa dicentang baru, hanya ikut lewat "Salin jadi baru".
- Semua modul ditampilkan; desktop menyembunyikan modul yang tidak aktif.

Pohon hak: `TokoProBlaze.Infrastructure/HakAkses.json`, diambil dari `frmPengguna.Designer.vb`.

## Status uji (30/12/2026, `dbnjalocal_baru`)
- Simpan ulang 9 user non-supervisor tanpa perubahan: teks `tbuser` identik. Tambah, salin, ubah, ganti password, hapus, penolakan: jalan.
- Dibandingkan dengan desktop (UJIDESK: user, Info Perusahaan, Baru pada Barang & Jasa): semua kolom `tbuser` termasuk `Passwd`,
  `tbuser_aksesbatas`, dan log sama. Ubah dan hapus belum dibandingkan.
- Login TokoProBlaze sendiri masih hanya untuk supervisor, jadi user buatan di sini dipakai di TokoPro desktop.

## Ubah Password (sendiri)
Meniru `frmUbahPasswd.vb`: `/pengaturan/password`, juga dari nama user di kanan atas. Tidak perlu hak khusus; password lama harus
benar, baru dan konfirmasi harus sama. Menulis `Passwd` dan `PasswdMD5`, log "Ubah Password" / "PASSWORD". Sesi web yang sedang
berjalan tidak diputus. Tanpa kunci enkripsi, `Passwd` dikosongkan dan form Ubah Password desktop akan menolak password lamanya.

Uji (30/12/2026, `dbnjalocal_baru`): penolakan, ganti, login web dengan password baru, dan dari browser. Dibandingkan dengan ganti password di desktop (user UJIDESK): baris
`tbuser` dan log identik.
