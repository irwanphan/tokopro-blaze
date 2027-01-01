SELECT tbbarang.Kode AS KodeBarang, tbbarang.Nama AS NamaBarang, tbbarang.*,
       CONCAT(tbbarang.QtyMin_Qty+'',' ',tbbarang.QtyMin_Satuan) AS QtyMin,
       CONCAT(tbbarang.QtyReorder_Qty+'',' ',tbbarang.QtyReorder_Satuan) AS QtyReorder,
       QTY_FORMAT(tbbarang.Kode,SUM(tbqty.QtyReady),NULL,' ',',') AS QtyReady,
       QTY_FORMAT(tbbarang.Kode,SUM(tbqty.Qty),NULL,' ',',') AS QtyTotal, 
       SUM(tbqty.QtyReady) AS QtyK, SUM(tbqty.Qty) AS QtyTotK, 
       tbbarang.Add1 AS Brg_Add1,
       tbbarang.Add2 AS Brg_Add2,
       tbbarang.Add3 AS Brg_Add3,
       tbbarang.Add4 AS Brg_Add4,
       tbbarang.Add5 AS Brg_Add5,

       (SELECT tbpemasok.Nama FROM tbpemasok WHERE tbpemasok.Kode=tbbarang.KodePemasok) AS NamaPemasok,

       (SELECT GROUP_CONCAT(CONCAT(tbpemasok.Nama,'\r\n[',DATE_FORMAT(tbt.TglForm,'%d/%m/%Y'),']\r\n',tbitem.Qty+'',' ',tbitem.Satuan,' @',DEC_FORMAT(tbitem.HargaSatuan,2,'IND'),'\r\n',
                      IF(tbitem.DiskonRp<>0,IF(tbitem.Diskon<>'' AND tbitem.Diskon<>'0',CONCAT('Disc ',tbitem.Diskon),CONCAT('Disc ',tbitem.DiskonRp+'')),''),
				IF(tbt.KodePajak IS NULL OR tbt.TotalPajak=0, '\r\nNon PPN', IF(tbt.bInclusive='1', '\r\nTermasuk PPN', '\r\nBelum termasuk PPN'))) 
		   ORDER BY tbitem.NoItem 
		   SEPARATOR '\r\n') 
        FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbpemasok 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbitem.KodeBarang=tbbarang.Kode 
          AND tbt.KodePemasok=tbpemasok.Kode 
#CABANG# 
	  GROUP BY tbt.TglForm DESC, tbt.NoForm DESC, tbitem.KodeBarang 
	  LIMIT 0,1) AS HargaBeli1,

       (SELECT GROUP_CONCAT(CONCAT(tbpemasok.Nama,'\r\n[',DATE_FORMAT(tbt.TglForm,'%d/%m/%Y'),']\r\n',tbitem.Qty+'',' ',tbitem.Satuan,' @',DEC_FORMAT(tbitem.HargaSatuan,2,'IND'),'\r\n',
                      IF(tbitem.DiskonRp<>0,IF(tbitem.Diskon<>'' AND tbitem.Diskon<>'0',CONCAT('Disc ',tbitem.Diskon),CONCAT('Disc ',tbitem.DiskonRp+'')),''),
				IF(tbt.KodePajak IS NULL OR tbt.TotalPajak=0, '\r\nNon PPN', IF(tbt.bInclusive='1', '\r\nTermasuk PPN', '\r\nBelum termasuk PPN'))) 
		   ORDER BY tbitem.NoItem 
		   SEPARATOR '\r\n')
        FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbpemasok 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbitem.KodeBarang=tbbarang.Kode 
          AND tbt.KodePemasok=tbpemasok.Kode 
#CABANG# 
	  GROUP BY tbt.TglForm DESC, tbt.NoForm DESC, tbitem.KodeBarang 
	  LIMIT 1,1) AS HargaBeli2,

       (SELECT GROUP_CONCAT(CONCAT(tbpemasok.Nama,'\r\n[',DATE_FORMAT(tbt.TglForm,'%d/%m/%Y'),']\r\n',tbitem.Qty+'',' ',tbitem.Satuan,' @',DEC_FORMAT(tbitem.HargaSatuan,2,'IND'),'\r\n',
                      IF(tbitem.DiskonRp<>0,IF(tbitem.Diskon<>'' AND tbitem.Diskon<>'0',CONCAT('Disc ',tbitem.Diskon),CONCAT('Disc ',tbitem.DiskonRp+'')),''),
				IF(tbt.KodePajak IS NULL OR tbt.TotalPajak=0, '\r\nNon PPN', IF(tbt.bInclusive='1', '\r\nTermasuk PPN', '\r\nBelum termasuk PPN'))) 
		   ORDER BY tbitem.NoItem 
		   SEPARATOR '\r\n')
        FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbpemasok 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbitem.KodeBarang=tbbarang.Kode 
          AND tbt.KodePemasok=tbpemasok.Kode 
#CABANG# 
	  GROUP BY tbt.TglForm DESC, tbt.NoForm DESC, tbitem.KodeBarang 
	  LIMIT 2,1) AS HargaBeli3 

FROM tbbarang, tbqty 
WHERE tbbarang.Kode=tbqty.KodeBarang 
  AND tbbarang.bNonAktif='0' 
  AND tbbarang.KodeTipeBarang='BRG' 
GROUP BY tbqty.KodeBarang 
HAVING CONCAT(IFNULL(HargaBeli1,''),IFNULL(HargaBeli2,''),IFNULL(HargaBeli3,''))<>''