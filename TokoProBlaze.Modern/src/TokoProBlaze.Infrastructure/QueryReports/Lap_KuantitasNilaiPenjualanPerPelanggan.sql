SELECT IF(TingkatPromo='2',CONCAT('BONUS: ',tbbarang.Nama),tbbarang.Nama) AS NamaBarang,
	 IF(TingkatPromo='2','BONUS','') AS Bonus,
IFNULL(SUM(QtyK),0) QtyK,
IFNULL(SUM(QtyJualK),0) QtyJualK,
IFNULL(SUM(QtyReturK),0) QtyReturK,
	 SUM(Nilai) AS Nilai,
       QTY_FORMAT(KodeBarang,SUM(QtyK),NULL,' ',',') AS Qty, ttt.*, tbmu.Kode AS KodeMU, 
QTY_FORMAT(KodeBarang,SUM(QtyJualK),NULL,' ',',') AS QtyJual,
QTY_FORMAT(KodeBarang,SUM(QtyReturK),NULL,' ',',') AS QtyRetur,
       tbbarang.*, tbpelanggan.*, tbbarang.Nama AS NamaBarang,
       tbbarang.Add1 AS Brg_Add1, tbpelanggan.Add1 AS Pel_Add1,
       tbbarang.Add2 AS Brg_Add2, tbpelanggan.Add2 AS Pel_Add2,
       tbbarang.Add3 AS Brg_Add3, tbpelanggan.Add3 AS Pel_Add3,
       tbbarang.Add4 AS Brg_Add4, tbpelanggan.Add4 AS Pel_Add4,
       tbbarang.Add5 AS Brg_Add5, tbpelanggan.Add5 AS Pel_Add5, 

       IFNULL(tbpemasok.Nama,'') AS NamaPemasok,
       IFNULL(tbsalesman.Nama,'') AS NamaSalesman,
       tbpelanggan.Nama AS NamaPelanggan, REPLACE(tbpelanggan.Alamat,'\r\n',', ') AS AlamatPelanggan  

FROM
(
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, tbt.KodeMU, '0' TingkatPromo,  
               IFNULL(SUM(tbitem.QtyK),0) AS QtyK, IFNULL(SUM(tbitem.HargaJualDPP),0) AS Nilai, IFNULL(SUM(tbitem.JumlahHargaNET),0) AS JumlahHargaNET,
               IFNULL(SUM(tbitem.QtyK),0) AS QtyJualK, 0 QtyReturK 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#' 
	    AND tbitem.KodePaket IS NULL
	    AND tbitem.TingkatPromo<>'2' 
#CABANG#  
        GROUP BY tbitem.KodePelanggan, tbt.KodeSalesman, tbitem.KodeBarang, TingkatPromo, tbt.KodeMU)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbitem.KodePelanggan, tbt.KodeSalesman, tbt.KodeMU, '2' TingkatPromo,  
               IFNULL(SUM(tbitem.QtyK),0) AS QtyK, IFNULL(SUM(tbitem.HargaJualDPP),0) AS Nilai, IFNULL(SUM(tbitem.JumlahHargaNET),0) AS JumlahHargaNET,
               0 QtyJualK, 0 QtyReturK 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#' 
	    AND tbitem.KodePaket IS NULL
	    AND tbitem.TingkatPromo='2' 
#CABANG# 
        GROUP BY tbitem.KodePelanggan, tbt.KodeSalesman, tbitem.KodeBarang, TingkatPromo, tbt.KodeMU)
       UNION ALL
       (SELECT tbitem.KodeBarang, tbt.KodePelanggan, tbt.KodeSalesman, tbt.KodeMU, '0' TingkatPromo, 
               -IFNULL(SUM(tbitem.QtyK),0) AS QtyK, -IFNULL(SUM(tbitem.HargaJualDPP),0) AS Nilai, -IFNULL(SUM(tbitem.JumlahHargaNET),0) AS JumlahHargaNET,
		   0 QtyJualK, -IFNULL(SUM(tbitem.QtyK),0) AS QtyReturK
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#'
	    AND tbitem.KodePaket IS NULL 
#CABANG# 
        GROUP BY tbt.KodePelanggan, tbt.KodeSalesman, tbitem.KodeBarang, TingkatPromo, tbt.KodeMU)
) AS ttt LEFT JOIN tbsalesman ON ttt.KodeSalesman=tbsalesman.Kode, tbpelanggan, tbbarang LEFT JOIN tbpemasok ON tbbarang.KodePemasok=tbpemasok.Kode, tbmu  
WHERE ttt.KodePelanggan=tbpelanggan.Kode
  AND ttt.KodeBarang=tbbarang.Kode 
  AND ttt.KodeMU=tbmu.Kode 
GROUP BY ttt.KodePelanggan, ttt.KodeSalesman, ttt.KodeBarang, ttt.TingkatPromo, ttt.KodeMU