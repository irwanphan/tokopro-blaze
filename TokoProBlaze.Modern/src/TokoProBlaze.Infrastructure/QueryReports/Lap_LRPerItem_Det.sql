SET @NoItem:=0, @lrNoForm:='', @HargaSatuan:=0.0000, @Diskon:='', @DiskonRp:=0.0000, @DiskonRp2:=0.0000;

SELECT KodeItem AS KodeBarang, 
	 QTY_FORMAT(KodeItem,SUM(QtyK),NULL,' ',',') AS Qty,
       IFNULL(SUM(JumlahHarga),0) AS JumlahHarga,
       SUM(IFNULL(NilaiItem,0)*IF(TipeForm='RJ',-1,1)) AS NilaiItem, 
       SUM(IFNULL(HPP_VI,0)*IF(TipeForm='RJ',-1,1)) AS HPP_VI, 
       SUM((IFNULL(NilaiItem,0)-IFNULL(HPP_VI,0))*IF(TipeForm='RJ',-1,1)) AS LabaKotor, 
       SUM(IFNULL(DPP,0)*IF(TipeForm='RJ',-1,1)) AS DPP, 

       SUM(HPP_I*IF(TipeForm='RJ',-1,1)) AS HPP, 
       SUM((IFNULL(DPP,0)-IFNULL(HPP_I,0))*IF(TipeForm='RJ',-1,1)) AS LR, 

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

	  tbitem.NoForm, tbt.TglForm, tbitem.Qty, tbitem.Satuan, IF(tbitem.KodePaket IS NULL,tbitem.QtyK,0) QtyK, 
	  tbitem.JumlahHarga, 
        (tbitem.JumlahHargaNET)*tbt.KursMU AS NilaiItem, 
        (tbitem.HargaJualDPP)*tbt.KursMU AS DPP, 

	 MAX(tHPP.TglForm),
       tbitem.QtyK*(tHPP.HPPK) AS HPP_I,
       tbitem.QtyK*(tHPP.AvgHargaBeliK+tHPP.FBKK) AS HPP_VI 

