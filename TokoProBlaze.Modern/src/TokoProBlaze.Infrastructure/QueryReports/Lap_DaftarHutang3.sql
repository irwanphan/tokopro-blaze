(SELECT tbt.NoForm, tbt.NoForm NoTampil, tbt.NoPrefix, 
	 tbt.NotaPemasok, tbt.TglPemasok,
       tbt.TglForm, 
       tbt.JatuhTempo, 
 	 tbt.Termin, tbt.KodeSB, tbt.KodePemasok, 
	 tbt.KodeGudang, 
	 tbt.KodeMU, tbt.KursMU, tbt.KursInfo,
	 tbt.SubTotal, tbt.Diskon2, tbt.TotalDiskon2, tbt.KodePajak, tbt.bInclusive, tbt.DPP, tbt.TotalPajak, tbt.TotalNET,
	 tbt.TotalJenis, tbt.TotalQty, tbt.Catatan, tbt.bCetak, tbt.TipeForm, tbt.bHutangAwal,
	 tbpemasok.Nama NamaPemasok, tbpemasok.Kota,
       tbpemasok.Add1 AS Pem_Add1,
       tbpemasok.Add2 AS Pem_Add2,
       tbpemasok.Add3 AS Pem_Add3,
       tbpemasok.Add4 AS Pem_Add4,
       tbpemasok.Add5 AS Pem_Add5,
  	      #NAMAPROYEK#
   	      #DIPERIKSAOLEH#
       ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
        -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
          FROM tblunasbeli, tblunasbeli_item 
          WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm 
            AND tblunasbeli_item.NoFaktur=tbt.NoForm 
            AND tblunasbeli_item.TipeForm=tbt.TipeForm
         )
       ) AS Terutang 
FROM (tbfakturbeli AS tbt LEFT JOIN tbpemasok ON tbt.KodePemasok=tbpemasok.Kode) #JOINTABELPROYEK# #JOINTABELDIPERIKSA-FJ# 
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.TipeForm='FB' 
  [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#']
  AND tbt.bLunas='0' 
  #CABANG#)

UNION ALL 

(SELECT tbt.NoForm, tbt.NoForm NoTampil, tbt.NoPrefix, 
	 '---' NotaPemasok, NULL TglPemasok,
       tbt.TglForm, 
       NULL AS JatuhTempo, 
 	 NULL Termin, NULL KodeSB, tbt.KodePemasok, 
	 NULL KodeGudang, 
	 tbt.KodeMU, tbt.KursMU, tbt.KursInfo,
	 -tbt.SubTotal, tbt.Diskon2, -tbt.TotalDiskon2, tbt.KodePajak, tbt.bInclusive, -tbt.DPP, -tbt.TotalPajak, -tbt.TotalNET,
	 tbt.TotalJenis, tbt.TotalQty, tbt.Catatan, tbt.bCetak, tbt.TipeForm, tbt.bHutangAwal,
	 tbpemasok.Nama NamaPemasok, tbpemasok.Kota,
       tbpemasok.Add1 AS Pem_Add1,
       tbpemasok.Add2 AS Pem_Add2,
       tbpemasok.Add3 AS Pem_Add3,
       tbpemasok.Add4 AS Pem_Add4,
       tbpemasok.Add5 AS Pem_Add5,
	      #NAMAPROYEK#
  	      #DIPERIKSAOLEH#
       (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
        -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
          FROM tblunasbeli, tblunasbeli_item 
          WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm 
            AND tblunasbeli_item.NoFaktur=tbt.NoForm 
            AND tblunasbeli_item.TipeForm=tbt.TipeForm
         )
       ) AS Terutang 
FROM (tbfakturbeli AS tbt LEFT JOIN tbpemasok ON tbt.KodePemasok=tbpemasok.Kode) #JOINTABELPROYEK# #JOINTABELDIPERIKSA-FJ# 
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.TipeForm='DN' 
  [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#']
   AND tbt.NoForm NOT IN (SELECT NoFormDN FROM tbfbdn WHERE tbfbdn.NoFormDN=tbt.NoForm) 
  AND tbt.bLunas='0'
  #CABANG#)


UNION ALL 

(SELECT tbt.NoForm, tbt.NoForm NoTampil, tbt.NoPrefix, 

 CONCAT(IFNULL(tbFB.NotaPemasok,''),IF(tbTB.NotaPemasok IS NOT NULL,CONCAT('TB ',tbTB.NotaPemasok),'')) AS NotaPemasok, 
 IFNULL(tbFB.TglPemasok,tbTB.TglPemasok) TglPemasok,

       tbt.TglForm, 
       NULL AS JatuhTempo, 
 	 NULL Termin, NULL KodeSB, tbt.KodePemasok, 
	 tbt.KodeGudang KodeGudang, 
	 tbt.KodeMU, tbt.KursMU, tbt.KursInfo,
	 -tbt.SubTotal, tbt.Diskon2, -tbt.TotalDiskon2, tbt.KodePajak, tbt.bInclusive, -tbt.DPP, -tbt.TotalPajak, -tbt.TotalNET,
	 tbt.TotalJenis, tbt.TotalQty, tbt.Catatan, tbt.bCetak, 'RB' TipeForm, '0' bHutangAwal,
	 tbpemasok.Nama NamaPemasok, tbpemasok.Kota,
       tbpemasok.Add1 AS Pem_Add1,
       tbpemasok.Add2 AS Pem_Add2,
       tbpemasok.Add3 AS Pem_Add3,
       tbpemasok.Add4 AS Pem_Add4,
       tbpemasok.Add5 AS Pem_Add5,
 	      #NAMAPROYEK#
	      #DIPERIKSAOLEH#
       (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)) 
        -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
          FROM tblunasbeli, tblunasbeli_item 
          WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm 
            AND tblunasbeli_item.NoRetur=tbt.NoForm
         )
       ) AS Terutang
