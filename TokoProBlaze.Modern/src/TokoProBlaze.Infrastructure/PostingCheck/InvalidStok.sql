SELECT tbbarang.Kode, tbbarang.Nama, tbbarang.KodeGrup,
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
	GROUP BY KodeBarang) tbqty,
	
     (SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(QtyT),0) QtyT
      FROM (	
	    (SELECT KodeBarang, QtyAwal QtyR, QtyAwal QtyT FROM tbqty) 
	     UNION ALL 
     	    (SELECT KodeBarang, QtyR, QtyT FROM tbfakturbeli_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbfakturjual_item)
  	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbitemused_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbkirimbarang_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbkonsinyasi_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbkoreksistok_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbrepacking_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbreturbeli_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbreturjual_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbreturkonsinyasi_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbsampelproduk_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbterimabarang_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbtukarbarang_item)
	     UNION ALL 
	    (SELECT KodeBarang, QtyR, QtyT FROM tbtukarpoin)
	) tt0 
	GROUP BY KodeBarang 
     ) ttt 

WHERE tbbarang.Kode=tbqty.KodeBarang
  AND tbbarang.Kode=ttt.KodeBarang 
GROUP BY tbbarang.Kode
HAVING Qty<>HPPQty OR QtyReady<>HPPQtyReady
ORDER BY Kode ASC