SELECT IFNULL(SUM(ttt.Value),0) AS Value,
       IFNULL(SUM(ttt.ValueMin1),0) AS ValueMin1,
       IFNULL(SUM(ttt.ValueMin2),0) AS ValueMin2,
       IFNULL(SUM(ttt.ValueMin3),0) AS ValueMin3,
       IFNULL(SUM(ttt.ValueMin4),0) AS ValueMin4,
       ttt.*,
       IFNULL(SUM(Value),0) AS Periode,   
       IFNULL(SUM(ValueMin1),0) AS PeriodeMin1,
       IFNULL(SUM(ValueMin2),0) AS PeriodeMin2,
       IFNULL(SUM(ValueMin3),0) AS PeriodeMin3,
       (SELECT tbpemasok.Nama FROM tbpemasok WHERE tbpemasok.Kode=tbbarang.KodePemasok) AS NamaPemasok,

       tbbarang.Add1 AS Brg_Add1, 
       tbbarang.Add2 AS Brg_Add2, 
       tbbarang.Add3 AS Brg_Add3, 
       tbbarang.Add4 AS Brg_Add4, 
       tbbarang.Add5 AS Brg_Add5, 

       tbbarang.Kode AS KodeBarang, tbbarang.Nama AS NamaBarang, tbbarang.*, tbsalesman.Nama AS NamaSalesman 

FROM
(
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
               IFNULL(SUM(tbitem.HargaJualDPP),0) AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4  
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
              -IFNULL(SUM(tbitem.HargaJualDPP),0) AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4 
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem  
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
               0 AS Value, IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
              0 AS Value, -IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4  
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4   
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#' 
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, -IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4   
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin3, 0 AS ValueMin4 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, -IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin3, 0 AS ValueMin4 
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#' 
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL 
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin4 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, -IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin4 
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang)
) AS ttt LEFT JOIN tbsalesman ON ttt.KodeSalesman=tbsalesman.Kode LEFT JOIN tbbarang ON ttt.KodeBarang=tbbarang.Kode 
WHERE (Value+ValueMin1+ValueMin2+ValueMin3+ValueMin4)<>0 
GROUP BY ttt.KodeSalesman, ttt.KodeBarang 