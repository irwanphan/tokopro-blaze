SET collation_connection='latin1_swedish_ci';
-- ************************************************************** PER FAKTUR **************************************************************
DROP TABLE IF EXISTS `#LOGINUSERID#_laptotalkomisi`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_laptotalkomisi` 
SELECT bLunas, TipeForm, NoForm, TglForm, TglLunas,
       KodePelanggan, NamaPelanggan, KodeSalesman, tbsalesman.Nama AS NamaSalesman, 
       tbbatasankomisi.Kode AS KodeKomisi,
       IF(tbbatasankomisi.CaraHitung='JUMLAH', 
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
                                                  IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(NilaiFaktur/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0))))),
              0)
       *IF(TipeForm='RJ',-1,1) AS JumlahKomisi,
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
GROUP BY tb0.NoForm, tbbatasankomisi.Kode
ORDER BY tbsalesman.Kode ASC, tb0.NoForm ASC;



DROP TABLE IF EXISTS `#LOGINUSERID#_laptotalkomisi_kp0`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_laptotalkomisi_kp0` 
SELECT ttt.KodeSalesman, ttt.NamaSalesman, 
    tbbatasankomisi.Kode AS KodeKomisi,
    IF(tbbatasankomisi.CaraHitung='JUMLAH', 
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
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0))))),
              0)
    AS JumlahKomisi 
FROM (SELECT * FROM `#LOGINUSERID#_laptotalkomisi` GROUP BY NoForm) AS ttt LEFT JOIN tbbatasankomisi 
  ON tbbatasankomisi.JenisHitung='FAKTUR' 
     AND tbbatasankomisi.TextSalesman LIKE CONCAT('%; ',ttt.KodeSalesman,';%')
     AND tbbatasankomisi.bHanyaLunas='0' 
WHERE ttt.TglForm>='#TGLDARI#'
  AND ttt.TglForm<='#TGLSAMPAI#' 
GROUP BY ttt.KodeSalesman, tbbatasankomisi.Kode;

DROP TABLE IF EXISTS `#LOGINUSERID#_laptotalkomisi_kp1`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_laptotalkomisi_kp1` 
SELECT ttt.KodeSalesman, ttt.NamaSalesman, 
    tbbatasankomisi.Kode AS KodeKomisi,
    IF(tbbatasankomisi.CaraHitung='JUMLAH', 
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
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(NilaiFaktur)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0))))),
              0)
    AS JumlahKomisi 
FROM (SELECT * FROM `#LOGINUSERID#_laptotalkomisi` GROUP BY NoForm) AS ttt LEFT JOIN tbbatasankomisi 
  ON tbbatasankomisi.JenisHitung='FAKTUR' 
     AND tbbatasankomisi.TextSalesman LIKE CONCAT('%; ',ttt.KodeSalesman,';%')
     AND tbbatasankomisi.bHanyaLunas='1' 
WHERE ttt.TglLunas>='#TGLDARI#'
  AND ttt.TglLunas<='#TGLSAMPAI#' 
