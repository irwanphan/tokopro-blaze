SELECT CONCAT(tbpemasok.Kode,'/',tbmu.Kode) AS KodePemasok_KodeMU, tbmu.Kode AS KodeMU, 
       tbpemasok.Kode, tbpemasok.Nama,
       tbpemasok.KodeAkunHutang, tbpemasok.KodeAkunUangMuka, tbpemasok.Alamat, tbpemasok.AlamatPajak,
       tbpemasok.Catatan, tbpemasok.ContactPerson, tbpemasok.Diskon, tbpemasok.Email, tbpemasok.Fax, tbpemasok.bInclusive, tbpemasok.JatuhTempo, 
       tbpemasok.KodePajak, tbpemasok.Kota, tbpemasok.LimitHutang, tbpemasok.NamaPajak, tbpemasok.bNonAktif, tbpemasok.NPWP, tbpemasok.Telp, tbpemasok.KodeTipePajak,
	'FB' AS TipeForm, 
	 tbpemasok.Kode AS KodePemasok, 
       tbpemasok.Add1 AS Pem_Add1, 
       tbpemasok.Add2 AS Pem_Add2,
       tbpemasok.Add3 AS Pem_Add3,
       tbpemasok.Add4 AS Pem_Add4,
       tbpemasok.Add5 AS Pem_Add5,

