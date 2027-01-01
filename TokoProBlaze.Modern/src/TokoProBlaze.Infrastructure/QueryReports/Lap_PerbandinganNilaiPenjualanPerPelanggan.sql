SELECT IFNULL(SUM(Value),0) AS Value,
       IFNULL(SUM(ValueMin1),0) AS ValueMin1,
       IFNULL(SUM(ValueMin2),0) AS ValueMin2,
       IFNULL(SUM(ValueMin3),0) AS ValueMin3,
       IFNULL(SUM(ValueMin4),0) AS ValueMin4,
	 tb0.*,
       IFNULL(SUM(Value),0) AS Periode,   
       IFNULL(SUM(ValueMin1),0) AS PeriodeMin1,
       IFNULL(SUM(ValueMin2),0) AS PeriodeMin2,
       IFNULL(SUM(ValueMin3),0) AS PeriodeMin3 
FROM 
(SELECT ttt.*,
       (SELECT tbpemasok.Nama FROM tbpemasok WHERE tbpemasok.Kode=tbbarang.KodePemasok) AS NamaPemasok,
       tbpelanggan.Nama AS NamaPelanggan, tbpelanggan.KodeTipePelanggan, tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan,

       tbbarang.Add1 AS Brg_Add1, tbpelanggan.Add1 AS Pel_Add1,
       tbbarang.Add2 AS Brg_Add2, tbpelanggan.Add2 AS Pel_Add2,
       tbbarang.Add3 AS Brg_Add3, tbpelanggan.Add3 AS Pel_Add3,
       tbbarang.Add4 AS Brg_Add4, tbpelanggan.Add4 AS Pel_Add4,
       tbbarang.Add5 AS Brg_Add5, tbpelanggan.Add5 AS Pel_Add5, 

       tbbarang.Nama AS NamaBarang, tbbarang.* 
      
FROM
(
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, 
               IFNULL(SUM(tbitem.HargaJualDPP),0) AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4  
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeSalesman, 
              -IFNULL(SUM(tbitem.HargaJualDPP),0) AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4 
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, 
               0 AS Value, IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeSalesman, 
              0 AS Value, -IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4  
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4   
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, -IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4   
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin3, 0 AS ValueMin4 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, -IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin3, 0 AS ValueMin4 
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodePelanggan, tbitem.KodeBarang)
       UNION ALL 
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, 
               0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin4 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeSalesman, 
              0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, -IFNULL(SUM(tbitem.HargaJualDPP),0) AS ValueMin4 
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodePelanggan, tbitem.KodeBarang)
) AS ttt, tbpelanggan, tbbarang 
WHERE ttt.KodePelanggan=tbpelanggan.Kode 
  AND ttt.KodeBarang=tbbarang.Kode 
HAVING (ABS(Value)+ABS(ValueMin1)+ABS(ValueMin2)+ABS(ValueMin3)+ABS(ValueMin4))<>0
) AS tb0 
GROUP BY KodePelanggan, KodeBarang 