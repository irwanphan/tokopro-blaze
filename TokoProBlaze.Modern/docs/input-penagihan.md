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
- **Tandai sudah kembali** mengubah status Menunggu menjadi Kembali; faktur yang belum lunas bisa ditagih lagi.
- Tidak ada nomor versi TG di TokoPro, jadi perubahan user lain dideteksi dari isi daftar.

## Belum didukung
- Cetak daftar penagihan dan bukti penitipan faktur.
- Rekap daftar penagihan lain (tipe TG), tagihan servis, aset, dan giro tolakan. Daftar yang memuat ini atau sudah
  cetak bukti titip ditolak saat dibuka; ubah lewat TokoPro lama.
- Master kolektor, cabang, mata uang asing, notifikasi B2B.

## Verifikasi
- Pada salinan: tolak tanpa kolektor, faktur dobel, faktur yang sedang dibawa, dan versi lama; simpan, ubah, tandai
  kembali, hapus. Lewat layar: simpan, tandai kembali, hapus.
- **Belum dibandingkan dengan TokoPro lama.**
