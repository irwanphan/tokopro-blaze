# Daftar Penagihan (TG)

Menu Penjualan > Penagihan > Daftar Penagihan (`/penjualan/tagihan`). Daftar faktur yang dibawa kolektor.
Tidak membuat jurnal, tidak mengubah faktur atau piutang. Sumber: `frmDaftarTagihan.vb`.

## Aturan
- Nomor `TG/yy/MM/000001`, urut per bulan.
- Kolektor wajib bila preferensi "pakai kolektor" aktif.
- Yang bisa ditagih: faktur jual (FJ), credit note (CN), dan retur jual (RJ) yang belum lunas, bertanggal sampai
  tanggal daftar, dan tidak sedang ada di daftar lain yang berstatus **Menunggu**. Bila preferensi rekap titip faktur
  aktif, faktur yang sudah dititipkan juga tidak muncul.
- Piutang = total - dibayar di faktur - pelunasan - diskon tunai yang masih berlaku - PPN pemungut (tipe pajak 05/06).
  CN dan retur bernilai negatif. Baris yang sudah tersimpan mempertahankan nilai saat pertama dimasukkan.
- Baris disimpan urut nama pelanggan, seperti tampilan grid TokoPro.
- **Tandai sudah kembali** mengubah status Menunggu menjadi Kembali; faktur yang belum lunas bisa ditagih lagi.
- Versi dicatat di `tbversiform` (tipe `TG`). Perubahan user lain dideteksi dari isi daftar.

## Cetak
Tombol **Cetak** di layar ubah membuka perancang (`/perancang/daftar-tagihan`), kertas continuous setengah. Kolom
Jumlah Bayar sengaja kosong untuk diisi kolektor. Layout bisa diubah dan disimpan seperti faktur. Layout `.repx`
lama tidak dibawa. Diuji dengan daftar 2 nota dan `TG/26/10/000039` (37 nota, 3 halaman, total sama dengan data lama).

## Bukti penitipan faktur
Di layar ubah, pilih pelanggan lalu:
- **Cetak bukti** (`/perancang/bukti-titip`): satu lembar per pelanggan. Tidak mengubah data.
- **Tandai sudah dititipkan**: menambah `bCetakBuktiPenitipanFaktur` pada faktur pelanggan itu dan mencatat log
  `CETAK` (`[HALF]: nama`). Di TokoPro lama ini terjadi saat bukti dikirim ke printer; di Blaze dibuat tombol
  tersendiri karena PDF tidak bisa diketahui benar-benar tercetak.
- **Batalkan tanda**: mengembalikan ke 0, log `CETAK [BATAL]`. Ditolak kalau sudah direkap di daftar lain.

Selama ada tanda: daftar tidak bisa dihapus dan fakturnya tidak bisa diubah. Catatan, kolektor, dan status masih bisa.
Setelah daftar asal **Kembali**, faktur yang dititipkan muncul di daftar baru sebagai satu baris rekap per pelanggan
(`TipeForm='TG'`, `NoTagih`, `TGRekap_*`), bukan per faktur.

Penandaan (cetak ke printer) dan **Belum Cetak** sama dengan TokoPro lama, kecuali jam dan nama komputer di log.
Baris rekap di daftar baru diuji di `_baru`, belum dibandingkan.

## Belum didukung
- Bentuk cetak "Full" dan "Kwitansi", serta pencatatan jumlah cetak daftar penagihan (`bCetak`, log `CETAK`).
- Tagihan servis, aset, dan giro tolakan. Daftar yang memuat ini ditolak saat dibuka; ubah lewat TokoPro lama.
- Master kolektor, cabang, mata uang asing, notifikasi B2B.

## Verifikasi
- Pada salinan: tolak tanpa kolektor, faktur dobel, faktur yang sedang dibawa, dan versi lama; simpan, ubah, tandai
  kembali, hapus. Lewat layar: simpan, tandai kembali, hapus.
- Simpan baru `TG/26/12/000001` (1 faktur, 1 retur) sama dengan TokoPro lama, kecuali jam di log.
- Ubah (tambah satu faktur) juga sama, termasuk urutan baris dan versi.
- Tandai kembali langsung (tanpa Ubah) juga sama: status, versi, dan log `STATUS`. Itu yang ditiru tombol di layar
  baru. Lewat **Ubah** lalu ganti status, TokoPro menyimpannya sebagai ubah biasa (log `UBAH`).
- Hapus dua daftar (status Kembali) juga sama, termasuk versi negatif dan log.
