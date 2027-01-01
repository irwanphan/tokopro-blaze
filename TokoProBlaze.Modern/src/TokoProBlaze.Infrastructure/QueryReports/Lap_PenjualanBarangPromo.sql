SELECT tbitem.KodeGudang, CONCAT(MemprosesPO,MemprosesKB,MemprosesKN) AS Memproses,
       IF(tbt.TipeKirim='I','Delivery /w Invoice',IF(tbt.TipeKirim='L','Delivery Later','Already Delivery')) AS TipeKirim,
       IF(tbt.StatusKirim='P','Terkirim',IF(tbt.StatusKirim='U','Menunggu','Mengantri')) AS StatusKirim,
       tbt.TglForm,
       tbt.JatuhTempo,

tbpemasok.Nama NamaPemasok, 

tbt.KodePelanggan AS KodePelanggan,
tbitem.KodePelanggan AS KodePelangganPerItem,
(SELECT tbpelanggan.Nama FROM tbpelanggan WHERE tbpelanggan.Kode=tbitem.KodePelanggan) AS NamaPelanggan,
       tbt.*, tbpelanggan.KodeTipePelanggan,
       tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, tbsalesman.Nama AS NamaSalesman,

       tbpelanggan.Add1 AS Pel_Add1, tbpelanggan.Add2 AS Pel_Add2, tbpelanggan.Add3 AS Pel_Add3, tbpelanggan.Add4 AS Pel_Add4, tbpelanggan.Add5 AS Pel_Add5,

       tbjasakirim.Nama AS NamaJasaKirim,
QTY_FORMAT(tbbarang.Kode,tbitem.QtyTerkirimK,NULL,' ',',') AS QtyTerkirim,

REPLACE(TRIM(REPLACE(tbitem.KodePromo,'#','  ')),'  ',' | ') AS KodePromo,
tbitem.*,

IFNULL((SELECT CAST(GROUP_CONCAT(CONCAT(tb0.Qty+'',' ',tb0.Satuan,' - ',tb0.NamaBarang) SEPARATOR '\r\n') AS CHAR) 
        FROM tbfakturjual_item AS tb0
        WHERE tb0.NoForm=tbt.NoForm 
          AND CONCAT('#',tbitem.KetPromo,'#') LIKE CONCAT('%#',tb0.NoItem,'#%')),'') AS DariPenjualan,

tbbarang.KodeTipeBarang, tbbarang.KodeDivisi, tbbarang.KodeMerk, tbbarang.KodeGrup,
tbbarang.RumusanSatuan, tbbarang.Ukuran, tbbarang.Satuan1, tbbarang.Satuan2, tbbarang.Satuan3, tbbarang.Satuan4,

tbbarang.Add1 AS Brg_Add1, tbbarang.Add2 AS Brg_Add2, tbbarang.Add3 AS Brg_Add3, tbbarang.Add4 AS Brg_Add4, tbbarang.Add5 AS Brg_Add5,

tbbarang.KodePemasok, tbbarang.bSerialNumber, tbbarang.Satuan1, tbbarang.Satuan2, tbbarang.Satuan3, tbbarang.Satuan4,
tbbarang.QtyBagi1, tbbarang.QtyBagi2, tbbarang.QtyBagi3, CONCAT(tbbarang.Kode,' - ',tbbarang.Nama) AS Barang 
FROM ((tbfakturjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode)
       LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode)
       LEFT JOIN tbjasakirim ON tbt.KodeJasaKirim=tbjasakirim.Kode, tbfakturjual_item AS tbitem, tbbarang LEFT JOIN tbpemasok ON tbbarang.KodePemasok=tbpemasok.Kode 
WHERE tbt.TglForm>='#TGLDARI#'
  AND tbt.TglForm<='#TGLSAMPAI#'
  AND tbt.TipeForm='FJ'
  AND tbt.NoForm=tbitem.NoForm
  AND tbitem.KodeBarang=tbbarang.Kode
  AND tbitem.TingkatPromo='2' 
  AND tbitem.KodePaket IS NULL 
#CABANG#  
ORDER BY tbitem.KodeBarang ASC, tbitem.NoItem ASC;