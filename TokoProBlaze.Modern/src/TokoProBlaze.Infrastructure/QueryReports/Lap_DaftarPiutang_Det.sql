(SELECT CONCAT(tbt.KodePelanggan,'/',tbt.KodeMU) AS KodePelanggan_KodeMU, IF(TipeForm='FJ','Z','CN') AS OrderTipe, 
 tbt.NoForm, tbt.NoForm NoFormTampil, 
 tbt.TglForm,
 tbt.JatuhTempo, 
 tbt.KursInfo, tbt.KodeMU, tbt.TotalNET, IF(bPiutangAwal='1','',tbt.TipeForm) AS TipeForm,
 ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
  -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
    FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm 
    WHERE tblunasjual.TglForm<='#TGLDARI#' 
      AND tblunasjual_item.NoFaktur=tbt.NoForm 
      AND tblunasjual_item.TipeForm=tbt.TipeForm 
      #APPROVAL# 
   )
 )-IF(tbpelanggan.KodeTipePajak='02' OR tbpelanggan.KodeTipePajak='03',tbt.TotalPajak,0) AS Terutang,
 IF(tbpelanggan.KodeTipePajak='02' OR tbpelanggan.KodeTipePajak='03',tbt.TotalPajak,0) PPNDipungutBendaharawan 
 FROM tbfakturjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode 
 WHERE tbt.TglForm<='#TGLDARI#'
   AND tbt.TipeForm='FJ'
   [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
 #CABANG# 
 HAVING Terutang<>0) 

 UNION ALL

(SELECT CONCAT(tbt.KodePelanggan,'/',tbt.KodeMU) AS KodePelanggan_KodeMU, IF(tbt.TipeForm='FJ','Z','CN') AS OrderTipe, 
 tbt.NoForm, tbt.NoForm NoFormTampil, 
 tbt.TglForm,
 NULL AS JatuhTempo, 
 tbt.KursInfo, tbt.KodeMU, -tbt.TotalNET AS TotalNET, tbt.TipeForm,
 (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
   -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
     FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm 
     WHERE tblunasjual.TglForm<='#TGLDARI#' 
       AND tblunasjual_item.NoFaktur=tbt.NoForm 
       AND tblunasjual_item.TipeForm=tbt.TipeForm 
       #APPROVAL# 
    )
 ) AS Terutang,
 0 PPNDipungutBendaharawan 
 FROM tbfakturjual AS tbt 
 WHERE tbt.TglForm<='#TGLDARI#'
   AND tbt.TipeForm='CN'
   [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#']
   AND NOT EXISTS (SELECT 1 FROM tbfjcn WHERE tbfjcn.NoFormCN=tbt.NoForm) 
 #CABANG# 
 HAVING Terutang<0) 

 UNION ALL

(SELECT CONCAT(tbt.KodePelanggan,'/',tbt.KodeMU) AS KodePelanggan_KodeMU, 'RJ' AS OrderTipe, 
 tbt.NoForm, tbt.NoForm NoFormTampil, 
 tbt.TglForm, 
 NULL AS JatuhTempo, 
 tbt.KursInfo, tbt.KodeMU, -tbt.TotalNET AS TotalNET, 'RJ' AS TipeForm, 
 (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)) 
   -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
     FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm 
     WHERE tblunasjual.TglForm<='#TGLDARI#' 
       AND tblunasjual_item.NoRetur=tbt.NoForm
       #APPROVAL# 
    )
 ) AS Terutang,
 0 PPNDipungutBendaharawan 
 FROM tbreturjual AS tbt 
 WHERE tbt.TglForm<='#TGLDARI#' 
   [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
   AND NOT EXISTS (SELECT 1 FROM tbfjcn WHERE tbfjcn.NoFormRJ=tbt.NoForm) 
 #CABANG# 
 HAVING Terutang<0) 

 UNION ALL 

(SELECT CONCAT(tbt.KodePelanggan,'/','#MU_DEFAULT#') AS KodePelanggan_KodeMU, 'SSVJ' AS OrderTipe, 
 tbt.NoForm, tbt.NoForm NoFormTampil, 
 tbt.TglSelesai AS TglForm,
 NULL AS JatuhTempo, 
 '---' AS KursInfo, '#MU_DEFAULT#' AS KodeMU, tbt.TotalBiaya AS TotalNET, 'SSVJ' AS TipeForm,
 ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
  -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
    FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm 
    WHERE tblunasjual.TglForm<='#TGLDARI#' 
      AND tblunasjual_item.NoServis=tbt.NoForm 
      #APPROVAL# 
    )
 ) AS Terutang,
 0 PPNDipungutBendaharawan 
 FROM tbservispelanggan AS tbt 
 WHERE tbt.TglSelesai<='#TGLDARI#'
   [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#']
 HAVING Terutang>0)

 UNION ALL

(SELECT CONCAT(tbt.K_KodePelanggan,'/',tbt.K_KodeMU) AS KodePelanggan_KodeMU, 'KA' AS OrderTipe, 
 tbt.Kode AS NoForm, tbt.Kode NoFormTampil, 
 tbt.K_TglRef AS TglForm, 
 NULL AS JatuhTempo, 
 tbt.K_KursInfo AS KursInfo, tbt.K_KodeMU AS KodeMU, tbt.K_HargaJual AS TotalNET, 'KA' AS TipeForm,
 ((tbt.K_HargaJual-(tbt.K_JumlahVia1+tbt.K_JumlahVia2-tbt.K_JumlahSaldo))
  -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
    FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm 
    WHERE tblunasjual.TglForm<='#TGLDARI#' 
      AND tblunasjual_item.KodeAset=tbt.Kode 
      #APPROVAL# 
   )
 ) AS Terutang,
 0 PPNDipungutBendaharawan 
 FROM tbaset AS tbt  
 WHERE tbt.K_TglRef<='#TGLDARI#'
   AND tbt.K_Status='J'
   [IF_ONLY_KODE1_NOT_NULL:AND tbt.K_KodeMU='#KODE1#']
 #CABANG# 
 HAVING Terutang>0) 

 UNION ALL 

(SELECT CONCAT(tbt.KodePelanggan,'/','#MU_DEFAULT#') AS KodePelanggan_KodeMU, 'BG' AS OrderTipe, 
 tbt.NoForm, CONCAT(tbt.NamaBank,' ',tbt.NoBG) NoFormTampil, 
 tbt.JatuhTempo AS TglForm, 
 tbt.JatuhTempo, 
 '---' AS KursInfo, '#MU_DEFAULT#' AS KodeMU, tbt.Jumlah AS TotalNET, 'BG' AS TipeForm,
 (tbt.Jumlah
  -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
    FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm 
    WHERE tblunasjual.TglForm<='#TGLDARI#' 
      AND tblunasjual_item.NoGiro=tbt.NoForm
      #APPROVAL# 
    )
 ) AS Terutang,
 0 PPNDipungutBendaharawan 
 FROM tbbg AS tbt 
 WHERE tbt.JatuhTempo<='#TGLDARI#'
   AND (tbt.bTolak='1' AND tbt.KodePelanggan IS NOT NULL)
   [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#']
 #CABANG# 
 HAVING Terutang>0)

ORDER BY OrderTipe DESC, NoForm ASC