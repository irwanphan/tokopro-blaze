(SELECT CONCAT(tbt.KodePemasok,'/',tbt.KodeMU) AS KodePemasok_KodeMU, IF(TipeForm='FB','Z','DN') AS OrderTipe, 
 tbt.NoForm, tbt.NoForm NoFormTampil, tbt.TglForm,
 tbt.NotaPemasok, 
 tbt.TglPemasok,
 tbt.JatuhTempo, 
 tbt.KursInfo, tbt.KodeMU, tbt.TotalNET, IF(bHutangAwal='1','',tbt.TipeForm) AS TipeForm,
 ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
  -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
    FROM tblunasbeli, tblunasbeli_item 
    WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm 
      AND tblunasbeli.TglForm<='#TGLDARI#' 
      AND tblunasbeli_item.NoFaktur=tbt.NoForm 
      AND tblunasbeli_item.TipeForm=tbt.TipeForm
   )
 ) AS Terutang
 FROM tbfakturbeli AS tbt  
 WHERE tbt.TglForm<='#TGLDARI#'
   AND tbt.TipeForm='FB'
   [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
#CABANG# 
 HAVING Terutang<>0 
 ORDER BY tbt.TipeForm DESC, tbt.NoForm ASC) 

 UNION ALL

(SELECT CONCAT(tbt.KodePemasok,'/',tbt.KodeMU) AS KodePemasok_KodeMU, IF(tbt.TipeForm='FB','Z','DN') AS OrderTipe, 
 tbt.NoForm, tbt.NoForm NoFormTampil, tbt.TglForm,
 '---' AS NotaPemasok, 
 NULL AS TglPemasok,
 NULL AS JatuhTempo, 
 tbt.KursInfo, tbt.KodeMU, -tbt.TotalNET AS TotalNET, tbt.TipeForm,
 (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
   -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
     FROM tblunasbeli, tblunasbeli_item 
     WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm 
       AND tblunasbeli.TglForm<='#TGLDARI#' 
       AND tblunasbeli_item.NoFaktur=tbt.NoForm 
       AND tblunasbeli_item.TipeForm=tbt.TipeForm
    )
 ) AS Terutang
 FROM tbfakturbeli AS tbt 
 WHERE tbt.TglForm<='#TGLDARI#'
   AND tbt.TipeForm='DN'
   [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#']
   AND tbt.NoForm NOT IN (SELECT NoFormDN FROM tbfbdn WHERE tbfbdn.NoFormDN=tbt.NoForm) 
#CABANG# 
 HAVING IF(TotalNET<0,Terutang<0,Terutang>0)
 ORDER BY tbt.TipeForm DESC, tbt.NoForm ASC) 

 UNION ALL

(SELECT CONCAT(tbt.KodePemasok,'/',tbt.KodeMU) AS KodePemasok_KodeMU, 'RJ' AS OrderTipe, 
 tbt.NoForm, tbt.NoForm NoFormTampil, tbt.TglForm, 
 CONCAT(IFNULL(tbFB.NotaPemasok,''),IF(tbTB.NotaPemasok IS NOT NULL,CONCAT('TB ',tbTB.NotaPemasok),'')) AS NotaPemasok, 
 IFNULL(tbFB.TglPemasok,tbTB.TglPemasok) TglPemasok,
 NULL AS JatuhTempo, 
 tbt.KursInfo, tbt.KodeMU, -tbt.TotalNET AS TotalNET, 'RB' AS TipeForm, 
 (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
   -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
     FROM tblunasbeli, tblunasbeli_item 
     WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm 
       AND tblunasbeli.TglForm<='#TGLDARI#' 
       AND  tblunasbeli_item.NoRetur=tbt.NoForm
     )
 ) AS Terutang
 FROM (tbreturbeli AS tbt LEFT JOIN tbfakturbeli tbFB ON tbt.FB_Teretur=tbFB.NoForm) LEFT JOIN tbterimabarang tbTB ON tbt.TB_Teretur=tbTB.NoForm  
 WHERE tbt.TglForm<='#TGLDARI#'
   [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#']
   AND tbt.NoForm NOT IN (SELECT NoFormRB FROM tbfbdn WHERE tbfbdn.NoFormRB=tbt.NoForm)  
   AND tbt.SubTotal<>0 
#CABANG# 
 HAVING Terutang<0 
 ORDER BY tbt.NoForm ASC) 

 UNION ALL 

