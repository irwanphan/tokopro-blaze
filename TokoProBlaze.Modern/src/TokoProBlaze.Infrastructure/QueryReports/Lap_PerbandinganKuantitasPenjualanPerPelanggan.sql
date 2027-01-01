SELECT IFNULL(SUM(ttt.Value),0) AS Value,
       IFNULL(SUM(ttt.ValueMin1),0) AS ValueMin1,
       IFNULL(SUM(ttt.ValueMin2),0) AS ValueMin2,
       IFNULL(SUM(ttt.ValueMin3),0) AS ValueMin3,
       IFNULL(SUM(ttt.ValueMin4),0) AS ValueMin4,
	 ttt.*,
       QTY_FORMAT(KodeBarang,IFNULL(SUM(Value),0),NULL,' ',',') AS Periode,   
       QTY_FORMAT(KodeBarang,IFNULL(SUM(ValueMin1),0),NULL,' ',',') AS PeriodeMin1,
       QTY_FORMAT(KodeBarang,IFNULL(SUM(ValueMin2),0),NULL,' ',',') AS PeriodeMin2,
       QTY_FORMAT(KodeBarang,IFNULL(SUM(ValueMin3),0),NULL,' ',',') AS PeriodeMin3,
	 
	 QTY_FORMAT(KodeBarang,IFNULL(SUM(ValueMax),0),NULL,' ',',') AS PeriodeMax,   
	 QTY_FORMAT(KodeBarang,IFNULL(SUM(ValueAvg),0),NULL,' ',',') AS PeriodeAvg,   
	 IFNULL(SUM(ValueAvg),0) AS PeriodeAvgK,

       tbpemasok.Nama AS NamaPemasok,
       tbpelanggan.Kode AS KodePelanggan, tbpelanggan.Nama AS NamaPelanggan, tbpelanggan.KodeTipePelanggan, tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan,
       tbbarang.Kode AS KodeBarang, tbbarang.Nama AS NamaBarang, 
       tbbarang.Add1 AS Brg_Add1, tbpelanggan.Add1 AS Pel_Add1,
       tbbarang.Add2 AS Brg_Add2, tbpelanggan.Add2 AS Pel_Add2,
       tbbarang.Add3 AS Brg_Add3, tbpelanggan.Add3 AS Pel_Add3,
       tbbarang.Add4 AS Brg_Add4, tbpelanggan.Add4 AS Pel_Add4,
       tbbarang.Add5 AS Brg_Add5, tbpelanggan.Add5 AS Pel_Add5,
	 tbbarang.* 

FROM
(
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4, MAX(tbitem.QtyK) AS ValueMax, AVG(tbitem.QtyK) AS ValueAvg  
        FROM tbfakturjual AS tbt LEFT JOIN tbfakturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm 
        WHERE tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbitem.KodeBarang)
	 UNION ALL
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, 
               IFNULL(SUM(tbitem.QtyK),0) AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4, 0 AS ValueMax, 0 AS ValueAvg 
        FROM tbfakturjual AS tbt LEFT JOIN tbfakturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm 
        WHERE tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeSalesman, 
              -IFNULL(SUM(tbitem.QtyK),0) AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4, 0 AS ValueMax, 0 AS ValueAvg 
        FROM tbreturjual AS tbt LEFT JOIN tbreturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm 
	  WHERE tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, 
               0 AS Value, IFNULL(SUM(tbitem.QtyK),0) AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4, 0 AS ValueMax, 0 AS ValueAvg  
        FROM tbfakturjual AS tbt LEFT JOIN tbfakturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm 
        WHERE tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeSalesman, 
              0 AS Value, -IFNULL(SUM(tbitem.QtyK),0) AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4, 0 AS ValueMax, 0 AS ValueAvg   
        FROM tbreturjual AS tbt LEFT JOIN tbreturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm 
	  WHERE tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, IFNULL(SUM(tbitem.QtyK),0) AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4, 0 AS ValueMax, 0 AS ValueAvg    
        FROM tbfakturjual AS tbt LEFT JOIN tbfakturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm 
        WHERE tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, -IFNULL(SUM(tbitem.QtyK),0) AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4, 0 AS ValueMax, 0 AS ValueAvg    
        FROM tbreturjual AS tbt LEFT JOIN tbreturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm 
	  WHERE tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, IFNULL(SUM(tbitem.QtyK),0) AS ValueMin3, 0 AS ValueMin4, 0 AS ValueMax, 0 AS ValueAvg  
        FROM tbfakturjual AS tbt LEFT JOIN tbfakturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm 
        WHERE tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, -IFNULL(SUM(tbitem.QtyK),0) AS ValueMin3, 0 AS ValueMin4, 0 AS ValueMax, 0 AS ValueAvg  
        FROM tbreturjual AS tbt LEFT JOIN tbreturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm 
	  WHERE tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodePelanggan, tbitem.KodeBarang)
       UNION ALL 
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, IFNULL(SUM(tbitem.QtyK),0) AS ValueMin4, 0 AS ValueMax, 0 AS ValueAvg  
        FROM tbfakturjual AS tbt LEFT JOIN tbfakturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm 
        WHERE tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, -IFNULL(SUM(tbitem.QtyK),0) AS ValueMin4, 0 AS ValueMax, 0 AS ValueAvg  
        FROM tbreturjual AS tbt LEFT JOIN tbreturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm 
	  WHERE tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodePelanggan, tbitem.KodeBarang)
       

) AS ttt LEFT JOIN tbpelanggan ON ttt.KodePelanggan=tbpelanggan.Kode
	LEFT JOIN tbbarang ON ttt.KodeBarang=tbbarang.Kode 
	LEFT JOIN tbpemasok ON tbpemasok.Kode=tbbarang.KodePemasok

WHERE (ABS(Value)+ABS(ValueMin1)+ABS(ValueMin2)+ABS(ValueMin3)+ABS(ValueMin4)+ABS(ValueMax)+ABS(ValueAvg))<>0
GROUP BY ttt.KodePelanggan, ttt.KodeBarang 