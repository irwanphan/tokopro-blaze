// Data contoh buatan, bukan data pelanggan.
const NAMES = ['Semen Contoh 40 kg', 'Cat Tembok Putih 5 kg', 'Pipa PVC 3/4 inci', 'Paku Kayu 5 cm',
  'Kabel Listrik 2x1,5 mm dengan nama panjang untuk menguji teks yang turun baris', 'Lampu LED 12 W'];
const rupiah = (n) => n.toLocaleString('id-ID');

export function sampleInput(count) {
  let total = 0;
  const items = Array.from({ length: count }, (_, i) => {
    const qty = (i % 5) + 1;
    const price = 7500 * ((i % 7) + 1);
    const disc = i % 4 === 0 ? 5 : 0;
    const sum = (qty * price * (100 - disc)) / 100;
    total += sum;
    return [String(i + 1), `BRG-${String(i + 1).padStart(3, '0')}`, NAMES[i % NAMES.length],
      String(qty), 'PCS', rupiah(price), String(disc), rupiah(sum)];
  });
  return {
    perusahaan: 'Toko Contoh', alamatPerusahaan: 'Jl. Contoh No. 1, Kota Contoh',
    noForm: 'FJ-0001', tanggal: '25/12/2026', jatuhTempo: '24/01/2027',
    pelanggan: 'Pelanggan Contoh', alamatPelanggan: 'Jl. Percobaan No. 2',
    salesman: 'Sales Contoh', terbilang: '(diisi oleh aplikasi)',
    total: rupiah(total), items: JSON.stringify(items),
  };
}
