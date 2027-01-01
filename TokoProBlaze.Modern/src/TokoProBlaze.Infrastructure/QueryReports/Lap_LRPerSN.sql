SET @NoItem:=0, @lrNoForm:='', @HargaSatuan:=0.0000, @Diskon:='', @DiskonRp:=0.0000, @DiskonRp2:=0.0000;

SELECT KodeItem AS KodeBarang, 
       (IFNULL(NilaiItem,0)*IF(TipeForm='RJ',-1,1)) AS NilaiItem, 
       (IFNULL(NilaiItem-((HargaBeli-PriceDrop)),0))/SUM(IFNULL(NilaiItem,0))*100*IF(TipeForm='RJ',-1,1) AS Margin, 
       ((IFNULL(NilaiItem,0)-IFNULL(((HargaBeli-PriceDrop)),0))*IF(TipeForm='RJ',-1,1)) AS LabaKotor, 

       IFNULL((JumlahHarga),0) AS JumlahHarga,
       (IFNULL(DPP,0)*IF(TipeForm='RJ',-1,1)) AS DPP, 

	 tbbarang.Nama AS NamaBarang, tbbarang.KodeTipeBarang, tbbarang.KodeDivisi, tbbarang.KodeMerk, tbbarang.KodeGrup, tbbarang.RumusanSatuan, tbbarang.Ukuran, 
       tbbarang.Add1 AS Brg_Add1, tbbarang.Add2 AS Brg_Add2, tbbarang.Add3 AS Brg_Add3, tbbarang.Add4 AS Brg_Add4, tbbarang.Add5 AS Brg_Add5, 
       tbbarang.KodePemasok, (SELECT tbpemasok.Nama FROM tbpemasok WHERE tbpemasok.Kode=tbbarang.KodePemasok) AS NamaPemasok,
	 
       ttt.* 
