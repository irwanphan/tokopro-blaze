# Input Pelunasan Hutang

Layar `/keuangan/pelunasan-hutang` (daftar), `/baru`, dan `/ubah?no=`. Mesinnya `LegacyMySqlPaymentWriter`,
meniru `frmLunasBeli.vb`.

## Yang didukung

- Faktur beli (`FB`) dan retur beli (`RB`) satu pemasok. Retur bernilai minus dan mengurangi yang dibayar.
- Mata uang utama, satu akun kas/bank. Kalau retur menutup seluruh faktur, tidak ada akun dan tidak ada uang keluar.
- Diskon pelunasan nominal untuk faktur; lebih besar dari bayar butuh password berhak `LL_PERIKSALUNAS`.
- Ubah dan hapus.

## Belum didukung (lewat TokoPro lama)

Aset, giro, servis pemasok, biaya-biaya, dua akun, kembalian, lebih bayar, uang muka, diskon persen dan
diskon pelunasan cepat, valuta asing, cabang/prefix. Retur yang sudah dipasangkan di faktur (`tbfbdn`) tidak ditawarkan.

## Yang ditulis

- `tblunasbeli`, `tblunasbeli_item` (faktur dulu lalu retur, menurut nomor).
- `bLunas` di `tbfakturbeli` dan `tbreturbeli`.
- Jurnal `LB/<nomor>`: debet hutang pemasok (baris 1), kredit kas/bank (baris 3), kredit diskon (akun
  `KodeAkunDiskonLunasHutang`). Baris bernilai nol tidak disimpan.
- `tbversiform` (`LB`), `tblog` (`Pelunasan Hutang`).

## Sudah dan belum diuji

Diuji di database salinan: simpan, ubah, hapus, potong retur, diskon, pembayaran nol, dan penolakan (lebih dari sisa,
retur positif, retur melebihi faktur, tanpa akun, versi lama).

Simpan baru sudah dibandingkan dengan TokoPro lama (`LB/26/12/000001`: faktur lunas dengan diskon 674, dipotong satu
retur): semua tabel sama, beda hanya jam dan nama komputer di `tblog`.
Ubah (`LB/26/12/000001` jadi 1.500.000 tanpa diskon) dan simpan lalu hapus (`LB/26/12/000002`) juga sudah
dibandingkan, hasilnya sama.
**Belum dibandingkan: pembayaran nol (retur menutup seluruh faktur) dan diskon lebih besar dari bayar.**

Debit Note pemasok tampil sebagai baris minus (TipeForm `DN`), sama seperti retur; lihat docs/debit-note.md.