GROUP BY ttt.KodeSalesman, tbbatasankomisi.Kode;
-- ************************************************************** PER ITEM **************************************************************
DROP TABLE IF EXISTS `#LOGINUSERID#_laptotalkomisi_item`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_laptotalkomisi_item` 
SELECT bLunas, TipeForm, NoForm, TglForm, TglLunas,
       KodeBarang, NamaBarang, KodeBarangNamaBarang, KodeSalesman, tbsalesman.Nama AS NamaSalesman, 
       KodeTipeBarang, KodeDivisi, KodeMerk, KodeGrup, KodePemasok, Add1, Add2, Add3, Add4, Add5, 
       QtyK*IF(TipeForm='RJ',-1,1) AS QtyK, 
       QtySat1*IF(TipeForm='RJ',-1,1) AS QtySat1, 
       QtySat2*IF(TipeForm='RJ',-1,1) AS QtySat2, 
       QtySat3*IF(TipeForm='RJ',-1,1) AS QtySat3, 
       QtySat4*IF(TipeForm='RJ',-1,1) AS QtySat4, 
       tbbatasankomisi.Kode AS KodeKomisi, 
       IF(tbbatasankomisi.CaraHitung='JUMLAH', 
              IF(tbbatasankomisi.Bonus1_Per='FAKTUR' AND NilaiItem>=tbbatasankomisi.Syarat1_Dari AND NilaiItem<=tbbatasankomisi.Syarat1_Sampai,
                                                  IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(NilaiItem/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus2_Per='FAKTUR' AND NilaiItem>=tbbatasankomisi.Syarat2_Dari AND NilaiItem<=tbbatasankomisi.Syarat2_Sampai,
                                                  IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(NilaiItem/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus3_Per='FAKTUR' AND NilaiItem>=tbbatasankomisi.Syarat3_Dari AND NilaiItem<=tbbatasankomisi.Syarat3_Sampai,
                                                  IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(NilaiItem/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus4_Per='FAKTUR' AND NilaiItem>=tbbatasankomisi.Syarat4_Dari AND NilaiItem<=tbbatasankomisi.Syarat4_Sampai,
                                                  IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(NilaiItem/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus5_Per='FAKTUR' AND NilaiItem>=tbbatasankomisi.Syarat5_Dari AND NilaiItem<=tbbatasankomisi.Syarat5_Sampai,
                                                  IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(NilaiItem/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0))))),
           IF(tbbatasankomisi.CaraHitung='LABA KOTOR', 
              0,
              IF(tbbatasankomisi.Bonus1_Per='FAKTUR' AND 
                 tbbatasankomisi.Syarat1_Satuan='Satuan 1' AND QtySat1>=tbbatasankomisi.Syarat1_Dari AND QtySat1<=tbbatasankomisi.Syarat1_Sampai,
                                                  IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(QtySat1/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus1_Per='FAKTUR' AND 
                  tbbatasankomisi.Syarat1_Satuan='Satuan 2' AND QtySat2>=tbbatasankomisi.Syarat1_Dari AND QtySat2<=tbbatasankomisi.Syarat1_Sampai,
                                                  IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(QtySat2/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus1_Per='FAKTUR' AND 
                   tbbatasankomisi.Syarat1_Satuan='Satuan 3' AND QtySat3>=tbbatasankomisi.Syarat1_Dari AND QtySat3<=tbbatasankomisi.Syarat1_Sampai,
                                                  IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(QtySat3/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus1_Per='FAKTUR' AND 
                    tbbatasankomisi.Syarat1_Satuan='Satuan 4' AND QtySat4>=tbbatasankomisi.Syarat1_Dari AND QtySat4<=tbbatasankomisi.Syarat1_Sampai,
                                                  IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(QtySat4/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus1_Per='FAKTUR' AND 
                     tbbatasankomisi.Syarat1_Satuan='Satuan Terkecil' AND QtyK>=tbbatasankomisi.Syarat1_Dari AND QtyK<=tbbatasankomisi.Syarat1_Sampai,
                                                  IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(QtyK/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus2_Per='FAKTUR' AND 
                 tbbatasankomisi.Syarat2_Satuan='Satuan 1' AND QtySat1>=tbbatasankomisi.Syarat2_Dari AND QtySat1<=tbbatasankomisi.Syarat2_Sampai,
                                                  IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(QtySat1/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus2_Per='FAKTUR' AND 
                  tbbatasankomisi.Syarat2_Satuan='Satuan 2' AND QtySat2>=tbbatasankomisi.Syarat2_Dari AND QtySat2<=tbbatasankomisi.Syarat2_Sampai,
                                                  IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(QtySat2/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus2_Per='FAKTUR' AND 
                   tbbatasankomisi.Syarat2_Satuan='Satuan 3' AND QtySat3>=tbbatasankomisi.Syarat2_Dari AND QtySat3<=tbbatasankomisi.Syarat2_Sampai,
                                                  IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(QtySat3/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus2_Per='FAKTUR' AND 
                    tbbatasankomisi.Syarat2_Satuan='Satuan 4' AND QtySat4>=tbbatasankomisi.Syarat2_Dari AND QtySat4<=tbbatasankomisi.Syarat2_Sampai,
                                                  IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(QtySat4/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus2_Per='FAKTUR' AND 
                     tbbatasankomisi.Syarat2_Satuan='Satuan Terkecil' AND QtyK>=tbbatasankomisi.Syarat2_Dari AND QtyK<=tbbatasankomisi.Syarat2_Sampai,
                                                  IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(QtyK/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus3_Per='FAKTUR' AND 
                 tbbatasankomisi.Syarat3_Satuan='Satuan 1' AND QtySat1>=tbbatasankomisi.Syarat3_Dari AND QtySat1<=tbbatasankomisi.Syarat3_Sampai,
                                                  IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(QtySat1/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus3_Per='FAKTUR' AND 
                  tbbatasankomisi.Syarat3_Satuan='Satuan 2' AND QtySat2>=tbbatasankomisi.Syarat3_Dari AND QtySat2<=tbbatasankomisi.Syarat3_Sampai,
                                                  IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(QtySat2/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus3_Per='FAKTUR' AND 
                   tbbatasankomisi.Syarat3_Satuan='Satuan 3' AND QtySat3>=tbbatasankomisi.Syarat3_Dari AND QtySat3<=tbbatasankomisi.Syarat3_Sampai,
                                                  IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(QtySat3/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus3_Per='FAKTUR' AND 
                    tbbatasankomisi.Syarat3_Satuan='Satuan 4' AND QtySat4>=tbbatasankomisi.Syarat3_Dari AND QtySat4<=tbbatasankomisi.Syarat3_Sampai,
                                                  IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(QtySat4/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus3_Per='FAKTUR' AND 
                     tbbatasankomisi.Syarat3_Satuan='Satuan Terkecil' AND QtyK>=tbbatasankomisi.Syarat3_Dari AND QtyK<=tbbatasankomisi.Syarat3_Sampai,
                                                  IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(QtyK/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus4_Per='FAKTUR' AND 
                 tbbatasankomisi.Syarat4_Satuan='Satuan 1' AND QtySat1>=tbbatasankomisi.Syarat4_Dari AND QtySat1<=tbbatasankomisi.Syarat4_Sampai,
                                                  IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(QtySat1/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus4_Per='FAKTUR' AND 
                  tbbatasankomisi.Syarat4_Satuan='Satuan 2' AND QtySat2>=tbbatasankomisi.Syarat4_Dari AND QtySat2<=tbbatasankomisi.Syarat4_Sampai,
                                                  IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(QtySat2/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus4_Per='FAKTUR' AND 
                   tbbatasankomisi.Syarat4_Satuan='Satuan 3' AND QtySat3>=tbbatasankomisi.Syarat4_Dari AND QtySat3<=tbbatasankomisi.Syarat4_Sampai,
                                                  IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(QtySat3/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus4_Per='FAKTUR' AND 
                    tbbatasankomisi.Syarat4_Satuan='Satuan 4' AND QtySat4>=tbbatasankomisi.Syarat4_Dari AND QtySat4<=tbbatasankomisi.Syarat4_Sampai,
                                                  IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(QtySat4/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus4_Per='FAKTUR' AND 
                     tbbatasankomisi.Syarat4_Satuan='Satuan Terkecil' AND QtyK>=tbbatasankomisi.Syarat4_Dari AND QtyK<=tbbatasankomisi.Syarat4_Sampai,
                                                  IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(QtyK/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus5_Per='FAKTUR' AND 
                 tbbatasankomisi.Syarat5_Satuan='Satuan 1' AND QtySat1>=tbbatasankomisi.Syarat5_Dari AND QtySat1<=tbbatasankomisi.Syarat5_Sampai,
                                                  IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(QtySat1/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus5_Per='FAKTUR' AND 
                  tbbatasankomisi.Syarat5_Satuan='Satuan 2' AND QtySat2>=tbbatasankomisi.Syarat5_Dari AND QtySat2<=tbbatasankomisi.Syarat5_Sampai,
                                                  IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(QtySat2/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus5_Per='FAKTUR' AND 
                   tbbatasankomisi.Syarat5_Satuan='Satuan 3' AND QtySat3>=tbbatasankomisi.Syarat5_Dari AND QtySat3<=tbbatasankomisi.Syarat5_Sampai,
                                                  IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(QtySat3/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus5_Per='FAKTUR' AND 
                    tbbatasankomisi.Syarat5_Satuan='Satuan 4' AND QtySat4>=tbbatasankomisi.Syarat5_Dari AND QtySat4<=tbbatasankomisi.Syarat5_Sampai,
                                                  IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(QtySat4/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus5_Per='FAKTUR' AND 
                     tbbatasankomisi.Syarat5_Satuan='Satuan Terkecil' AND QtyK>=tbbatasankomisi.Syarat5_Dari AND QtyK<=tbbatasankomisi.Syarat5_Sampai,
                                                  IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*NilaiItem/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                  IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(QtyK/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0)
                  ))))))))))))))))))))))))))
       *IF(TipeForm='RJ',-1,1) AS JumlahKomisi,
       NilaiItem*IF(TipeForm='RJ',-1,1) AS NilaiItem
	   
FROM
  ((SELECT '0' AS fHanyaLunas, tb1.TipeForm, tb1.NoForm, tb1.TglForm, tb1.bLunas,
         IF(tb1.bLunas='1',IFNULL(LJ.TglLunas,tb1.TglForm),NULL) AS TglLunas,
         tbitem.KodeBarang, tbbarang.Nama AS NamaBarang, CONCAT(tbitem.KodeBarang,' - ',tbbarang.Nama) AS KodeBarangNamaBarang, tb1.KodeSalesman,
         tbbarang.KodeTipeBarang, tbbarang.KodeDivisi, tbbarang.KodeMerk, tbbarang.KodeGrup, tbbarang.KodePemasok, 
         tbbarang.Add1, tbbarang.Add2, tbbarang.Add3, tbbarang.Add4, tbbarang.Add5, 
         SUM(tbitem.QtyK) AS QtyK, tbbarang.QtyBagi1, tbbarang.QtyBagi2, tbbarang.QtyBagi3, tbbarang.Satuan1, tbbarang.Satuan2, tbbarang.Satuan3, tbbarang.Satuan4,
         SUM(QtyK/IF(QtyBagi1=0,1,QtyBagi1)) AS QtySat1,
         SUM(QtyK/IF(QtyBagi2=0,1,QtyBagi2)) AS QtySat2,
         SUM(QtyK/IF(QtyBagi3=0,1,QtyBagi3)) AS QtySat3,
         SUM(QtyK) AS QtySat4,
         SUM((tbitem.HargaJualDPP)*tb1.KursMU) AS NilaiItem
    FROM tbfakturjual AS tb1 LEFT JOIN tbfakturjual_item AS tbitem ON tb1.NoForm=tbitem.NoForm
 	   LEFT JOIN tbbarang ON tbitem.KodeBarang=tbbarang.Kode
         LEFT JOIN (SELECT * FROM (SELECT tbLJ.TglForm TglLunas, itemLJ.NoFaktur NoTerlunas  
                                   FROM tblunasjual tbLJ, tblunasjual_item itemLJ 
                                   WHERE tbLJ.NoForm=itemLJ.NoForm
                                     AND itemLJ.TipeForm='FJ' 
                                   ORDER BY tbLJ.TglForm DESC) LJ0 
                    GROUP BY NoTerlunas) LJ ON LJ.NoTerlunas=tb1.NoForm AND tb1.bLunas='1' 
    WHERE tbitem.TingkatPromo<>'2'
      AND tb1.TipeForm='FJ'
      AND tb1.TglForm>='#TGLDARI#'
      AND tb1.TglForm<='#TGLSAMPAI#'
      [IF_ONLY_KODE1_NOT_NULL:AND tb1.KodeSalesman='#KODE1#'] 
#CABANG_tb1# 
    GROUP BY tb1.NoForm, tbitem.KodeBarang)



   UNION ALL
   (SELECT '1' AS fHanyaLunas, tb1.TipeForm, tb1.NoForm, tb1.TglForm, tb1.bLunas,
         IF(tb1.bLunas='1',IFNULL(LJ.TglLunas,tb1.TglForm),NULL) AS TglLunas,
         tbitem.KodeBarang, tbbarang.Nama AS NamaBarang, CONCAT(tbitem.KodeBarang,' - ',tbbarang.Nama) AS KodeBarangNamaBarang, tb1.KodeSalesman,
         tbbarang.KodeTipeBarang, tbbarang.KodeDivisi, tbbarang.KodeMerk, tbbarang.KodeGrup, tbbarang.KodePemasok, 
         tbbarang.Add1, tbbarang.Add2, tbbarang.Add3, tbbarang.Add4, tbbarang.Add5, 
         SUM(tbitem.QtyK) AS QtyK, tbbarang.QtyBagi1, tbbarang.QtyBagi2, tbbarang.QtyBagi3, tbbarang.Satuan1, tbbarang.Satuan2, tbbarang.Satuan3, tbbarang.Satuan4,
         SUM(QtyK/IF(QtyBagi1=0,1,QtyBagi1)) AS QtySat1,
         SUM(QtyK/IF(QtyBagi2=0,1,QtyBagi2)) AS QtySat2,
         SUM(QtyK/IF(QtyBagi3=0,1,QtyBagi3)) AS QtySat3,
         SUM(QtyK) AS QtySat4,
         SUM((tbitem.HargaJualDPP)*tb1.KursMU) AS NilaiItem
    FROM (SELECT * FROM (SELECT tbLJ.TglForm TglLunas, itemLJ.NoFaktur NoTerlunas  
                                   FROM tblunasjual tbLJ, tblunasjual_item itemLJ 
                                   WHERE tbLJ.NoForm=itemLJ.NoForm
                                     AND itemLJ.TipeForm='FJ' 
						 AND tbLJ.TglForm>='#TGLDARI#'
					       AND tbLJ.TglForm<='#TGLSAMPAI#' 
                                   ORDER BY tbLJ.TglForm DESC) LJ0 
                    GROUP BY NoTerlunas) LJ
	   LEFT JOIN tbfakturjual AS tb1 ON LJ.NoTerlunas=tb1.NoForm AND tb1.bLunas='1' 
	   LEFT JOIN tbfakturjual_item AS tbitem ON tb1.NoForm=tbitem.NoForm
	   LEFT JOIN tbbarang ON tbitem.KodeBarang=tbbarang.Kode
    WHERE tbitem.TingkatPromo<>'2'
      AND tb1.TipeForm='FJ'
      AND tb1.bLunas='1' 
      [IF_ONLY_KODE1_NOT_NULL:AND tb1.KodeSalesman='#KODE1#'] 
#CABANG_tb1# 
    GROUP BY tb1.NoForm, tbitem.KodeBarang 
    HAVING TglLunas>='#TGLDARI#'
       AND TglLunas<='#TGLSAMPAI#')



    UNION ALL
    (SELECT '0' AS fHanyaLunas, 'RJ' AS TipeForm, tb1.NoForm, tb1.TglForm, tb1.bLunas,
         IF(tb1.bLunas='1',IFNULL(LJ.TglLunas,tb1.TglForm),NULL) AS TglLunas,
         tbitem.KodeBarang, tbbarang.Nama AS NamaBarang, CONCAT(tbitem.KodeBarang,' - ',tbbarang.Nama) AS KodeBarangNamaBarang, tb1.KodeSalesman,
         tbbarang.KodeTipeBarang, tbbarang.KodeDivisi, tbbarang.KodeMerk, tbbarang.KodeGrup, tbbarang.KodePemasok, 
         tbbarang.Add1, tbbarang.Add2, tbbarang.Add3, tbbarang.Add4, tbbarang.Add5, 
         SUM(tbitem.QtyK) AS QtyK, tbbarang.QtyBagi1, tbbarang.QtyBagi2, tbbarang.QtyBagi3, tbbarang.Satuan1, tbbarang.Satuan2, tbbarang.Satuan3, tbbarang.Satuan4,
         SUM(QtyK/IF(QtyBagi1=0,1,QtyBagi1)) AS QtySat1,
         SUM(QtyK/IF(QtyBagi2=0,1,QtyBagi2)) AS QtySat2,
         SUM(QtyK/IF(QtyBagi3=0,1,QtyBagi3)) AS QtySat3,
         SUM(QtyK) AS QtySat4,
         SUM((tbitem.HargaJualDPP)*tb1.KursMU) AS NilaiItem
    FROM tbreturjual AS tb1 LEFT JOIN tbreturjual_item AS tbitem ON tb1.NoForm=tbitem.NoForm
         LEFT JOIN tbbarang ON tbitem.KodeBarang=tbbarang.Kode 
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
    GROUP BY tb1.NoForm, tbitem.KodeBarang)



   UNION ALL
   (SELECT '1' AS fHanyaLunas, 'RJ' AS TipeForm, tb1.NoForm, tb1.TglForm, tb1.bLunas,
         IF(tb1.bLunas='1',IFNULL(LJ.TglLunas,tb1.TglForm),NULL) AS TglLunas,
         tbitem.KodeBarang, tbbarang.Nama AS NamaBarang, CONCAT(tbitem.KodeBarang,' - ',tbbarang.Nama) AS KodeBarangNamaBarang, tb1.KodeSalesman,
         tbbarang.KodeTipeBarang, tbbarang.KodeDivisi, tbbarang.KodeMerk, tbbarang.KodeGrup, tbbarang.KodePemasok, 
         tbbarang.Add1, tbbarang.Add2, tbbarang.Add3, tbbarang.Add4, tbbarang.Add5, 
         SUM(tbitem.QtyK) AS QtyK, tbbarang.QtyBagi1, tbbarang.QtyBagi2, tbbarang.QtyBagi3, tbbarang.Satuan1, tbbarang.Satuan2, tbbarang.Satuan3, tbbarang.Satuan4,
         SUM(QtyK/IF(QtyBagi1=0,1,QtyBagi1)) AS QtySat1,
         SUM(QtyK/IF(QtyBagi2=0,1,QtyBagi2)) AS QtySat2,
         SUM(QtyK/IF(QtyBagi3=0,1,QtyBagi3)) AS QtySat3,
         SUM(QtyK) AS QtySat4,
         SUM((tbitem.HargaJualDPP)*tb1.KursMU) AS NilaiItem
    FROM (SELECT * FROM (SELECT tbLJ.TglForm TglLunas, itemLJ.NoRetur NoTerlunas  
                                   FROM tblunasjual tbLJ, tblunasjual_item itemLJ 
                                   WHERE tbLJ.NoForm=itemLJ.NoForm
                                     AND itemLJ.TipeForm='RJ' 
						 AND tbLJ.TglForm>='#TGLDARI#'
					       AND tbLJ.TglForm<='#TGLSAMPAI#' 
                                   ORDER BY tbLJ.TglForm DESC) LJ0 
                    GROUP BY NoTerlunas) LJ
	   LEFT JOIN tbreturjual AS tb1 ON LJ.NoTerlunas=tb1.NoForm AND tb1.bLunas='1' 
	   LEFT JOIN tbreturjual_item AS tbitem ON tb1.NoForm=tbitem.NoForm
         LEFT JOIN tbbarang ON tbitem.KodeBarang=tbbarang.Kode
    WHERE tb1.KB_Teretur IS NULL 
      AND tb1.bLunas='1' 
      [IF_ONLY_KODE1_NOT_NULL:AND tb1.KodeSalesman='#KODE1#'] 
#CABANG_tb1# 
    GROUP BY tb1.NoForm, tbitem.KodeBarang  
    HAVING TglLunas>='#TGLDARI#'
       AND TglLunas<='#TGLSAMPAI#')



  ) AS tb0 LEFT JOIN tbsalesman ON tb0.KodeSalesman=tbsalesman.Kode, tbbatasankomisi
      WHERE tbbatasankomisi.TextSalesman LIKE CONCAT('%; ',tbsalesman.Kode,';%')
        AND ((tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.KodeBarang,';%') AND tbbatasankomisi.JenisHitung='KODE ITEM') 
         OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.NamaBarang,';%') AND tbbatasankomisi.JenisHitung='NAMA ITEM') 
         OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.KodeTipeBarang,';%') AND tbbatasankomisi.JenisHitung='TIPE ITEM') 
         OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.KodeDivisi,';%') AND tbbatasankomisi.JenisHitung='DIVISI') 
         OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.KodeMerk,';%') AND tbbatasankomisi.JenisHitung='MERK') 
         OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.KodeGrup,';%') AND tbbatasankomisi.JenisHitung='GRUP') 
         OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.KodePemasok,';%') AND tbbatasankomisi.JenisHitung='PEMASOK UTAMA') 
         OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.Add1,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #1') 
         OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.Add2,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #2') 
         OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.Add3,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #3') 
         OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.Add4,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #4') 
         OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',tb0.Add5,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #5')) 
        AND tbbatasankomisi.bHanyaLunas=tb0.fHanyaLunas 
  GROUP BY tbsalesman.Kode, tb0.KodeBarang, tb0.TipeForm, tb0.NoForm, tbbatasankomisi.Kode 
  ORDER BY tbsalesman.Kode ASC, tb0.KodeBarang ASC;

DROP TABLE IF EXISTS `#LOGINUSERID#_laptotalkomisi_item_kp0`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_laptotalkomisi_item_kp0` 
SELECT ttt.KodeSalesman, ttt.KodeBarang, ttt.NamaSalesman, 
     tbbatasankomisi.Kode AS KodeKomisi,
     IF(tbbatasankomisi.CaraHitung='JUMLAH', 
              IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND SUM(NilaiItem)>=tbbatasankomisi.Syarat1_Dari AND SUM(NilaiItem)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(NilaiItem)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND SUM(NilaiItem)>=tbbatasankomisi.Syarat2_Dari AND SUM(NilaiItem)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(NilaiItem)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND SUM(NilaiItem)>=tbbatasankomisi.Syarat3_Dari AND SUM(NilaiItem)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(NilaiItem)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND SUM(NilaiItem)>=tbbatasankomisi.Syarat4_Dari AND SUM(NilaiItem)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(NilaiItem)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND SUM(NilaiItem)>=tbbatasankomisi.Syarat5_Dari AND SUM(NilaiItem)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(NilaiItem)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0))))),
         IF(tbbatasankomisi.CaraHitung='LABA KOTOR', 
              0,
              IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND 
                 tbbatasankomisi.Syarat1_Satuan='Satuan 1' AND SUM(QtySat1)>=tbbatasankomisi.Syarat1_Dari AND SUM(QtySat1)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(QtySat1)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND 
                  tbbatasankomisi.Syarat1_Satuan='Satuan 2' AND SUM(QtySat2)>=tbbatasankomisi.Syarat1_Dari AND SUM(QtySat2)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(QtySat2)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND 
                   tbbatasankomisi.Syarat1_Satuan='Satuan 3' AND SUM(QtySat3)>=tbbatasankomisi.Syarat1_Dari AND SUM(QtySat3)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(QtySat3)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND 
                    tbbatasankomisi.Syarat1_Satuan='Satuan 4' AND SUM(QtySat4)>=tbbatasankomisi.Syarat1_Dari AND SUM(QtySat4)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(QtySat4)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND 
                     tbbatasankomisi.Syarat1_Satuan='Satuan Terkecil' AND SUM(QtyK)>=tbbatasankomisi.Syarat1_Dari AND SUM(QtyK)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(QtyK)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND 
                 tbbatasankomisi.Syarat2_Satuan='Satuan 1' AND SUM(QtySat1)>=tbbatasankomisi.Syarat2_Dari AND SUM(QtySat1)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(QtySat1)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND 
                  tbbatasankomisi.Syarat2_Satuan='Satuan 2' AND SUM(QtySat2)>=tbbatasankomisi.Syarat2_Dari AND SUM(QtySat2)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(QtySat2)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND 
                   tbbatasankomisi.Syarat2_Satuan='Satuan 3' AND SUM(QtySat3)>=tbbatasankomisi.Syarat2_Dari AND SUM(QtySat3)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(QtySat3)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND 
                    tbbatasankomisi.Syarat2_Satuan='Satuan 4' AND SUM(QtySat4)>=tbbatasankomisi.Syarat2_Dari AND SUM(QtySat4)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(QtySat4)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND 
                     tbbatasankomisi.Syarat2_Satuan='Satuan Terkecil' AND SUM(QtyK)>=tbbatasankomisi.Syarat2_Dari AND SUM(QtyK)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(QtyK)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND 
                 tbbatasankomisi.Syarat3_Satuan='Satuan 1' AND SUM(QtySat1)>=tbbatasankomisi.Syarat3_Dari AND SUM(QtySat1)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(QtySat1)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND 
                  tbbatasankomisi.Syarat3_Satuan='Satuan 2' AND SUM(QtySat2)>=tbbatasankomisi.Syarat3_Dari AND SUM(QtySat2)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(QtySat2)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND 
                   tbbatasankomisi.Syarat3_Satuan='Satuan 3' AND SUM(QtySat3)>=tbbatasankomisi.Syarat3_Dari AND SUM(QtySat3)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(QtySat3)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND 
                    tbbatasankomisi.Syarat3_Satuan='Satuan 4' AND SUM(QtySat4)>=tbbatasankomisi.Syarat3_Dari AND SUM(QtySat4)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(QtySat4)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND 
                     tbbatasankomisi.Syarat3_Satuan='Satuan Terkecil' AND SUM(QtyK)>=tbbatasankomisi.Syarat3_Dari AND SUM(QtyK)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(QtyK)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND 
                 tbbatasankomisi.Syarat4_Satuan='Satuan 1' AND SUM(QtySat1)>=tbbatasankomisi.Syarat4_Dari AND SUM(QtySat1)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(QtySat1)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND 
                  tbbatasankomisi.Syarat4_Satuan='Satuan 2' AND SUM(QtySat2)>=tbbatasankomisi.Syarat4_Dari AND SUM(QtySat2)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(QtySat2)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND 
                   tbbatasankomisi.Syarat4_Satuan='Satuan 3' AND SUM(QtySat3)>=tbbatasankomisi.Syarat4_Dari AND SUM(QtySat3)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(QtySat3)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND 
                    tbbatasankomisi.Syarat4_Satuan='Satuan 4' AND SUM(QtySat4)>=tbbatasankomisi.Syarat4_Dari AND SUM(QtySat4)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(QtySat4)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND 
                     tbbatasankomisi.Syarat4_Satuan='Satuan Terkecil' AND SUM(QtyK)>=tbbatasankomisi.Syarat4_Dari AND SUM(QtyK)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(QtyK)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND 
                 tbbatasankomisi.Syarat5_Satuan='Satuan 1' AND SUM(QtySat1)>=tbbatasankomisi.Syarat5_Dari AND SUM(QtySat1)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(QtySat1)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND 
                  tbbatasankomisi.Syarat5_Satuan='Satuan 2' AND SUM(QtySat2)>=tbbatasankomisi.Syarat5_Dari AND SUM(QtySat2)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(QtySat2)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND 
                   tbbatasankomisi.Syarat5_Satuan='Satuan 3' AND SUM(QtySat3)>=tbbatasankomisi.Syarat5_Dari AND SUM(QtySat3)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(QtySat3)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND 
                    tbbatasankomisi.Syarat5_Satuan='Satuan 4' AND SUM(QtySat4)>=tbbatasankomisi.Syarat5_Dari AND SUM(QtySat4)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(QtySat4)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND 
                     tbbatasankomisi.Syarat5_Satuan='Satuan Terkecil' AND SUM(QtyK)>=tbbatasankomisi.Syarat5_Dari AND SUM(QtyK)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(QtyK)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0)
                  )))))))))))))))))))))))))) AS JumlahKomisi 
