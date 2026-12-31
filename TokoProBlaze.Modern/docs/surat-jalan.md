# Surat Jalan

Meniru `Transaksi/frmSuratJalan.vb`. `/penjualan/surat-jalan` (ribbon Penjualan), cetak lewat `/perancang/surat-jalan`.
Tidak menyentuh stok maupun jurnal.

## Aturan yang ditiru
- Nomor `SJ/yy/MM/000001`.
- Pilihan: faktur jual kirim langsung (kirim belakangan bila `SJPILIHFJL`) dan pengiriman barang yang belum punya surat jalan,
  30 hari sebelum tanggal form. Disimpan di `SJ_NoForm` pada faktur/pengiriman.
- Impor Item merekap barang per nama (`SJRekapQtyGroupBySatuan` diikuti). Tanpa `LL_UBAHSJIMPOR`, nama dan qty hasil impor terkunci.
- Pelanggan boleh kosong. Alamat tujuan dan jasa kirim terisi dari pelanggan; No. Kendaraan mengikuti kode jasa kirim.
- `TotalJenis`, log `tblog` (BARU/UBAH/HAPUS), hak `|SJ|`, `LL_UBAHCETAK`, awal periode, dan tutup buku.

## Beda dengan desktop
- Minimal satu baris barang.
- Cetak memakai layout bawaan Blaze (bukan `SuratJalan.repx`), tidak menambah `bCetak` dan tidak mencatat log cetak.
  Bentuk "Surat Jalan (Full)" belum ada.
- Belum ada: nomor berprefiks, Validasi SJ, notifikasi B2B.
- Ditolak: `bPakaiCabang`, `PAKAIQTYB`, `1SJ1FJ`, `FormatItemSJ` yang diisi.

## Uji (30/12/2026, `dbnjalocal_baru`)
- Rekap dibandingkan dengan 429 surat jalan impor lama: qty sama pada 428 (satu beda nama satuan, DUS menjadi BOX);
  nama dan qty sama pada 242. Selisih nama yang diperiksa (tiga) berupa nama barang yang berubah sejak itu.
- Simpan, ubah, hapus, penolakan, dan dari browser termasuk pratinjau cetak.
- Dibandingkan dengan simpan desktop (31/12/2026, pelanggan LK/108, faktur FJ/26/12/000101, Impor Item): `tbsj`, barang,
  faktur terhubung, `tbmru`, dan log identik. Ubah dan hapus belum dibandingkan.
