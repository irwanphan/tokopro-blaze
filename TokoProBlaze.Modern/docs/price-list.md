# Price List

Menu Inventori → Price List. Meniru `frmDaftarHarga` (#1) dan [Edit Harga].

## Yang ada

- Satu baris per barang per kode harga; kode harga bisa dipilih, jadi satu kode harga saja meniru tampilan #2.
- Harga dan diskon satuan 1–4, %margin, harga beli, tanggal harga, filter gudang dan "Aktif saja". Kolom bisa diatur dan disimpan.
- Qty Ready tidak menghitung gudang bertanda `bTidakReady` kalau gudangnya "Semua".
- %margin = (harga sesudah diskon, ditambah pajak kalau kode harganya belum termasuk pajak − `HargaBeli_I`) ÷ harga itu.
- Edit Harga menulis `tbhargajual` (harga, diskon, `DiskonNET`), `tbbarang.TglHarga`, dan `tblog`. Barang dengan kalkulasi otomatis menyesuaikan satuan lainnya.
- Hak: `LL_SETHARGAJUAL` untuk mengubah, `LL_HARGABELI` untuk harga beli dan margin, `KDHRG_x` membatasi kode harga.

## Belum ada

Set Harga Jual dan rekalkulasi (rumusan, margin, markup), Import dari Excel, Update Harga Terjadwal, Export Excel, Cetak, foto, tanggal terakhir beli, ubah harga beli, dan pilihan "Cek Margin" selain harga beli. Diskon di sini hanya persen (mis. `20` atau `20+5`). Pemisahan cabang dan duplikasi database: simpan ditolak.

## Diuji

BB001 GENERAL TRADE 54.865 → 55.000 di desktop (`_lama`) lalu lewat web (`_baru`): `tbhargajual`, `tbbarang`, dan `tblog` sama. 998 barang, margin, dan qty contoh cocok dengan screenshot desktop build 2026.12.06r06.