FROM (tbfakturjual AS tbt LEFT JOIN tbfakturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm)
	LEFT JOIN 
	(SELECT * FROM (
		(SELECT CAST('1900-01-01' AS DATE) AS TglForm, CONCAT('0','') NoForm, KodeBarang, HPPK, FBKK, AvgHargaBeliK FROM tbqty GROUP BY KodeBarang) 
		UNION ALL 
		(SELECT t1.TglForm, CONCAT('9',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='FB' AND t1.NoForm=t2.NoForm AND (t1.TipeKirim='I' OR t1.TipeKirim='A') AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL) AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#') 
		UNION ALL 
		(SELECT t1.TglForm, CONCAT('8',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbterimabarang t1, tbterimabarang_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#') 
		UNION ALL 
		(SELECT t1.TglForm, CONCAT('7',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbrepacking t1, tbrepacking_item t2 WHERE t1.NoForm=t2.NoForm AND t2.QtyT>0 AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#')  
		UNION ALL 
		(SELECT t1.TglForm, CONCAT('6',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbkonsinyasi t1, tbkonsinyasi_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TipeKonsinyasi='S' AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#')
		UNION ALL 
		(SELECT t1.TglForm, CONCAT('1','') NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='DN' AND t1.TipePilih='PD' AND t1.NoForm=t2.NoForm AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#')
		[CABANG:UNION ALL 
		(SELECT t1.TglForm, CONCAT('5',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbmutasigudang t1, tbmutasigudang_item t2, tbgudang gDari, tbgudang WHERE t1.NoForm=t2.NoForm AND t2.QtyR>0 AND IFNULL(t2.HPPK,0)<>0 AND t1.KodeGudangDari=gDari.Kode AND t1.KodeGudangTuju=tbgudang.Kode AND IFNULL(gDari.KodeCabang,'')<>IFNULL(tbgudang.KodeCabang,'') AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#' #CABANG_GUDANG# #APPROVAL#)]
	) hpp0 
	ORDER BY TglForm DESC, NoForm DESC) tHPP 

	ON tbitem.KodeBarang=tHPP.KodeBarang AND tbt.TglForm>=tHPP.TglForm, 
	(SELECT @NoItem:=0.0, @lrNoForm:='', @HargaSatuan:=0.0000, @Diskon:='', @DiskonRp:=0.0000, @DiskonRp2:=0.0000) tmp  
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.TipeForm='FJ'
  AND tbt.bPiutangAwal='0' 
#CABANG# 
GROUP BY tbitem.NoForm, tbitem.KodeBarang, tbitem.NoItem)

UNION ALL 

(SELECT 'RJ' AS TipeForm, IF(tbitem.KodePaket IS NULL,tbitem.KodeBarang,tbitem.KodePaket) KodeItem, tbitem.KodeBarang, 
	  IF(@lrNoForm<>tbitem.NoForm,@NoItem:=0,0),
	  IF(@lrNoForm<>tbitem.NoForm,@lrNoForm:=tbitem.NoForm,''),
	  IF(tbitem.KodePaket IS NOT NULL,@NoItem,@NoItem:=@NoItem+1) NoItem,
	  IF(tbitem.KodePaket IS NOT NULL,@HargaSatuan,@HargaSatuan:=tbitem.HargaSatuan) HargaSatuan,
	  IF(tbitem.KodePaket IS NOT NULL,@Diskon,@Diskon:=tbitem.Diskon) Diskon,
	  IF(tbitem.KodePaket IS NOT NULL,@DiskonRp,@DiskonRp:=tbitem.DiskonRp) DiskonRp,
	  IF(tbitem.KodePaket IS NOT NULL,@DiskonRp2,@DiskonRp2:=tbitem.DiskonRp2) DiskonRp2,

  	  tbitem.NoForm, tbt.TglForm, tbitem.Qty, tbitem.Satuan, IF(tbitem.KodePaket IS NULL,-tbitem.QtyK,0) QtyK, 
	  -tbitem.JumlahHarga, 
        (tbitem.JumlahHargaNET)*tbt.KursMU AS NilaiItem, 
        (tbitem.HargaJualDPP)*tbt.KursMU AS DPP, 

	 MAX(tHPP.TglForm),
       tbitem.QtyK*(tHPP.HPPK) AS HPP_I,
       tbitem.QtyK*(tHPP.AvgHargaBeliK+tHPP.FBKK) AS HPP_VI 

FROM (tbreturjual AS tbt LEFT JOIN tbreturjual_item AS tbitem ON tbt.NoForm=tbitem.NoForm)
	LEFT JOIN 
	(SELECT * FROM (
		(SELECT CAST('1900-01-01' AS DATE) AS TglForm, CONCAT('0','') NoForm, KodeBarang, HPPK, FBKK, AvgHargaBeliK FROM tbqty GROUP BY KodeBarang) 
		UNION ALL 
		(SELECT t1.TglForm, CONCAT('9',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='FB' AND t1.NoForm=t2.NoForm AND (t1.TipeKirim='I' OR t1.TipeKirim='A') AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL) AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#') 
		UNION ALL 
		(SELECT t1.TglForm, CONCAT('8',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbterimabarang t1, tbterimabarang_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#') 
		UNION ALL 
		(SELECT t1.TglForm, CONCAT('7',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbrepacking t1, tbrepacking_item t2 WHERE t1.NoForm=t2.NoForm AND t2.QtyT>0 AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#')  
		UNION ALL 
		(SELECT t1.TglForm, CONCAT('6',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbkonsinyasi t1, tbkonsinyasi_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TipeKonsinyasi='S' AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#')
		UNION ALL 
		(SELECT t1.TglForm, CONCAT('1','') NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='DN' AND t1.TipePilih='PD' AND t1.NoForm=t2.NoForm AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#')
		[CABANG:UNION ALL 
		(SELECT t1.TglForm, CONCAT('5',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbmutasigudang t1, tbmutasigudang_item t2, tbgudang gDari, tbgudang WHERE t1.NoForm=t2.NoForm AND t2.QtyR>0 AND IFNULL(t2.HPPK,0)<>0 AND t1.KodeGudangDari=gDari.Kode AND t1.KodeGudangTuju=tbgudang.Kode AND IFNULL(gDari.KodeCabang,'')<>IFNULL(tbgudang.KodeCabang,'') AND t1.TglForm<='#TGLSAMPAI#' AND t1.TglForm>='#STARTINGPERIOD#' #CABANG_GUDANG# #APPROVAL#)]
	) hpp0 
	ORDER BY TglForm DESC, NoForm DESC) tHPP 

	ON tbitem.KodeBarang=tHPP.KodeBarang AND tbt.TglForm>=tHPP.TglForm, 
	(SELECT @NoItem:=0.0, @lrNoForm:='', @HargaSatuan:=0.0000, @Diskon:='', @DiskonRp:=0.0000, @DiskonRp2:=0.0000) tmp  
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.KB_Teretur IS NULL 
#CABANG# 
GROUP BY tbitem.NoForm, tbitem.KodeBarang, tbitem.NoItem)

) AS ttt, tbbarang 
WHERE ttt.KodeItem=tbbarang.Kode  
GROUP BY TipeForm, NoForm, KodeItem, NoItem  
ORDER BY KodeItem ASC, NoForm ASC, TglForm ASC, NoItem ASC;