SELECT IF(TingkatPromo='2',CONCAT('BONUS: ',NamaBarang),NamaBarang) AS Nama,
	 IF(TingkatPromo='2','BONUS','') AS Bonus,

	 tb0.*,
       tbpemasok.Nama AS NamaPemasok,
       QTY_FORMAT(KodeBarang,QtyK,NULL,' ',',') AS Qty,

   IF(QtyBagi1<>0,TRUNCATE(QtyK/QtyBagi1,0),QtyK) Qty_1, 
   IF(QtyBagi2<>0,TRUNCATE((QtyK MOD QtyBagi1)/QtyBagi2,0),QtyK MOD QtyBagi1) Qty_2,
   IF(QtyBagi3<>0,TRUNCATE(((QtyK MOD QtyBagi1) MOD QtyBagi2)/QtyBagi3,0),(QtyK MOD QtyBagi1) MOD QtyBagi2) Qty_3,
   IF(QtyBagi3<>0,((QtyK MOD QtyBagi1) MOD QtyBagi2) MOD QtyBagi3,NULL) Qty_4 

FROM
(
 SELECT tbbarang.Kode AS KodeBarang, tbbarang.Nama AS NamaBarang, 

	 tbbarang.Add1 AS Brg_Add1, 
	 tbbarang.Add2 AS Brg_Add2, 
	 tbbarang.Add3 AS Brg_Add3, 
	 tbbarang.Add4 AS Brg_Add4, 
	 tbbarang.Add5 AS Brg_Add5, 

tbbarang.*, tbmu.Kode AS KodeMU, tb1.QtyK, tb1.Nilai, tb1.JumlahHargaNET, TingkatPromo  

 FROM tbbarang, tbmu,
	(SELECT KodeBarang, KodeMU, IFNULL(SUM(QtyK),0) QtyK, IFNULL(SUM(Nilai),0) Nilai, IFNULL(SUM(JumlahHargaNET),0) JumlahHargaNET, TingkatPromo  
	 FROM (
       (SELECT KodeBarang, KodeMU, QtyK, tbitem.HargaJualDPP Nilai, tbitem.JumlahHargaNET, '0' TingkatPromo 
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#'
	    AND tbitem.KodePaket IS NULL 
	    AND tbitem.TingkatPromo<>'2' 
#CABANG#) 
	  UNION ALL 
       (SELECT KodeBarang, KodeMU, QtyK, tbitem.HargaJualDPP Nilai, tbitem.JumlahHargaNET, '2' TingkatPromo  
        FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FJ' 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#'
	    AND tbitem.KodePaket IS NULL 
	    AND tbitem.TingkatPromo='2' 
#CABANG#) 
	  UNION ALL 
	 (SELECT KodeBarang, KodeMU, -QtyK, -tbitem.HargaJualDPP Nilai, -tbitem.JumlahHargaNET JumlahHargaNET, '0' TingkatPromo  
        FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.KB_Teretur IS NULL 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#'
 	    AND tbitem.KodePaket IS NULL 
#CABANG#)) tb1x
	GROUP BY KodeBarang, TingkatPromo, KodeMU) AS tb1  

 WHERE tbbarang.Kode=tb1.KodeBarang 
   AND tbmu.Kode=tb1.KodeMU 
 HAVING QtyK<>0 OR Nilai<>0 
) AS tb0 
LEFT JOIN tbpemasok ON tb0.KodePemasok=tbpemasok.Kode 