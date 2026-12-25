# Alur pembelian TokoPro lama

Dipetakan dari kode VB (`frmPesanBeli`, `frmTerimaBarang`, `frmFakturBeli`) dan hasil dekompilasi
`clsKSP.dll` versi terbaru (`/Users/irwanphan/ルフス/Elevens VM/clsKSP.dll`, 436.736 byte, diterima
25/12/2026; lebih baru dari yang ada di repo). Source asli `clsKSP` tidak ada.
Hanya dibaca, **belum diuji di database**.

## 1. Dokumen dan tautannya

| Dokumen | Tabel | Bisa mengambil dari |
|---|---|---|
| Pesanan Beli (PB) | `tbpesanbeli`, `_item` | – |
| Terima Barang (TB) | `tbterimabarang`, `_item` | PB atau FB (`TipePilih`) |
| Faktur Beli (FB, `TipeForm='FB'`) | `tbfakturbeli`, `_item` | PB, TB, atau Konsinyasi (KN) |

Tautan disimpan **per baris item**: `PB_Terproses`+`PB_NoItem`, `TB_Terproses`+`TB_NoItem`,
`FB_Terproses`+`FB_NoItem` (di item TB), `KN_Terproses`+`KN_NoItem`.

## 2. Tipe kirim pada faktur (`TipeKirim`)

| Kode | Arti | Syarat | `StatusKirim` | Stok dari faktur |
|---|---|---|---|---|
| `I` | Barang diterima bersama faktur | tanpa TB/KN | `P` | bertambah |
| `L` | Barang menyusul | – | `A` → `U` → `P` | tidak; bertambah saat TB |
| `A` | Barang sudah diterima | wajib memilih TB atau KN | `P` | tidak (sudah dari TB/KN) |
| `XL` | Data dari database lama | tidak bisa diubah/disimpan | | |

Empat alur: **PB→FB(L)→TB**, **PB→TB→FB(A)**, **TB→FB(A)**, **FB(L)→TB**. Ditambah faktur
langsung **FB(I)**, dan PB→FB(I).

## 3. Stok

- Stok ada di `tbqty` (per barang per gudang): `Qty` (fisik) dan `QtyReady` (siap jual).
- Tiap baris item menyimpan `QtyK` (satuan terkecil), `QtyT` dan `QtyR`. Simpan = `tbqty + QtyT/QtyR`
  (`QTY_CALC`); ubah atau hapus = dikurangi dulu (`QTY_RETURN`).
- Hanya barang (`KodeTipeBarang='BRG'`) yang diisi. Jasa dan non-stok tidak.
- TB: `QtyT=QtyR=QtyK`. Jika setting `|TBStatus|` aktif, hanya saat `Status='P'`.
- FB: `QtyT=QtyR=QtyK` hanya untuk tipe `I`/`A` yang barisnya tidak berasal dari TB/KN.
- PB tidak menyentuh stok.
- Jika persetujuan (approval) dipakai, stok dan HPP baru bergerak setelah `IDApproval` terisi.

## 4. Sisa qty dan status

Nilai terproses **dihitung ulang dari semua dokumen turunan** (bukan ditambah/kurang), termasuk dari
database lama bila pernah pindah database (`PindahDB_Dari`).

| Yang diperbarui | Dihitung dari | Baris selesai |
|---|---|---|
| `tbpesanbeli_item.QtyTerprosesK` | TB + FB yang menunjuk baris PB | `QtyTerprosesK >= QtyK` → `bClosed=1` |
| `tbfakturbeli_item.QtyTerimaK` | TB yang menunjuk baris FB (dan retur yang belum diganti) | `QtyTerimaK >= QtyK` |
| `tbkonsinyasi_item.QtyTerjualK` | FB yang menunjuk baris KN | `QtyTerjualK+QtyReturK >= QtyK` |

Status: `A` belum diproses, `U` sebagian, `P` selesai, `C` ditutup manual. Awalan `X` berarti berasal
dari database lama.

## 5. Harga, HPP, dan harga beli terakhir

- **FB yang mengambil TB menimpa harga di TB** dan retur terkait: harga satuan, jumlah, DPP, pajak,
  diskon, `SubTotal`, `TotalNET`.
