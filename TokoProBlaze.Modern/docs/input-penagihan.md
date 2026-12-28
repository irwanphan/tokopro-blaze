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

## Belum didukung
- Cetak daftar penagihan dan bukti penitipan faktur.
- Rekap daftar penagihan lain (tipe TG), tagihan servis, aset, dan giro tolakan. Daftar yang memuat ini atau sudah
  cetak bukti titip ditolak saat dibuka; ubah lewat TokoPro lama.
- Master kolektor, cabang, mata uang asing, notifikasi B2B.

## Verifikasi
- Pada salinan: tolak tanpa kolektor, faktur dobel, faktur yang sedang dibawa, dan versi lama; simpan, ubah, tandai
  kembali, hapus. Lewat layar: simpan, tandai kembali, hapus.
- Simpan baru `TG/26/12/000001` (1 faktur, 1 retur) sama dengan TokoPro lama, kecuali jam di log.
- Ubah (tambah satu faktur) juga sama, termasuk urutan baris dan versi.
- Tandai kembali di TokoPro lama ada dua jalan. Lewat **Ubah** lalu ganti status: tersimpan sebagai ubah biasa
  (versi naik, log `UBAH`). Langsung tanpa Ubah: hanya status dan log `STATUS` (menurut sumber lama). Tombol di layar
  baru mengikuti jalan langsung, **belum dibandingkan**.
- Belum dibandingkan dengan TokoPro lama: hapus.
