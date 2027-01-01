DROP TABLE IF EXISTS `#LOGINUSERID#_totalhutang`;
CREATE TEMPORARY TABLE `#LOGINUSERID#_totalhutang` 
SELECT 
  tbmu.Kode AS KodeMU, 
  (SELECT IFNULL(SUM(
          ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasbeli, tblunasbeli_item
             WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
               AND tblunasbeli.TglForm<='#TGLSAMPAI#'
               AND tblunasbeli_item.NoFaktur=tbt.NoForm
               AND tblunasbeli_item.TipeForm=tbt.TipeForm
            )
          )),0) 
   FROM tbfakturbeli AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='FB'
     AND tbt.KodeMU=tbmu.Kode 
#CABANG#)
  +
  (SELECT IFNULL(SUM(
          (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm<='#TGLSAMPAI#'
                AND tblunasbeli_item.NoFaktur=tbt.NoForm
                AND tblunasbeli_item.TipeForm=tbt.TipeForm
             )
          )),0)
   FROM tbfakturbeli AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='DN'
     AND tbt.KodeMU=tbmu.Kode 
#CABANG#)
  +
  (SELECT IFNULL(SUM(
          (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm<='#TGLSAMPAI#'
                AND tblunasbeli_item.NoRetur=tbt.NoForm
             )
          )),0) 
   FROM tbreturbeli AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TB_Teretur IS NULL 
     AND tbt.KodeMU=tbmu.Kode 
#CABANG#)
  +
  (SELECT IFNULL(SUM(
          ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm<='#TGLSAMPAI#'
                AND tblunasbeli_item.NoServis=tbt.NoForm
             )
          )),0) 
   FROM tbservispemasok AS tbt
   WHERE tbt.TglSelesai<='#TGLSAMPAI#'
     AND '#MUDEFAULT#'=tbmu.Kode)
  +
  (SELECT IFNULL(SUM(
          ((tbt.T_HargaBeli-(tbt.T_JumlahVia1+tbt.T_JumlahVia2-tbt.T_JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasbeli, tblunasbeli_item
             WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
               AND tblunasbeli.TglForm<='#TGLSAMPAI#'
               AND tblunasbeli_item.KodeAset=tbt.Kode
            )
          )),0) 
   FROM tbaset AS tbt
   WHERE tbt.T_TglRef<='#TGLSAMPAI#'
     AND tbt.T_KodeMU=tbmu.Kode 
#CABANG#) AS TotalHutang 
FROM tbmu;



SELECT ttt.*, 
       HutangAkhir/
       (SELECT t9.TotalHutang 
        FROM #LOGINUSERID#_totalhutang AS t9 
        WHERE t9.KodeMU=ttt.KodeMU 
       )*100 AS Persentase 


FROM (

(SELECT CONCAT(tbpemasok.Kode,'/',tbmu.Kode) AS KodePemasok_KodeMU, tbmu.Kode AS KodeMU, 

       tbpemasok.Add1 AS Pem_Add1,
       tbpemasok.Add2 AS Pem_Add2,
       tbpemasok.Add3 AS Pem_Add3,
       tbpemasok.Add4 AS Pem_Add4,
       tbpemasok.Add5 AS Pem_Add5,

       tbpemasok.Kode AS KodePemasok, tbpemasok.Nama AS NamaPemasok,

(SELECT IFNULL(SUM(Terutang),0)
FROM (
  (SELECT KodePemasok, KodeMU, ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasbeli, tblunasbeli_item
             WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
               AND tblunasbeli.TglForm<'#TGLDARI#'
               AND tblunasbeli_item.NoFaktur=tbt.NoForm
               AND tblunasbeli_item.TipeForm=tbt.TipeForm
            )
          ) AS Terutang
   FROM tbfakturbeli AS tbt
   WHERE tbt.TglForm<'#TGLDARI#'
     AND tbt.TipeForm='FB' 
#CABANG# 
   HAVING Terutang<>0)
 UNION ALL
  (SELECT KodePemasok, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm<'#TGLDARI#'
                AND tblunasbeli_item.NoFaktur=tbt.NoForm
                AND tblunasbeli_item.TipeForm=tbt.TipeForm
             )
          ) AS Terutang
   FROM tbfakturbeli AS tbt
   WHERE tbt.TglForm<'#TGLDARI#'
     AND tbt.TipeForm='DN' 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePemasok, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm<'#TGLDARI#'
                AND tblunasbeli_item.NoRetur=tbt.NoForm
             )
          ) AS Terutang
   FROM tbreturbeli AS tbt
   WHERE tbt.TglForm<'#TGLDARI#'
     AND tbt.TB_Teretur IS NULL 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePemasok, '#MU_DEFAULT#' AS KodeMU, ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm<'#TGLDARI#'
                AND tblunasbeli_item.NoServis=tbt.NoForm
             )
          ) AS Terutang
   FROM tbservispemasok AS tbt
   WHERE tbt.TglSelesai<'#TGLDARI#'
   HAVING Terutang>0)
 UNION ALL
  (SELECT T_KodePemasok AS KodePemasok, T_KodeMU AS KodeMU, ((tbt.T_HargaBeli-(tbt.T_JumlahVia1+tbt.T_JumlahVia2-tbt.T_JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasbeli, tblunasbeli_item
             WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
               AND tblunasbeli.TglForm<'#TGLDARI#'
               AND tblunasbeli_item.KodeAset=tbt.Kode
            )
          ) AS Terutang
   FROM tbaset AS tbt
   WHERE tbt.T_TglRef<'#TGLDARI#' 
#CABANG# 
   HAVING Terutang>0)
) AS tb1
WHERE KodePemasok=tbpemasok.Kode
  AND KodeMU=tbmu.Kode) AS HutangAwal,


