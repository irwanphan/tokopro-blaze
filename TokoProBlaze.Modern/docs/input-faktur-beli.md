# Rancangan input Faktur Beli (tahap 1)

Status: rancangan, belum ada kode. Sumber: `SIMPAN` di `Transaksi/frmFakturBeli.vb` dan `docs/alur-pembelian.md`.

## Lingkup tahap 1

Masuk: faktur **baru**, mata uang utama, kredit (belum dibayar), tanpa pesanan/penerimaan/konsinyasi,
tipe terima **I** (diterima dengan faktur) saja, diskon dan pajak
(termasuk/belum termasuk harga), syarat bayar.

Belum: ubah dan hapus, pembayaran tunai/transfer/giro, DP dan overpay, debet note, biaya-biaya,
nomor seri, mata uang asing, proyek, aset tetap.

Aplikasi harus **menolak** menyimpan kalau database memakai approval atau fitur lain yang belum
ditangani, bukan menyimpan sebagian.

## Validasi (dari TokoPro lama)

- No Form terisi dan belum dipakai; Nota Pemasok belum ada.
- Pemasok, gudang, mata uang dan minimal satu barang terisi.
- Qty terisi, satuan sesuai barang, Total Nett tidak minus.

## Yang ditulis saat simpan, berurutan

1. `INSERT` kepala `tbfakturbeli` (`TipeForm='FB'`), lalu `UPDATE` semua kolomnya.
2. `tbfakturpajak` mengikuti nomor dan tanggal.
3. Termin, jatuh tempo dan diskon syarat bayar dari `tbsyaratbayar`.
4. Baris `tbfakturbeli_item`.
5. Padanan `QTY_RETURN` lalu `QTY_CALC` (stok).
6. Padanan `UpdateHPP` dan `UpdateHargaBeli`.
7. Padanan `PostingGL` (jurnal `tbju`).
8. Catatan log.

Semuanya dalam **satu transaksi**. Fungsi `cKSP` hanya ada di DLL, jadi ditulis ulang dari hasil
dekompilasi dan harus dibuktikan sama lewat perbandingan.

## Cara membuktikan

Dua salinan database dengan isi awal sama: `dbnjalocal_lama` diisi lewat TokoPro lama,
`dbnjalocal_baru` lewat Blazor. Faktur yang sama diinput di keduanya, lalu semua tabel dibandingkan.
Perbedaan yang boleh hanya waktu dan catatan log.

Kasus minimal: satu barang tanpa pajak; beberapa barang dengan diskon dan pajak belum termasuk;
pajak sudah termasuk; satuan kedua; tanggal mundur (HPP dihitung ulang).

## Patokan 1: barang non-stok (26/12/2026)

`FB/26/12/000001` diinput lewat TokoPro lama di `dbnjalocal_lama`: barang `CB` (tipe `NON`), qty 1,
kredit, tanpa nilai pajak. Seluruh perubahan dibanding database asli:

| Tabel | Perubahan |
|---|---|
| `tbfakturbeli` | 1 baris baru. `StatusKirim='P'`, `Termin`/`JatuhTempo` dari syarat bayar pemasok, `KodePajak` tetap terisi walau pajak 0, `TotalJenis='1'`, `TotalQty='1 .'` |
| `tbfakturbeli_item` | 1 baris baru. `bClosed='1'`, `QtyK`=`QtyTerimaK`=qty, `HargaBeliNET` terisi, `TglExpired=9999-12-31` |
| `tbbarang` | `HargaBeli_I`, `HargaBeli_NET`, `HargaBeli_FBK` = harga beli; `bBaruBeli='1'` |
| `tbversiform` | baris baru `FB`, `Versi=1` |
| `tblog` | catatan `BARU` berisi pemasok, total, dan ringkasan qty |
| `tbextra` | tanggal auto-update daftar harga (bukan bagian simpan faktur) |

Tidak berubah: `tbqty`, `tbju`, `tbfakturpajak`. Ini karena barangnya non-stok, jadi stok, HPP dan
jurnal **belum** punya patokan.

## Pemakaian di data nyata (2.440 faktur beli)

Semua tipe `I` dan semua berjurnal. 1.801 berpajak, tidak ada yang pajaknya termasuk harga,
201 berdiskon faktur, 35 dibayar langsung, 31 memakai biaya-biaya.

## Patokan 2: barang stok dengan PPN 12% DPP nilai lain (26/12/2026)

`FB/26/12/000002`: barang `BX010`, 5 PCS x 37.216, kredit.

| Angka | Nilai | Cara hitung |
|---|---|---|
| `SubTotal` | 186.080 | qty x harga |
| `DPP` | 170.573 | subtotal x `tbpajak.FaktorNilaiLain` (11/12), dibulatkan |
| `TotalPajak` | 20.469 | DPP sebelum dibulatkan x 12%, dibulatkan |
| `TotalNET` | 206.549 | subtotal + pajak (bukan DPP + pajak) |