t111.TotalHutang,
t111.nHutang,
t111.JumlahFaktur, t111.JumlahRetur, 

 ((SELECT IFNULL(COUNT(bLunas),0) FROM tbfakturbeli AS tbt WHERE tbt.TglForm<='#TGLDARI#' AND bLunas='0' 
                                                             AND KodePemasok=tbpemasok.Kode [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] #CABANG#)+
  (SELECT IFNULL(COUNT(bLunas),0) FROM tbreturbeli AS tbt WHERE tbt.TglForm<='#TGLDARI#' AND bLunas='0' 
                                                            AND KodePemasok=tbpemasok.Kode 
															[IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeMU='#KODE1#'] #CABANG#)+
  (SELECT IFNULL(COUNT(bLunas),0) FROM tbservispemasok AS tbt WHERE tbt.TglSelesai<='#TGLDARI#' AND bLunas='0' AND StatusServis<>'P' 
                                                                AND KodePemasok=tbpemasok.Kode [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#'])+
  (SELECT IFNULL(COUNT(bLunasOUT),0) FROM tbbg AS tbt WHERE tbt.JatuhTempo<='#TGLDARI#' AND bLunasOUT='0' AND (tbt.bTolak='1' AND tbt.KodePemasok IS NOT NULL)
                                                                AND KodePemasok=tbpemasok.Kode [IF_ONLY_KODE1_NOT_NULL:AND '#MU_DEFAULT#'='#KODE1#'] #CABANG#)+
  (SELECT IFNULL(COUNT(K_bLunas),0) FROM tbaset AS tbt WHERE tbt.T_TglRef<='#TGLDARI#' AND K_bLunas='0' 
                                                         AND T_KodePemasok=tbpemasok.Kode [IF_ONLY_KODE1_NOT_NULL:AND tbt.T_KodeMU='#KODE1#'] #CABANG#)) AS bTOTLunas 

FROM tbpemasok, tbmu,
       (SELECT KodePemasok, KodeMU, IFNULL(SUM(Terutang),0) AS TotalHutang, IFNULL(COUNT(Terutang),0) AS nHutang,
		IFNULL(SUM(JumlahFaktur),0) JumlahFaktur, IFNULL(SUM(JumlahRetur),0) JumlahRetur   
	FROM (
	  (SELECT KodePemasok, KodeMU, tbt.TotalNET, ((tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
	           -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
        	     FROM tblunasbeli, tblunasbeli_item
	             WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
        	       AND tblunasbeli.TglForm<='#TGLDARI#'
	               AND tblunasbeli_item.NoFaktur=tbt.NoForm
        	       AND tblunasbeli_item.TipeForm=tbt.TipeForm
	            )
        	  ) AS Terutang,
			1 JumlahFaktur, 0 JumlahRetur  
	   FROM tbfakturbeli AS tbt
	   WHERE tbt.TglForm<='#TGLDARI#' 
	     AND tbt.TipeForm='FB' 
#CABANG# 
	   HAVING Terutang<>0)

	   UNION ALL

	  (SELECT KodePemasok, KodeMU, -tbt.TotalNET TotalNET, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
        	    -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
	              FROM tblunasbeli, tblunasbeli_item
        	      WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
                	AND tblunasbeli.TglForm<='#TGLDARI#'
	                AND tblunasbeli_item.NoFaktur=tbt.NoForm
        	        AND tblunasbeli_item.TipeForm=tbt.TipeForm
	             )
        	  ) AS Terutang, 
			0 JumlahFaktur, 0 JumlahRetur  
	   FROM tbfakturbeli AS tbt 
	   WHERE tbt.TglForm<='#TGLDARI#'
	     AND tbt.TipeForm='DN'
           AND tbt.NoForm NOT IN (SELECT NoFormDN FROM tbfbdn WHERE tbfbdn.NoFormDN=tbt.NoForm) 
#CABANG# 
 	   HAVING IF(TotalNET<0,Terutang<0,Terutang>0))

	   UNION ALL

	  (SELECT KodePemasok, KodeMU, -tbt.TotalNET TotalNET, (-(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
        	    -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
	              FROM tblunasbeli, tblunasbeli_item
        	      WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
        	        AND tblunasbeli.TglForm<='#TGLDARI#'
	                AND tblunasbeli_item.NoRetur=tbt.NoForm
	             )
	          ) AS Terutang, 
			0 JumlahFaktur, 1 JumlahRetur  
	   FROM tbreturbeli AS tbt
	   WHERE tbt.TglForm<='#TGLDARI#'
	     AND tbt.NoForm NOT IN (SELECT NoFormRB FROM tbfbdn WHERE tbfbdn.NoFormRB=tbt.NoForm) 
           AND tbt.SubTotal<>0 
#CABANG# 
	   HAVING Terutang<0)

	   UNION ALL

	  (SELECT KodePemasok, '#MU_DEFAULT#' AS KodeMU, tbt.TotalBiaya TotalNET, ((tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))
	            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
        	      FROM tblunasbeli, tblunasbeli_item
	              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
	                AND tblunasbeli.TglForm<='#TGLDARI#'
        	        AND tblunasbeli_item.NoServis=tbt.NoForm
	             )
        	  ) AS Terutang, 
			0 JumlahFaktur, 0 JumlahRetur  
	   FROM tbservispemasok AS tbt
	   WHERE tbt.TglSelesai<='#TGLDARI#'
	   HAVING Terutang>0)

	   UNION ALL

	  (SELECT T_KodePemasok AS KodePemasok, T_KodeMU AS KodeMU, tbt.T_HargaBeli TotalNET, ((tbt.T_HargaBeli-(tbt.T_JumlahVia1+tbt.T_JumlahVia2-tbt.T_JumlahSaldo))
        	   -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
	             FROM tblunasbeli, tblunasbeli_item
	             WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
        	       AND tblunasbeli.TglForm<='#TGLDARI#'
	               AND tblunasbeli_item.KodeAset=tbt.Kode
        	    )
	          ) AS Terutang,
			0 JumlahFaktur, 0 JumlahRetur  
	   FROM tbaset AS tbt
	   WHERE tbt.T_TglRef<='#TGLDARI#' 
#CABANG# 
	   HAVING Terutang>0)

	   UNION ALL

	  (SELECT KodePemasok, '#MU_DEFAULT#' AS KodeMU, tbt.Jumlah TotalNET, (tbt.Jumlah
	            -(SELECT IFNULL(SUM(JumlahBayar0+JumlahDiskon0),0)
        	      FROM tblunasbeli, tblunasbeli_item
	              WHERE tblunasbeli.NoForm=tblunasbeli_item.NoForm
	                AND tblunasbeli.TglForm<='#TGLDARI#'
        	        AND tblunasbeli_item.NoGiro=tbt.NoForm
	             )
        	  ) AS Terutang, 
			0 JumlahFaktur, 0 JumlahRetur  
	   FROM tbbg AS tbt
	   WHERE tbt.JatuhTempo<='#TGLDARI#'
           AND (tbt.bTolak='1' AND tbt.KodePemasok IS NOT NULL) 
#CABANG# 
	   HAVING Terutang>0)

	) AS tb1
	GROUP BY KodePemasok, KodeMU) AS t111

WHERE (tbpemasok.bNonAktif='0' OR tbpemasok.bNonAktif='1')
  AND tbpemasok.Kode=t111.KodePemasok
  AND tbmu.Kode=t111.KodeMU 
      [IF_ONLY_KODE1_NOT_NULL:AND tbmu.Kode='#KODE1#']
HAVING nHutang<>0 OR bTOTLunas>0
ORDER BY tbpemasok.bNonAktif ASC, tbpemasok.Kode ASC;