(SELECT IFNULL(SUM(Terutang),0)
FROM (
  (SELECT KodePemasok, KodeMU, ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasbeli, tblunasbeli_item
             WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
               AND tblunasbeli.TglForm<='#TGLSAMPAI#'
               AND tblunasbeli_item.NoFaktur=tbt.NoForm
               AND tblunasbeli_item.TipeForm=tbt.TipeForm
            )
          ) AS Terutang
   FROM tbfakturbeli AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='FB' 
#CABANG# 
   HAVING Terutang<>0)
 UNION ALL
  (SELECT KodePemasok, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm<='#TGLSAMPAI#'
                AND tblunasbeli_item.NoFaktur=tbt.NoForm
                AND tblunasbeli_item.TipeForm=tbt.TipeForm
             )
          ) AS Terutang
   FROM tbfakturbeli AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='DN' 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePemasok, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm<='#TGLSAMPAI#'
                AND tblunasbeli_item.NoRetur=tbt.NoForm
             )
          ) AS Terutang
   FROM tbreturbeli AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TB_Teretur IS NULL 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePemasok, '#MU_DEFAULT#' AS KodeMU, ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm<='#TGLSAMPAI#'
                AND tblunasbeli_item.NoServis=tbt.NoForm
             )
          ) AS Terutang
   FROM tbservispemasok AS tbt
   WHERE tbt.TglSelesai<='#TGLSAMPAI#'
   HAVING Terutang>0)
 UNION ALL
  (SELECT T_KodePemasok AS KodePemasok, T_KodeMU AS KodeMU, ((tbt.T_HargaBeli-(tbt.T_JumlahVia1+tbt.T_JumlahVia2-tbt.T_JumlahSaldo))
           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasbeli, tblunasbeli_item
             WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
               AND tblunasbeli.TglForm<='#TGLSAMPAI#'
               AND tblunasbeli_item.KodeAset=tbt.Kode
            )
          ) AS Terutang
   FROM tbaset AS tbt
   WHERE tbt.T_TglRef<='#TGLSAMPAI#' 
#CABANG# 
   HAVING Terutang>0)
) AS tb1
WHERE KodePemasok=tbpemasok.Kode
  AND KodeMU=tbmu.Kode) AS HutangAkhir,


(SELECT IFNULL(SUM(Terutang),0)
FROM (
  (SELECT KodePemasok, KodeMU, ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))) AS Terutang
   FROM tbfakturbeli AS tbt
   WHERE tbt.TglForm>='#TGLDARI#'
     AND tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='FB' 
