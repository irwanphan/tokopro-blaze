-- Query desktop Lap_KartuTransaksiAset.qry; tanggal dan kode aset jadi parameter.
SELECT 

tbbarang.Add1 AS Brg_Add1,
tbbarang.Add2 AS Brg_Add2,
tbbarang.Add3 AS Brg_Add3,
tbbarang.Add4 AS Brg_Add4,
tbbarang.Add5 AS Brg_Add5,
ttt.*

FROM (
SELECT '001' NoUrut, 'PB' TipeForm, CONCAT('Pesanan Pembelian kepada ',tbt.KodePemasok) Keterangan, [IF_ENABLED_PROYEK:tbt.KodeProyek,]
	 tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.Qty, tbitem.Satuan, tbitem.HargaSatuan, 
	 tbitem.Diskon, tbitem.DiskonRp, tbitem.bPajak, tbitem.JumlahHarga
FROM tbpesanbeli tbt, tbpesanbeli_item tbitem 
WHERE tbt.NoForm=tbitem.NoForm 
  AND tbt.TglForm>=@dari
  AND tbt.TglForm<=@sampai
  AND tbitem.KodeAset=@aset

UNION ALL 

SELECT '001a' NoUrut, 'PJ' TipeForm, CONCAT('Pesanan Penjualan dari ',tbt.KodePelanggan) Keterangan, [IF_ENABLED_PROYEK:tbt.KodeProyek,]
	 tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.Qty, tbitem.Satuan, tbitem.HargaSatuan, 
	 tbitem.Diskon, tbitem.DiskonRp, tbitem.bPajak, tbitem.JumlahHarga
FROM tbpesanjual tbt, tbpesanjual_item tbitem 
WHERE tbt.NoForm=tbitem.NoForm 
  AND tbt.TglForm>=@dari
  AND tbt.TglForm<=@sampai
  AND tbitem.KodeAset=@aset

UNION ALL 

SELECT IF(TipeKirim='I' OR TipeKirim='L','002','004') NoUrut, 'FB' TipeForm, CONCAT('Faktur Pembelian dari ',tbt.KodePemasok) Keterangan, [IF_ENABLED_PROYEK:tbt.KodeProyek,]
	 tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.Qty, tbitem.Satuan, tbitem.HargaSatuan, 
	 tbitem.Diskon, tbitem.DiskonRp, tbitem.bPajak, tbitem.JumlahHarga
FROM tbfakturbeli tbt, tbfakturbeli_item tbitem 
WHERE tbt.NoForm=tbitem.NoForm 
  AND tbt.TglForm>=@dari
  AND tbt.TglForm<=@sampai
  AND tbitem.KodeAset=@aset

UNION ALL 

SELECT '003' NoUrut, 'TB' TipeForm, CONCAT('Penerimaan Barang dari ',tbt.KodePemasok) Keterangan, [IF_ENABLED_PROYEK:tbt.KodeProyek,]
	 tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.Qty, tbitem.Satuan, tbitem.HargaSatuan, 
	 tbitem.Diskon, tbitem.DiskonRp, tbitem.bPajak, tbitem.JumlahHarga
FROM tbterimabarang tbt, tbterimabarang_item tbitem 
WHERE tbt.NoForm=tbitem.NoForm 
  AND tbt.TglForm>=@dari
  AND tbt.TglForm<=@sampai
  AND tbitem.KodeAset=@aset

UNION ALL 

SELECT '019' NoUrut, 'RJ' TipeForm, CONCAT('Retur Penjualan/Pengiriman dari ',tbt.KodePelanggan) Keterangan, [IF_ENABLED_PROYEK:tbt.KodeProyek,]
	 tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.Qty, tbitem.Satuan, tbitem.HargaSatuan, 
	 tbitem.Diskon, tbitem.DiskonRp, tbitem.bPajak, tbitem.JumlahHarga
FROM tbreturjual tbt, tbreturjual_item tbitem 
WHERE tbt.NoForm=tbitem.NoForm 
  AND tbt.TglForm>=@dari
  AND tbt.TglForm<=@sampai
  AND tbitem.KodeAset=@aset

UNION ALL 

SELECT IF(TipeKirim='I' OR TipeKirim='L','011','012') NoUrut, 'FJ' TipeForm, CONCAT('Faktur Penjualan kepada ',tbt.KodePelanggan) Keterangan, [IF_ENABLED_PROYEK:tbt.KodeProyek,]
	 tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.Qty, tbitem.Satuan, tbitem.HargaSatuan, 
	 tbitem.Diskon, tbitem.DiskonRp, tbitem.bPajak, tbitem.JumlahHarga
FROM tbfakturjual tbt, tbfakturjual_item tbitem 
WHERE tbt.NoForm=tbitem.NoForm 
  AND tbt.TglForm>=@dari
  AND tbt.TglForm<=@sampai
  AND tbitem.KodeAset=@aset

UNION ALL 

SELECT '013' NoUrut, 'KB' TipeForm, CONCAT('Pengiriman Barang kepada ',tbt.KodePelanggan) Keterangan, [IF_ENABLED_PROYEK:tbt.KodeProyek,]
	 tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.Qty, tbitem.Satuan, tbitem.HargaSatuan, 
	 tbitem.Diskon, tbitem.DiskonRp, tbitem.bPajak, tbitem.JumlahHarga
FROM tbkirimbarang tbt, tbkirimbarang_item tbitem 
WHERE tbt.NoForm=tbitem.NoForm 
  AND tbt.TglForm>=@dari
  AND tbt.TglForm<=@sampai
  AND tbitem.KodeAset=@aset

UNION ALL 

SELECT '009' NoUrut, 'RB' TipeForm, CONCAT('Retur Pembelian dari ',tbt.KodePemasok) Keterangan, [IF_ENABLED_PROYEK:tbt.KodeProyek,]
	 tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.Qty, tbitem.Satuan, tbitem.HargaSatuan, 
	 tbitem.Diskon, tbitem.DiskonRp, tbitem.bPajak, tbitem.JumlahHarga
FROM tbreturbeli tbt, tbreturbeli_item tbitem 
WHERE tbt.NoForm=tbitem.NoForm 
  AND tbt.TglForm>=@dari
  AND tbt.TglForm<=@sampai
  AND tbitem.KodeAset=@aset

UNION ALL 

SELECT '020' NoUrut, 'KK' TipeForm, CONCAT('Pengeluaran Kas kepada ',tbt.Kepada) Keterangan, [IF_ENABLED_PROYEK:tbitem.KodeProyek,]
	 tbt.NoForm, tbt.TglForm, tbitem.KodeAkun KodeBarang, tbitem.Keterangan NamaBarang, NULL Qty, NULL Satuan, Jumlah HargaSatuan, 
	 NULL Diskon, NULL DiskonRp, 0 bPajak, Jumlah JumlahHarga
FROM tbkaskeluar tbt, tbkaskeluar_item tbitem 
WHERE tbt.NoForm=tbitem.NoForm 
  AND tbt.TglForm>=@dari
  AND tbt.TglForm<=@sampai
  AND tbitem.KodeAset=@aset

UNION ALL 

SELECT '021' NoUrut, 'U' TipeForm, 'Item Used' Keterangan, [IF_ENABLED_PROYEK:NULL KodeProyek,]
	 tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.Qty, tbitem.Satuan, NULL HargaSatuan, 
	 NULL Diskon, NULL DiskonRp, 0 bPajak, NULL JumlahHarga
FROM tbitemused tbt, tbitemused_item tbitem 
WHERE tbt.NoForm=tbitem.NoForm 
  AND tbt.TglForm>=@dari
  AND tbt.TglForm<=@sampai
  AND tbitem.KodeAset=@aset) ttt LEFT JOIN tbbarang ON ttt.KodeBarang=tbbarang.Kode 
ORDER BY TglForm, NoUrut