Item: `bPajak='1'`, `JumlahHargaNET`=206.549, `HargaBeliNET`=186.080 (tanpa pajak),
`HargaSatuanK`=41.310 (dengan pajak, dibulatkan), `HPPK`=37.216 (tanpa pajak),
`AvgHargaBeliK`=41.309,8 (dengan pajak), `QtyR`=`QtyT`=5.

Selain yang tercatat di patokan 1:

- `tbqty`: `Qty` dan `QtyReady` barang di gudang itu bertambah 5.
- `tbbarang`: `HargaBeli_VI`, `HargaBeli_NET`, `HargaBeli_FBK` = 41.309,8.

## Jurnal tidak dibuat saat simpan faktur kredit

`SIMPAN` menghapus `tbju` faktur itu, lalu memanggil `PostingGL` **hanya** jika ada pembayaran
tunai atau bank (`JumlahVia1 + JumlahVia2 <> 0`), dengan catatan "Perlu posting...". Faktur kredit
dijurnal belakangan oleh proses posting/reposting TokoPro. Karena tahap 1 hanya kredit, **tahap 1
tidak menulis jurnal**.

## Hasil uji mesin simpan (26 Des 2026)

Mesin simpan: `LegacyMySqlPurchaseWriter` + `PurchaseHppSql` di Infrastructure.
Endpoint API dan layarnya dibuat sesudah uji ini, lihat di bawah.

Dua faktur patokan disimpan lewat mesin ke `dbnjalocal_baru`, lalu dibandingkan dengan
`dbnjalocal_lama`. Yang berbeda hanya `tblog` (jam, komputer, dan baris login) dan
`tbextra` (penanda yang diubah saat login di TokoPro lama).

Uji tolak: nomor dobel, campuran pajak, satuan salah, diskon berlebih, qty kosong.

Rumus dicocokkan (hanya membaca) dengan faktur beli lama:

- Harga beli per baris: sama di semua baris yang diperiksa.
- Nilai per baris termasuk pajak: selisih hanya pada nilai pas ,5.
- DPP dan total 182 faktur berdiskon: sama; pajak beda di 1 faktur (sebab belum diketahui).

Faktur patokan ketiga (FB/26/12/000003) juga sama: dua baris, diskon faktur 10.000,
PPN 12%, HPP rata-rata untuk barang yang sudah ada stoknya, dan barang baru yang dibeli
dalam satuan besar (2 dus = 40 pcs). Faktur, item, stok dan master barang identik.
Selisih lain hanya `tbumum.TingkatanSatuan`, dari preferensi yang diubah di TokoPro lama.

Belum diuji dengan hasil TokoPro lama: diskon per baris (`DiskonRp`), pembelian dalam
satuan kecil untuk barang bersatuan ganda, dan barang yang sama di dua baris.

Ditolak mesin: campuran barang kena/tidak kena pajak, pajak inclusive (tidak bisa dipilih),
nomor seri, tanggal kedaluwarsa, cabang, approval, proyek, qty B, DPP desimal,
pengaturan HPP minus dan harga beli nol.

## Endpoint dan layar input

Layar: `/pembelian/faktur/baru` (tombol "Faktur baru" di daftar faktur).
API: `/api/purchase-input/{options,next-number,items,preview,save}`, hanya untuk user
yang boleh melihat harga beli. `preview` menjalankan pemeriksaan dan hitungan yang sama
dengan simpan tanpa menulis, jadi total di layar sama dengan yang tersimpan.

Diuji lewat browser ke `dbnjalocal_baru`: faktur dengan isi yang sama dengan 000003
tersimpan sebagai FB/26/12/000004 dengan total dan nilai per baris yang sama.

## Ubah dan hapus

Layar: tombol "Ubah" dan "Hapus" di halaman detail faktur beli.

Dibandingkan dengan TokoPro lama (26 Des 2026): ubah qty FB/26/12/000003 lalu hapus
FB/26/12/000002. Faktur, item, stok, master barang, `tbversiform` dan teks log sama.

Urutan ubah: header, harga beli dihitung tanpa faktur ini, stok lama ditarik, item diganti,
stok, HPP dan harga beli. Hapus menandai `tbversiform.Versi` menjadi -(versi+1).
Versi juga dipakai untuk menolak simpan kalau faktur sudah diubah user lain.

Ditolak: faktur yang sudah dipakai Terima Barang, Retur, Pelunasan Hutang atau Debit Note;
serta faktur dengan isian di luar layar (pembayaran langsung, biaya kirim,
pajak inclusive, catatan per barang, TB/KN, gudang per baris).
Nomor faktur tidak bisa diganti. Tanggal nota pemasok dipertahankan.

Nomor yang pernah dihapus boleh dipakai lagi (usulan otomatis tetap nomor terakhir + 1, bisa
diganti manual). Versinya menjadi positif lagi, -2 menjadi 3. Sudah dibandingkan dengan TokoPro lama.

Jasa kirim mengikuti data pemasok; saat ubah dengan pemasok sama, isian lama dipertahankan.
Barang bertanggal kedaluwarsa disimpan tanpa tanggal. Faktur yang tanggalnya terisi belum bisa
diubah. Nomor seri belum didukung.