FROM (

(SELECT 'FJ' AS TipeForm, IF(tbitem.KodePaket IS NULL,tbitem.KodeBarang,tbitem.KodePaket) KodeItem, tbitem.KodeBarang, 
	  IF(@lrNoForm<>tbitem.NoForm,@NoItem:=0,0),
	  IF(@lrNoForm<>tbitem.NoForm,@lrNoForm:=tbitem.NoForm,''),
	  IF(tbitem.KodePaket IS NOT NULL,@NoItem,@NoItem:=@NoItem+1) NoItem,
	  IF(tbitem.KodePaket IS NOT NULL,@HargaSatuan,@HargaSatuan:=tbitem.HargaSatuan) HargaSatuan,
	  IF(tbitem.KodePaket IS NOT NULL,@Diskon,@Diskon:=tbitem.Diskon) Diskon,
	  IF(tbitem.KodePaket IS NOT NULL,@DiskonRp,@DiskonRp:=tbitem.DiskonRp) DiskonRp,
	  IF(tbitem.KodePaket IS NOT NULL,@DiskonRp2,@DiskonRp2:=tbitem.DiskonRp2) DiskonRp2,

tbitem.KodePromo, tbitem.DiscPromo, 

	  tbitem.NoForm, tbt.TglForm, tbitem.Qty, tbitem.Satuan, IF(tbitem.KodePaket IS NULL,tbitem.QtyK,0) QtyK, 
	  tbitem.JumlahHarga, 
        (tbitem.JumlahHargaNET/tbitem.QtyK)*tbt.KursMU AS NilaiItem, 
        (tbitem.HargaJualDPP/tbitem.QtyK)*tbt.KursMU AS DPP, 

	tbSN.NoFormFB, tbSN.NoFormDN, 
	tbSN.SN, tbSN.HargaBeli, IFNULL(tbSN.PriceDrop,0) PriceDrop 


FROM 
	(SELECT snFJ.SN, snFJ.NoForm, snFJ.KodeBarang, snFJ.NoItem, itemFB.NoForm NoFormFB, itemFB.JumlahHargaNET/itemFB.QtyK HargaBeli, NoFormDN, PriceDrop  
	 FROM tbsn 

		LEFT JOIN tbfakturbeli_item itemFB ON tbsn.KodeBarang=itemFB.KodeBarang AND tbsn.NoForm=itemFB.NoForm AND tbsn.NoItem=itemFB.NoItem

		LEFT JOIN (SELECT tbsn.SN, tbsn.DN_NoFB, itemDN.KodeBarang, 
			 		GROUP_CONCAT(itemDN.NoForm SEPARATOR ', ') NoFormDN, IFNULL(SUM(itemDN.JumlahHargaNET/itemDN.QtyK),0) PriceDrop 
								FROM tbsn, tbfakturbeli_item itemDN 
								WHERE tbsn.TipeForm='DN' 
							        AND tbsn.KodeBarang=itemDN.KodeBarang 
	   							  AND tbsn.NoForm=itemDN.NoForm 
	   							  AND tbsn.NoItem=itemDN.NoItem 
							      GROUP BY tbsn.SN, tbsn.KodeBarang  
							     ) tbDN ON tbDN.DN_NoFB=itemFB.NoForm AND tbDN.KodeBarang=itemFB.KodeBarang AND tbsn.SN=tbDN.SN 

		,(SELECT * FROM tbsn WHERE TglForm>='#TGLDARI#' AND TglForm<='#TGLSAMPAI#' AND TipeForm='FJ') snFJ

	 WHERE tbsn.TipeForm='FB' 
	   AND tbsn.SN=snFJ.SN 
	 GROUP BY snFJ.SN, SNFJ.KodeBarang  
	) tbSN

	LEFT JOIN 
	(tbfakturjual AS tbt LEFT JOIN tbfakturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm)
	ON tbSN.NoForm=tbt.NoForm AND tbSN.KodeBarang=tbitem.KodeBarang AND tbSN.NoItem=tbitem.NoItem

 	,(SELECT @NoItem:=0.0, @lrNoForm:='', @HargaSatuan:=0.0000, @Diskon:='', @DiskonRp:=0.0000, @DiskonRp2:=0.0000) tmp  
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.TipeForm='FJ'
  AND tbt.bPiutangAwal='0' 
#CABANG# 
GROUP BY tbsn.SN, tbitem.NoForm, tbitem.KodeBarang, tbitem.NoItem)

UNION ALL 

(SELECT 'RJ' AS TipeForm, IF(tbitem.KodePaket IS NULL,tbitem.KodeBarang,tbitem.KodePaket) KodeItem, tbitem.KodeBarang, 
	  IF(@lrNoForm<>tbitem.NoForm,@NoItem:=0,0),
	  IF(@lrNoForm<>tbitem.NoForm,@lrNoForm:=tbitem.NoForm,''),
	  IF(tbitem.KodePaket IS NOT NULL,@NoItem,@NoItem:=@NoItem+1) NoItem,
	  IF(tbitem.KodePaket IS NOT NULL,@HargaSatuan,@HargaSatuan:=tbitem.HargaSatuan) HargaSatuan,
	  IF(tbitem.KodePaket IS NOT NULL,@Diskon,@Diskon:=tbitem.Diskon) Diskon,
	  IF(tbitem.KodePaket IS NOT NULL,@DiskonRp,@DiskonRp:=tbitem.DiskonRp) DiskonRp,
	  IF(tbitem.KodePaket IS NOT NULL,@DiskonRp2,@DiskonRp2:=tbitem.DiskonRp2) DiskonRp2,

'' KodePromo, '' DiscPromo, 

  	  tbitem.NoForm, tbt.TglForm, tbitem.Qty, tbitem.Satuan, IF(tbitem.KodePaket IS NULL,-tbitem.QtyK,0) QtyK, 
	  -tbitem.JumlahHarga, 
        (tbitem.JumlahHargaNET/tbitem.QtyK)*tbt.KursMU AS NilaiItem, 
        (tbitem.HargaJualDPP/tbitem.QtyK)*tbt.KursMU AS DPP, 

	tbSN.NoFormFB, tbSN.NoFormDN, 
	tbSN.SN, tbSN.HargaBeli, IFNULL(tbSN.PriceDrop,0) PriceDrop 


FROM (tbreturjual AS tbt LEFT JOIN tbreturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm)

	LEFT JOIN 
	(SELECT snFJ.SN, snFJ.NoForm, snFJ.KodeBarang, snFJ.NoItem, itemFB.NoForm NoFormFB, itemFB.JumlahHargaNET/itemFB.QtyK HargaBeli, NoFormDN, PriceDrop  
	 FROM tbsn 

		LEFT JOIN tbfakturbeli_item itemFB ON tbsn.KodeBarang=itemFB.KodeBarang AND tbsn.NoForm=itemFB.NoForm AND tbsn.NoItem=itemFB.NoItem

		LEFT JOIN (SELECT tbsn.SN, tbsn.DN_NoFB, itemDN.KodeBarang, 
					GROUP_CONCAT(itemDN.NoForm SEPARATOR ', ') NoFormDN, IFNULL(SUM(itemDN.JumlahHargaNET/itemDN.QtyK),0) PriceDrop 
								FROM tbsn, tbfakturbeli_item itemDN 
								WHERE tbsn.TipeForm='DN' 
							        AND tbsn.KodeBarang=itemDN.KodeBarang 
	   							  AND tbsn.NoForm=itemDN.NoForm 
	   							  AND tbsn.NoItem=itemDN.NoItem 
							      GROUP BY tbsn.SN, tbsn.KodeBarang  
							     ) tbDN ON tbDN.DN_NoFB=itemFB.NoForm AND tbDN.KodeBarang=itemFB.KodeBarang AND tbsn.SN=tbDN.SN 

		,(SELECT * FROM tbsn WHERE TglForm>='#TGLDARI#' AND TglForm<='#TGLSAMPAI#' AND TipeForm='RJ') snFJ

	 WHERE tbsn.TipeForm='FB' 
	   AND tbsn.SN=snFJ.SN 
	 GROUP BY snFJ.SN, SNFJ.KodeBarang  
	) tbSN
	ON tbSN.NoForm=tbt.NoForm AND tbSN.KodeBarang=tbitem.KodeBarang AND tbSN.NoItem=tbitem.NoItem

	,(SELECT @NoItem:=0.0, @lrNoForm:='', @HargaSatuan:=0.0000, @Diskon:='', @DiskonRp:=0.0000, @DiskonRp2:=0.0000) tmp  
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.KB_Teretur IS NULL 
#CABANG# 
GROUP BY tbsn.SN, tbitem.NoForm, tbitem.KodeBarang, tbitem.NoItem)

) AS ttt, tbbarang 
WHERE ttt.KodeItem=tbbarang.Kode  
GROUP BY TipeForm, NoForm, KodeItem, NoItem, SN   
ORDER BY KodeItem ASC, NoForm ASC, TglForm ASC, NoItem ASC;