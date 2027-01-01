(SELECT tbt.NoForm, tbt.NoForm NoTampil, tbt.NoPrefix, 
       tbt.TglForm, 
       tbt.JatuhTempo, 
 	 tbt.Termin, tbt.KodeSB, tbt.KodePelanggan, 
	 tbt.AlamatTujuan, tbt.KodeSalesman, tbsalesman.Nama NamaSalesman, tbt.KodeGudang, 
	 tbt.KodeMU, tbt.KursMU, tbt.KursInfo,
	 tbt.SubTotal, tbt.Diskon2, tbt.TotalDiskon2, tbt.KodePajak, tbt.bInclusive, tbt.DPP, tbt.TotalPajak, tbt.TotalNET,
	 tbt.TotalJenis, tbt.TotalQty, tbt.Catatan, tbt.bCetak, tbt.TipeForm, tbt.bPiutangAwal,
	 tbpelanggan.Nama NamaPelanggan, tbpelanggan.KodeTipePelanggan, tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, tbpelanggan.Kota,
       tbpelanggan.Add1 AS Pel_Add1,
       tbpelanggan.Add2 AS Pel_Add2,
       tbpelanggan.Add3 AS Pel_Add3,
       tbpelanggan.Add4 AS Pel_Add4,
       tbpelanggan.Add5 AS Pel_Add5,
  	      #NAMAPROYEK#
   	      #DIPERIKSAOLEH#
       ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
        -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
          FROM tblunasjual, tblunasjual_item 
          WHERE tblunasjual.NoForm=tblunasjual_item.NoForm 
            AND tblunasjual_item.NoFaktur=tbt.NoForm 
            AND tblunasjual_item.TipeForm=tbt.TipeForm 
		#APPROVAL# 
         )
       )-IF(tbpelanggan.KodeTipePajak='02' OR tbpelanggan.KodeTipePajak='03',tbt.TotalPajak,0) AS Terutang,
       IF(tbpelanggan.KodeTipePajak='02' OR tbpelanggan.KodeTipePajak='03',tbt.TotalPajak,0) PPNDipungutBendaharawan 
