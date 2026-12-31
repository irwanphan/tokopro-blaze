# Kurs Pajak dan Bayar Pajak

Menu Pajak. Mengikuti `fKursPajak`, `fBayarPajak`, dan `frmJurnalUmum.BayarPajak`.

## Kurs Pajak (`/pajak/kurs`)

- Periode per minggu (Senin-Minggu), dari minggu ini mundur sampai awal pembukuan.
- Semua mata uang selain mata uang utama; kurs yang belum diisi tampil 1.
- Simpan menulis `tbkurspajak` dan memperbarui `tbfakturpajak.KursPajak` pada periode itu, lalu dicatat di log.

## Bayar Pajak (`/pajak/bayar`)

- Pilih masa pajak (awalnya bulan lalu), lalu OK.
- Ditolak bila masih ada faktur/retur beli atau jual yang belum diposting di bulan yang belum tutup buku (semua bulan, bukan hanya masa yang dipilih).
- Bila lolos, halaman Jurnal Umum baru terbuka terisi: PPN keluaran, PPN masukan, PPh, dan selisihnya ke akun kas pertama.
  Saldo dihitung sampai akhir masa. Jurnal baru tersimpan setelah tombol Simpan.
- Web menolak bila tidak ada pajak yang perlu disetor; desktop menampilkan jurnal kosong/nol.

## Uji

- `dbnjalocal_baru` dan `_lama`: ditolak karena ada faktur jual belum posting (aturan sama dengan desktop).
- Isi jurnal diperiksa di `_baru` dengan menandai tutup buku sementara: masa 11/2026 debet = kredit
  10.126.503.901, cocok dengan saldo akun 2009 dan 1099. Tutup buku sudah dipulihkan.
- Kurs Pajak diuji di `_baru` dengan mata uang uji, lalu dihapus.
- Desktop (31/12/2026, masa November 2026) menolak dengan pesan yang sama: "ada Faktur/Retur belum posting".
- Isi jurnal dan layar Kurs Pajak belum dibandingkan dengan desktop.
