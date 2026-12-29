# Price List

Menu Inventori → Price List. Meniru `frmDaftarHarga` (#1) dan [Edit Harga].

## Yang ada

- Satu baris per barang per kode harga; kode harga bisa dipilih, jadi satu kode harga saja meniru tampilan #2.
- Harga dan diskon satuan 1–4, %margin, harga beli, tanggal harga, filter gudang dan "Aktif saja". Kolom bisa diatur dan disimpan.
- Qty Ready tidak menghitung gudang bertanda `bTidakReady` kalau gudangnya "Semua".
- %margin = (harga sesudah diskon, ditambah pajak kalau kode harganya belum termasuk pajak − `HargaBeli_I`) ÷ harga itu.
- Edit Harga menulis `tbhargajual` (harga, diskon, `DiskonNET`), `tbbarang.TglHarga`, dan `tblog`. Barang dengan kalkulasi otomatis menyesuaikan satuan lainnya.
- Hak: `LL_SETHARGAJUAL` untuk mengubah, `LL_HARGABELI` untuk harga beli dan margin, `KDHRG_x` membatasi kode harga.

## Export dan Import Excel

Meniru `ImportHargaDariExcel` (modMain.vb). Hanya `.xlsx` (ClosedXML).

- Export: satu baris per barang per kode harga sesuai pencarian, "Aktif saja", dan kode harga yang dicentang; judul kolom sama dengan export desktop.
- Kolom dikenali dari judul di baris 1 (kode/nama barang, kode harga, harga dan diskon satuan 1–4, margin/markup tetap, harga beli, diskon beli). Dibaca sampai kolom A kosong.
- Selalu ada pratinjau dulu. Baris bermasalah dilewati; sisanya disimpan dalam satu transaksi.
- Menulis `tbhargajual` dan `tbbarang` (`TglHarga`, harga beli). Seperti desktop, tidak menulis `tblog`, tidak menghitung satuan lain otomatis.

Sengaja beda dari desktop:

- Sel harga kosong tidak diubah (desktop menulis 0).
- `DiskonNET` dihitung ulang juga kalau hanya harganya yang berubah (desktop membiarkan nilai lama).
- Teks angka yang meragukan seperti `55.5` ditolak.

## Update Harga Terjadwal

Tombol "Harga Terjadwal" di Price List. Meniru `fUpdateHargaTerjadwal` dan `AutoUpdatePriceListDariExcel` (zMENU.vb).

- Desktop: file `{database}_{tanggal}.xlsx` disimpan di komputer itu (`XLSX/PriceList`) dan diterapkan saat aplikasi dibuka.
- Web: file disimpan di server (`App_Data/XLSX/PriceList`, bisa diubah lewat `PriceSchedule:Folder`; tidak masuk git, ikutkan dalam backup) dan diterapkan oleh API saat mulai lalu tiap menit. "Hari ini" mengikuti tanggal database.
- Isinya diterapkan sama dengan Import Excel. File diperiksa waktu diunggah; hak `LL_SETHARGAJUAL` diperiksa saat mengunggah dan menghapus.
- Tanggal yang sudah lewat ditolak. File yang gagal dicoba lagi, dan tanggal sesudahnya menunggu.
- Web **tidak** menulis `tbextra.dtTerakhirAutoUpdatePriceList`. Kalau ditulis, komputer desktop akan melewati filenya sendiri. Sebaliknya, jadwal desktop dan web tidak saling terlihat.
- API harus berjalan sebagai satu instance.

Diuji di `_baru`: tanggal lewat ditolak, jadwal besok menunggu, jadwal hari ini diterapkan sekali, hapus. Belum dibandingkan dengan jadwal desktop.

## Set Harga Jual

Meniru `fSetHargaJual`. Berlaku untuk barang yang sedang tampil di tabel (pencarian dan filter), per kode harga yang dicentang, dengan pratinjau dulu.

- Untuk: harga satuan 1–4, diskon satuan (sesuai pengaturan), satuan default, satuan terkecil.
- Berdasarkan: harga sekarang, harga lama, harga beli, HPP+FBK, harga jual minimal, terakhir beli net/FBK (dan kode harga `NoUrut=0` kalau ada). Dasar harga beli dibagi isi untuk satuan yang lebih kecil.
- Menulis harga baru dan `HargaLama`, `SetHarga_*`, `DiskonNET` (fungsi `fDiskon` database), `tbbarang.TglHarga`, dan `tblog`.
- Beda dari desktop: barang yang tidak punya satuan atau kode harga itu dilewati utuh (desktop masih mengubah `TglHarga`); diskon hanya persen.

Diuji di `_baru` (hitungan, pembulatan, barang dua satuan, diskon). Dibandingkan dengan desktop: GENERAL TRADE satuan 1 = harga beli + 30%, bulat ke atas 100, BB001 dan BB003 → 55.900 dan 61.800; seluruh isi `tbhargajual` dan `tbbarang` sama, log sama (`UBAH` per barang). Dasar lain, diskon, dan barang dua satuan belum dibandingkan dengan desktop.

## Cetak

Meniru cetak grid desktop: nama perusahaan, judul "Price List", jumlah barang, lalu tabel dengan kolom, urutan, pencarian, dan filter seperti di layar; bawahnya "Printed by" dan waktu. A4 lanskap lewat dialog cetak browser (bisa disimpan sebagai PDF). Perlu hak cetak Barang (`|BRG|` di `HakCetak`) dan menulis `tblog` `CETAK`.

Beda dari desktop: pengelompokan grid tidak ikut tercetak, tidak ada ukuran kertas dari pengaturan, dan nomor halaman mengikuti browser. Desktop menawarkan izin supervisor kalau tidak punya hak; web menolak.

Diuji di browser (1996 baris, pencarian dan urutan ikut). Belum dibandingkan dengan hasil cetak desktop.

## Belum ada

Rekalkulasi rumusan, margin tetap, dan markup tetap; foto, tanggal terakhir beli, ubah harga beli, dan pilihan "Cek Margin" selain harga beli. Diskon di sini hanya persen (mis. `20` atau `20+5`). Pemisahan cabang dan duplikasi database: simpan ditolak.

## Diuji

BB001 GENERAL TRADE 54.865 → 55.000 di desktop (`_lama`) lalu lewat web (`_baru`): `tbhargajual`, `tbbarang`, dan `tblog` sama. 998 barang, margin, dan qty contoh cocok dengan screenshot desktop build 2026.12.06r06.

Export lalu impor ulang: 1996 baris, 0 berubah. Import di `_baru` diuji untuk harga, diskon, dan baris bermasalah. File tiga baris (harga, diskon `15+5`, satu baris tanpa perubahan) diimpor di desktop (`_lama`) dan lewat web (`_baru`): seluruh isi `tbhargajual` dan `tbbarang` sama, dan keduanya tidak menulis `tblog`. Kejadian yang sengaja dibedakan di atas tidak ada di file itu. Desktop build 2026.12.06r06 menampilkan import 3 langkah yang tidak ada di source lama; isi langkah 1–2 belum diketahui.