FROM ((tbreturbeli AS tbt LEFT JOIN tbpemasok ON tbt.KodePemasok=tbpemasok.Kode) LEFT JOIN tbfakturbeli tbFB ON tbt.FB_Teretur=tbFB.NoForm) 
       LEFT JOIN tbterimabarang tbTB ON tbt.TB_Teretur=tbTB.NoForm  #JOINTABELPROYEK# #JOINTABELDIPERIKSA-FJ# 
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
   AND tbt.NoForm NOT IN (SELECT NoFormRB FROM tbfbdn WHERE tbfbdn.NoFormRB=tbt.NoForm) 
  AND tbt.bLunas='0' 
  AND tbt.SubTotal<>0 
  #CABANG#)


UNION ALL 

(SELECT tbt.NoForm, tbt.NoForm NoTampil, '' NoPrefix, 
	 '---' NotaPemasok, NULL TglPemasok,
       tbt.TglForm, 
       NULL AS JatuhTempo, 
 	 NULL Termin, NULL KodeSB, tbt.KodePemasok, 
	 '' KodeGudang, 
	 '#MU_DEFAULT#' KodeMU, 1 KursMU, NULL KursInfo,
	 tbt.TotalBiaya SubTotal, '' Diskon2, 0 TotalDiskon2, NULL KodePajak, 0 bInclusive, 0 DPP, 0 TotalPajak, tbt.TotalBiaya TotalNET,
	 '' TotalJenis, '' TotalQty, '' Catatan, tbt.bCetakSelesai bCetak, 'SSVB' TipeForm, '0' bHutangAwal,
	 tbpemasok.Nama NamaPemasok, tbpemasok.Kota,
       tbpemasok.Add1 AS Pem_Add1,
       tbpemasok.Add2 AS Pem_Add2,
       tbpemasok.Add3 AS Pem_Add3,
       tbpemasok.Add4 AS Pem_Add4,
       tbpemasok.Add5 AS Pem_Add5,
   	       #NAMAPROYEK_NULL#
   	       #DIPERIKSAOLEH_NULL#
       ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
        -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
          FROM tblunasbeli, tblunasbeli_item 
          WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm 
            AND tblunasbeli_item.NoServis=tbt.NoForm
         )
       ) AS Terutang
FROM tbservispemasok AS tbt LEFT JOIN tbpemasok ON tbt.KodePemasok=tbpemasok.Kode 
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#']
  AND tbt.bLunas='0')

UNION ALL

