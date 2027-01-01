


SELECT CONCAT(tbpelanggan.Kode,'/',tbmu.Kode) AS KodePelanggan_KodeMU, tbmu.Kode AS KodeMU, 
       tbpelanggan.Kode, tbpelanggan.Nama, tbpelanggan.KodeTipePelanggan, tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan,
       tbpelanggan.KodeSalesman, tbpelanggan.KodeAkunPiutang, tbpelanggan.KodeAkunUangMuka, tbpelanggan.Alamat, tbpelanggan.AlamatPajak,
       tbpelanggan.Catatan, tbpelanggan.ContactPerson, tbpelanggan.Diskon, tbpelanggan.Email, tbpelanggan.Fax, tbpelanggan.bInclusive,             tbpelanggan.KodeJasaKirim, tbpelanggan.JatuhTempo, tbpelanggan.KodeHargaJual, tbpelanggan.KodePajak, tbpelanggan.Kota,               tbpelanggan.LimitPiutang, tbpelanggan.NamaPajak, tbpelanggan.bNonAktif, tbpelanggan.NPWP, tbpelanggan.Telp,        tbpelanggan.KodeTipePajak, 'FJ' AS TipeForm, 
       tbpelanggan.Add1 AS Pel_Add1, 
       tbpelanggan.Add2 AS Pel_Add2,
       tbpelanggan.Add3 AS Pel_Add3,
       tbpelanggan.Add4 AS Pel_Add4,
       tbpelanggan.Add5 AS Pel_Add5,

