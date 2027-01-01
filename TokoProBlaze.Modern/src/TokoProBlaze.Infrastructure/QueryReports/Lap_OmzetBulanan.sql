SELECT Bulan,

       IFNULL((SELECT COUNT(tbt.NoForm)
	  FROM tbfakturjual AS tbt 
	  WHERE tbt.TipeForm='FJ' 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(tbt.TglForm)='#THN#' AND MONTH(tbt.TglForm)=NoBulan 
#CABANG# 
	 ),0) AS NPenjualan,

       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem  
	  WHERE tbt.TipeForm='FJ' 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(tbt.TglForm)='#THN#' AND MONTH(tbt.TglForm)=NoBulan 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) AS Penjualan,

       IFNULL((SELECT COUNT(tbt.NoForm)
	  FROM tbreturjual AS tbt 
	  WHERE tbt.KB_Teretur IS NULL 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(tbt.TglForm)='#THN#' 
	    AND MONTH(tbt.TglForm)=NoBulan 
#CABANG# 
	 ),0) AS NRetur,

       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
	  WHERE tbt.KB_Teretur IS NULL 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(tbt.TglForm)='#THN#' 
	    AND MONTH(tbt.TglForm)=NoBulan 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) AS Retur, 

       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem  
	  WHERE tbt.TipeForm='FJ' 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(tbt.TglForm)='#THN#' AND MONTH(tbt.TglForm)=NoBulan 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) -
       (SELECT IFNULL(SUM(tbitem.HargaJualDPP),0) 
	  FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
	  WHERE tbt.KB_Teretur IS NULL 
	    [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
	    [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodeSalesman='#KODE2#'] 
	    AND YEAR(tbt.TglForm)='#THN#' 
	    AND MONTH(tbt.TglForm)=NoBulan 
AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
	 ) AS Total

FROM
(SELECT '01' AS NoBulan, 'Januari' AS Bulan UNION ALL
 SELECT '02' AS NoBulan, 'Februari' UNION ALL
 SELECT '03' AS NoBulan, 'Maret' UNION ALL
 SELECT '04' AS NoBulan, 'April' UNION ALL
 SELECT '05' AS NoBulan, 'Mei' UNION ALL
 SELECT '06' AS NoBulan, 'Juni' UNION ALL
 SELECT '07' AS NoBulan, 'Juli' UNION ALL
 SELECT '08' AS NoBulan, 'Agustus' UNION ALL
 SELECT '09' AS NoBulan, 'September' UNION ALL
 SELECT '10' AS NoBulan, 'Oktober' UNION ALL
 SELECT '11' AS NoBulan, 'November' UNION ALL
 SELECT '12' AS NoBulan, 'Desember') AS tb1