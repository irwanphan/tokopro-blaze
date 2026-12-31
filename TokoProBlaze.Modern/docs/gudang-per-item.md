# Gudang Per Item

Preferensi `tbumum.bGudangPerItem`. Kalau dicentang, tiap baris barang di Faktur Jual dan Faktur Beli
memilih gudangnya sendiri, dan isian Gudang di kepala faktur disembunyikan.

- Baris baru terisi gudang bawaan (`tbumum.KodeGudang`), bisa diganti per baris.
- Kepala faktur tetap menyimpan gudang bawaan, seperti TokoPro lama.
- Stok dicek dan digerakkan per gudang baris.
- Baris dari Terima Barang atau Kirim Barang mengikuti gudang dokumen asalnya.
- "Terima nanti" dan "kirim nanti": Terima Barang / Kirim Barang harus memakai gudang baris fakturnya,
  jadi satu dokumen per gudang.
- Baris bonus promo memakai gudang bawaan.
- Kalau preferensi mati, faktur yang gudang barisnya berbeda-beda tidak bisa diubah dari web.

Belum per baris di web: retur jual/beli (satu gudang per dokumen), mutasi, pemakaian, sampel,
dan baris yang diambil dari pesanan (memakai gudang bawaan).
