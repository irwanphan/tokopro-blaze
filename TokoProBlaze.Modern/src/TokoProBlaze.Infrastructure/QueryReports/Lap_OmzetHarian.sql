SELECT Tanggal,

       IFNULL((SELECT COUNT(tbt.NoForm)
	  FROM tbfakturjual AS tbt 
	  WHERE tbt.TipeForm='FJ' 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND DATE_FORMAT(TglForm,'%Y-%m-%d')=CONCAT(MID('#BLNTHN#',1,8),Tanggal) 
#CABANG# 
	 ),0) AS NPenjualan,

       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbfakturjual AS tbt, tbfakturjual_item tbitem  
	  WHERE tbt.TipeForm='FJ' 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND DATE_FORMAT(tbt.TglForm,'%Y-%m-%d')=CONCAT(MID('#BLNTHN#',1,8),Tanggal) 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) AS Penjualan,

       IFNULL((SELECT COUNT(tbt.NoForm)
	  FROM tbreturjual AS tbt 
	  WHERE tbt.KB_Teretur IS NULL 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND DATE_FORMAT(TglForm,'%Y-%m-%d')=CONCAT(MID('#BLNTHN#',1,8),Tanggal) 
#CABANG# 
	 ),0) AS NRetur,

       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbreturjual AS tbt, tbreturjual_item tbitem  
	  WHERE tbt.KB_Teretur IS NULL 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND DATE_FORMAT(tbt.TglForm,'%Y-%m-%d')=CONCAT(MID('#BLNTHN#',1,8),Tanggal) 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) AS Retur,

       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbfakturjual AS tbt, tbfakturjual_item tbitem  
	  WHERE tbt.TipeForm='FJ' 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND DATE_FORMAT(tbt.TglForm,'%Y-%m-%d')=CONCAT(MID('#BLNTHN#',1,8),Tanggal) 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) -
       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbreturjual AS tbt, tbreturjual_item tbitem  
	  WHERE tbt.KB_Teretur IS NULL 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND DATE_FORMAT(tbt.TglForm,'%Y-%m-%d')=CONCAT(MID('#BLNTHN#',1,8),Tanggal) 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) AS Total 

FROM
(SELECT '01' AS Tanggal UNION ALL
 SELECT '02' UNION ALL
 SELECT '03' UNION ALL
 SELECT '04' UNION ALL
 SELECT '05' UNION ALL
 SELECT '06' UNION ALL
 SELECT '07' UNION ALL
 SELECT '08' UNION ALL
 SELECT '09' UNION ALL
 SELECT '10' UNION ALL
 SELECT '11' UNION ALL
 SELECT '12' UNION ALL
 SELECT '13' UNION ALL
 SELECT '14' UNION ALL
 SELECT '15' UNION ALL
 SELECT '16' UNION ALL
 SELECT '17' UNION ALL
 SELECT '18' UNION ALL
 SELECT '19' UNION ALL
 SELECT '20' UNION ALL
 SELECT '21' UNION ALL
 SELECT '22' UNION ALL
 SELECT '23' UNION ALL
 SELECT '24' UNION ALL
 SELECT '25' UNION ALL
 SELECT '26' UNION ALL
 SELECT '27' UNION ALL
 SELECT '28' UNION ALL
 SELECT '29' UNION ALL
 SELECT '30' UNION ALL
 SELECT '31') AS tb1
WHERE Tanggal<=MID('#BLNTHN#',9,2) 