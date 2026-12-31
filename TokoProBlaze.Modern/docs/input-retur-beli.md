# Input Retur Pembelian

Meniru `SIMPAN` dan hapus di `frmReturBeli.vb`. Mesinnya `LegacyMySqlPurchaseReturnWriter`, layarnya
`/pembelian/retur` (menu Pembelian → Retur Pembelian).

## Cakupan

Retur atas **satu faktur pembelian**, tanpa uang tunai; nilainya dipotong di Pelunasan Hutang.
Semua 249 retur 2026 di data contoh berpola ini (238 terhubung faktur, tidak ada yang tunai atau dari Terima Barang).

## Yang ditulis saat simpan

- `tbreturbeli`, `tbreturbeli_item` (`QtyR`/`QtyT` minus).
- `tbqty` berkurang di **gudang retur**, yang boleh beda dari gudang faktur.
- `bLunas` retur, `TotalQty`, `TotalJenis`, diskon per baris.
- `tbumum.TglReposting`, `tblog` "Retur Pembelian", `tbversiform` `RB`.
- Jurnal `RB/...` **tidak dibuat** saat simpan (dibuat TokoPro saat posting); yang lama dihapus.
- HPP dan harga beli tidak dihitung ulang.

## Aturan

- Harga, satuan, pajak mengikuti baris faktur.
- Qty retur dibatasi qty faktur dikurangi retur lain.
- Stok gudang dicek kalau pengaturan TokoPro memintanya (`iTransaksi_SaatCekStok` 2 atau 3).
- Diskon faktur diusulkan sebagai persen dari diskon fakturnya, boleh diganti (nominal atau persen).
  TokoPro lama mengisi nominal diskon faktur utuh, user yang menyesuaikan.
- Ubah/hapus butuh hak `RB`; yang sudah dicetak butuh `LL_UBAHCETAK`.
- Retur yang sudah dipakai Pelunasan Hutang tidak bisa diubah atau dihapus.
- Perubahan oleh user lain dideteksi dari isi returnya.

## Ditolak (pakai TokoPro lama)

Retur tanpa faktur atau dari Terima Barang, barang diterima terpisah dari faktur, mata uang asing,
harga termasuk pajak, nomor seri, PPN dibebaskan, campuran kena dan tidak kena pajak, uang kembali,
ganti satuan atau harga.

## Pemeriksaan (di salinan database)

- 12 retur buatan TokoPro lama disimpan ulang tanpa perubahan: `tbreturbeli`, item, dan `tbqty` tidak berubah.
  Yang berbeda hanya log dan jurnal posting yang terhapus.
- Baru, ubah (dengan diskon 1%), hapus: stok berkurang dan kembali sesuai.
- Ditolak: nomor dobel, qty melebihi sisa faktur, stok gudang kurang, versi lama, retur yang sudah dilunasi.
- Layar: simpan, daftar, buka ulang, hapus.

## Dibandingkan dengan TokoPro lama

RB/26/12/000001 (retur baru, 1 barang) dibuat di TokoPro lama lalu diulang dengan mesin ini: `tbreturbeli`,
`tbqty`, `tbversiform` sama persis. `tblog` beda jam dan komputer saja. `tbreturbeli_item` beda satu kolom:
`FBTB_NoItem` di TokoPro lama 0 (barang diketik sendiri di tabel), di sini 9 (nomor baris faktur).
Semua 540 baris retur 2026 lainnya terisi nomor baris faktur. Retur yang barisnya 0 ditolak saat diubah
atau dihapus di sini.

**Belum dibandingkan:** ubah dan hapus.

## Diskon Jumlah

Diskon per satuan mengikuti faktur. Diskon Jumlah diisi bawaan sebesar potongan baris fakturnya secara utuh, seperti TokoPro lama, dan boleh diganti di layar (mis. saat retur sebagian). Tidak boleh melebihi jumlah baris retur. Diuji 31/12/2026 di database salinan: retur penuh sama dengan fakturnya; belum dibandingkan dengan retur buatan TokoPro lama.

Dibandingkan 01/01/2027 dengan RB/27/01/000001 buatan TokoPro lama (satu baris ber-Diskon Harga, diskon faktur 10.000): header, baris, versi, dan log sama. Dibandingkan juga dengan RB/27/01/000002 (dua baris ber-Diskon Jumlah, qty penuh): sama. Di layar TokoPro lama retur beli sebagian juga mengisi Diskon Jumlah utuh; hitungan web untuk isian yang sama cocok dengan layar (total 310.932).
