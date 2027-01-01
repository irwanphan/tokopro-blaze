SELECT IF(TingkatPromo='2',CONCAT('BONUS: ',tbbarang.Nama),tbbarang.Nama) AS NamaBarang,
	 IF(TingkatPromo='2','BONUS','') AS Bonus,
IFNULL(SUM(QtyK),0) QtyK,
	 SUM(JumlahHargaNET) AS JumlahHargaNET,
	 SUM(Nilai) AS Nilai,
       QTY_FORMAT(KodeBarang,SUM(QtyK),NULL,' ',',') AS Qty, ttt.*, 
       tbbarang.*, tbsalesman.Kode AS KodeSalesman, tbbarang.Nama AS NamaBarang,
       tbbarang.Add1 AS Brg_Add1, 
       tbbarang.Add2 AS Brg_Add2, 
       tbbarang.Add3 AS Brg_Add3, 
       tbbarang.Add4 AS Brg_Add4, 
       tbbarang.Add5 AS Brg_Add5, 

       (SELECT tbpemasok.Nama FROM tbpemasok WHERE tbpemasok.Kode=tbbarang.KodePemasok) AS NamaPemasok,
       tbsalesman.Nama AS NamaSalesman 
FROM
(
       (SELECT tbbarang.Kode AS KodeBarang, tbsalesman.Kode AS KodeSalesman, tbt.KodeMU, IFNULL(SUM(tbitem.QtyK),0) AS QtyK, '0' TingkatPromo,
               IFNULL(SUM(tbitem.JumlahHargaNET),0) AS JumlahHargaNET,
               IFNULL(SUM(tbitem.HargaJualDPP),0) AS Nilai
        FROM (tbfakturjual AS tbt LEFT JOIN tbfakturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm AND tbitem.KodePaket IS NULL)
             LEFT JOIN tbbarang ON tbitem.KodeBarang=tbbarang.Kode 
             LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode 
        WHERE tbt.TipeForm='FJ' 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#' 
	    AND tbitem.TingkatPromo<>'2' 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang, TingkatPromo, tbt.KodeMU)
       UNION ALL
       (SELECT tbbarang.Kode AS KodeBarang, tbsalesman.Kode AS KodeSalesman, tbt.KodeMU, IFNULL(SUM(tbitem.QtyK),0) AS QtyK, '2' TingkatPromo,
               IFNULL(SUM(tbitem.JumlahHargaNET),0) AS JumlahHargaNET,
               IFNULL(SUM(tbitem.HargaJualDPP),0) AS Nilai
        FROM (tbfakturjual AS tbt LEFT JOIN tbfakturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm AND tbitem.KodePaket IS NULL)
             LEFT JOIN tbbarang ON tbitem.KodeBarang=tbbarang.Kode 
             LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode 
        WHERE tbt.TipeForm='FJ' 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#' 
	    AND tbitem.TingkatPromo='2' 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang, TingkatPromo, tbt.KodeMU)
       UNION ALL 
       (SELECT tbbarang.Kode AS KodeBarang, tbsalesman.Kode AS KodeSalesman, tbt.KodeMU, -IFNULL(SUM(tbitem.QtyK),0) AS QtyK, '0' TingkatPromo,
              -IFNULL(SUM(tbitem.JumlahHargaNET),0) AS JumlahHargaNET,
              -IFNULL(SUM(tbitem.HargaJualDPP),0) AS Nilai 
        FROM (tbreturjual AS tbt LEFT JOIN tbreturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm AND tbitem.KodePaket IS NULL)
             LEFT JOIN tbbarang ON tbitem.KodeBarang=tbbarang.Kode 
             LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode 
        WHERE tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#'
	    AND tbt.KB_Teretur IS NULL 
#CABANG# 
        GROUP BY tbt.KodeSalesman, tbitem.KodeBarang, TingkatPromo, tbt.KodeMU)
) AS ttt LEFT JOIN tbbarang ON ttt.KodeBarang=tbbarang.Kode
         LEFT JOIN tbmu ON ttt.KodeMU=tbmu.Kode 
         LEFT JOIN tbsalesman ON ttt.KodeSalesman=tbsalesman.Kode 
GROUP BY ttt.KodeSalesman, ttt.KodeBarang, TingkatPromo, ttt.KodeMU  