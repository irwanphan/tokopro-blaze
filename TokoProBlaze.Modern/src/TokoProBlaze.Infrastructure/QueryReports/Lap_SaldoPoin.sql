SET @PoinAkhir:=0;
SELECT tbpelanggan.Kode KodePelanggan, tbpelanggan.Nama NamaPelanggan, tbpelanggan.Alamat AlamatPelanggan,

tbpelanggan.Add1 AS Pel_Add1,
tbpelanggan.Add2 AS Pel_Add2,
tbpelanggan.Add3 AS Pel_Add3,
tbpelanggan.Add4 AS Pel_Add4,
tbpelanggan.Add5 AS Pel_Add5,

	 tbpelanggan.*, 
	 IFNULL(PoinAwal, 0) PoinAwal, 
	 IFNULL(TambahPoin,0) TambahPoin, 
	 IFNULL(ReturPoin,0) ReturPoin, 
	 IFNULL(KurangPoin, 0) KurangPoin, 
	 @PoinAkhir:=IFNULL(PoinAwal,0)+IFNULL(TambahPoin,0)+IFNULL(ReturPoin,0)-IFNULL(KurangPoin,0),
	 IF(@PoinAkhir<>0,@PoinAkhir, 0) PoinAkhir  

FROM tbpelanggan 

LEFT JOIN 
(SELECT IFNULL(SUM(JumlahPoin),0) PoinAwal, KodePelanggan
 FROM
 (SELECT JumlahPoin, KodePelanggan 
  FROM tbtambahpoin 
  WHERE TglForm<'#TGLDARI#' 

  UNION ALL

  SELECT -PakaiPoin JumlahPoin, KodePelanggan 
  FROM tbtukarpoin 
  WHERE TglForm<'#TGLDARI#'
 ) t0
 GROUP BY KodePelanggan
) tbAwal
ON tbpelanggan.Kode=tbAwal.KodePelanggan 

LEFT JOIN 
(SELECT IFNULL(SUM(JumlahPoin),0) TambahPoin, KodePelanggan
 FROM tbtambahpoin 
 WHERE TglForm>='#TGLDARI#'
   AND TglForm<='#TGLSAMPAI#'
   AND NoFormFJ IS NOT NULL 
 GROUP BY KodePelanggan) tbTambah 
ON tbpelanggan.Kode=tbTambah.KodePelanggan 

LEFT JOIN 
(SELECT IFNULL(SUM(JumlahPoin),0) ReturPoin, KodePelanggan
 FROM tbtambahpoin 
 WHERE TglForm>='#TGLDARI#'
   AND TglForm<='#TGLSAMPAI#' 
   AND NoFormRJ IS NOT NULL 
 GROUP BY KodePelanggan) tbRetur 
ON tbpelanggan.Kode=tbRetur.KodePelanggan 

LEFT JOIN 
(SELECT IFNULL(SUM(PakaiPoin),0) KurangPoin, KodePelanggan
 FROM tbtukarpoin 
 WHERE TglForm>='#TGLDARI#'
   AND TglForm<='#TGLSAMPAI#'
 GROUP BY KodePelanggan) tbKurang 
ON tbpelanggan.Kode=tbKurang.KodePelanggan

WHERE tbpelanggan.Kode IS NOT NULL 
[IF_ONLY_KODE1_NOT_NULL:AND tbpelanggan.Kode='#KODE1#']
#CABANG_PELANGGAN# 

ORDER BY tbpelanggan.Kode ASC;