SELECT tb0.*, tbpemasok.Nama NamaPemasok, 

       Value AS Periode,   
       ValueMin1 AS PeriodeMin1,
       ValueMin2 AS PeriodeMin2,
       ValueMin3 AS PeriodeMin3 
FROM
(
 SELECT tbbarang.Kode AS KodeBarang, tbbarang.Nama AS NamaBarang, tbbarang.*,

tbbarang.Add1 AS Brg_Add1,
tbbarang.Add2 AS Brg_Add2,
tbbarang.Add3 AS Brg_Add3,
tbbarang.Add4 AS Brg_Add4,
tbbarang.Add5 AS Brg_Add5,

	  IFNULL(v0.Nilai,0) Value, 
	  IFNULL(vMIN1.Nilai,0) ValueMin1,
	  IFNULL(vMIN2.Nilai,0) ValueMin2,
	  IFNULL(vMIN3.Nilai,0) ValueMin3,
	  IFNULL(vMIN4.Nilai,0) ValueMin4
  
 FROM tbbarang

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(HargaJualDPP),0) Nilai FROM (
       (SELECT tbitem.KodeBarang, tbitem.HargaJualDPP
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ'
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)
       UNION ALL 
	 (SELECT tbitem.KodeBarang, -tbitem.HargaJualDPP
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS v0 
 ON tbbarang.Kode=v0.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(HargaJualDPP),0) Nilai FROM (
       (SELECT tbitem.KodeBarang, tbitem.HargaJualDPP 
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ'
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)
       UNION ALL 
	 (SELECT tbitem.KodeBarang, -tbitem.HargaJualDPP  
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN1 
 ON tbbarang.Kode=vMIN1.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(HargaJualDPP),0) Nilai FROM (
       (SELECT tbitem.KodeBarang, tbitem.HargaJualDPP 
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ'
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)
       UNION ALL 
	 (SELECT tbitem.KodeBarang, -tbitem.HargaJualDPP  
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN2 
 ON tbbarang.Kode=vMIN2.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(HargaJualDPP),0) Nilai FROM (
       (SELECT tbitem.KodeBarang, tbitem.HargaJualDPP 
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ'
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)
       UNION ALL 
	 (SELECT tbitem.KodeBarang, -tbitem.HargaJualDPP  
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN3 
 ON tbbarang.Kode=vMIN3.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(HargaJualDPP),0) Nilai FROM (
       (SELECT tbitem.KodeBarang, tbitem.HargaJualDPP 
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FJ'
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)
       UNION ALL 
	 (SELECT tbitem.KodeBarang, -tbitem.HargaJualDPP  
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#'
	    AND tbitem.KodePaket IS NULL 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN4 
 ON tbbarang.Kode=vMIN4.KodeBarang 

 WHERE tbbarang.bNonAktif<>'9'
 HAVING (ABS(Value)+ABS(ValueMin1)+ABS(ValueMin2)+ABS(ValueMin3)+ABS(ValueMin4))<>0
) AS tb0 LEFT JOIN tbpemasok ON tb0.KodePemasok=tbpemasok.Kode 