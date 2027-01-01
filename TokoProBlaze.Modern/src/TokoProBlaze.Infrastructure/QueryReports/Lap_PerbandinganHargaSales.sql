SELECT tbitem.KodeGudang, CONCAT(MemprosesPO,MemprosesKB,MemprosesKN) AS Memproses,
       IF(tbt.TipeKirim='I','Delivery /w Invoice',IF(tbt.TipeKirim='L','Delivery Later','Already Delivery')) AS TipeKirim,
       IF(tbt.StatusKirim='P','Terkirim',IF(tbt.StatusKirim='U','Menunggu','Mengantri')) AS StatusKirim,
       DATE_FORMAT(tbt.TglForm,'%d/%m/%Y') AS TglForm,
       DATE_FORMAT(tbt.JatuhTempo,'%d/%m/%Y') AS JatuhTempo,
       DATE_FORMAT(tbt.TglDiskonSB,'%d/%m/%Y') AS TglDiskonSB,
tbt.KodePelanggan AS KodePelanggan,
tbitem.KodePelanggan AS KodePelangganPerItem,
(SELECT tbpelanggan.Nama FROM tbpelanggan WHERE tbpelanggan.Kode=tbitem.KodePelanggan) AS NamaPelanggan,
       tbt.*, tbpelanggan.KodeTipePelanggan,
       tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, tbsalesman.Nama AS NamaSalesman,
       tbpelanggan.Add1 AS Pel_Add1, tbpelanggan.Add2 AS Pel_Add2, tbpelanggan.Add3 AS Pel_Add3, tbpelanggan.Add4 AS Pel_Add4, tbpelanggan.Add5 AS Pel_Add5,
       tbjasakirim.Nama AS NamaJasaKirim,
QTY_FORMAT(tbbarang.Kode,tbitem.QtyTerkirimK,NULL,' ',',') AS QtyTerkirim,

tbitem.Qty*tbitem.HargaSales AS JumlahHargaSales,
(tbitem.JumlahHarga-tbitem.DiskonRp2-tbitem.NETDiskonFaktur)-(tbitem.Qty*tbitem.HargaSales) AS SelisihHargaSales,
tbitem.*,
IFNULL((SELECT CAST(GROUP_CONCAT(tbsn.SN SEPARATOR ' / ') AS CHAR) FROM tbsn WHERE tbsn.KodeBarang=tbbarang.Kode AND tbsn.TipeForm='FJ' AND tbsn.NoForm=tbt.NoForm AND tbsn.NoItem=tbitem.NoItem),'') AS SerialNumber,
IFNULL((SELECT tbpesanjual.NoPO FROM tbpesanjual WHERE tbpesanjual.NoForm=tbitem.PJ_Terproses),'') AS PJ_NoPO,
tbbarang.KodeTipeBarang, tbbarang.KodeDivisi, tbbarang.KodeMerk, tbbarang.KodeGrup,
tbbarang.RumusanSatuan, tbbarang.Ukuran, tbbarang.Satuan1, tbbarang.Satuan2, tbbarang.Satuan3, tbbarang.Satuan4,
tbbarang.Add1 AS Brg_Add1, tbbarang.Add2 AS Brg_Add2, tbbarang.Add3 AS Brg_Add3, tbbarang.Add4 AS Brg_Add4, tbbarang.Add5 AS Brg_Add5,
tbbarang.KodePemasok, tbbarang.bSerialNumber, tbbarang.Satuan1, tbbarang.Satuan2, tbbarang.Satuan3, tbbarang.Satuan4,
tbbarang.QtyBagi1, tbbarang.QtyBagi2, tbbarang.QtyBagi3, CONCAT(tbbarang.Kode,' - ',tbbarang.Nama) AS Barang 
FROM ((tbfakturjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode)
       LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode)
       LEFT JOIN tbjasakirim ON tbt.KodeJasaKirim=tbjasakirim.Kode, tbfakturjual_item AS tbitem, tbbarang
WHERE tbt.TglForm>='#TGLDARI#'
  AND tbt.TglForm<='#TGLSAMPAI#'
  AND tbt.TipeForm='FJ'
  AND tbt.NoForm=tbitem.NoForm
  AND tbitem.KodeBarang=tbbarang.Kode 
  AND tbitem.HargaSales>0 
ORDER BY tbitem.KodeBarang ASC, tbitem.NoItem ASC;