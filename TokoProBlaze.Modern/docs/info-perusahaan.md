# Info Perusahaan

Meniru `frmInfoPerusahaan.vb`. Menu: ikon perisai > Info Perusahaan (`/pengaturan/perusahaan`), perlu hak `INFOCORP`.

## Seperti desktop
- Nama Perusahaan wajib; ID TKU kosong menjadi `000000`; NPWP 15 digit diberi awalan `0`.
- Nama pajak ditambahkan ke `tbmru.AtasNama` kalau belum ada. Log "Info Perusahaan" / "PERSIAPAN" berisi nama lama dan baru.
- Bagian Pajak hanya tampil kalau fitur pajak aktif.

## Beda dengan desktop
- Hanya kolom yang berubah yang ditulis.
- Logo hanya berupa lokasi file di komputer desktop; gambarnya dipilih dari desktop.
- Desktop mengirim alamat dan telepon ke layanan luar (`csbiz.id`) kalau B2B TokoPro aktif. TokoProBlaze tidak mengirim apa pun.

## Status uji (30/12/2026, `dbnjalocal_baru`)
Simpan tanpa ubah, ubah lalu kembalikan (identik), penolakan, simpan dari browser. Dibandingkan dengan desktop (30/12/2026 22:44, Fax = 123): semua kolom, `tbmru`, dan isi log sama.
