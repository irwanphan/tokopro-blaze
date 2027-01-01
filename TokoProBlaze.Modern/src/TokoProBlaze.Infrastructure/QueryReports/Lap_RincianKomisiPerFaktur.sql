SET collation_connection='latin1_swedish_ci';
DROP TABLE IF EXISTS `#LOGINUSERID#_lapkomisiperfaktur`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_lapkomisiperfaktur` 
SELECT bLunas, TipeForm, NoForm, TglForm, TglLunas,
       KodePelanggan, NamaPelanggan, KodeSalesman, tbsalesman.Nama AS NamaSalesman, 
tbbatasankomisi.Kode KodeKomisi, 
       SUM(IF(tbbatasankomisi.CaraHitung='JUMLAH', 
              IF(tbbatasankomisi.Bonus1_Per='FAKTUR' AND NilaiFaktur>=tbbatasankomisi.Syarat1_Dari AND NilaiFaktur<=tbbatasankomisi.Syarat1_Sampai,
                                                  IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*NilaiFaktur/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(NilaiFaktur/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus2_Per='FAKTUR' AND NilaiFaktur>=tbbatasankomisi.Syarat2_Dari AND NilaiFaktur<=tbbatasankomisi.Syarat2_Sampai,
                                                  IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*NilaiFaktur/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(NilaiFaktur/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus3_Per='FAKTUR' AND NilaiFaktur>=tbbatasankomisi.Syarat3_Dari AND NilaiFaktur<=tbbatasankomisi.Syarat3_Sampai,
                                                  IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*NilaiFaktur/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(NilaiFaktur/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus4_Per='FAKTUR' AND NilaiFaktur>=tbbatasankomisi.Syarat4_Dari AND NilaiFaktur<=tbbatasankomisi.Syarat4_Sampai,
                                                  IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*NilaiFaktur/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(NilaiFaktur/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus5_Per='FAKTUR' AND NilaiFaktur>=tbbatasankomisi.Syarat5_Dari AND NilaiFaktur<=tbbatasankomisi.Syarat5_Sampai,
                                                  IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*NilaiFaktur/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(NilaiFaktur/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0))))),0))
       *IF(TipeForm='RJ',-1,1) AS KomisiPerFaktur,
       NilaiFaktur*IF(TipeForm='RJ',-1,1) AS NilaiFaktur 
FROM
  ((SELECT '0' AS fHanyaLunas, tb1.TipeForm, tb1.NoForm, tb1.TglForm, tb1.bLunas,
         IF(tb1.bLunas='1',IFNULL(LJ.TglLunas,tb1.TglForm),NULL) AS TglLunas,
         tb1.KodePelanggan, tbpelanggan.Nama AS NamaPelanggan, tb1.KodeSalesman,
         (IF(tb1.DPP<>0, tb1.DPP/tbpajak.FaktorNilaiLain, tb1.TotalNET)-tb1.BiayaKirim)*tb1.KursMU AS NilaiFaktur
    FROM tbfakturjual AS tb1 LEFT JOIN tbpelanggan ON tb1.KodePelanggan=tbpelanggan.Kode LEFT JOIN tbpajak ON tb1.KodePajak=tbpajak.Kode 
         LEFT JOIN (SELECT * FROM (SELECT tbLJ.TglForm TglLunas, itemLJ.NoFaktur NoTerlunas  
                                   FROM tblunasjual tbLJ, tblunasjual_item itemLJ 
                                   WHERE tbLJ.NoForm=itemLJ.NoForm
                                     AND itemLJ.TipeForm='FJ' 
                                   ORDER BY tbLJ.TglForm DESC) LJ0 
                    GROUP BY NoTerlunas) LJ ON LJ.NoTerlunas=tb1.NoForm AND tb1.bLunas='1' 
    WHERE tb1.TipeForm='FJ'
      AND tb1.TglForm>='#TGLDARI#'
      AND tb1.TglForm<='#TGLSAMPAI#'
      [IF_ONLY_KODE1_NOT_NULL:AND tb1.KodeSalesman='#KODE1#'] 
#CABANG_tb1#  
    ORDER BY tb1.NoForm ASC)



   UNION ALL
   (SELECT '1' AS fHanyaLunas, tb1.TipeForm, tb1.NoForm, tb1.TglForm, tb1.bLunas,
         IF(tb1.bLunas='1',IFNULL(LJ.TglLunas,tb1.TglForm),NULL) AS TglLunas,
         tb1.KodePelanggan, tbpelanggan.Nama AS NamaPelanggan, tb1.KodeSalesman,
         (IF(tb1.DPP<>0, tb1.DPP/tbpajak.FaktorNilaiLain, tb1.TotalNET)-tb1.BiayaKirim)*tb1.KursMU AS NilaiFaktur
    FROM (SELECT * FROM (SELECT tbLJ.TglForm TglLunas, itemLJ.NoFaktur NoTerlunas  
                                   FROM tblunasjual tbLJ, tblunasjual_item itemLJ 
                                   WHERE tbLJ.NoForm=itemLJ.NoForm
                                     AND itemLJ.TipeForm='FJ' 
						 AND tbLJ.TglForm>='#TGLDARI#'
					       AND tbLJ.TglForm<='#TGLSAMPAI#' 
                                   ORDER BY tbLJ.TglForm DESC) LJ0 
                    GROUP BY NoTerlunas) LJ
	   LEFT JOIN tbfakturjual AS tb1 ON LJ.NoTerlunas=tb1.NoForm AND tb1.bLunas='1' 
	   LEFT JOIN tbpelanggan ON tb1.KodePelanggan=tbpelanggan.Kode 
	   LEFT JOIN tbpajak ON tb1.KodePajak=tbpajak.Kode 
    WHERE tb1.TipeForm='FJ'
      AND tb1.bLunas='1' 
      [IF_ONLY_KODE1_NOT_NULL:AND tb1.KodeSalesman='#KODE1#'] 
#CABANG_tb1# 
    HAVING TglLunas>='#TGLDARI#'
       AND TglLunas<='#TGLSAMPAI#'
    ORDER BY tb1.NoForm ASC)



    UNION ALL
    (SELECT '0' AS fHanyaLunas, 'RJ' AS TipeForm, tb1.NoForm, tb1.TglForm, tb1.bLunas,
          IF(tb1.bLunas='1',IFNULL(LJ.TglLunas,tb1.TglForm),NULL) AS TglLunas,
          tb1.KodePelanggan, tbpelanggan.Nama AS NamaPelanggan, tb1.KodeSalesman,
          IF(tb1.DPP<>0, tb1.DPP/tbpajak.FaktorNilaiLain, tb1.TotalNET)*tb1.KursMU AS NilaiFaktur
    FROM tbreturjual AS tb1 LEFT JOIN tbpelanggan ON tb1.KodePelanggan=tbpelanggan.Kode LEFT JOIN tbpajak ON tb1.KodePajak=tbpajak.Kode 
         LEFT JOIN (SELECT * FROM (SELECT tbLJ.TglForm TglLunas, itemLJ.NoRetur NoTerlunas  
                                   FROM tblunasjual tbLJ, tblunasjual_item itemLJ 
                                   WHERE tbLJ.NoForm=itemLJ.NoForm
                                     AND itemLJ.TipeForm='RJ' 
                                   ORDER BY tbLJ.TglForm DESC) LJ0 
                    GROUP BY NoTerlunas) LJ ON LJ.NoTerlunas=tb1.NoForm AND tb1.bLunas='1' 
    WHERE tb1.KB_Teretur IS NULL 
      AND tb1.TglForm>='#TGLDARI#'
      AND tb1.TglForm<='#TGLSAMPAI#'
      [IF_ONLY_KODE1_NOT_NULL:AND tb1.KodeSalesman='#KODE1#'] 
#CABANG_tb1# 
    ORDER BY tb1.NoForm ASC)



   UNION ALL
   (SELECT '1' AS fHanyaLunas, 'RJ' AS TipeForm, tb1.NoForm, tb1.TglForm, tb1.bLunas,
          IF(tb1.bLunas='1',IFNULL(LJ.TglLunas,tb1.TglForm),NULL) AS TglLunas,
          tb1.KodePelanggan, tbpelanggan.Nama AS NamaPelanggan, tb1.KodeSalesman,
          IF(tb1.DPP<>0, tb1.DPP/tbpajak.FaktorNilaiLain, tb1.TotalNET)*tb1.KursMU AS NilaiFaktur
    FROM (SELECT * FROM (SELECT tbLJ.TglForm TglLunas, itemLJ.NoRetur NoTerlunas  
                                   FROM tblunasjual tbLJ, tblunasjual_item itemLJ 
                                   WHERE tbLJ.NoForm=itemLJ.NoForm
                                     AND itemLJ.TipeForm='RJ' 
						 AND tbLJ.TglForm>='#TGLDARI#'
					       AND tbLJ.TglForm<='#TGLSAMPAI#' 
                                   ORDER BY tbLJ.TglForm DESC) LJ0 
                    GROUP BY NoTerlunas) LJ
	   LEFT JOIN tbreturjual AS tb1 ON LJ.NoTerlunas=tb1.NoForm AND tb1.bLunas='1' 
	   LEFT JOIN tbpelanggan ON tb1.KodePelanggan=tbpelanggan.Kode 
	   LEFT JOIN tbpajak ON tb1.KodePajak=tbpajak.Kode 
    WHERE tb1.KB_Teretur IS NULL 
      AND tb1.bLunas='1'  
      [IF_ONLY_KODE1_NOT_NULL:AND tb1.KodeSalesman='#KODE1#'] 
#CABANG_tb1# 
    HAVING TglLunas>='#TGLDARI#'
       AND TglLunas<='#TGLSAMPAI#'
    ORDER BY tb1.NoForm ASC)



  ) AS tb0 LEFT JOIN tbsalesman ON tb0.KodeSalesman=tbsalesman.Kode, tbbatasankomisi
      WHERE tbbatasankomisi.TextSalesman LIKE CONCAT('%; ',tbsalesman.Kode,';%')
        AND tbbatasankomisi.bHanyaLunas=tb0.fHanyaLunas
        AND tbbatasankomisi.JenisHitung='FAKTUR' 
  GROUP BY tb0.NoForm
  ORDER BY tbsalesman.Kode ASC, tb0.NoForm ASC;

DROP TABLE IF EXISTS `#LOGINUSERID#_lapkomisiperfaktur_kf`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_lapkomisiperfaktur_kf` 
SELECT ttt.KodeSalesman, 
   SUM(ttt.NilaiFaktur) AS TOTNilaiFaktur,
   SUM(ttt.KomisiPerFaktur) AS TOTKomisiPerFaktur 