Nomor faktur pajak disimpan huruf besar di `tbfakturbeli`. Baris `tbfakturpajak` dibuat dari menu
Pajak; simpan hanya menyelaraskan nomor dan tanggalnya bila sudah ada. Sudah dibandingkan
dengan TokoPro lama (isi nomor pada faktur yang belum punya baris `tbfakturpajak`).

## Faktur dari pesanan

Baris menyimpan `PB_Terproses` dan `PB_NoItem`; header `TipePilih='PB'` dan `MemprosesPB='PB/..;'`.
Sesudah simpan, ubah atau hapus, `QtyTerprosesK` (terima barang + faktur), `bClosed` dan `Status`
pesanan (A, U, P; status C dibiarkan) dihitung ulang. Simpan baru dari pesanan sudah dibandingkan
dengan TokoPro lama; ubah dan hapus baru diuji di salinan.

Di layar: pilih pemasok, lalu "Ambil dari pesanan" mengisi sisa qty, harga, gudang, pajak dan
diskon (diskon hanya pada faktur pertama). Pesanan inclusive atau berdiskon persen tidak
ditawarkan. Database hasil pindah periode ditolak.

Belum ada patokannya:

- Hapus faktur yang tidak punya baris di `tbversiform` (ditulis -1, dugaan).
- Barang dengan tiga atau empat satuan, dan beli dalam satuan tengah.

## Faktur dari penerimaan ("Pilih penerimaan")

Untuk barang yang sudah masuk lewat Terima Barang.

- Tiap baris penerimaan difaktur utuh (qty dan satuan terkunci); harga, diskon dan pajak boleh diisi. Boleh hanya
  sebagian baris. Tidak bisa dicampur dengan barang lain atau pesanan.
- Faktur: `TipeKirim='A'`, `TipePilih='TB'`, `MemprosesTB`; baris dengan `TB_Terproses` dan tanpa gerakan stok.
- Penerimaan: harga faktur ditulis balik ke barisnya, `FB_Pemroses` diisi, `SubTotal` dan `TotalNET` dihitung ulang,
  `DPP` dan `TotalPajak` menjadi 0, harga pokoknya dihitung ulang.
- Hapus mengikuti TokoPro lama: harga satuan penerimaan kembali ke asli, tetapi `JumlahHargaNET`, `HargaBeliNET` dan
  `HargaSatuanK` tetap memakai harga faktur.
- Ditolak: tanggal faktur sebelum tanggal penerimaan (termasuk bila TokoPro diatur membolehkannya), penerimaan yang
  sudah diretur, periode penerimaan yang sudah ditutup.
- Retur untuk faktur ini masih lewat TokoPro lama.

Dibandingkan dengan TokoPro lama (27 Des 2026): `FB/26/12/000005` (BB003 dari `TB/26/12/000001`) diulang lewat mesin
baru: faktur, stok, harga barang, penerimaan dan `tbversiform` sama. Beda hanya jam di log dan digit paling ujung harga
pokok. Hapus faktur yang sama juga dibandingkan: sama, beda hanya jam di log. Ubah dan penolakan diuji lewat mesin;
baru dan hapus juga lewat layar. Ubah **belum dibandingkan**.

## Diskon per baris

Kolom mengikuti Preferensi (`bJual_` / `bBeli_PakaiDiskon`, `...Rp`, `...Rp2`, `...Faktur`); kolom yang dimatikan tetap tampil kalau barisnya sudah berisi nilai.

| Kolom | Arti | Disimpan di |
|---|---|---|
| Diskon % | persen, boleh bertingkat (`20+5`) | `Diskon`, hasilnya di `DiskonRp` |
| Diskon Harga | rupiah per satuan; terisi sendiri kalau Diskon % diisi | `DiskonRp` |
| Diskon Jumlah | rupiah per baris | `DiskonRp2` |

`JumlahHarga` = Qty x (Harga - Diskon Harga). Diskon Jumlah dipotong sesudahnya: sub total, pembagian diskon faktur, pajak, dan harga beli memakai nilai sesudah potongan.

Diuji 31/12/2026 terhadap FJ/26/12/000104 dan FB/26/12/000104 buatan TokoPro lama: angka header dan baris sama (`HPPK` / `AvgHargaBeliK` beda di desimal ke-12). Belum diuji: satuan selain PCS. Diskon Jumlah belum bisa dipakai bersama promo, dan di retur lihat input-retur-jual.md / input-retur-beli.md. Pesanan sudah mendukungnya (31/12/2026): angka barisnya sama dengan faktur TokoPro lama di atas, tetapi belum dibandingkan dengan pesanan buatan TokoPro lama.

Terima dan Kirim Barang membawa Diskon %, Diskon Harga, dan Diskon Jumlah dari pesanan atau faktur sumbernya (layarnya tidak menampilkan harga), dan faktur dari penerimaan atau pengiriman membawanya lagi. Seperti TokoPro lama, Diskon Jumlah disalin utuh walaupun diambil sebagian. Diuji 31/12/2026 di database salinan, belum dibandingkan dengan dokumen buatan TokoPro lama.
