import { Designer } from '@pdfme/ui';
import { generate } from '@pdfme/generator';
import { text, table, line, rectangle, image, barcodes } from '@pdfme/schemas';
import { defaultTemplate } from './template.js';
import { sampleInput } from './data.js';

const plugins = { Text: text, Table: table, Line: line, Rectangle: rectangle, Image: image, QR: barcodes.qrcode };
const KEY = 'tokopro.prototipe.faktur';
const $ = (id) => document.getElementById(id);
const say = (message) => { $('status').textContent = message; };

let template = JSON.parse(localStorage.getItem(KEY) ?? 'null') ?? defaultTemplate();
let mode = 'body';

// Perancang pdfme tidak bisa mengedit staticSchema, jadi pada mode "kop & kaki"
// elemennya dipinjam sebagai elemen biasa, lalu dikembalikan.
const toView = () => mode === 'body'
  ? structuredClone(template)
  : { basePdf: { ...template.basePdf, staticSchema: [] }, schemas: [structuredClone(template.basePdf.staticSchema)] };

const designer = new Designer({ domContainer: $('designer'), template: toView(), plugins });

function pull() {
  const view = designer.getTemplate();
  if (mode === 'body') template = structuredClone(view);
  else template.basePdf.staticSchema = structuredClone(view.schemas.flat());
}

function setMode(next) {
  if (next === mode) return;
  pull();
  mode = next;
  designer.updateTemplate(toView());
  $('modeBody').setAttribute('aria-pressed', String(mode === 'body'));
  $('modeHead').setAttribute('aria-pressed', String(mode === 'head'));
}

async function buildPdf(count) {
  pull();
  return generate({ template, inputs: [sampleInput(count)], plugins });
}

$('modeBody').onclick = () => setMode('body');
$('modeHead').onclick = () => setMode('head');
$('save').onclick = () => { pull(); localStorage.setItem(KEY, JSON.stringify(template)); say('Layout disimpan di browser ini.'); };
$('reset').onclick = () => {
  localStorage.removeItem(KEY);
  template = defaultTemplate();
  designer.updateTemplate(toView());
  say('Layout bawaan dipakai lagi.');
};
$('pdf').onclick = async () => {
  const tab = window.open('', '_blank');
  try {
    say('Membuat PDF...');
    const pdf = await buildPdf(Number($('count').value) || 1);
    const url = URL.createObjectURL(new Blob([pdf], { type: 'application/pdf' }));
    if (tab) tab.location = url;
    else window.location = url;
    say('PDF dibuat.');
  } catch (error) {
    tab?.close();
    console.error(error);
    say(`Gagal: ${error.message}`);
  }
};
