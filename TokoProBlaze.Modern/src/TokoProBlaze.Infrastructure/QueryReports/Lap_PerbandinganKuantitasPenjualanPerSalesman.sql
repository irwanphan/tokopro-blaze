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
       (SELECT tbpemasok.Nama FROM tbpemasok WHERE tbpemasok.Kode=tbbarang.KodePemasok) AS NamaPemasok,
       tbbarang.Kode AS KodeBarang, tbbarang.Nama AS NamaBarang, tbbarang.*, 
       tbbarang.Add1 AS Brg_Add1, 
       tbbarang.Add2 AS Brg_Add2, 
       tbbarang.Add3 AS Brg_Add3, 
       tbbarang.Add4 AS Brg_Add4, 
       tbbarang.Add5 AS Brg_Add5, 
	 tbsalesman.Nama AS NamaSalesman 
FROM
(
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
               IFNULL(SUM(tbitem.QtyK),0) AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4  
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
              -IFNULL(SUM(tbitem.QtyK),0) AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4 
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
               0 AS Value, IFNULL(SUM(tbitem.QtyK),0) AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
              0 AS Value, -IFNULL(SUM(tbitem.QtyK),0) AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4  
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, IFNULL(SUM(tbitem.QtyK),0) AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4   
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, -IFNULL(SUM(tbitem.QtyK),0) AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4   
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, IFNULL(SUM(tbitem.QtyK),0) AS ValueMin3, 0 AS ValueMin4 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, -IFNULL(SUM(tbitem.QtyK),0) AS ValueMin3, 0 AS ValueMin4 
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL 
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, IFNULL(SUM(tbitem.QtyK),0) AS ValueMin4 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, -IFNULL(SUM(tbitem.QtyK),0) AS ValueMin4 
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
) AS ttt LEFT JOIN tbsalesman ON ttt.KodeSalesman=tbsalesman.Kode, tbbarang 
WHERE ttt.KodeBarang=tbbarang.Kode 
  AND (ABS(Value)+ABS(ValueMin1)+ABS(ValueMin2)+ABS(ValueMin3)+ABS(ValueMin4))<>0
GROUP BY ttt.KodeSalesman, ttt.KodeBarang 