FROM `#LOGINUSERID#_lapkomisiperfaktur` AS ttt 
GROUP BY ttt.KodeSalesman;

DROP TABLE IF EXISTS `#LOGINUSERID#_lapkomisiperfaktur_kp0`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_lapkomisiperfaktur_kp0` 
SELECT ttt.KodeSalesman, 
    (SELECT SUM(IF(tbbatasankomisi.CaraHitung='JUMLAH', 
              IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND SUM(NilaiFaktur)>=tbbatasankomisi.Syarat1_Dari AND SUM(NilaiFaktur)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiFaktur)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND SUM(NilaiFaktur)>=tbbatasankomisi.Syarat2_Dari AND SUM(NilaiFaktur)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiFaktur)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND SUM(NilaiFaktur)>=tbbatasankomisi.Syarat3_Dari AND SUM(NilaiFaktur)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiFaktur)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND SUM(NilaiFaktur)>=tbbatasankomisi.Syarat4_Dari AND SUM(NilaiFaktur)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiFaktur)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND SUM(NilaiFaktur)>=tbbatasankomisi.Syarat5_Dari AND SUM(NilaiFaktur)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiFaktur)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0))))),0))
    FROM tbbatasankomisi
    WHERE tbbatasankomisi.JenisHitung='FAKTUR' 
      AND tbbatasankomisi.TextSalesman LIKE CONCAT('%; ',ttt.KodeSalesman,';%')
      AND tbbatasankomisi.bHanyaLunas='0') AS KomisiPerPeriode 
FROM `#LOGINUSERID#_lapkomisiperfaktur` AS ttt 
WHERE ttt.TglForm>='#TGLDARI#'
  AND ttt.TglForm<='#TGLSAMPAI#' 
