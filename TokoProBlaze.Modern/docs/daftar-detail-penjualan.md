# Daftar Detail Penjualan

Dari ikon daftar. Satu baris per item; isi paket tidak ikut. Kolom bisa disembunyikan, diurutkan, disaring, dan dikelompokkan
seperti Detail Faktur, dan tampilannya bisa disimpan per user.

| Halaman | Asal di desktop |
|---|---|
| `/penjualan/detail-pesanan` | `Det_PJ` (status kosong tidak ikut) |
| `/penjualan/detail-kirim` | `Det_KJ` |
| `/penjualan/detail-retur` | `Det_RJ` |
| `/penjualan/detail-tagihan` | `Det_TG` |

- Kolomnya pilihan yang umum dipakai, **bukan seluruh kolom** yang disediakan query desktop.
- Belum ada: saringan pelanggan/salesman di atas (pakai saringan kolom), proyek, diperiksa/divalidasi oleh, serial number,
  dan referensi faktur lama di retur.
- Lebih dari 30.000 baris ditolak. Pesanan setahun sudah melewatinya.

## Uji (31/12/2026, `dbnjalocal_baru`, Okt-Des 2026)
Jumlah baris dan total sama dengan hitungan langsung dari tabel: pesanan 4.593, pengiriman 3, retur 46, penagihan 1.474.
Keempat halaman dibuka di browser. **Belum dibandingkan dengan tampilan desktop.**
