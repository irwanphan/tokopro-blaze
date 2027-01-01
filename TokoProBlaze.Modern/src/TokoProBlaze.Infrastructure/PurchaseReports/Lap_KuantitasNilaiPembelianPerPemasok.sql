SELECT SUM(Nilai) AS Nilai,
IFNULL(SUM(QtyK),0) QtyK,
       QTY_FORMAT(KodeBarang,SUM(QtyK),NULL,' ',',') AS Qty, ttt.*, tbmu.Kode AS KodeMU, 
       tbbarang.*, tbpemasok.*, tbbarang.Nama AS NamaBarang,
       tbbarang.Add1 AS Brg_Add1, tbpemasok.Add1 AS Pem_Add1,
       tbbarang.Add2 AS Brg_Add2, tbpemasok.Add2 AS Pem_Add2,
       tbbarang.Add3 AS Brg_Add3, tbpemasok.Add3 AS Pem_Add3,
       tbbarang.Add4 AS Brg_Add4, tbpemasok.Add4 AS Pem_Add4,
       tbbarang.Add5 AS Brg_Add5, tbpemasok.Add5 AS Pem_Add5, 

       tbpemasok.Nama AS NamaPemasok 

FROM
(
       (SELECT tbitem.KodeBarang, tbt.KodePemasok, tbt.KodeMU, 
               IFNULL(SUM(tbitem.QtyK),0) AS QtyK, IFNULL(SUM(tbitem.HargaBeliNET),0) AS Nilai, IFNULL(SUM(tbitem.JumlahHargaNET),0) AS JumlahHargaNET 
        FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FB' 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang, tbt.KodeMU)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePemasok, tbt.KodeMU, 
               -IFNULL(SUM(tbitem.QtyK),0) AS QtyK, -IFNULL(SUM((tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100))),0) AS Nilai, -IFNULL(SUM(tbitem.JumlahHargaNET),0) AS JumlahHargaNET 
 
        FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem  
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#' 
#CABANG# 
        GROUP BY tbt.KodePemasok, tbitem.KodeBarang, tbt.KodeMU)
) AS ttt, tbpemasok, tbbarang, tbmu   
WHERE ttt.KodePemasok=tbpemasok.Kode
  AND ttt.KodeBarang=tbbarang.Kode 
  AND ttt.KodeMU=tbmu.Kode 
GROUP BY ttt.KodePemasok, ttt.KodeBarang, ttt.KodeMU 