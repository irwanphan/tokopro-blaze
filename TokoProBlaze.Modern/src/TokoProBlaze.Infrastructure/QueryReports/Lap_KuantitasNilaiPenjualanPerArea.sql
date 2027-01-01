SELECT IF(TingkatPromo='2',CONCAT('BONUS: ',tbbarang.Nama),tbbarang.Nama) AS NamaBarang,
	 IF(TingkatPromo='2','BONUS','') AS Bonus,
IFNULL(SUM(QtyK),0) QtyK,
	 SUM(Nilai) AS Nilai,
       QTY_FORMAT(KodeBarang,SUM(QtyK),NULL,' ',',') AS Qty, ttt.*, tbmu.Kode AS KodeMU, 
       tbbarang.*, tbpelanggan.*, tbbarang.Nama AS NamaBarang, tbareapelanggan.Nama AS NamaAreaPelanggan, 
       tbbarang.Add1 AS Brg_Add1, 
       tbbarang.Add2 AS Brg_Add2, 
       tbbarang.Add3 AS Brg_Add3, 
       tbbarang.Add4 AS Brg_Add4, 
       tbbarang.Add5 AS Brg_Add5, 

       (SELECT tbpemasok.Nama FROM tbpemasok WHERE tbpemasok.Kode=tbbarang.KodePemasok) AS NamaPemasok,
       tbpelanggan.Nama AS NamaPelanggan 

FROM
(
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeMU, '0' TingkatPromo,
               IFNULL(SUM(tbitem.QtyK),0) AS QtyK, IFNULL(SUM(tbitem.HargaJualDPP),0) AS Nilai, IFNULL(SUM(tbitem.JumlahHargaNET),0) AS JumlahHargaNET 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem, tbpelanggan 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#' 
          AND tbitem.KodePelanggan=tbpelanggan.Kode 
	    AND tbitem.KodePaket IS NULL
	    AND tbitem.TingkatPromo<>'2' 
#CABANG# 
        GROUP BY tbpelanggan.KodeAreaPelanggan, tbitem.KodeBarang, TingkatPromo, tbt.KodeMU)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeMU, '2' TingkatPromo,
               IFNULL(SUM(tbitem.QtyK),0) AS QtyK, IFNULL(SUM(tbitem.HargaJualDPP),0) AS Nilai, IFNULL(SUM(tbitem.JumlahHargaNET),0) AS JumlahHargaNET 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem, tbpelanggan 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#' 
          AND tbitem.KodePelanggan=tbpelanggan.Kode 
	    AND tbitem.KodePaket IS NULL
	    AND tbitem.TingkatPromo='2' 
#CABANG# 
        GROUP BY tbpelanggan.KodeAreaPelanggan, tbitem.KodeBarang, TingkatPromo, tbt.KodeMU)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeMU, '0' TingkatPromo,
               -IFNULL(SUM(tbitem.QtyK),0) AS QtyK, -IFNULL(SUM(tbitem.HargaJualDPP),0) AS Nilai, -IFNULL(SUM(tbitem.JumlahHargaNET),0) AS JumlahHargaNET 
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem, tbpelanggan  
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL  
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#'
          AND tbt.KodePelanggan=tbpelanggan.Kode 
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbpelanggan.KodeAreaPelanggan, tbitem.KodeBarang, TingkatPromo, tbt.KodeMU)
) AS ttt, tbpelanggan LEFT JOIN tbareapelanggan ON tbpelanggan.KodeAreaPelanggan=tbareapelanggan.Kode, tbbarang, tbmu  
WHERE ttt.KodePelanggan=tbpelanggan.Kode
  AND ttt.KodeBarang=tbbarang.Kode 
  AND ttt.KodeMU=tbmu.Kode 
GROUP BY tbpelanggan.KodeAreaPelanggan, ttt.KodeBarang, ttt.TingkatPromo, ttt.KodeMU