FROM (SELECT * FROM `#LOGINUSERID#_laptotalkomisi_item` GROUP BY NoForm, KodeBarang) AS ttt LEFT JOIN tbbatasankomisi  
  ON tbbatasankomisi.TextSalesman LIKE CONCAT('%; ',ttt.KodeSalesman,';%')
     AND ((tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodeBarang,';%') AND tbbatasankomisi.JenisHitung='KODE ITEM') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.NamaBarang,';%') AND tbbatasankomisi.JenisHitung='NAMA ITEM') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodeTipeBarang,';%') AND tbbatasankomisi.JenisHitung='TIPE ITEM') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodeDivisi,';%') AND tbbatasankomisi.JenisHitung='DIVISI') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodeMerk,';%') AND tbbatasankomisi.JenisHitung='MERK') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodeGrup,';%') AND tbbatasankomisi.JenisHitung='GRUP') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodePemasok,';%') AND tbbatasankomisi.JenisHitung='PEMASOK UTAMA') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.Add1,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #1') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.Add2,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #2') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.Add3,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #3') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.Add4,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #4') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.Add5,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #5')) 
     AND tbbatasankomisi.bHanyaLunas='0' 
WHERE ttt.TglForm>='#TGLDARI#'
  AND ttt.TglForm<='#TGLSAMPAI#' 
