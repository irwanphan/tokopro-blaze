SELECT tbbarang.Kode, tbbarang.Nama, tbbarang.KodeTipeBarang, tbbarang.KodeGrup, 
   tbbarang.Add1 AS Brg_Add1,
   tbbarang.Add2 AS Brg_Add2,
   tbbarang.Add3 AS Brg_Add3,
   tbbarang.Add4 AS Brg_Add4,
   tbbarang.Add5 AS Brg_Add5,
       QTY_FORMAT(Kode,tbqty.Qty,NULL,' ',',') AS Qty,
       QTY_FORMAT(Kode,tbqty.QtyReady,NULL,' ',',') AS QtyReady,
       QTY_FORMAT(Kode,ttt.QtyT,NULL,' ',',') AS HPPQty,
       QTY_FORMAT(Kode,ttt.QtyR,NULL,' ',',') AS HPPQtyReady
       
FROM tbbarang, 
 
     (SELECT KodeBarang, IFNULL(SUM(Qty),0) Qty, IFNULL(SUM(QtyReady),0) QtyReady 
	FROM tbqty 	
	WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND tbqty.KodeGudang='#KODE1#']
	GROUP BY KodeBarang) tbqty,
	
     (SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(QtyT),0) QtyT
      FROM (	
	    (SELECT KodeBarang, QtyAwal QtyR, QtyAwal QtyT FROM tbqty WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND tbqty.KodeGudang='#KODE1#']) 
	     UNION ALL 
     	    (SELECT KodeBarang, QtyR, QtyT FROM tbfakturbeli_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbfakturjual_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
  	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbitemused_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbkirimbarang_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbkonsinyasi_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbkoreksistok_item tbitem INNER JOIN tbkoreksistok tbt ON tbt.NoForm=tbitem.NoForm WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT tbitem.KodeBarang, -tbitem.QtyR, -tbitem.QtyT FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeGudangDari='#KODE1#'])
	     UNION ALL 
	    (SELECT tbitem.KodeBarang, tbitem.QtyR, tbitem.QtyT FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeGudangTuju='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbrepacking_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbreturbeli_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbreturjual_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbreturkonsinyasi_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbsampelproduk_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbterimabarang_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbtukarbarang_item WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbtukarpoin WHERE 1=1 [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'])
	) tt0 
	GROUP BY KodeBarang 
     ) ttt 

WHERE tbbarang.Kode=tbqty.KodeBarang
  AND tbbarang.Kode=ttt.KodeBarang 
GROUP BY tbbarang.Kode
HAVING Qty<>HPPQty OR QtyReady<>HPPQtyReady
ORDER BY Kode ASC
