SET collation_connection='latin1_swedish_ci';
DROP TABLE IF EXISTS `#LOGINUSERID#_lapkomisiperitem`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_lapkomisiperitem` 
SELECT bLunas, TipeForm, NoForm, TglForm, TglLunas,
       KodeBarang, NamaBarang, KodeBarangNamaBarang, KodeSalesman, tbsalesman.Nama AS NamaSalesman, 
       KodeTipeBarang, KodeDivisi, KodeMerk, KodeGrup, KodePemasok, Add1, Add2, Add3, Add4, Add5, 
       QtyK*IF(TipeForm='RJ',-1,1) AS QtyK, 
       QtySat1*IF(TipeForm='RJ',-1,1) AS QtySat1, 
       QtySat2*IF(TipeForm='RJ',-1,1) AS QtySat2, 
       QtySat3*IF(TipeForm='RJ',-1,1) AS QtySat3, 
       QtySat4*IF(TipeForm='RJ',-1,1) AS QtySat4, 
tbbatasankomisi.Kode KodeKomisi, 
       SUM(IF(tbbatasankomisi.CaraHitung='JUMLAH', 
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
                  )))))))))))))))))))))))))))
       *IF(TipeForm='RJ',-1,1) AS KomisiPerFaktur,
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
      [IF_ONLY_KODE2_NOT_NULL:AND tbitem.KodeBarang='#KODE2#'] 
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
      [IF_ONLY_KODE2_NOT_NULL:AND tbitem.KodeBarang='#KODE2#'] 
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
      [IF_ONLY_KODE2_NOT_NULL:AND tbitem.KodeBarang='#KODE2#'] 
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
      [IF_ONLY_KODE2_NOT_NULL:AND tbitem.KodeBarang='#KODE2#'] 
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
  GROUP BY tbsalesman.Kode, tb0.KodeBarang, tb0.TipeForm, tb0.NoForm 
  ORDER BY tbsalesman.Kode ASC, tb0.KodeBarang ASC;

DROP TABLE IF EXISTS `#LOGINUSERID#_lapkomisiperitem_kf`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_lapkomisiperitem_kf` 
SELECT ttt.KodeSalesman, ttt.KodeBarang, 
   SUM(ttt.NilaiItem) AS TOTNilaiItem,
   SUM(ttt.QtyK) AS TOTQtyK,
   SUM(ttt.KomisiPerFaktur) AS TOTKomisiPerFaktur 
FROM `#LOGINUSERID#_lapkomisiperitem` AS ttt 
GROUP BY ttt.KodeSalesman, ttt.KodeBarang;

DROP TABLE IF EXISTS `#LOGINUSERID#_lapkomisiperitem_kp0`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_lapkomisiperitem_kp0` 
SELECT ttt.KodeSalesman, ttt.KodeBarang, 
    (SELECT 
     SUM(IF(tbbatasankomisi.CaraHitung='JUMLAH', 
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
                  )))))))))))))))))))))))))))
    FROM tbbatasankomisi
    WHERE tbbatasankomisi.TextSalesman LIKE CONCAT('%; ',ttt.KodeSalesman,';%')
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
      AND tbbatasankomisi.bHanyaLunas='0') AS KomisiPerPeriode 
FROM `#LOGINUSERID#_lapkomisiperitem` AS ttt 
WHERE ttt.TglForm>='#TGLDARI#'
  AND ttt.TglForm<='#TGLSAMPAI#' 
GROUP BY ttt.KodeSalesman, ttt.KodeBarang;

DROP TABLE IF EXISTS `#LOGINUSERID#_lapkomisiperitem_kp1`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_lapkomisiperitem_kp1` 
SELECT ttt.KodeSalesman, ttt.KodeBarang, 
    (SELECT 
     SUM(IF(tbbatasankomisi.CaraHitung='JUMLAH', 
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
                  )))))))))))))))))))))))))))
    FROM tbbatasankomisi
    WHERE tbbatasankomisi.TextSalesman LIKE CONCAT('%; ',ttt.KodeSalesman,';%')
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
      AND tbbatasankomisi.bHanyaLunas='1') AS KomisiPerPeriode 
FROM `#LOGINUSERID#_lapkomisiperitem` AS ttt 
WHERE ttt.TglLunas>='#TGLDARI#'
  AND ttt.TglLunas<='#TGLSAMPAI#' 
GROUP BY ttt.KodeSalesman, ttt.KodeBarang;



SET @KomisiPerPeriode:=0;
SELECT DATE_FORMAT(TglForm,'%d/%m/%Y') AS TglForm,
       IF(bLunas='0',NULL,DATE_FORMAT(TglLunas,'%d/%m/%Y')) AS TglLunas,
	 ttttt.* 
FROM (
   SELECT 
       QTY_FORMAT(ttt.KodeBarang,ttt.QtyK,NULL,' ',',') AS Qty,
       ttt.*, 
       @KomisiPerPeriode:=IFNULL((SELECT SUM(tb0.KomisiPerPeriode)
                                  FROM `#LOGINUSERID#_lapkomisiperitem_kp0` AS tb0
                                  WHERE tb0.KodeSalesman=ttt.KodeSalesman
                                    AND tb0.KodeBarang=ttt.KodeBarang),0)+
                          IFNULL((SELECT SUM(tb1.KomisiPerPeriode)
                                  FROM `#LOGINUSERID#_lapkomisiperitem_kp1` AS tb1
                                  WHERE tb1.KodeSalesman=ttt.KodeSalesman
                                    AND tb1.KodeBarang=ttt.KodeBarang),0)
                          AS KomisiPerPeriode,
       QTY_FORMAT(ttt.KodeBarang,IFNULL(tf.TOTQtyK,0),NULL,' ',',') AS TotQty,
       @KomisiPerPeriode+IFNULL(tf.TOTKomisiPerFaktur,0) AS TotalKomisi
   FROM `#LOGINUSERID#_lapkomisiperitem` AS ttt, `#LOGINUSERID#_lapkomisiperitem_kf` AS tf
   WHERE tf.KodeSalesman=ttt.KodeSalesman
     AND tf.KodeBarang=ttt.KodeBarang
) ttttt 
WHERE TotalKomisi<>0;