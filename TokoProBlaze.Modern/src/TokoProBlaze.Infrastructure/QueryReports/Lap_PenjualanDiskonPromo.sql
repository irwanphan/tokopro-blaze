SELECT tbitem.KodeGudang, CONCAT(MemprosesPO,MemprosesKB,MemprosesKN) AS Memproses,
       IF(tbt.TipeKirim='I','Delivery /w Invoice',IF(tbt.TipeKirim='L','Delivery Later','Already Delivery')) AS TipeKirim,
       IF(tbt.StatusKirim='P','Terkirim',IF(tbt.StatusKirim='U','Menunggu','Mengantri')) AS StatusKirim,
       tbt.TglForm,
       tbt.JatuhTempo,
       tbt.TglDiskonSB,
       DATEDIFF(tbt.TglKembali,tbt.TglForm) AS HariKembali,

tbpemasok.Nama NamaPemasok, 

       IF(tbt.SJ_NoForm IS NULL,'',
          CONCAT(tbt.SJ_NoForm,
                 '; ',(SELECT IFNULL(tbsj.KodeJasaKirim,'---') FROM tbsj WHERE tbsj.NoForm=tbt.SJ_NoForm),
                 '; ',(SELECT IF(tbsj.NoKB='','---',tbsj.NoKB) FROM tbsj WHERE tbsj.NoForm=tbt.SJ_NoForm))) AS SJ_NoForm,

       (SELECT t1.NoFakturPajak FROM tbfakturpajak AS t1 WHERE t1.NoForm=tbt.NoForm AND t1.TipeForm='FJ') AS NoFakturPajak,
tbt.KodePelanggan AS KodePelanggan,
tbitem.KodePelanggan AS KodePelangganPerItem,
(SELECT tbpelanggan.Nama FROM tbpelanggan WHERE tbpelanggan.Kode=tbitem.KodePelanggan) AS NamaPelanggan,
       tbt.*, tbpelanggan.KodeTipePelanggan,
       tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, tbsalesman.Nama AS NamaSalesman,

       tbpelanggan.Add1 AS Pel_Add1, tbpelanggan.Add2 AS Pel_Add2, tbpelanggan.Add3 AS Pel_Add3, tbpelanggan.Add4 AS Pel_Add4, tbpelanggan.Add5 AS Pel_Add5,

       tbjasakirim.Nama AS NamaJasaKirim,
QTY_FORMAT(tbbarang.Kode,tbitem.QtyTerkirimK,NULL,' ',',') AS QtyTerkirim,


IF(INSTR(tbitem.DiscPromo,'#DISC%')>0 OR INSTR(tbitem.DiscPromo,'#+DISC')>0 OR INSTR(tbitem.DiscPromo,'#DISC+')>0 OR INSTR(tbitem.DiscPromo,'#DISC_HRG')>0 
OR INSTR(tbitem.DiscPromo,'#[Disc1]')>0 OR INSTR(tbitem.DiscPromo,'#[Disc2]')>0 OR INSTR(tbitem.DiscPromo,'#[Disc3]')>0,tbitem.Qty*tbitem.DiskonRp,0)+
IF(INSTR(tbitem.DiscPromo,'#DISC_GAB')>0,tbitem.Qty*ABS(tbitem.HargaSatuan),0)+
  IF(INSTR(tbitem.DiscPromo,'#DISC_JUM')>0,tbitem.DiskonRp2,0)+
    IF(INSTR(tbitem.DiscPromo,'#DISC_FAK')>0,tbt.TotalDiskon2,0)+
      IF(INSTR(tbitem.DiscPromo,'#DISC_TOT')>0,tbt.TotalDiskon2,0) AS JumlahDiskon, 
0 JumlahDiskon1,

REPLACE(TRIM(REPLACE(REPLACE(REPLACE(tbitem.DiscPromo,'#POINPERITEM',''),'#POINTOTAL',''),'#','  ')),'  ',' | ') AS DiscPromo,
REPLACE(TRIM(REPLACE(tbitem.KodePromo,'#','  ')),'  ',' | ') AS KodePromo000,

@KodePromo:=MID(tbitem.KodePromo,2),
IF(INSTR(@KodePromo,'#')>0,MID(@KodePromo,1,INSTR(@KodePromo,'#')-1),@KodePromo) KodePromo1,
IF(INSTR(@KodePromo,'#')>0,MID(@KodePromo,INSTR(@KodePromo,'#')+1),'') KodePromo2,

tbitem.*,
IFNULL((SELECT CAST(GROUP_CONCAT(tbsn.SN SEPARATOR ' / ') AS CHAR) FROM tbsn WHERE tbsn.KodeBarang=tbbarang.Kode AND tbsn.TipeForm='FJ' AND tbsn.NoForm=tbt.NoForm AND tbsn.NoItem=tbitem.NoItem),'') AS SerialNumber,
IFNULL((SELECT tbpesanjual.NoPO FROM tbpesanjual WHERE tbpesanjual.NoForm=tbitem.PJ_Terproses),'') AS PJ_NoPO,
tbbarang.KodeTipeBarang, tbbarang.KodeDivisi, tbbarang.KodeMerk, tbbarang.KodeGrup,
tbbarang.RumusanSatuan, tbbarang.Ukuran, tbbarang.Satuan1, tbbarang.Satuan2, tbbarang.Satuan3, tbbarang.Satuan4, tbbarang.SatuanDef,

tbbarang.Add1 AS Brg_Add1, tbbarang.Add2 AS Brg_Add2, tbbarang.Add3 AS Brg_Add3, tbbarang.Add4 AS Brg_Add4, tbbarang.Add5 AS Brg_Add5,

tbbarang.KodePemasok, tbbarang.bSerialNumber, tbbarang.Satuan1, tbbarang.Satuan2, tbbarang.Satuan3, tbbarang.Satuan4,
tbbarang.QtyBagi1, tbbarang.QtyBagi2, tbbarang.QtyBagi3, CONCAT(tbbarang.Kode,' - ',tbbarang.Nama) AS Barang 
FROM ((tbfakturjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode)
       LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode)
       LEFT JOIN tbjasakirim ON tbt.KodeJasaKirim=tbjasakirim.Kode, tbfakturjual_item AS tbitem, tbbarang LEFT JOIN tbpemasok ON tbbarang.KodePemasok=tbpemasok.Kode, (SELECT @KodePromo:='') tttt 
WHERE tbt.TglForm>='#TGLDARI#'
  AND tbt.TglForm<='#TGLSAMPAI#'
  AND tbt.TipeForm='FJ'
  AND tbt.NoForm=tbitem.NoForm
  AND tbitem.KodeBarang=tbbarang.Kode 
#CABANG#  
HAVING JumlahDiskon>0 
ORDER BY tbitem.KodeBarang ASC, tbitem.NoItem ASC;