GROUP BY ttt.KodeSalesman;

DROP TABLE IF EXISTS `#LOGINUSERID#_lapkomisiperfaktur_kp1`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_lapkomisiperfaktur_kp1` 
SELECT ttt.KodeSalesman, 
    (SELECT SUM(IF(tbbatasankomisi.CaraHitung='JUMLAH', 
              IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND SUM(NilaiFaktur)>=tbbatasankomisi.Syarat1_Dari AND SUM(NilaiFaktur)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiFaktur)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND SUM(NilaiFaktur)>=tbbatasankomisi.Syarat2_Dari AND SUM(NilaiFaktur)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiFaktur)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND SUM(NilaiFaktur)>=tbbatasankomisi.Syarat3_Dari AND SUM(NilaiFaktur)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiFaktur)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND SUM(NilaiFaktur)>=tbbatasankomisi.Syarat4_Dari AND SUM(NilaiFaktur)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiFaktur)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND SUM(NilaiFaktur)>=tbbatasankomisi.Syarat5_Dari AND SUM(NilaiFaktur)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiFaktur)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0))))),0))
    FROM tbbatasankomisi
    WHERE tbbatasankomisi.JenisHitung='FAKTUR' 
      AND tbbatasankomisi.TextSalesman LIKE CONCAT('%; ',ttt.KodeSalesman,';%')
      AND tbbatasankomisi.bHanyaLunas='1') AS KomisiPerPeriode 
FROM `#LOGINUSERID#_lapkomisiperfaktur` AS ttt 
WHERE ttt.TglLunas>='#TGLDARI#'
  AND ttt.TglLunas<='#TGLSAMPAI#' 