t111.TotalPiutang,
t111.PPNDipungutBendaharawan,
t111.nPiutang, 
t111.JumlahFaktur, t111.JumlahRetur,  

 ((SELECT IFNULL(COUNT(bLunas),0) FROM tbfakturjual AS tbt WHERE tbt.TglForm<='#TGLDARI#' AND bLunas='0' 
                                                           AND KodePelanggan=tbpelanggan.Kode [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] #CABANG#)+
  (SELECT IFNULL(COUNT(bLunas),0) FROM tbreturjual AS tbt WHERE tbt.TglForm<='#TGLDARI#' AND bLunas='0' 
                                                          AND KodePelanggan=tbpelanggan.Kode 
														   [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] #CABANG#)+
  (SELECT IFNULL(COUNT(bLunas),0) FROM tbservispelanggan AS tbt WHERE tbt.TglSelesai<='#TGLDARI#' AND bLunas='0' AND StatusServis<>'P' 
                                                                AND KodePelanggan=tbpelanggan.Kode [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#'])+
  (SELECT IFNULL(COUNT(bLunasIN),0) FROM tbbg AS tbt WHERE tbt.JatuhTempo<='#TGLDARI#' AND bLunasIN='0' AND (tbt.bTolak='1' AND tbt.KodePelanggan IS NOT NULL)
                                                                AND KodePelanggan=tbpelanggan.Kode [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#'] #CABANG#)+
  (SELECT IFNULL(COUNT(K_bLunas),0) FROM tbaset AS tbt WHERE tbt.K_TglRef<='#TGLDARI#' AND K_bLunas='0' AND K_Status='J' 
                                                       AND K_KodePelanggan=tbpelanggan.Kode [IF_ONLY_KODE1_NOT_NULL:AND tbt.K_KodeMU='#KODE1#'] #CABANG#)) AS bTOTLunas 


FROM tbpelanggan, tbmu, 
       (SELECT KodePelanggan, KodeMU, IFNULL(SUM(Terutang),0) AS TotalPiutang, IFNULL(SUM(PPNDipungutBendaharawan ),0) AS PPNDipungutBendaharawan, IFNULL(COUNT(Terutang),0) AS nPiutang, IFNULL(SUM(JumlahFaktur),0) JumlahFaktur, IFNULL(SUM(JumlahRetur),0) JumlahRetur  
	FROM (
	  (SELECT KodePelanggan, tbt.KodeMU, ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
        	   -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
	           FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm
	           WHERE tblunasjual.TglForm<='#TGLDARI#'
        	         AND tblunasjual_item.NoFaktur=tbt.NoForm
	               AND tblunasjual_item.TipeForm=tbt.TipeForm 
		  	   #APPROVAL# 

        	    )
	          )-IF(tbpelanggan.KodeTipePajak='02' OR tbpelanggan.KodeTipePajak='03',tbt.TotalPajak,0) AS Terutang,
		    IF(tbpelanggan.KodeTipePajak='02' OR tbpelanggan.KodeTipePajak='03',tbt.TotalPajak,0) PPNDipungutBendaharawan,
			1 JumlahFaktur, 0 JumlahRetur  
	   FROM tbfakturjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode 
	   WHERE tbt.TglForm<='#TGLDARI#'
	     AND tbt.TipeForm='FJ'
 #CABANG# 
           HAVING Terutang<>0)

	   UNION ALL

	  (SELECT KodePelanggan, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
	            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
        	        FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm 
        	        WHERE tblunasjual.TglForm<='#TGLDARI#'
                	    AND tblunasjual_item.NoFaktur=tbt.NoForm
	                AND tblunasjual_item.TipeForm=tbt.TipeForm
		  	    #APPROVAL# 
        	     )
	          ) AS Terutang,
		    0 PPNDipungutBendaharawan, 
			0 JumlahFaktur, 0 JumlahRetur  
	   FROM tbfakturjual AS tbt 
	   WHERE tbt.TglForm<='#TGLDARI#'
	     AND tbt.TipeForm='CN'	   
	     AND NOT EXISTS (SELECT 1 FROM tbfjcn WHERE tbfjcn.NoFormCN=tbt.NoForm) 
 #CABANG# 
           HAVING Terutang<0)

	   UNION ALL

	  (SELECT KodePelanggan, KodeMU, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
	            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
        	        FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm
	              WHERE tblunasjual.TglForm<='#TGLDARI#'
        	          AND tblunasjual_item.NoRetur=tbt.NoForm 
		  	    #APPROVAL# 
	             )
        	  ) AS Terutang,
		    0 PPNDipungutBendaharawan,
			0 JumlahFaktur, 1 JumlahRetur 
	   FROM tbreturjual AS tbt
	   WHERE tbt.TglForm<='#TGLDARI#' 
           AND NOT EXISTS (SELECT 1 FROM tbfjcn WHERE tbfjcn.NoFormRJ=tbt.NoForm) 
 #CABANG# 
	   HAVING Terutang<0)

	   UNION ALL

	  (SELECT KodePelanggan, '#MU_DEFAULT#' AS KodeMU, ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
	            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
        	        FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm
        	        WHERE tblunasjual.TglForm<='#TGLDARI#'
	                AND tblunasjual_item.NoServis=tbt.NoForm 
		  	    #APPROVAL# 
        	     )
	          ) AS Terutang,
		    0 PPNDipungutBendaharawan,
			0 JumlahFaktur, 0 JumlahRetur   
	   FROM tbservispelanggan AS tbt
	   WHERE tbt.TglSelesai<='#TGLDARI#'
	   HAVING Terutang>0)

	   UNION ALL

	  (SELECT K_KodePelanggan AS KodePelanggan, K_KodeMU AS KodeMU, ((tbt.K_HargaJual-(tbt.K_JumlahVia1+tbt.K_JumlahVia2-tbt.K_JumlahSaldo))
	           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
        	       FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm
        	       WHERE tblunasjual.TglForm<='#TGLDARI#'
	               AND tblunasjual_item.KodeAset=tbt.Kode
		  	   #APPROVAL# 
        	    )
	          ) AS Terutang,
		    0 PPNDipungutBendaharawan,
			0 JumlahFaktur, 0 JumlahRetur   
	   FROM tbaset AS tbt
	   WHERE tbt.K_TglRef<='#TGLDARI#'
	     AND tbt.K_Status='J' 
 #CABANG# 
	   HAVING Terutang>0)

	   UNION ALL

	  (SELECT KodePelanggan, '#MU_DEFAULT#' AS KodeMU, (tbt.Jumlah
	            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
        	        FROM tblunasjual LEFT JOIN tblunasjual_item ON tblunasjual.NoForm=tblunasjual_item.NoForm
        	        WHERE tblunasjual.TglForm<='#TGLDARI#'
	                AND tblunasjual_item.NoGiro=tbt.NoForm
		  	    #APPROVAL# 
        	     )
	          ) AS Terutang,
		    0 PPNDipungutBendaharawan,
			0 JumlahFaktur, 0 JumlahRetur   
	   FROM tbbg AS tbt
	   WHERE tbt.JatuhTempo<='#TGLDARI#'
           AND (tbt.bTolak='1' AND tbt.KodePelanggan IS NOT NULL) 
 #CABANG# 
	   HAVING Terutang>0)

	) AS tb1
	GROUP BY KodePelanggan, KodeMU) AS t111

WHERE (tbpelanggan.bNonAktif='0' OR tbpelanggan.bNonAktif='1')
  AND tbpelanggan.Kode=t111.KodePelanggan
  AND tbmu.Kode=t111.KodeMU 
      [IF_ONLY_KODE1_NOT_NULL:AND tbmu.Kode='#KODE1#']
HAVING nPiutang<>0 OR bTOTLunas>0
ORDER BY tbpelanggan.bNonAktif ASC, tbpelanggan.Kode ASC;