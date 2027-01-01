SELECT tb0.*,

tbpemasok.Add1 AS Pem_Add1,
tbpemasok.Add2 AS Pem_Add2,
tbpemasok.Add3 AS Pem_Add3,
tbpemasok.Add4 AS Pem_Add4,
tbpemasok.Add5 AS Pem_Add5,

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
	(SELECT KodeBarang, IFNULL(SUM(Nilai),0) Nilai FROM (
       (SELECT tbitem.KodeBarang, tbitem.HargaBeliNET Nilai 
	  FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FB'
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#' 
#CABANG#)
       UNION ALL 
	 (SELECT tbitem.KodeBarang, -(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)) Nilai 
	  FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#' 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS v0 
 ON tbbarang.Kode=v0.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(Nilai),0) Nilai FROM (
       (SELECT tbitem.KodeBarang, tbitem.HargaBeliNET Nilai 
	  FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FB'
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#' 
#CABANG#)
       UNION ALL 
	 (SELECT tbitem.KodeBarang, -(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)) Nilai 
	  FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#' 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN1 
 ON tbbarang.Kode=vMIN1.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(Nilai),0) Nilai FROM (
       (SELECT tbitem.KodeBarang, tbitem.HargaBeliNET Nilai 
	  FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FB'
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#' 
#CABANG#)
       UNION ALL 
	 (SELECT tbitem.KodeBarang, -(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)) Nilai 
	  FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#' 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN2 
 ON tbbarang.Kode=vMIN2.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(Nilai),0) Nilai FROM (
       (SELECT tbitem.KodeBarang, tbitem.HargaBeliNET Nilai 
	  FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FB'
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#' 
#CABANG#)
       UNION ALL 
	 (SELECT tbitem.KodeBarang, -(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)) Nilai 
	  FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#' 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN3 
 ON tbbarang.Kode=vMIN3.KodeBarang 

 LEFT JOIN 
	(SELECT KodeBarang, IFNULL(SUM(Nilai),0) Nilai FROM (
       (SELECT tbitem.KodeBarang, tbitem.HargaBeliNET Nilai 
	  FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FB'
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#' 
#CABANG#)
       UNION ALL 
	 (SELECT tbitem.KodeBarang, -(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)) Nilai 
	  FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#' 
#CABANG#)) t0
	 GROUP BY KodeBarang) AS vMIN4 
 ON tbbarang.Kode=vMIN4.KodeBarang 

 WHERE tbbarang.bNonAktif='0'
 HAVING (ABS(Value)+ABS(ValueMin1)+ABS(ValueMin2)+ABS(ValueMin3)+ABS(ValueMin4))<>0
) AS tb0 LEFT JOIN tbpemasok ON tb0.KodePemasok=tbpemasok.Kode 