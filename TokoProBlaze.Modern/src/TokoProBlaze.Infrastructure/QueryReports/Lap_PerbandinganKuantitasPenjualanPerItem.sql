SELECT tb0.*,

       QTY_FORMAT(KodeBarang,Value,NULL,' ',',') AS Periode,   
       QTY_FORMAT(KodeBarang,ValueMin1,NULL,' ',',') AS PeriodeMin1,
       QTY_FORMAT(KodeBarang,ValueMin2,NULL,' ',',') AS PeriodeMin2,
       QTY_FORMAT(KodeBarang,ValueMin3,NULL,' ',',') AS PeriodeMin3 
FROM
(
 SELECT tbbarang.Kode AS KodeBarang, tbbarang.Nama AS NamaBarang, tbbarang.*, 

       tbbarang.Add1 AS Brg_Add1, 
       tbbarang.Add2 AS Brg_Add2, 
       tbbarang.Add3 AS Brg_Add3, 
       tbbarang.Add4 AS Brg_Add4, 
       tbbarang.Add5 AS Brg_Add5, 

	  IFNULL(v0.QtyK,0) Value,
	  IFNULL(vMIN1.QtyK,0) ValueMin1,
	  IFNULL(vMIN2.QtyK,0) ValueMin2,
	  IFNULL(vMIN3.QtyK,0) ValueMin3,
	  IFNULL(vMIN4.QtyK,0) ValueMin4 

 FROM tbbarang 
 
 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(QtyK),0) QtyK FROM (
       (SELECT tbitem.KodeBarang, tbitem.QtyK 
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ'
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)
	 UNION ALL 
	 (SELECT tbitem.KodeBarang, -tbitem.QtyK 
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS v0 
 ON tbbarang.Kode=v0.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(QtyK),0) QtyK FROM (
       (SELECT tbitem.KodeBarang, tbitem.QtyK 
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ'
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)
	 UNION ALL 
	 (SELECT tbitem.KodeBarang, -tbitem.QtyK 
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN1 
 ON tbbarang.Kode=vMin1.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(QtyK),0) QtyK FROM (
       (SELECT tbitem.KodeBarang, tbitem.QtyK 
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ'
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)
	 UNION ALL 
	 (SELECT tbitem.KodeBarang, -tbitem.QtyK 
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN2
 ON tbbarang.Kode=vMin2.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(QtyK),0) QtyK FROM (
       (SELECT tbitem.KodeBarang, tbitem.QtyK 
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ'
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)
	 UNION ALL 
	 (SELECT tbitem.KodeBarang, -tbitem.QtyK 
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN3
 ON tbbarang.Kode=vMin3.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(QtyK),0) QtyK FROM (
       (SELECT tbitem.KodeBarang, tbitem.QtyK 
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ'
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)
	 UNION ALL 
	 (SELECT tbitem.KodeBarang, -tbitem.QtyK 
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN4 
 ON tbbarang.Kode=vMin4.KodeBarang 

 WHERE tbbarang.bNonAktif<>'9' 
 HAVING (ABS(Value)+ABS(ValueMin1)+ABS(ValueMin2)+ABS(ValueMin3)+ABS(ValueMin4))<>0
) AS tb0