#CABANG# 
   HAVING Terutang<>0)
 UNION ALL
  (SELECT KodePemasok, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))) AS Terutang
   FROM tbfakturbeli AS tbt
   WHERE tbt.TglForm>='#TGLDARI#'
     AND tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='DN' 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePemasok, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))) AS Terutang
   FROM tbreturbeli AS tbt
   WHERE tbt.TglForm>='#TGLDARI#'
     AND tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TB_Teretur IS NULL  
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePemasok, '#MU_DEFAULT#' AS KodeMU, ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))) AS Terutang
   FROM tbservispemasok AS tbt
   WHERE tbt.TglSelesai>='#TGLDARI#'
     AND tbt.TglSelesai<='#TGLSAMPAI#' 
   HAVING Terutang>0)
 UNION ALL
  (SELECT T_KodePemasok AS KodePemasok, T_KodeMU AS KodeMU, ((tbt.T_HargaBeli-(tbt.T_JumlahVia1+tbt.T_JumlahVia2-tbt.T_JumlahSaldo))) AS Terutang
   FROM tbaset AS tbt
   WHERE tbt.T_TglRef>='#TGLDARI#'
     AND tbt.T_TglRef<='#TGLSAMPAI#' 
#CABANG# 
   HAVING Terutang>0)
) AS tb1
WHERE KodePemasok=tbpemasok.Kode
  AND KodeMU=tbmu.Kode) AS Penambahan,


(SELECT IFNULL(SUM(Terutang),0)
FROM (
  (SELECT KodePemasok, KodeMU, (
            (SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasbeli, tblunasbeli_item
             WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
               AND tblunasbeli.TglForm>='#TGLDARI#'
               AND tblunasbeli.TglForm<='#TGLSAMPAI#'
               AND tblunasbeli_item.NoFaktur=tbt.NoForm
               AND tblunasbeli_item.TipeForm=tbt.TipeForm
            )
          ) AS Terutang
   FROM tbfakturbeli AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='FB' 
#CABANG# 
   HAVING Terutang<>0)
 UNION ALL
  (SELECT KodePemasok, KodeMU, (
             (SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm>='#TGLDARI#'
                AND tblunasbeli.TglForm<='#TGLSAMPAI#'
                AND tblunasbeli_item.NoFaktur=tbt.NoForm
                AND tblunasbeli_item.TipeForm=tbt.TipeForm
             )
          ) AS Terutang
   FROM tbfakturbeli AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TipeForm='DN' 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePemasok, KodeMU, (
             (SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm>='#TGLDARI#'
                AND tblunasbeli.TglForm<='#TGLSAMPAI#'
                AND tblunasbeli_item.NoRetur=tbt.NoForm
             )
          ) AS Terutang
   FROM tbreturbeli AS tbt
   WHERE tbt.TglForm<='#TGLSAMPAI#'
     AND tbt.TB_Teretur IS NULL 
#CABANG# 
   HAVING Terutang<0)
 UNION ALL
  (SELECT KodePemasok, '#MU_DEFAULT#' AS KodeMU, (
             (SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
              FROM tblunasbeli, tblunasbeli_item
              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                AND tblunasbeli.TglForm>='#TGLDARI#'
                AND tblunasbeli.TglForm<='#TGLSAMPAI#'
                AND tblunasbeli_item.NoServis=tbt.NoForm
             )
          ) AS Terutang
   FROM tbservispemasok AS tbt
   WHERE tbt.TglSelesai<='#TGLSAMPAI#' 
   HAVING Terutang>0)
 UNION ALL
  (SELECT T_KodePemasok AS KodePemasok, T_KodeMU AS KodeMU, (
            (SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
             FROM tblunasbeli, tblunasbeli_item
             WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
               AND tblunasbeli.TglForm>='#TGLDARI#'
               AND tblunasbeli.TglForm<='#TGLSAMPAI#'
               AND tblunasbeli_item.KodeAset=tbt.Kode
            )
          ) AS Terutang
   FROM tbaset AS tbt
   WHERE tbt.T_TglRef<='#TGLSAMPAI#' 
#CABANG# 
   HAVING Terutang>0)
) AS tb1
WHERE KodePemasok=tbpemasok.Kode
  AND KodeMU=tbmu.Kode) AS Pelunasan 


FROM tbpemasok, tbmu
WHERE (tbpemasok.bNonAktif='0' OR tbpemasok.bNonAktif='1')
ORDER BY tbpemasok.bNonAktif ASC, tbpemasok.Kode ASC)) AS ttt 