GROUP BY ttt.KodeSalesman;



SET @KomisiPerPeriode:=0;
SELECT DATE_FORMAT(TglForm,'%d/%m/%Y') AS TglForm,
       IF(bLunas='0',NULL,DATE_FORMAT(TglLunas,'%d/%m/%Y')) AS TglLunas, ttttt.* 
FROM (
   SELECT ttt.*, 
          @KomisiPerPeriode:=IFNULL((SELECT tb0.KomisiPerPeriode FROM `#LOGINUSERID#_lapkomisiperfaktur_kp0` AS tb0 WHERE tb0.KodeSalesman=ttt.KodeSalesman),0)+                                                IFNULL((SELECT tb1.KomisiPerPeriode FROM `#LOGINUSERID#_lapkomisiperfaktur_kp1` AS tb1 WHERE tb1.KodeSalesman=ttt.KodeSalesman),0) 
                          AS KomisiPerPeriode, 
          @KomisiPerPeriode+IFNULL((SELECT tf.TOTKomisiPerFaktur FROM `#LOGINUSERID#_lapkomisiperfaktur_kf` AS tf WHERE tf.KodeSalesman=ttt.KodeSalesman),0) AS TotalKomisi 
   FROM `#LOGINUSERID#_lapkomisiperfaktur` AS ttt 
   ORDER BY ttt.TipeForm ASC, ttt.NoForm ASC
) ttttt 
WHERE TotalKomisi<>0;