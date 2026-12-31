SELECT 
   '#TGLDARI#' Tanggal,
   QtyK+'' AS QtyK, 
   tbl.*,
   QTY_FORMAT(Kode,QtyK,NULL,' ',',') AS QtyMinus 

FROM 
(
 SELECT tbbarang.*,
        tbbarang.Add1 AS Brg_Add1,
        tbbarang.Add2 AS Brg_Add2,
        tbbarang.Add3 AS Brg_Add3,
        tbbarang.Add4 AS Brg_Add4,
        tbbarang.Add5 AS Brg_Add5,

	  ttt.QtyR QtyK,
	  tt00.bAda, 

        IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1) AS Q1

FROM tbbarang, 
     (SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR 
      FROM (	
	    (SELECT KodeBarang, QtyAwal QtyR, QtyAwal QtyT FROM tbqty WHERE '#STARTINGPERIOD#'<='#TGLDARI#') 
	     UNION ALL 
     	    (SELECT KodeBarang, QtyR, QtyT FROM tbfakturbeli tbt, tbfakturbeli_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#' AND tbitem.QtyR<>0)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbfakturjual tbt, tbfakturjual_item tbitem WHERE tbt.TipeForm='FJ' AND tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#' AND tbt.Catatan<>'PENDING' AND tbitem.QtyR<>0)
  	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbitemused tbt, tbitemused_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbkirimbarang tbt, tbkirimbarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbkonsinyasi tbt, tbkonsinyasi_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, -QtyR, -QtyT FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbkoreksistok tbt, tbkoreksistok_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbrepacking tbt, tbrepacking_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbreturbeli tbt, tbreturbeli_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbreturjual tbt, tbreturjual_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#' AND tbt.Catatan<>'PENDING')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbreturkonsinyasi tbt, tbreturkonsinyasi_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbsampelproduk tbt, tbsampelproduk_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbterimabarang tbt, tbterimabarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbtukarbarang tbt, tbtukarbarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbtukarpoin tbt WHERE tbt.TglForm<='#TGLDARI#')
	) tt0 
	GROUP BY KodeBarang 
     ) ttt,

     (SELECT KodeBarang, COUNT(KodeBarang) bAda 
      FROM (	
	    (SELECT KodeBarang FROM tbqty WHERE '#STARTINGPERIOD#'='#TGLDARI#') 
	     UNION ALL 
     	    (SELECT KodeBarang FROM tbfakturbeli tbt, tbfakturbeli_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#' AND tbitem.QtyR<>0)
	     UNION ALL 
	    (SELECT KodeBarang FROM tbfakturjual tbt, tbfakturjual_item tbitem WHERE tbt.TipeForm='FJ' AND tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#' AND tbt.Catatan<>'PENDING'  AND tbitem.QtyR<>0)
  	     UNION ALL 
	    (SELECT KodeBarang FROM tbitemused tbt, tbitemused_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbkirimbarang tbt, tbkirimbarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbkonsinyasi tbt, tbkonsinyasi_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbkoreksistok tbt, tbkoreksistok_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbrepacking tbt, tbrepacking_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbreturbeli tbt, tbreturbeli_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbreturjual tbt, tbreturjual_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#' AND tbt.Catatan<>'PENDING')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbreturkonsinyasi tbt, tbreturkonsinyasi_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbsampelproduk tbt, tbsampelproduk_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbterimabarang tbt, tbterimabarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbtukarbarang tbt, tbtukarbarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm='#TGLDARI#')
	     UNION ALL 
	    (SELECT KodeBarang FROM tbtukarpoin tbt WHERE tbt.TglForm='#TGLDARI#')
	) tt0 
	GROUP BY KodeBarang 
     ) tt00 

WHERE tbbarang.KodeTipeBarang='BRG'
  AND tbbarang.Kode=ttt.KodeBarang 
  AND tbbarang.Kode=tt00.KodeBarang 
GROUP BY tbbarang.Kode 
) AS tbl 
WHERE QtyK<0 AND bAda>0  
ORDER BY tbl.Kode;