(SELECT tbt.Kode NoForm, tbt.Kode NoTampil, '' NoPrefix, 
	 '---' NotaPemasok, NULL TglPemasok,
       tbt.T_TglRef AS TglForm, 
       NULL AS JatuhTempo, 
 	 NULL Termin, NULL KodeSB, tbt.T_KodePemasok, 
	 '' KodeGudang, 
	 tbt.T_KodeMU KodeMU, tbt.T_KursMU KursMU, tbt.T_KursInfo KursInfo,
	 tbt.T_HargaBeli SubTotal, '' Diskon2, 0 TotalDiskon2, NULL KodePajak, 0 bInclusive, 0 DPP, 0 TotalPajak, tbt.T_Hargabeli TotalNET,
	 '' TotalJenis, '' TotalQty, '' Catatan, tbt.T_bCetak bCetak, 'TA' TipeForm, '0' bHutangAwal,
	 tbpemasok.Nama NamaPemasok, tbpemasok.Kota,
       tbpemasok.Add1 AS Pem_Add1,
       tbpemasok.Add2 AS Pem_Add2,
       tbpemasok.Add3 AS Pem_Add3,
       tbpemasok.Add4 AS Pem_Add4,
       tbpemasok.Add5 AS Pem_Add5,
   	       #NAMAPROYEK_NULL#
   	       #DIPERIKSAOLEH_NULL#
       ((tbt.T_Hargabeli-(tbt.T_JumlahVia1+tbt.T_JumlahVia2-tbt.T_JumlahSaldo))
        -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
          FROM tblunasbeli, tblunasbeli_item 
          WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm 
            AND tblunasbeli_item.KodeAset=tbt.Kode
         )
       ) AS Terutang
 FROM tbaset AS tbt, tbpemasok   
 WHERE tbt.T_TglRef>='#TGLDARI#'
   AND tbt.T_TglRef<='#TGLSAMPAI#'
   AND tbt.T_KodePemasok=tbpemasok.Kode 
   [IF_ONLY_KODE1_NOT_NULL:AND tbt.T_KodeMU='#KODE1#']
   AND tbt.T_bLunas='0'
  #CABANG#)

UNION ALL

(SELECT tbt.NoForm, CONCAT(tbt.NamaBank,' ',tbt.NoBG) NoTampil, '' NoPrefix, 
	 '---' NotaPemasok, NULL TglPemasok,
       tbt.TglTerbit AS TglForm, 
       tbt.JatuhTempo AS JatuhTempo, 
 	 NULL Termin, NULL KodeSB, tbt.KodePemasok, 
	 '' KodeGudang, 
	 '#MU_DEFAULT#' KodeMU, 1 KursMU, NULL KursInfo,
	 tbt.Jumlah SubTotal, '' Diskon2, 0 TotalDiskon2, NULL KodePajak, 0 bInclusive, 0 DPP, 0 TotalPajak, tbt.Jumlah TotalNET,
	 '' TotalJenis, '' TotalQty, '' Catatan, tbt.bCetak, 'BG' TipeForm, '0' bHutangAwal,
	 tbpemasok.Nama NamaPemasok, tbpemasok.Kota,
       tbpemasok.Add1 AS Pem_Add1,
       tbpemasok.Add2 AS Pem_Add2,
       tbpemasok.Add3 AS Pem_Add3,
       tbpemasok.Add4 AS Pem_Add4,
       tbpemasok.Add5 AS Pem_Add5,
   	       #NAMAPROYEK_NULL#
   	       #DIPERIKSAOLEH_NULL#
       (tbt.Jumlah 
       -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
         FROM tblunasbeli, tblunasbeli_item 
         WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm 
           AND tblunasbeli_item.NoGiro=tbt.NoForm
        )
       ) AS Terutang
 FROM tbbg AS tbt, tbpemasok  
 WHERE tbt.JatuhTempo>='#TGLDARI#' 
   AND tbt.JatuhTempo<='#TGLSAMPAI#' 
   AND tbt.KodePemasok=tbpemasok.Kode 
   AND (tbt.bTolak='1' AND tbt.KodePemasok IS NOT NULL)
   [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#']
   AND tbt.bLunasIN='0'
  #CABANG#)