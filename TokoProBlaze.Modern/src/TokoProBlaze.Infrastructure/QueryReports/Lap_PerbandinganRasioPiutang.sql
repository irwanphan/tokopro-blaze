DROP TABLE IF EXISTS `#LOGINUSERID#_totalpiutang`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_totalpiutang` 
SELECT 
  tbmu.Kode AS KodeMU, 
  (SELECT IFNULL(SUM(
          ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasjual, tblunasjual_item
             WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
               AND tblunasjual.TglForm<='#TGLSAMPAI#'
               AND tblunasjual_item.NoFaktur=tbt.NoForm
               AND tblunasjual_item.TipeForm=tbt.TipeForm 
               #APPROVAL# 
            )
          )),0) 
   FROM tbfakturjual AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='FJ'
     AND tbt.KodeMU=tbmu.Kode 
#CABANG#)
  +
  (SELECT IFNULL(SUM(
          (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm<='#TGLSAMPAI#'
                AND tblunasjual_item.NoFaktur=tbt.NoForm
                AND tblunasjual_item.TipeForm=tbt.TipeForm
                #APPROVAL# 
             )
          )),0)
   FROM tbfakturjual AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='CN'
     AND tbt.KodeMU=tbmu.Kode 
#CABANG#)
  +
  (SELECT IFNULL(SUM(
          (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm<='#TGLSAMPAI#'
                AND tblunasjual_item.NoRetur=tbt.NoForm
                #APPROVAL# 
             )
          )),0) 
   FROM tbreturjual AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.KB_Teretur IS NULL 
     AND tbt.KodeMU=tbmu.Kode 
#CABANG#)
  +
  (SELECT IFNULL(SUM(
          ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm<='#TGLSAMPAI#'
                AND tblunasjual_item.NoServis=tbt.NoForm
                #APPROVAL# 
             )
          )),0) 
   FROM tbservispelanggan AS tbt
   WHERE tbt.TglSelesai<='#TGLSAMPAI#'
     AND '#MUDEFAULT#'=tbmu.Kode)
  +
  (SELECT IFNULL(SUM(
          ((tbt.K_HargaJual-(tbt.K_JumlahVia1+tbt.K_JumlahVia2-tbt.K_JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasjual, tblunasjual_item
             WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
               AND tblunasjual.TglForm<='#TGLSAMPAI#'
               AND tblunasjual_item.KodeAset=tbt.Kode
               #APPROVAL# 
            )
          )),0) 
   FROM tbaset AS tbt
   WHERE tbt.K_TglRef<='#TGLSAMPAI#'
     AND tbt.K_KodeMU=tbmu.Kode 
#CABANG#) AS TotalPiutang 
FROM tbmu;



SELECT ttt.*, 
       PiutangAkhir/
       (SELECT t9.TotalPiutang 
        FROM #LOGINUSERID#_totalpiutang AS t9 
        WHERE t9.KodeMU=ttt.KodeMU 
       )*100 AS Persentase 


FROM (

(SELECT CONCAT(tbpelanggan.Kode,'/',tbmu.Kode) AS KodePelanggan_KodeMU, tbmu.Kode AS KodeMU, 
       tbpelanggan.KodeTipePelanggan, tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, 

       tbpelanggan.Add1 AS Pel_Add1,
       tbpelanggan.Add2 AS Pel_Add2,
       tbpelanggan.Add3 AS Pel_Add3,
       tbpelanggan.Add4 AS Pel_Add4,
       tbpelanggan.Add5 AS Pel_Add5,

       tbpelanggan.Kode AS KodePelanggan, tbpelanggan.Nama AS NamaPelanggan,
       tbpelanggan.KodeSalesman, (SELECT tbsalesman.Nama FROM tbsalesman WHERE tbsalesman.Kode=tbpelanggan.KodeSalesman) AS NamaSalesman, 

(SELECT IFNULL(SUM(Terutang),0)
FROM (
  (SELECT KodePelanggan, KodeMU, ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasjual, tblunasjual_item
             WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
               AND tblunasjual.TglForm<'#TGLDARI#'
               AND tblunasjual_item.NoFaktur=tbt.NoForm
               AND tblunasjual_item.TipeForm=tbt.TipeForm 
                #APPROVAL# 
            )
          ) AS Terutang
   FROM tbfakturjual AS tbt
   WHERE tbt.TglForm<'#TGLDARI#'
     AND tbt.TipeForm='FJ' 
#CABANG# 
   HAVING Terutang<>0)
 UNION ALL
  (SELECT KodePelanggan, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm<'#TGLDARI#'
                AND tblunasjual_item.NoFaktur=tbt.NoForm
                AND tblunasjual_item.TipeForm=tbt.TipeForm 
                #APPROVAL# 
             )
          ) AS Terutang
   FROM tbfakturjual AS tbt
   WHERE tbt.TglForm<'#TGLDARI#'
     AND tbt.TipeForm='CN' 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePelanggan, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm<'#TGLDARI#'
                AND tblunasjual_item.NoRetur=tbt.NoForm 
                #APPROVAL# 
             )
          ) AS Terutang
   FROM tbreturjual AS tbt
   WHERE tbt.TglForm<'#TGLDARI#'
     AND tbt.KB_Teretur IS NULL 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePelanggan, '#MU_DEFAULT#' AS KodeMU, ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm<'#TGLDARI#'
                AND tblunasjual_item.NoServis=tbt.NoForm 
                #APPROVAL# 
             )
          ) AS Terutang
   FROM tbservispelanggan AS tbt
   WHERE tbt.TglSelesai<'#TGLDARI#'
   HAVING Terutang>0)
 UNION ALL
  (SELECT K_KodePelanggan AS KodePelanggan, K_KodeMU AS KodeMU, ((tbt.K_HargaJual-(tbt.K_JumlahVia1+tbt.K_JumlahVia2-tbt.K_JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasjual, tblunasjual_item
             WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
               AND tblunasjual.TglForm<'#TGLDARI#'
               AND tblunasjual_item.KodeAset=tbt.Kode 
                #APPROVAL# 
            )
          ) AS Terutang
   FROM tbaset AS tbt
   WHERE tbt.K_TglRef<'#TGLDARI#' 
#CABANG# 
   HAVING Terutang>0)
) AS tb1
WHERE KodePelanggan=tbpelanggan.Kode
  AND KodeMU=tbmu.Kode) AS PiutangAwal,


(SELECT IFNULL(SUM(Terutang),0)
FROM (
  (SELECT KodePelanggan, KodeMU, ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasjual, tblunasjual_item
             WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
               AND tblunasjual.TglForm<='#TGLSAMPAI#'
               AND tblunasjual_item.NoFaktur=tbt.NoForm
               AND tblunasjual_item.TipeForm=tbt.TipeForm 
                #APPROVAL# 
            )
          ) AS Terutang
   FROM tbfakturjual AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='FJ' 
#CABANG# 
   HAVING Terutang<>0)
 UNION ALL
  (SELECT KodePelanggan, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm<='#TGLSAMPAI#'
                AND tblunasjual_item.NoFaktur=tbt.NoForm
                AND tblunasjual_item.TipeForm=tbt.TipeForm 
                #APPROVAL# 
             )
          ) AS Terutang
   FROM tbfakturjual AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='CN' 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePelanggan, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm<='#TGLSAMPAI#'
                AND tblunasjual_item.NoRetur=tbt.NoForm 
                #APPROVAL# 
             )
          ) AS Terutang
   FROM tbreturjual AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.KB_Teretur IS NULL  
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePelanggan, '#MU_DEFAULT#' AS KodeMU, ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm<='#TGLSAMPAI#'
                AND tblunasjual_item.NoServis=tbt.NoForm 
                #APPROVAL# 
             )
          ) AS Terutang
   FROM tbservispelanggan AS tbt
   WHERE tbt.TglSelesai<='#TGLSAMPAI#'
   HAVING Terutang>0)
 UNION ALL
  (SELECT K_KodePelanggan AS KodePelanggan, K_KodeMU AS KodeMU, ((tbt.K_HargaJual-(tbt.K_JumlahVia1+tbt.K_JumlahVia2-tbt.K_JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasjual, tblunasjual_item
             WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
               AND tblunasjual.TglForm<='#TGLSAMPAI#'
               AND tblunasjual_item.KodeAset=tbt.Kode 
                #APPROVAL# 
            )
          ) AS Terutang
   FROM tbaset AS tbt
   WHERE tbt.K_TglRef<='#TGLSAMPAI#' 
#CABANG# 
   HAVING Terutang>0)
) AS tb1
WHERE KodePelanggan=tbpelanggan.Kode
  AND KodeMU=tbmu.Kode) AS PiutangAkhir,


(SELECT IFNULL(SUM(Terutang),0)
FROM (
  (SELECT KodePelanggan, KodeMU, ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))) AS Terutang
   FROM tbfakturjual AS tbt
   WHERE tbt.TglForm>='#TGLDARI#'
     AND tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='FJ' 
#CABANG# 
   HAVING Terutang<>0)
 UNION ALL
  (SELECT KodePelanggan, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))) AS Terutang
   FROM tbfakturjual AS tbt
   WHERE tbt.TglForm>='#TGLDARI#'
     AND tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='CN' 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePelanggan, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))) AS Terutang
   FROM tbreturjual AS tbt
   WHERE tbt.TglForm>='#TGLDARI#'
     AND tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.KB_Teretur IS NULL 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePelanggan, '#MU_DEFAULT#' AS KodeMU, ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))) AS Terutang
   FROM tbservispelanggan AS tbt
   WHERE tbt.TglSelesai>='#TGLDARI#'
     AND tbt.TglSelesai<='#TGLSAMPAI#'
   HAVING Terutang>0)
 UNION ALL
  (SELECT K_KodePelanggan AS KodePelanggan, K_KodeMU AS KodeMU, ((tbt.K_HargaJual-(tbt.K_JumlahVia1+tbt.K_JumlahVia2-tbt.K_JumlahSaldo))) AS Terutang
   FROM tbaset AS tbt
   WHERE tbt.K_TglRef>='#TGLDARI#'
     AND tbt.K_TglRef<='#TGLSAMPAI#' 
#CABANG# 
   HAVING Terutang>0)
) AS tb1
WHERE KodePelanggan=tbpelanggan.Kode
  AND KodeMU=tbmu.Kode) AS Penambahan,


(SELECT IFNULL(SUM(Terutang),0)
FROM (
  (SELECT KodePelanggan, KodeMU, (
            (SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasjual, tblunasjual_item
             WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
               AND tblunasjual.TglForm>='#TGLDARI#'
               AND tblunasjual.TglForm<='#TGLSAMPAI#'
               AND tblunasjual_item.NoFaktur=tbt.NoForm
               AND tblunasjual_item.TipeForm=tbt.TipeForm 
                #APPROVAL# 
            )
          ) AS Terutang
   FROM tbfakturjual AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='FJ' 
#CABANG# 
   HAVING Terutang<>0)
 UNION ALL
  (SELECT KodePelanggan, KodeMU, (
             (SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm>='#TGLDARI#'
                AND tblunasjual.TglForm<='#TGLSAMPAI#'
                AND tblunasjual_item.NoFaktur=tbt.NoForm
                AND tblunasjual_item.TipeForm=tbt.TipeForm 
                #APPROVAL# 
             )
          ) AS Terutang
   FROM tbfakturjual AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='CN' 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePelanggan, KodeMU, (
             (SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm>='#TGLDARI#'
                AND tblunasjual.TglForm<='#TGLSAMPAI#'
                AND tblunasjual_item.NoRetur=tbt.NoForm 
                #APPROVAL# 
             )
          ) AS Terutang
   FROM tbreturjual AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#' 
     AND tbt.KB_Teretur IS NULL 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePelanggan, '#MU_DEFAULT#' AS KodeMU, (
             (SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasjual, tblunasjual_item
              WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
                AND tblunasjual.TglForm>='#TGLDARI#'
                AND tblunasjual.TglForm<='#TGLSAMPAI#'
                AND tblunasjual_item.NoServis=tbt.NoForm 
                #APPROVAL# 
             )
          ) AS Terutang
   FROM tbservispelanggan AS tbt
   WHERE tbt.TglSelesai<='#TGLSAMPAI#'
   HAVING Terutang>0)
 UNION ALL
  (SELECT K_KodePelanggan AS KodePelanggan, K_KodeMU AS KodeMU, (
            (SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasjual, tblunasjual_item
             WHERE tblunasjual.NoForm=tblunasjual_item.NoForm
               AND tblunasjual.TglForm>='#TGLDARI#'
               AND tblunasjual.TglForm<='#TGLSAMPAI#'
               AND tblunasjual_item.KodeAset=tbt.Kode 
                #APPROVAL# 
            )
          ) AS Terutang
   FROM tbaset AS tbt
   WHERE tbt.K_TglRef<='#TGLSAMPAI#' 
#CABANG# 
   HAVING Terutang>0)
) AS tb1
WHERE KodePelanggan=tbpelanggan.Kode
  AND KodeMU=tbmu.Kode) AS Pelunasan 


FROM tbpelanggan, tbmu
WHERE (tbpelanggan.bNonAktif='0' OR tbpelanggan.bNonAktif='1') 
#CABANG_PELANGGAN# 
ORDER BY tbpelanggan.bNonAktif ASC, tbpelanggan.Kode ASC)) AS ttt 
