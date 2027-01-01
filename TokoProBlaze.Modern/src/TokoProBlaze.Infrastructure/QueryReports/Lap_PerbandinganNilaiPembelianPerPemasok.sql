SELECT IFNULL(SUM(Value),0) AS Value,
       IFNULL(SUM(ValueMin1),0) AS ValueMin1,
       IFNULL(SUM(ValueMin2),0) AS ValueMin2,
       IFNULL(SUM(ValueMin3),0) AS ValueMin3,
       IFNULL(SUM(ValueMin4),0) AS ValueMin4,
	 ttt.*,
       IFNULL(SUM(Value),0) AS Periode,   
       IFNULL(SUM(ValueMin1),0) AS PeriodeMin1,
       IFNULL(SUM(ValueMin2),0) AS PeriodeMin2,
       IFNULL(SUM(ValueMin3),0) AS PeriodeMin3,
       tbpemasok.Nama AS NamaPemasok, 

       tbbarang.Add1 AS Brg_Add1, tbpemasok.Add1 AS Pem_Add1,
       tbbarang.Add2 AS Brg_Add2, tbpemasok.Add2 AS Pem_Add2,
       tbbarang.Add3 AS Brg_Add3, tbpemasok.Add3 AS Pem_Add3,
       tbbarang.Add4 AS Brg_Add4, tbpemasok.Add4 AS Pem_Add4,
       tbbarang.Add5 AS Brg_Add5, tbpemasok.Add5 AS Pem_Add5,

       tbbarang.Kode AS KodeBarang, tbbarang.Nama AS NamaBarang, tbbarang.* 
  
FROM
(
       (SELECT tbitem.KodeBarang, tbt.KodePemasok,
               IFNULL(SUM(tbitem.HargaBeliNET),0) AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4  
        FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FB' 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePemasok,
              -IFNULL(SUM(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)),0) AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4 
        FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN#'
          AND tbt.TglForm>'#BLNTHN-1#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePemasok, 
               0 AS Value, IFNULL(SUM(tbitem.HargaBeliNET),0) AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4 
        FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FB' 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePemasok,
              0 AS Value, -IFNULL(SUM(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)),0) AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4  
        FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-1#'
          AND tbt.TglForm>'#BLNTHN-2#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePemasok,
               0 AS Value, 0 AS ValueMin1, IFNULL(SUM(tbitem.HargaBeliNET),0) AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4   
        FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FB' 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePemasok, 
              0 AS Value, 0 AS ValueMin1, -IFNULL(SUM(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)),0) AS ValueMin2, 0 AS ValueMin3, 0 AS ValueMin4   
        FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-2#'
          AND tbt.TglForm>'#BLNTHN-3#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePemasok,
               0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, IFNULL(SUM(tbitem.HargaBeliNET),0) AS ValueMin3, 0 AS ValueMin4 
        FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FB' 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePemasok,
              0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, -IFNULL(SUM(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)),0) AS ValueMin3, 0 AS ValueMin4 
        FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-3#'
          AND tbt.TglForm>'#BLNTHN-4#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang)
       UNION ALL 
       (SELECT tbitem.KodeBarang, tbt.KodePemasok,
               0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, IFNULL(SUM(tbitem.HargaBeliNET),0) AS ValueMin4 
        FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TipeForm='FB' 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePemasok,
              0 AS Value, 0 AS ValueMin1, 0 AS ValueMin2, 0 AS ValueMin3, -IFNULL(SUM(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)),0) AS ValueMin4 
        FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.KodeMU='#KODE1#' 
          AND tbt.TglForm<='#BLNTHN-4#'
          AND tbt.TglForm>'#BLNTHN-5#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang)
) AS ttt, tbpemasok, tbbarang 
WHERE ttt.KodePemasok=tbpemasok.Kode
  AND ttt.KodeBarang=tbbarang.Kode 
  AND (Value+ValueMin1+ValueMin2+ValueMin3+ValueMin4)<>0
GROUP BY ttt.KodePemasok, ttt.KodeBarang 