import { defineConfig } from 'vite';

// Build "app" (bukan lib) supaya hasilnya diperkecil, dengan export entry tetap ada.
export default defineConfig({
  base: './',
  build: {
    outDir: '../src/TokoProBlaze.Blazor/wwwroot/report-designer',
    emptyOutDir: true,
    modulePreload: false,
    chunkSizeWarningLimit: 20000,
    rolldownOptions: {
      input: 'src/designer.js',
      preserveEntrySignatures: 'strict',
      output: { entryFileNames: 'designer.js' },
    },
  },
});
