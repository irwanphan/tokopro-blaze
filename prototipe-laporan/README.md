# Uji coba faktur dengan pdfme

Perancang layout faktur di browser. Data di dalamnya contoh buatan.

    bun install
    bun run dev

Ukuran kertas mengikuti FakturJual.repx lama (215,9 x 139,7 mm).

## Sudah dicoba
- 60 item menjadi 5 halaman; kop, judul tabel dan nomor halaman berulang.
- Total dan tanda tangan terdorong ke halaman setelah tabel.
- Kop bisa digeser lewat mode "Kop & kaki" (perancang pdfme sendiri tidak bisa mengedit bagian ini).

## Batasan yang ditemukan
- Tinggi area kop tetap (38 mm). Kop yang digeser melewatinya akan menimpa tabel.
- Total bisa terpisah sendirian di halaman terakhir.

## Belum dicoba
- Subtotal per halaman atau per grup, cetak ke kertas asli, dot matrix, integrasi ke Blazor.
