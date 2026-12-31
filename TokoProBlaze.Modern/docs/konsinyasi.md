# Konsinyasi

Menu: Inventori > Konsinyasi, atau Daftar > Daftar Konsinyasi. Meniru `frmKonsinyasi.vb`; tabel `tbkonsinyasi` dan `tbkonsinyasi_item`, nomor `KN/yy/MM/000001`.

| Arah | Stok | Harga beli |
|---|---|---|
| Ke Pelanggan (`C`) | hanya `QtyReady` berkurang (barang masih milik kita) | tidak berubah |
| Dari Pemasok (`S`) | `Qty` dan `QtyReady` bertambah | HPP item dan harga beli master ikut dihitung |

Jurnal tidak ditulis web; TokoPro membuatnya saat reposting.

## Retur Konsinyasi

Menu: Inventori > Retur Konsinyasi. Meniru `frmReturKonsinyasi.vb`; nomor `RN/yy/MM/000001`. Pilih pelanggan atau pemasok, lalu isi qty retur di baris konsinyasi yang masih bersisa.

| Arah | Stok |
|---|---|
| Dari Pelanggan | `QtyReady` bertambah |
| Ke Pemasok | `Qty` dan `QtyReady` berkurang |

## Faktur dari konsinyasi

Faktur Jual dan Faktur Beli punya "Pilih konsinyasi". Harga, diskon, dan pajak mengikuti konsinyasi; qty boleh sebagian.

| Faktur | Stok |
|---|---|
| Jual | `Qty` (fisik) berkurang; `QtyReady` sudah berkurang saat dititipkan |
| Beli | tidak berubah; sudah masuk saat konsinyasi |

`QtyTerjualK`, `QtyReturK`, `bClosed` per baris dan `Status` konsinyasi (`A` belum, `U` sebagian, `P` habis) dihitung ulang setiap simpan, ubah, dan hapus.

Satu faktur dari konsinyasi tidak bisa dicampur barang lain, dan tidak bisa memakai promo atau kirim/terima nanti.

## Belum didukung

- harga termasuk pajak (inclusive)
- diskon kaki konsinyasi dalam persen (hanya rupiah); diskon kaki tidak otomatis terbawa ke faktur
- mata uang asing, barang paket, nomor seri
- ubah alamat tujuan (diisi dari data pelanggan/pemasok)
- ganti satuan saat faktur atau retur (ikut satuan konsinyasi)
- "Copy ke Konsinyasi Baru" di layar retur
- cetak retur konsinyasi

Konsinyasi yang memakai fitur di atas ditolak; yang sudah dipakai faktur atau retur tidak bisa diubah atau dihapus.

## Hasil uji (31/12/2026)

Contoh dibuat di TokoPro lama pada `dbnjalocal_lama`: dua konsinyasi (ke LK/108, dari BBES), FJ/26/12/000103, FB/26/12/000103, RN/26/12/000001 dan 000002. Semuanya diulang lewat web pada `dbnjalocal_baru`:

- header, baris, versi, log, progres konsinyasi, dan harga master barang sama persis
- kecuali `HPPK` / `AvgHargaBeliK` baris konsinyasi pemasok: beda di desimal ke-12
- ubah, hapus, dan penolakan (versi basi, stok kurang, nomor ganda, melebihi sisa, sudah dipakai) berjalan; stok dan harga master kembali setelah hapus

Belum diuji: satuan selain PCS, gudang per item, tanggal kadaluwarsa, Simpan dari layar, layar ubah, membuka dokumen buatan web di TokoPro lama.