GROUP BY ttt.KodeSalesman, ttt.KodeBarang, tbbatasankomisi.Kode;

DROP TABLE IF EXISTS `#LOGINUSERID#_laptotalkomisi_item_kp1`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_laptotalkomisi_item_kp1` 
SELECT ttt.KodeSalesman, ttt.KodeBarang, ttt.NamaSalesman, 
     tbbatasankomisi.Kode AS KodeKomisi,
     IF(tbbatasankomisi.CaraHitung='JUMLAH', 
              IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND SUM(NilaiItem)>=tbbatasankomisi.Syarat1_Dari AND SUM(NilaiItem)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(NilaiItem)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND SUM(NilaiItem)>=tbbatasankomisi.Syarat2_Dari AND SUM(NilaiItem)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(NilaiItem)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND SUM(NilaiItem)>=tbbatasankomisi.Syarat3_Dari AND SUM(NilaiItem)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(NilaiItem)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND SUM(NilaiItem)>=tbbatasankomisi.Syarat4_Dari AND SUM(NilaiItem)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(NilaiItem)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND SUM(NilaiItem)>=tbbatasankomisi.Syarat5_Dari AND SUM(NilaiItem)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(NilaiItem)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0))))),
         IF(tbbatasankomisi.CaraHitung='LABA KOTOR', 
              0,
              IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND 
                 tbbatasankomisi.Syarat1_Satuan='Satuan 1' AND SUM(QtySat1)>=tbbatasankomisi.Syarat1_Dari AND SUM(QtySat1)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(QtySat1)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND 
                  tbbatasankomisi.Syarat1_Satuan='Satuan 2' AND SUM(QtySat2)>=tbbatasankomisi.Syarat1_Dari AND SUM(QtySat2)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(QtySat2)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND 
                   tbbatasankomisi.Syarat1_Satuan='Satuan 3' AND SUM(QtySat3)>=tbbatasankomisi.Syarat1_Dari AND SUM(QtySat3)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(QtySat3)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND 
                    tbbatasankomisi.Syarat1_Satuan='Satuan 4' AND SUM(QtySat4)>=tbbatasankomisi.Syarat1_Dari AND SUM(QtySat4)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(QtySat4)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus1_Per='PERIODE' AND 
                     tbbatasankomisi.Syarat1_Satuan='Satuan Terkecil' AND SUM(QtyK)>=tbbatasankomisi.Syarat1_Dari AND SUM(QtyK)<=tbbatasankomisi.Syarat1_Sampai,
                                                 IF(tbbatasankomisi.Bonus1_Jenis='PERSENTASE',tbbatasankomisi.Bonus1_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus1_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat1_bKelipatan='1',TRUNCATE(SUM(QtyK)/tbbatasankomisi.Syarat1_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND 
                 tbbatasankomisi.Syarat2_Satuan='Satuan 1' AND SUM(QtySat1)>=tbbatasankomisi.Syarat2_Dari AND SUM(QtySat1)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(QtySat1)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND 
                  tbbatasankomisi.Syarat2_Satuan='Satuan 2' AND SUM(QtySat2)>=tbbatasankomisi.Syarat2_Dari AND SUM(QtySat2)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(QtySat2)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND 
                   tbbatasankomisi.Syarat2_Satuan='Satuan 3' AND SUM(QtySat3)>=tbbatasankomisi.Syarat2_Dari AND SUM(QtySat3)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(QtySat3)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND 
                    tbbatasankomisi.Syarat2_Satuan='Satuan 4' AND SUM(QtySat4)>=tbbatasankomisi.Syarat2_Dari AND SUM(QtySat4)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(QtySat4)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus2_Per='PERIODE' AND 
                     tbbatasankomisi.Syarat2_Satuan='Satuan Terkecil' AND SUM(QtyK)>=tbbatasankomisi.Syarat2_Dari AND SUM(QtyK)<=tbbatasankomisi.Syarat2_Sampai,
                                                 IF(tbbatasankomisi.Bonus2_Jenis='PERSENTASE',tbbatasankomisi.Bonus2_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus2_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat2_bKelipatan='1',TRUNCATE(SUM(QtyK)/tbbatasankomisi.Syarat2_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND 
                 tbbatasankomisi.Syarat3_Satuan='Satuan 1' AND SUM(QtySat1)>=tbbatasankomisi.Syarat3_Dari AND SUM(QtySat1)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(QtySat1)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND 
                  tbbatasankomisi.Syarat3_Satuan='Satuan 2' AND SUM(QtySat2)>=tbbatasankomisi.Syarat3_Dari AND SUM(QtySat2)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(QtySat2)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND 
                   tbbatasankomisi.Syarat3_Satuan='Satuan 3' AND SUM(QtySat3)>=tbbatasankomisi.Syarat3_Dari AND SUM(QtySat3)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(QtySat3)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND 
                    tbbatasankomisi.Syarat3_Satuan='Satuan 4' AND SUM(QtySat4)>=tbbatasankomisi.Syarat3_Dari AND SUM(QtySat4)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(QtySat4)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus3_Per='PERIODE' AND 
                     tbbatasankomisi.Syarat3_Satuan='Satuan Terkecil' AND SUM(QtyK)>=tbbatasankomisi.Syarat3_Dari AND SUM(QtyK)<=tbbatasankomisi.Syarat3_Sampai,
                                                 IF(tbbatasankomisi.Bonus3_Jenis='PERSENTASE',tbbatasankomisi.Bonus3_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus3_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat3_bKelipatan='1',TRUNCATE(SUM(QtyK)/tbbatasankomisi.Syarat3_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND 
                 tbbatasankomisi.Syarat4_Satuan='Satuan 1' AND SUM(QtySat1)>=tbbatasankomisi.Syarat4_Dari AND SUM(QtySat1)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(QtySat1)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND 
                  tbbatasankomisi.Syarat4_Satuan='Satuan 2' AND SUM(QtySat2)>=tbbatasankomisi.Syarat4_Dari AND SUM(QtySat2)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(QtySat2)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND 
                   tbbatasankomisi.Syarat4_Satuan='Satuan 3' AND SUM(QtySat3)>=tbbatasankomisi.Syarat4_Dari AND SUM(QtySat3)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(QtySat3)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND 
                    tbbatasankomisi.Syarat4_Satuan='Satuan 4' AND SUM(QtySat4)>=tbbatasankomisi.Syarat4_Dari AND SUM(QtySat4)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(QtySat4)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus4_Per='PERIODE' AND 
                     tbbatasankomisi.Syarat4_Satuan='Satuan Terkecil' AND SUM(QtyK)>=tbbatasankomisi.Syarat4_Dari AND SUM(QtyK)<=tbbatasankomisi.Syarat4_Sampai,
                                                 IF(tbbatasankomisi.Bonus4_Jenis='PERSENTASE',tbbatasankomisi.Bonus4_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus4_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat4_bKelipatan='1',TRUNCATE(SUM(QtyK)/tbbatasankomisi.Syarat4_PerKelipatan,0),1),
              IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND 
                 tbbatasankomisi.Syarat5_Satuan='Satuan 1' AND SUM(QtySat1)>=tbbatasankomisi.Syarat5_Dari AND SUM(QtySat1)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(QtySat1)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
               IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND 
                  tbbatasankomisi.Syarat5_Satuan='Satuan 2' AND SUM(QtySat2)>=tbbatasankomisi.Syarat5_Dari AND SUM(QtySat2)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(QtySat2)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
                IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND 
                   tbbatasankomisi.Syarat5_Satuan='Satuan 3' AND SUM(QtySat3)>=tbbatasankomisi.Syarat5_Dari AND SUM(QtySat3)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(QtySat3)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
                 IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND 
                    tbbatasankomisi.Syarat5_Satuan='Satuan 4' AND SUM(QtySat4)>=tbbatasankomisi.Syarat5_Dari AND SUM(QtySat4)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(QtySat4)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),
                  IF(tbbatasankomisi.Bonus5_Per='PERIODE' AND 
                     tbbatasankomisi.Syarat5_Satuan='Satuan Terkecil' AND SUM(QtyK)>=tbbatasankomisi.Syarat5_Dari AND SUM(QtyK)<=tbbatasankomisi.Syarat5_Sampai,
                                                 IF(tbbatasankomisi.Bonus5_Jenis='PERSENTASE',tbbatasankomisi.Bonus5_Jumlah*SUM(NilaiItem)/100,tbbatasankomisi.Bonus5_Jumlah)*
                                                 IF(tbbatasankomisi.Syarat5_bKelipatan='1',TRUNCATE(SUM(QtyK)/tbbatasankomisi.Syarat5_PerKelipatan,0),1),0)
                  )))))))))))))))))))))))))) AS JumlahKomisi 
FROM (SELECT * FROM `#LOGINUSERID#_laptotalkomisi_item` GROUP BY NoForm, KodeBarang) AS ttt LEFT JOIN tbbatasankomisi  
  ON tbbatasankomisi.TextSalesman LIKE CONCAT('%; ',ttt.KodeSalesman,';%')
     AND ((tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodeBarang,';%') AND tbbatasankomisi.JenisHitung='KODE ITEM') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.NamaBarang,';%') AND tbbatasankomisi.JenisHitung='NAMA ITEM') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodeTipeBarang,';%') AND tbbatasankomisi.JenisHitung='TIPE ITEM') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodeDivisi,';%') AND tbbatasankomisi.JenisHitung='DIVISI') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodeMerk,';%') AND tbbatasankomisi.JenisHitung='MERK') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodeGrup,';%') AND tbbatasankomisi.JenisHitung='GRUP') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.KodePemasok,';%') AND tbbatasankomisi.JenisHitung='PEMASOK UTAMA') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.Add1,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #1') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.Add2,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #2') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.Add3,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #3') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.Add4,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #4') 
        OR (tbbatasankomisi.TextBarang LIKE CONCAT('%; ',ttt.Add5,';%') AND tbbatasankomisi.JenisHitung='CUSTOM #5')) 
     AND tbbatasankomisi.bHanyaLunas='1' 
