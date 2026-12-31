# Backup Database

Menu Database → Backup (`/pengaturan/backup`), mengikuti `zBackup` desktop.

- Menjalankan `mysqldump --routines` dari **server API**; nama file sama dengan desktop:
  `NamaPerusahaan [yyyy-MM-dd]` + ekstensi dari Info Perusahaan.
- Folder: `Backup:Folder` (bawaan `App_Data/backup` di server API). Folder backup desktop (`FolderBackup`)
  adalah path Windows di komputer user, jadi tidak dipakai.
- `mysqldump`: `Backup:MysqlDump`; kalau kosong dipakai `mysqldump` 5.7 MAMP bila ada, lalu yang di PATH.
  `mysqldump` 9 tidak bisa membaca MySQL 5.5.
- Bila semua tabel InnoDB dipakai `--single-transaction`, jadi user lain tetap bisa bekerja.
- Dicatat di Log Events sebagai `BACKUP`.
- Belum ada: enkripsi/RAR (opsi `EnkripBackup`), hapus backup lama otomatis, dan **Restore**.
