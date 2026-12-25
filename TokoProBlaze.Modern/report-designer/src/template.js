// Ukuran dari FakturJual.repx lama: kertas continuous setengah, margin 9 mm / 5,1 mm.
export const PAGE = { width: 215.9, height: 139.7 };
const PADDING = [38, 9, 12, 9]; // atas, kanan, bawah, kiri (mm)

const text = (name, x, y, width, content, extra = {}) => ({
  name, type: 'text', content, readOnly: true,
  position: { x, y }, width, height: 5,
  fontSize: 9, alignment: 'left', verticalAlignment: 'top', lineHeight: 1,
  characterSpacing: 0, fontColor: '#000000', backgroundColor: '', ...extra,
});

const line = (name, y) => ({
  name, type: 'line', readOnly: true, content: '',
  position: { x: 9, y }, width: 197.9, height: 0.3, color: '#000000',
});

// Kop dan kaki: tampil di setiap halaman.
const header = [
  text('txtPerusahaan', 9, 5.5, 120, '{NamaPerusahaan}', { fontSize: 12 }),
  text('txtAlamatPerusahaan', 9, 11, 120, '{AlamatPerusahaan}'),
  text('txtJudul', 146, 5.5, 60.9, 'Faktur Penjualan', { fontSize: 15, alignment: 'right' }),
  line('garisAtas', 17),
  text('txtNoForm', 9, 19, 80, 'No Form    : {NoForm}'),
  text('txtTanggal', 9, 24, 80, 'Tanggal     : {TglForm}'),
  text('txtJatuhTempo', 9, 29, 80, 'Jatuh Tempo : {JatuhTempo}'),
  text('txtPelanggan', 100, 19, 106.9, 'Kepada Yth. : {NamaPelanggan}'),
  text('txtAlamatPelanggan', 100, 24, 106.9, '{AlamatTujuan}', { height: 12 }),
  text('txtSalesman', 9, 33.5, 89, 'Salesman     : {NamaSalesman}'),
  text('txtInfoCetak', 9, 131, 135, 'Dicetak oleh {DicetakOleh}, {HariCetak} {WaktuCetak}', { fontSize: 8 }),
  text('txtHalaman', 146, 131, 60.9, 'Hal. {currentPage} / {totalPages}', { alignment: 'right' }),
];

const cell = {
  alignment: 'left', verticalAlignment: 'middle', fontSize: 9, lineHeight: 1,
  characterSpacing: 0, fontColor: '#000000', backgroundColor: '', borderColor: '#000000',
  padding: { top: 0.8, right: 1, bottom: 0.8, left: 1 },
};
const rule = { top: 0, right: 0, left: 0, bottom: 0.2 };

const table = {
  name: 'items', type: 'table',
  position: { x: 9, y: PADDING[0] }, width: 197.9, height: 20,
  showHead: true, repeatHead: true,
  head: ['No.', 'Kode', 'Nama', 'Qty', 'Satuan', 'Hrg Satuan', 'Disc%', 'Jumlah Hrg'],
  headWidthPercentages: [5, 13, 33, 7, 8, 13, 7, 14],
  content: '[["1","BRG-001","Contoh barang","1","PCS","10.000","0","10.000"]]',
  tableStyles: { borderColor: '#000000', borderWidth: 0 },
  headStyles: { ...cell, borderWidth: rule },
  bodyStyles: { ...cell, borderWidth: { top: 0, right: 0, left: 0, bottom: 0 }, alternateBackgroundColor: '' },
  columnStyles: { alignment: { 3: 'right', 5: 'right', 6: 'right', 7: 'right' } },
};

// Isi: tabel item, lalu total dan tanda tangan yang ikut terdorong ke bawah tabel.
const body = [
  table,
  text('txtTerbilangLabel', 9, 62, 112, 'Terbilang : {Terbilang}', { height: 24, lineHeight: 1.2 }),
  text('txtTtdPenerima', 9, 73, 45, 'Penerima,', { height: 13 }),
  text('txtTtdHormat', 65, 73, 45, 'Hormat kami,', { height: 13 }),
  // Semua elemen di bawah tabel berakhir di y = 86 supaya pindah halaman bersama.
  // Satu elemen untuk semua label dan satu untuk semua nilai, supaya rincian
  // total pindah halaman bersamaan, tidak terpotong.
  text('lblTotal', 130, 62, 30, 'Sub Total\nDiskon\nDPP\nPajak\nBiaya Kirim\nTotal Nett', { height: 24, lineHeight: 1.2 }),
  text('valTotal', 162, 62, 44.9, '{SubTotal}\n{TotalDiskon2}\n{DPP}\n{TotalPajak}\n{BiayaKirim}\n{TotalNET}', { height: 24, lineHeight: 1.2, alignment: 'right' }),
];

// Kolom tabel item. tag = nama kolom pada query, sama seperti Property Tag di laporan lama.
const columns = [
  ['NoItem', 'No.', 5, 'left'], ['KodeBarang', 'Kode', 13, 'left'], ['NamaBarang', 'Nama', 33, 'left'],
  ['Qty', 'Qty', 7, 'right'], ['Satuan', 'Satuan', 8, 'left'], ['HargaSatuan', 'Hrg Satuan', 13, 'right'],
  ['Diskon', 'Disc%', 7, 'right'], ['JumlahHarga', 'Jumlah Hrg', 14, 'right'],
].map(([tag, title, width, align]) => ({ tag, title, width, align }));

export const defaultLayout = () => structuredClone({
  columns,
  template: {
    basePdf: { ...PAGE, padding: PADDING, staticSchema: header },
    schemas: [body],
  },
});
