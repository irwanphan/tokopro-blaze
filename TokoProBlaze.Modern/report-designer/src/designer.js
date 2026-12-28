import { Designer } from '@pdfme/ui';
import { generate } from '@pdfme/generator';
import { pdf2img } from '@pdfme/converter';
import { text, table, line, rectangle, image, barcodes } from '@pdfme/schemas';
import { defaultLayout } from './template.js';

const plugins = { Text: text, Table: table, Line: line, Rectangle: rectangle, Image: image, QR: barcodes.qrcode };
const tableOf = (template) => template.schemas.flat().find((s) => s.type === 'table');

// Bukti penitipan dicetak satu lembar (atau lebih) per pelanggan.
const amount = (value) => Number(String(value).replaceAll('.', '').replace(',', '.')) || 0;
function perCustomer({ header, items }) {
  const groups = Map.groupBy(items, (item) => item.KodePelanggan);
  return [...groups.values()].map((rows) => ({
    header: {
      ...header,
      NamaPelanggan: rows[0].NamaPelanggan ?? '',
      AlamatPelanggan: rows[0].AlamatPelanggan ?? '',
      JumlahNota: String(rows.length),
      TotalNET: rows.reduce((sum, row) => sum + amount(row.JumlahPiutang), 0).toLocaleString('id-ID'),
    },
    items: rows.map((row, i) => ({ ...row, NoItem: String(i + 1) })),
  }));
}

// Menulis daftar kolom ke schema tabel pdfme.
function applyColumns(template, columns) {
  const target = tableOf(template);
  if (!target || !columns.length) return;
  const total = columns.reduce((sum, c) => sum + c.width, 0);
  target.head = columns.map((c) => c.title);
  target.headWidthPercentages = columns.map((c) => (c.width / total) * 100);
  target.columnStyles = { alignment: Object.fromEntries(columns.map((c, i) => [i, c.align])) };
  target.content = JSON.stringify([columns.map((c) => `[${c.tag}]`)]);
}

export function create(container, savedJson, documentId) {
  let layout = savedJson ? JSON.parse(savedJson) : defaultLayout(documentId);
  let mode = 'body';
  let urls = [];
  applyColumns(layout.template, layout.columns);

  // Perancang pdfme tidak bisa mengedit staticSchema, jadi pada mode "kop & kaki"
  // elemennya dipinjam sebagai elemen biasa, lalu dikembalikan.
  const toView = () => mode === 'body'
    ? structuredClone(layout.template)
    : { basePdf: { ...layout.template.basePdf, staticSchema: [] }, schemas: [structuredClone(layout.template.basePdf.staticSchema)] };

  const designer = new Designer({ domContainer: container, template: toView(), plugins });
  const show = () => designer.updateTemplate(toView());

  function pull() {
    const view = structuredClone(designer.getTemplate());
    if (mode === 'head') {
      layout.template.basePdf.staticSchema = view.schemas.flat();
      return;
    }
    layout.template = view;
    const target = tableOf(view);
    // Judul dan lebar yang diubah di perancang ikut disimpan. Kalau jumlah kolom
    // diubah di sana, tag-nya tidak diketahui, jadi daftar kolom yang berlaku.
    if (target && target.head.length === layout.columns.length) {
      layout.columns.forEach((c, i) => {
        c.title = target.head[i];
        c.width = Math.round(target.headWidthPercentages[i] * 10) / 10;
      });
    }
    applyColumns(layout.template, layout.columns);
  }

  async function buildPdf(data) {
    pull();
    const pages = documentId === 'bukti-titip' ? perCustomer(data) : [data];
    return generate({ template: layout.template, inputs: pages.map(toInput), plugins });
  }

  function toInput({ header, items }) {
    const rows = items.map((item) => layout.columns.map((c) => item[c.tag] ?? ''));
    const target = tableOf(layout.template);
    // pdfme menjalankan JSON.parse pada nilai yang mirip angka, sehingga "25.000"
    // tercetak 25. Dikirim sebagai string JSON supaya kembali persis seperti aslinya.
    const input = Object.fromEntries(Object.entries(header).map(([key, value]) => [key, JSON.stringify(value)]));
    if (target) input[target.name] = JSON.stringify(rows);
    return input;
  }

  const release = () => { urls.forEach(URL.revokeObjectURL); urls = []; };
  const toUrl = (data, type) => {
    const url = URL.createObjectURL(new Blob([data], { type }));
    urls.push(url);
    return url;
  };

  return {
    setMode(next) {
      pull();
      mode = next;
      show();
    },
    // Menambah teks berisi {Tag} di pojok kiri atas area yang sedang diedit.
    insertField(tag) {
      pull();
      const list = mode === 'head' ? layout.template.basePdf.staticSchema : layout.template.schemas[0];
      let name = `txt${tag}`;
      for (let n = 2; list.some((s) => s.name === name); n++) name = `txt${tag}${n}`;
      list.push({
        name, type: 'text', content: `{${tag}}`, readOnly: true,
        position: { x: 9, y: mode === 'head' ? 5 : 90 }, width: 50, height: 5,
        fontSize: 9, alignment: 'left', verticalAlignment: 'top', lineHeight: 1,
        characterSpacing: 0, fontColor: '#000000', backgroundColor: '',
      });
      show();
    },
    getColumns() {
      pull();
      return layout.columns;
    },
    setColumns(columns) {
      pull();
      layout.columns = columns;
      applyColumns(layout.template, columns);
      show();
    },
    getLayout() {
      pull();
      return JSON.stringify(layout);
    },
    reset() {
      layout = defaultLayout(documentId);
      applyColumns(layout.template, layout.columns);
      show();
    },
    async preview(data) {
      const pdf = await buildPdf(data);
      release();
      const pages = await pdf2img(pdf.slice(), { scale: 1.6 });
      return { pdf: toUrl(pdf, 'application/pdf'), pages: pages.map((p) => toUrl(p, 'image/jpeg')) };
    },
    dispose() {
      release();
      designer.destroy();
    },
  };
}
