# Input faktur jual

Layar `/penjualan/faktur/baru`, mesin simpan `LegacyMySqlSalesWriter`. Meniru `SIMPAN` di `Transaksi/frmFakturJual.vb`.

## Cakupan

Faktur kredit, mata uang utama, pajak di luar harga. Barang dikirim bersama faktur, atau sudah dikirim lewat
pengiriman barang.

Bisa juga diambil dari pesanan jual, seluruhnya atau sebagian.

Belum didukung (simpan lewat TokoPro lama): promo selain diskon dan bonus barang, paket, bayar langsung, biaya kirim,
diskon faktur persen di luar promo, harga termasuk pajak, nomor seri, campuran barang kena dan tidak kena pajak.

## Tabel yang ditulis

`tbfakturjual`, `tbfakturjual_item`, `tbqty` (Qty dan QtyReady berkurang), `tbversiform`, `tblog`.
Faktur kredit tidak mengubah HPP dan belum dijurnal saat simpan.

## Dari pesanan

- Yang ditawarkan: pesanan pelanggan berstatus `A` atau `U`, dengan sisa qty tiap barisnya. Pesanan termasuk pajak,
  berdiskon persen, atau berisi paket tidak ditawarkan.
- Salesman, kirim via, syarat bayar, pajak, dan catatan mengikuti pesanan pertama yang diambil. Alamat tetap dari pelanggan.
- Baris faktur mencatat `PJ_Terproses` dan `PJ_NoItem`; kepala faktur `TipePilih='PJ'` dan `MemprosesPO` (No. PO).
- Sesudah simpan, `QtyTerprosesK` dan `bClosed` tiap baris pesanan dihitung ulang (kirim barang + faktur), lalu
  status pesanan: `P` selesai, `U` sebagian, `A` belum.
- Qty melebihi sisa pesanan ditolak.

## Dari pengiriman barang

- Yang ditawarkan: pengiriman pelanggan yang belum difaktur. Pengiriman termasuk pajak, berdiskon persen, berisi paket,
  atau yang dibuat dari faktur tidak ditawarkan.
- Semua barang tiap pengiriman ikut dengan qty utuh (qty dikurangi retur). Harga dan diskon boleh diubah. Menghapus
  satu baris melepas seluruh pengiriman itu.
- Boleh beberapa pengiriman sekaligus asal gudangnya sama. Tidak bisa dicampur dengan barang lain, pesanan, atau promo.
- Salesman, gudang, kirim via, syarat bayar, pajak, dan catatan mengikuti pengiriman pertama yang diambil.
  Pengiriman tanpa pesanan tidak menyimpan syarat bayar, jadi dipakai syarat bayar pelanggan.
- Faktur disimpan `TipeKirim='A'`, `TipePilih='KB'`, `MemprosesKB`; barisnya `KB_Terproses`, `KB_NoItem`,
  `QtyR=QtyT=0` (stok tidak bergerak lagi). `tbkirimbarang.FJ_Pemroses` diisi, dan dikosongkan saat ubah atau hapus.
- Retur jual atas faktur seperti ini belum bisa di layar baru.

## Dikirim nanti

Centang **Dikirim nanti**: barang hanya dipesan (`QtyReady` berkurang), stok fisik berkurang saat dikirim lewat
Pengiriman Barang. Tersimpan `TipeKirim='L'`, `StatusKirim='A'` (`U` sebagian, `P` semua terkirim). Faktur yang sudah
dikirim tidak bisa diubah atau dihapus. Pengaturan `FJLTidakKurangiQtyReady` belum didukung, dan retur faktur ini
masih lewat TokoPro lama. `FJ/26/12/000008` (BB001 5 PCS) dari TokoPro lama, dengan `KJ/26/12/000001`
2 PCS darinya, ditiru mesin baru: semua tabel sama persis, kecuali jam di log. Penghapusannya juga sama. Ubah **belum dibandingkan**.

## Ubah dan hapus

Tombol ada di halaman detail faktur. Ubah membatalkan baris lama (stok kembali, pesanan dihitung ulang) lalu
menyimpan ulang dalam satu transaksi. Versi di `tbversiform` naik; hapus membuatnya negatif. No. Faktur tidak bisa diubah.

Ditolak:

- Faktur sudah dipakai kirim barang, penagihan, retur, pelunasan, credit note, atau lebih bayar.
- Faktur memakai fitur di luar layar ini (paket, bayar langsung, dll.), supaya isinya tidak hilang.
- Baris bonus yang tersimpan berbeda dengan hitungan promo (mis. diketik manual di TokoPro lama): tidak bisa diubah.
- User tanpa hak ubah/hapus `FJ`, atau faktur sudah dicetak dan user tidak punya `LL_UBAHCETAK`.
- Periode sudah tutup buku, atau faktur sudah diubah user lain.