FROM (tbfakturjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode) #JOINTABELPROYEK# #JOINTABELDIPERIKSA-FJ# 
      LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.TipeForm='FJ' 
  [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#']
  AND (tbt.bLunas='0' #APPROVAL_WHERELJ_FJ#)
 #CABANG# )

UNION ALL 

(SELECT tbt.NoForm, tbt.NoForm NoTampil, tbt.NoPrefix, 
       tbt.TglForm, 
       NULL AS JatuhTempo, 
 	 NULL Termin, NULL KodeSB, tbt.KodePelanggan, 
	 tbt.AlamatTujuan, tbt.KodeSalesman, tbsalesman.Nama NamaSalesman, NULL KodeGudang, 
	 tbt.KodeMU, tbt.KursMU, tbt.KursInfo,
	 -tbt.SubTotal, tbt.Diskon2, -tbt.TotalDiskon2, tbt.KodePajak, tbt.bInclusive, -tbt.DPP, -tbt.TotalPajak, -tbt.TotalNET,
	 tbt.TotalJenis, tbt.TotalQty, tbt.Catatan, tbt.bCetak, tbt.TipeForm, tbt.bPiutangAwal,
	 tbpelanggan.Nama NamaPelanggan, tbpelanggan.KodeTipePelanggan, tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, tbpelanggan.Kota,
       tbpelanggan.Add1 AS Pel_Add1,
       tbpelanggan.Add2 AS Pel_Add2,
       tbpelanggan.Add3 AS Pel_Add3,
       tbpelanggan.Add4 AS Pel_Add4,
       tbpelanggan.Add5 AS Pel_Add5,
	      #NAMAPROYEK#
  	      #DIPERIKSAOLEH#
       (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
        -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
          FROM tblunasjual, tblunasjual_item 
          WHERE tblunasjual.NoForm=tblunasjual_item.NoForm 
            AND tblunasjual_item.NoFaktur=tbt.NoForm 
            AND tblunasjual_item.TipeForm=tbt.TipeForm
		#APPROVAL# 
         )
       ) AS Terutang,
	 0 PPNDipungutBendaharawan  
FROM (tbfakturjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode) #JOINTABELPROYEK# #JOINTABELDIPERIKSA-FJ# 
      LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.TipeForm='CN' 
  [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#']
   AND tbt.NoForm NOT IN (SELECT NoFormCN FROM tbfjcn WHERE tbfjcn.NoFormCN=tbt.NoForm) 
  AND (tbt.bLunas='0' #APPROVAL_WHERELJ_FJ#)
 #CABANG# )


UNION ALL 

(SELECT tbt.NoForm, tbt.NoForm NoTampil, tbt.NoPrefix, 
       tbt.TglForm, 
       NULL AS JatuhTempo, 
 	 NULL Termin, NULL KodeSB, tbt.KodePelanggan, 
	 tbt.AlamatTujuan, tbt.KodeSalesman, tbsalesman.Nama NamaSalesman, tbt.KodeGudang KodeGudang, 
	 tbt.KodeMU, tbt.KursMU, tbt.KursInfo,
	 -tbt.SubTotal, tbt.Diskon2, -tbt.TotalDiskon2, tbt.KodePajak, tbt.bInclusive, -tbt.DPP, -tbt.TotalPajak, -tbt.TotalNET,
	 tbt.TotalJenis, tbt.TotalQty, tbt.Catatan, tbt.bCetak, 'RJ' TipeForm, '0' bPiutangAwal,
	 tbpelanggan.Nama NamaPelanggan, tbpelanggan.KodeTipePelanggan, tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, tbpelanggan.Kota,
       tbpelanggan.Add1 AS Pel_Add1,
       tbpelanggan.Add2 AS Pel_Add2,
       tbpelanggan.Add3 AS Pel_Add3,
       tbpelanggan.Add4 AS Pel_Add4,
       tbpelanggan.Add5 AS Pel_Add5,
 	      #NAMAPROYEK#
	      #DIPERIKSAOLEH#
       (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)) 
        -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
          FROM tblunasjual, tblunasjual_item 
          WHERE tblunasjual.NoForm=tblunasjual_item.NoForm 
            AND tblunasjual_item.NoRetur=tbt.NoForm
		#APPROVAL# 
         )
       ) AS Terutang,
	 0 PPNDipungutBendaharawan 
FROM (tbreturjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode) #JOINTABELPROYEK# #JOINTABELDIPERIKSA-FJ# 
      LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] 
   AND tbt.NoForm NOT IN (SELECT NoFormRJ FROM tbfjcn WHERE tbfjcn.NoFormRJ=tbt.NoForm) 
  AND (tbt.bLunas='0' #APPROVAL_WHERELJ_RJ#)
 #CABANG# )

UNION ALL 

(SELECT tbt.NoForm, tbt.NoForm NoTampil, '' NoPrefix, 
       tbt.TglForm, 
       NULL AS JatuhTempo, 
 	 NULL Termin, NULL KodeSB, tbt.KodePelanggan, 
	 tbt.AlamatTujuan, '' KodeSalesman, '' NamaSalesman, '' KodeGudang, 
	 '#MU_DEFAULT#' KodeMU, 1 KursMU, NULL KursInfo,
	 tbt.TotalBiaya SubTotal, '' Diskon2, 0 TotalDiskon2, NULL KodePajak, 0 bInclusive, 0 DPP, 0 TotalPajak, tbt.TotalBiaya TotalNET,
	 '' TotalJenis, '' TotalQty, '' Catatan, tbt.bCetakSelesai bCetak, 'SSVJ' TipeForm, '0' bPiutangAwal,
	 tbpelanggan.Nama NamaPelanggan, tbpelanggan.KodeTipePelanggan, tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, tbpelanggan.Kota,
       tbpelanggan.Add1 AS Pel_Add1,
       tbpelanggan.Add2 AS Pel_Add2,
       tbpelanggan.Add3 AS Pel_Add3,
       tbpelanggan.Add4 AS Pel_Add4,
       tbpelanggan.Add5 AS Pel_Add5,
   	       #NAMAPROYEK_NULL#
   	       #DIPERIKSAOLEH_NULL#
       ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
        -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
          FROM tblunasjual, tblunasjual_item 
          WHERE tblunasjual.NoForm=tblunasjual_item.NoForm 
            AND tblunasjual_item.NoServis=tbt.NoForm
		#APPROVAL# 
         )
       ) AS Terutang,
	 0 PPNDipungutBendaharawan 
FROM tbservispelanggan AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode 
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#']
  AND (tbt.bLunas='0' #APPROVAL_WHERELJ_SVJ#))

UNION ALL

(SELECT tbt.Kode NoForm, tbt.Kode NoTampil, '' NoPrefix, 
       tbt.K_TglRef AS TglForm, 
       NULL AS JatuhTempo, 
 	 NULL Termin, NULL KodeSB, tbt.K_KodePelanggan, 
	 NULL AlamatTujuan, '' KodeSalesman, '' NamaSalesman, '' KodeGudang, 
	 tbt.K_KodeMU KodeMU, tbt.K_KursMU KursMU, tbt.K_KursInfo KursInfo,
	 tbt.K_HargaJual SubTotal, '' Diskon2, 0 TotalDiskon2, NULL KodePajak, 0 bInclusive, 0 DPP, 0 TotalPajak, tbt.K_HargaJual TotalNET,
	 '' TotalJenis, '' TotalQty, '' Catatan, tbt.K_bCetak bCetak, 'KA' TipeForm, '0' bPiutangAwal,
	 tbpelanggan.Nama NamaPelanggan, tbpelanggan.KodeTipePelanggan, tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, tbpelanggan.Kota,
       tbpelanggan.Add1 AS Pel_Add1,
       tbpelanggan.Add2 AS Pel_Add2,
       tbpelanggan.Add3 AS Pel_Add3,
       tbpelanggan.Add4 AS Pel_Add4,
       tbpelanggan.Add5 AS Pel_Add5,
   	       #NAMAPROYEK_NULL#
   	       #DIPERIKSAOLEH_NULL#
       ((tbt.K_HargaJual-(tbt.K_JumlahVia1+tbt.K_JumlahVia2-tbt.K_JumlahSaldo))
        -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
          FROM tblunasjual, tblunasjual_item 
          WHERE tblunasjual.NoForm=tblunasjual_item.NoForm 
            AND tblunasjual_item.KodeAset=tbt.Kode
		#APPROVAL# 
         )
       ) AS Terutang,
	 0 PPNDipungutBendaharawan 
 FROM tbaset AS tbt, tbpelanggan   
 WHERE tbt.K_TglRef>='#TGLDARI#'
   AND tbt.K_TglRef<='#TGLSAMPAI#'
   AND tbt.K_Status='J' 
   AND tbt.K_KodePelanggan=tbpelanggan.Kode 
   [IF_ONLY_KODE1_NOT_NULL:AND tbt.K_KodeMU='#KODE1#']
   AND (tbt.K_bLunas='0' #APPROVAL_WHERELJ_KA#)
 #CABANG# )

UNION ALL

(SELECT tbt.NoForm, CONCAT(tbt.NamaBank,' ',tbt.NoBG) NoTampil, '' NoPrefix, 
       tbt.JatuhTempo AS TglForm, 
       tbt.JatuhTempo, 
 	 NULL Termin, NULL KodeSB, tbt.KodePelanggan, 
	 NULL AlamatTujuan, '' KodeSalesman, '' NamaSalesman, '' KodeGudang, 
	 '#MU_DEFAULT#' KodeMU, 1 KursMU, NULL KursInfo,
	 tbt.Jumlah SubTotal, '' Diskon2, 0 TotalDiskon2, NULL KodePajak, 0 bInclusive, 0 DPP, 0 TotalPajak, tbt.Jumlah TotalNET,
	 '' TotalJenis, '' TotalQty, '' Catatan, tbt.bCetak, 'BG' TipeForm, '0' bPiutangAwal,
	 tbpelanggan.Nama NamaPelanggan, tbpelanggan.KodeTipePelanggan, tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, tbpelanggan.Kota,
       tbpelanggan.Add1 AS Pel_Add1,
       tbpelanggan.Add2 AS Pel_Add2,
       tbpelanggan.Add3 AS Pel_Add3,
       tbpelanggan.Add4 AS Pel_Add4,
       tbpelanggan.Add5 AS Pel_Add5,
   	       #NAMAPROYEK_NULL#
   	       #DIPERIKSAOLEH_NULL#
       (tbt.Jumlah 
       -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0) 
         FROM tblunasjual, tblunasjual_item 
         WHERE tblunasjual.NoForm=tblunasjual_item.NoForm 
           AND tblunasjual_item.NoGiro=tbt.NoForm
	     #APPROVAL# 
        )
       ) AS Terutang,
	 0 PPNDipungutBendaharawan 
 FROM tbbg AS tbt, tbpelanggan  
 WHERE tbt.JatuhTempo>='#TGLDARI#' 
   AND tbt.JatuhTempo<='#TGLSAMPAI#' 
   AND tbt.KodePelanggan=tbpelanggan.Kode 
   AND (tbt.bTolak='1' AND tbt.KodePelanggan IS NOT NULL)
   [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#']
   AND (tbt.bLunasIN='0' #APPROVAL_WHERELJ_BG#)
 #CABANG# )