(SELECT CONCAT(tbt.KodePemasok,'/','#MU_DEFAULT#') AS KodePemasok_KodeMU, 'SSVB' AS OrderTipe, 
 tbt.NoForm, tbt.NoForm NoFormTampil, tbt.TglSelesai AS TglForm, 
 '---' AS NotaPemasok, 
 NULL AS TglPemasok,
 NULL AS JatuhTempo, 
 '---' AS KursInfo, '#MU_DEFAULT#' AS KodeMU, tbt.TotalBiaya AS TotalNET, 'SSVB' AS TipeForm,
 ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))-(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) FROM tblunasbeli, tblunasbeli_item WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm AND tblunasbeli.TglForm<='#TGLDARI#' AND  tblunasbeli_item.NoServis=tbt.NoForm)) AS Terutang
 FROM tbservispemasok AS tbt 
 WHERE tbt.TglSelesai<='#TGLDARI#'
   [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#'] 
 HAVING Terutang>0 
 ORDER BY tbt.NoForm ASC)

 UNION ALL

(SELECT CONCAT(tbt.T_KodePemasok,'/',tbt.T_KodeMU) AS KodePemasok_KodeMU, 'TA' AS OrderTipe, 
 tbt.Kode AS NoForm, tbt.Kode NoFormTampil, tbt.T_TglRef AS TglForm, 
 '---' AS NotaPemasok, 
 NULL AS TglPemasok,
 NULL AS JatuhTempo, 
 tbt.T_KursInfo AS KursInfo, tbt.T_KodeMU AS KodeMU, tbt.T_HargaBeli AS TotalNET, 'TA' AS TipeForm,
 ((tbt.T_HargaBeli-(tbt.T_JumlahVia1+tbt.T_JumlahVia2-tbt.T_JumlahSaldo))
  -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
    FROM tblunasbeli, tblunasbeli_item 
    WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm 
      AND tblunasbeli.TglForm<='#TGLDARI#' 
      AND tblunasbeli_item.KodeAset=tbt.Kode
   )
 ) AS Terutang
 FROM tbaset AS tbt  
 WHERE tbt.T_TglRef<='#TGLDARI#'
   [IF_ONLY_KODE1_NOT_NULL:AND tbt.T_KodeMU='#KODE1#'] 
#CABANG# 
 HAVING Terutang>0 
 ORDER BY tbt.Kode ASC) 

 UNION ALL 

(SELECT CONCAT(tbt.KodePemasok,'/','#MU_DEFAULT#') AS KodePemasok_KodeMU, 'BG' AS OrderTipe, 
 tbt.NoForm, CONCAT(tbt.NamaBank,' ',tbt.NoBG) NoFormTampil, 
 tbt.JatuhTempo AS TglForm, 
 '---' AS NotaPemasok, 
 NULL AS TglPemasok,
 tbt.JatuhTempo, 
 '---' AS KursInfo, '#MU_DEFAULT#' AS KodeMU, tbt.Jumlah AS TotalNET, 'BG' AS TipeForm,
 (tbt.Jumlah-(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) FROM tblunasbeli, tblunasbeli_item WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm AND tblunasbeli.TglForm<='#TGLDARI#' AND  tblunasbeli_item.NoGiro=tbt.NoForm)) AS Terutang
 FROM tbbg AS tbt 
 WHERE tbt.JatuhTempo<='#TGLDARI#'
   AND (tbt.bTolak='1' AND tbt.KodePemasok IS NOT NULL)
   [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#'] 
#CABANG# 
 HAVING Terutang>0 
 ORDER BY tbt.NoForm ASC)

ORDER BY OrderTipe DESC, NoForm ASC