Saat ubah, password jatuh tempo hanya diminta lagi kalau pelanggan atau tanggal jatuh temponya berubah; password
limit piutang kalau pelanggan atau total faktur berubah.

## Aturan

- Isian bawaan dari pelanggan: salesman, kirim via, syarat bayar, pajak.
- Harga dan diskon dari `tbhargajual` menurut `tbpelanggan.KodeHargaJual` dan satuan.
- Diskon baris boleh bertingkat (`20+5`). Harga sesudah diskon dibulatkan ke rupiah, jadi potongan yang
  pas ,5 turun (15% x 39.550 = 5.932). Berlaku juga untuk diskon faktur persen.
- DPP nilai lain: `DPP = sub total setelah diskon x FaktorNilaiLain`.
- Alamat tujuan: alamat, kota, dan ` / nomor HP`, masing-masing satu baris.
- Jatuh tempo: kalau pelanggan punya faktur lewat tempo dan `BilaOverduePiutang=2`, simpan butuh password user
  berhak `LL_OVERPAYPIUTANG`; dicatat di `tblog` sebagai `PERMIT`. Nilai 4 menolak.
- Stok tidak boleh minus, apa pun pengaturan TokoPro.
- Limit piutang dari `tblimitpiutang`: piutang faktur dan aset dikurangi retur, ditambah giro belum cair bila
  `bOverlimitCekBG`, ditambah total faktur. Tindakannya menurut `iTransaksi_BilaOverlimitPiutang` (2 password,
  3 diabaikan, 4 tolak; 1 hanya peringatan).

## Promo

Centang **Promosi Penjualan** (sama dengan tombol di TokoPro lama; tidak diterapkan otomatis).
Kode: `LegacySalesPromo`, aturan dari `tbbatasanpromosi`.

- Syarat yang didukung: kuantitas satuan terkecil (barang satu satuan), dan untuk bonus juga `TOTAL NET`
  (total belanja barang yang cocok, sesudah diskon **dan pajak**).
- `<DISC %>` (mengganti diskon baris) dan `<DISC +>` (menambah, mis. `8,25+3`): tanpa gabung, dihitung per baris.
- `BRG` (bonus barang): tanpa gabung (per baris) atau gabung 1 (qty semua barang dalam daftar promo dijumlahkan),
  dengan atau tanpa kelipatan. Contoh: beli 24 gratis 1, dibeli 50 mendapat 2.
- Baris bonus ditulis sesudah baris barang: `TingkatPromo='2'`, `KetPromo` berisi nomor baris pemicu (`#1#2`), harga
  dari daftar harga pelanggan, diskon 100, jumlah 0. Stoknya berkurang dan ikut dicek.
- Baris pemicu ditandai `TingkatPromo='1'`. Seperti TokoPro lama, saat gabung hanya baris dengan barang pertama di
  daftar promo yang ditandai.
- Bonus tidak diketik di layar; dihitung ulang setiap pratinjau dan simpan.
- `<DISC FAKTUR>` (mis. NJA COD 2%): syarat `TOTAL NET` atau kuantitas dari barang yang cocok, tetapi diskonnya
  berlaku untuk **seluruh faktur** dan menggantikan nominal yang diisi. Disimpan sebagai `Diskon2` (persen) dan
  `TotalDiskon2`; baris pertama ditandai `#DISC_FAK`. Nilai tiap baris dibulatkan ke rupiah sesudah diskon.
- Bila ada bonus `TOTAL NET` sesudah diskon faktur dan diskon itu mengubah hasilnya, faktur ditolak: TokoPro lama
  tidak selalu menghitung ulang nilai baris pada urutan ini.
- Promo lain (bonus jasa atau poin, gabungan satuan, barang multi-satuan) membuat faktur ditolak bila
  syaratnya bisa terpenuhi, supaya hasilnya tidak diam-diam berbeda.

## Verifikasi

FJ/26/12/000001 dibuat di TokoPro lama, lalu ditiru mesin baru pada salinan database: faktur, item, stok,
versi dan log sama persis, kecuali jam dan nama komputer.

FJ/26/12/000002 diambil sebagian dari PJ261015-0014 di TokoPro lama, lalu ditiru: faktur, item, pesanan, stok dan
versi sama persis.

