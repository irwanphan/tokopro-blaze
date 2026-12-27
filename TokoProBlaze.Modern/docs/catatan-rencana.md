# Catatan rencana

Urutan yang diusulkan setelah jual-beli: Mutasi Gudang, Koreksi Stok, Kas Keluar/Masuk, Penagihan, lalu tutup buku dan laporan
akuntansi (sebagian logika jurnal lama hanya ada di DLL tanpa source). Saat ini yang dikerjakan: melengkapi fitur dulu.

## Ditunda, jangan sampai terlupa

### Faktur pajak
Dokumen pajak yang wajib dibuat pengusaha kena pajak (PKP) untuk penjualan ber-PPN, lalu dilaporkan ke DJP. TokoPro lama
menyimpannya di `tbfakturpajak` (data contoh: hampir satu per faktur jual) dan punya layar Faktur Pajak dengan ekspor ke
Coretax/e-Faktur. Mesin baru **belum** punya layar maupun ekspornya; yang ada baru isian No Faktur Pajak di sebagian layar.
Perlu ditanyakan ke klien: apakah mereka mengekspor dari TokoPro atau mengisi Coretax sendiri.

### Credit Note
Nota yang **mengurangi piutang pelanggan tanpa harus ada barang kembali**, misalnya potongan susulan, klaim promo, koreksi
harga, atau barang rusak yang tidak dikirim balik. Bedanya dengan retur: retur mengembalikan barang dan menambah stok.
TokoPro lama sudah punya (menu Keuangan, `frmMemo`, tabel `tbmemo`, bersama Debit Note); data contoh tidak pernah memakainya.
Ada klien yang sempat menanyakan penggunaannya.

### Lainnya
- Retur untuk faktur "kirim/terima nanti" masih lewat TokoPro lama.
- Format nomor dari pengaturan perusahaan (sekarang tetap di kode).