WHERE ttt.TglLunas>='#TGLDARI#'
  AND ttt.TglLunas<='#TGLSAMPAI#' 
GROUP BY ttt.KodeSalesman, ttt.KodeBarang, tbbatasankomisi.Kode;

SELECT IFNULL(SUM(xyz.JumlahKomisi),0) AS JumlahKomisi, xyz.* FROM
(
SELECT t0.KodeSalesman, t0.NamaSalesman, t0.KodeKomisi, t0.JumlahKomisi FROM `#LOGINUSERID#_laptotalkomisi` AS t0 
UNION ALL 
SELECT t1.KodeSalesman, t1.NamaSalesman, t1.KodeKomisi, t1.JumlahKomisi FROM `#LOGINUSERID#_laptotalkomisi_kp0` AS t1 
UNION ALL 
SELECT t2.KodeSalesman, t2.NamaSalesman, t2.KodeKomisi, t2.JumlahKomisi FROM `#LOGINUSERID#_laptotalkomisi_kp1` AS t2
UNION ALL 
SELECT t3.KodeSalesman, t3.NamaSalesman, t3.KodeKomisi, t3.JumlahKomisi FROM `#LOGINUSERID#_laptotalkomisi_item` AS t3 
UNION ALL 
SELECT t4.KodeSalesman, t4.NamaSalesman, t4.KodeKomisi, t4.JumlahKomisi FROM `#LOGINUSERID#_laptotalkomisi_item_kp0` AS t4 
UNION ALL 
SELECT t5.KodeSalesman, t5.NamaSalesman, t5.KodeKomisi, t5.JumlahKomisi FROM `#LOGINUSERID#_laptotalkomisi_item_kp1` AS t5
) AS xyz 
GROUP BY KodeSalesman, KodeKomisi 
HAVING JumlahKomisi<>0;