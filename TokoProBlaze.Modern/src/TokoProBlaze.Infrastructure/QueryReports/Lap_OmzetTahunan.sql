SELECT Tahun,

       IFNULL((SELECT COUNT(tbt.NoForm)
	  FROM tbfakturjual AS tbt 
	  WHERE tbt.TipeForm='FJ' 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(TglForm)=Tahun 
#CABANG# 
	 ),0) AS NPenjualan,

       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbfakturjual AS tbt, tbfakturjual_item tbitem  
	  WHERE tbt.TipeForm='FJ' 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(tbt.TglForm)=Tahun 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) AS Penjualan,

       IFNULL((SELECT COUNT(tbt.NoForm)
	  FROM tbreturjual AS tbt 
	  WHERE tbt.KB_Teretur IS NULL 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(TglForm)=Tahun 
#CABANG# 
	 ),0) AS NRetur,

       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem  
	  WHERE tbt.KB_Teretur IS NULL 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(tbt.TglForm)=Tahun 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) AS Retur,

       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbfakturjual AS tbt, tbfakturjual_item tbitem  
	  WHERE tbt.TipeForm='FJ' 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(tbt.TglForm)=Tahun 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) -
       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem  
	  WHERE tbt.KB_Teretur IS NULL 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(tbt.TglForm)=Tahun 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) AS Total

FROM
(SELECT #THN#-4 AS Tahun UNION ALL
 SELECT #THN#-3 UNION ALL
 SELECT #THN#-2 UNION ALL
 SELECT #THN#-1 UNION ALL
 SELECT #THN#) AS tb1