Layar diuji pada salinan: isian bawaan, diskon bawaan, peringatan jatuh tempo, simpan tanpa dan dengan password.
Penolakan stok kurang diuji lewat mesin. Ambil dari pesanan sebagian dan penolakan qty melebihi sisa diuji di layar.

Ubah FJ/26/12/000002 (qty pesanan) dan hapus FJ/26/12/000001 ditiru dan sama persis, termasuk isi log.

FJ/26/12/000003 (`8,25+3`) dan FJ/26/12/000004 (`25`) dibuat di TokoPro lama dengan promo, lalu ditiru: faktur,
item, stok dan versi sama persis. Di layar: promo pada NP105 memberi 25%, disimpan dengan password, dibuka lagi lewat
Ubah. Penolakan limit piutang diuji lewat mesin.

FJ/26/12/000005 (CA001 30 + CA002 20, bonus CA001 2) dibuat di TokoPro lama, lalu ditiru: semua tabel sama persis,
kecuali jam di log. Pada salinan: qty diubah lalu dikembalikan menghasilkan data yang sama, 23 pcs tanpa bonus,
24 pcs bonus 1, bonus tanpa stok ditolak. Di layar: ubah, simpan, dan hapus faktur berbonus (stok kembali).

FJ/26/12/000006 (SAFF & CO., total 5.335.992, sebelum pajak 4.807.200) dibuat di TokoPro lama dan mendapat bonus
SF010 dan SF088, lalu ditiru: semua tabel sama persis, kecuali jam di log. Pada salinan: di bawah 5 juta tanpa
bonus, tingkat 15 juta memberi SF011 2 dan SF002 3, tanpa pajak (4.807.200) tanpa bonus.

FJ/26/12/000007 (LK/108: diskon faktur 2% = 26.961, `<DISC %>` SF TS, bonus CA001 1, total 1.466.387) dibuat di
TokoPro lama, lalu ditiru: semua tabel sama persis, kecuali jam di log.

Faktur dari pengiriman diuji pada salinan: simpan, ubah harga, hapus, penolakan (qty sebagian, baris kurang,
campuran, tanggal mundur, gudang lain, difaktur dua kali), serta simpan lewat layar.

FJ/26/12/000008 dibuat di TokoPro lama dari KJ/26/12/000001 (pengiriman tanpa pesanan), lalu ditiru mesin baru:
semua tabel sama persis, kecuali jam di log. Penghapusannya juga ditiru dan sama persis, termasuk daftar barang di log.

## Belum diverifikasi

- Faktur dari pengiriman: ubah dibandingkan dengan TokoPro lama, dan dari beberapa pengiriman.

- Ubah dan hapus faktur yang sudah dicetak, dan ubah pelanggan atau tanggal pada faktur lama.
- Faktur dari dua pesanan sekaligus (penulisan `MemprosesPO`), dan pesanan yang sebagian sudah dikirim lewat kirim barang.
- Satuan besar (konversi ke satuan terkecil), diskon faktur, diskon bertingkat, faktur tanpa pajak.
- Persetujuan hanya menerima password; PIN sekali pakai TokoPro lama belum didukung.
- Harga khusus per pelanggan (`tbhargaperpelanggan`, kosong di data contoh) belum dibaca.
- Persetujuan limit piutang dengan password (database contoh memakai mode tolak).
- Ubah faktur berpromo dibandingkan dengan TokoPro lama, dan promo pada faktur yang diambil dari pesanan.
- Bonus tanpa gabung, bonus satuan besar, dan bonus pada faktur tanpa pajak.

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

## Biaya-Biaya, No Packing, No PO
Mengikuti Preferensi; isian yang sudah terisi tetap tampil walau fiturnya dimatikan.

- Biaya-Biaya (`bJual_PakaiBiayaKirim`): baris akun, jumlah, catatan di `tbfjbiaya`. Jumlahnya masuk `BiayaKirim` dan
  menambah Total Nett sesudah pajak. Jurnalnya dibuat saat posting. Pajak per baris biaya belum bisa diisi, hanya dibawa
  ulang saat faktur diubah.
- No Packing (`bJual_PakaiNoPacking`): per baris, juga di Pengiriman Barang, dan ikut dari pengiriman ke faktur.
- No PO (`|PakaiNoPOManual|`): isiannya disimpan di `MemprosesPO`, menggantikan daftar nomor pesanan.
- Pengiriman Barang punya Biaya Kirim. Saat difaktur nilainya tidak otomatis jadi biaya; layar hanya mengingatkan.
  Di source desktop nilai itu diisikan lalu tertimpa total baris biaya; perlu dicek di TokoPro lama.