- **HPP rata-rata bergerak, dihitung per tanggal** (`UpdateHPP`):
  `HPP = (HPP lama × stok + HargaBeliNET hari itu × kurs) / (stok + qty hari itu)`
  - `stok` = stok siap jual per **akhir hari sebelumnya** (fungsi database `fQtyK`, atau
    `fQtyKApproval`). Stok negatif dianggap nol bila `KalkulasiHPP_bStokMinusJadiNol` aktif.
  - "Hari itu" menggabungkan semua sumber bertanggal sama: FB (`I`/`A` tanpa TB/KN), TB, repacking
    (dikurangi ongkos), konsinyasi tipe `S`, dan price drop dari debet note (mengurangi nilai).
  - `bHitungHPPAbaikanHargaBeliNol` mengecualikan baris bernilai nol.
  - `FBKK` (biaya tambahan) dan `AvgHargaBeliK` dihitung dengan pola yang sama.
- Jika cabang aktif, stok dan HPP dihitung **per cabang**, mutasi gudang antar cabang membawa HPP
  cabang asal, dan dokumen lain pada tanggal dan cabang yang sama disamakan HPP-nya.
- `UpdateHargaBeli` memperbarui harga dan diskon beli terakhir di `tbbarang`.
- Transaksi bertanggal mundur, ubah, atau hapus memundurkan `tbumum.TglReposting`; koreksi
  dilakukan lewat **Posting Harian** (`frmPostingHarian`).

## 6. Hutang dan jurnal (`tbju`, `tbju_item`)

Hutang lahir di **FB** (semua tipe kirim).
`bLunas = TotalNET − bayar1 − bayar2 − pelunasan <= 0`.

**Jurnal FB** (`FB/<NoForm>`, dibuat saat simpan). Sisi debet bergantung tipe kirim:

| Baris | Debet |
|---|---|
| Tipe `L`/`XL` (semua baris) | akun *Purchase on Shipping* (barang dalam perjalanan) |
| Tipe `I`/`A`, tanpa TB/KN | persediaan (barang) atau biaya servis (jasa) |
| Tipe `A`, dari TB | akun *Hutang Temp*, sebesar nilai TB |
| Tipe `A`, dari KN | akun barang konsinyasi dari pemasok; selisih ke diskon pembelian dan laba-rugi kurs |

Ditambah debet PPN masukan, biaya kirim atau biaya tambahan, dan biaya ekspedisi (hanya `I`).
Sisi kredit: hutang pemasok, kas/bank/BG/uang muka (bayar 1 dan 2), saldo bayar. Potongan debet note
dan retur mendebet hutang. Selisih dibukukan ke akun laba-rugi kurs atau pembulatan.

**Jurnal TB** (`TB/<NoForm>`, dibuat oleh Posting Harian, bukan saat simpan): debet persediaan atau
biaya servis; kreditnya

| Asal TB | Kredit |
|---|---|
| Berdiri sendiri atau dari PB | *Hutang Temp*, sebesar `TotalNET − TotalPajak` |
| Dari FB (`L`) | *Purchase on Shipping*, sebesar `HargaBeliNET` |

Jadi *Hutang Temp* dan *Purchase on Shipping* adalah akun perantara yang harus kembali nol setelah
faktur dan penerimaan lengkap. Ini bisa dipakai untuk menguji aplikasi baru.

## 7. Cara simpan

- Nomor otomatis dari `fNewNoForm` (format dan rotasi dari pengaturan, bisa memakai kode cabang).
  Nomor ganda ditolak database (error 1062) dan user diminta menyimpan ulang.
- Ubah = hapus semua baris item lalu sisipkan lagi.
- Satu kumpulan query utama dijalankan dalam satu transaksi. Log (`tblog`) terpisah.
- ⚠️ Pemeriksaan sisa qty dilakukan **sebelum** transaksi, tanpa mengunci baris. Dua user yang
  memproses pesanan yang sama bersamaan bisa melebihi qty. Aplikasi baru sebaiknya memeriksa ulang
  di dalam transaksi.

## 8. Belum dipetakan

Retur beli dan barang pengganti, uang muka, kelebihan bayar, debet note, biaya tambahan (`tbfbbiaya`),
BG, serial/batch number (`tbsn`), konsinyasi, aset, proyek, multi mata uang, cabang, tutup buku,
pelunasan hutang.

## 9. Pertanyaan untuk dicek

1. Apakah semua pelanggan memakai versi `clsKSP.dll` yang sama?
2. Pengaturan mana yang dipakai pelanggan: approval, `TBStatus`, cabang, serial number, stok minus?
3. Apakah Posting Harian rutin dijalankan?
