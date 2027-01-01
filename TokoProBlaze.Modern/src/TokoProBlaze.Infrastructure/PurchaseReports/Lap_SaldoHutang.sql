SELECT IFNULL(SUM(Awal),0) SaldoAwal,
	 IFNULL(SUM(Debet),0) Debet,
	 IFNULL(SUM(-Kredit),0) Kredit,
	 IFNULL(SUM(Awal+Debet+Kredit),0) SaldoAkhir,
	 tbpemasok.Nama NamaPemasok, 
	 tbpemasok.Alamat, tbpemasok.Kota, CONCAT(tbpemasok.Telp,IF(tbpemasok.NoHP<>'',CONCAT(' / ',tbpemasok.NoHP),'')) TelpHP,

       tbpemasok.Add1 AS Pem_Add1, 
       tbpemasok.Add2 AS Pem_Add2,
       tbpemasok.Add3 AS Pem_Add3,
       tbpemasok.Add4 AS Pem_Add4,
       tbpemasok.Add5 AS Pem_Add5,

	 tbl.*
FROM
(
  SELECT KodePemasok, 
         IFNULL(Debet,0)-IFNULL(Kredit,0) AS Awal, 
	   0 AS Debet,
	   0 AS Kredit  
  FROM
  (
		(SELECT KodePemasok, TotalNET-(JumlahVia1+JumlahVia2-JumlahSaldo) AS Debet, NULL AS Kredit
		FROM tbfakturbeli tbt 
		WHERE KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND KodePemasok='#KODE2#']
		  AND TglForm<'#TGLDARI#'
		  AND TipeForm='FB' #CABANG#)
		
		UNION ALL 
		
		(SELECT KodePemasok, NULL AS Debet, tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo) AS Kredit
		FROM tbfakturbeli tbt 
		WHERE tbt.KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
		  AND tbt.TglForm<'#TGLDARI#'
		  AND tbt.TipeForm='DN'
		  AND tbt.NoForm NOT IN (SELECT NoFormDN FROM tbfbdn WHERE tbfbdn.NoFormDN=tbt.NoForm) #CABANG#)
		
		UNION ALL
		
		(SELECT KodePemasok, TotalBiaya-(JumlahVia1+JumlahVia2-JumlahSaldo) AS Debet, NULL AS Kredit
		FROM tbservispemasok
		WHERE '#KODE1#'='#MU_DEFAULT#'
		  [IF_ONLY_KODE2_NOT_NULL:AND KodePemasok='#KODE2#']
		  AND TglSelesai<'#TGLDARI#')
	  
		UNION ALL
	  
		(SELECT KodePemasok, NULL AS Debet, TotalNET-(JumlahVia1+JumlahVia2-JumlahSaldo) AS Kredit
		FROM tbreturbeli tbt 
		WHERE KodeMU='#KODE1#' 
		  [IF_ONLY_KODE2_NOT_NULL:AND KodePemasok='#KODE2#']
		  AND TglForm<'#TGLDARI#'
              AND tbt.SubTotal<>0 
		  AND tbt.NoForm NOT IN (SELECT NoFormRB FROM tbfbdn WHERE tbfbdn.NoFormRB=tbt.NoForm) #CABANG#)
	  
		UNION ALL 

		(SELECT T_KodePemasok KodePemasok, T_HargaBeli-(T_JumlahVia1+T_JumlahVia2-T_JumlahSaldo) AS Debet, NULL AS Kredit
		FROM tbaset tbt 
		WHERE T_KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND T_KodePemasok='#KODE2#']
		  AND T_TglRef<'#TGLDARI#' #CABANG#)

		UNION ALL
		
		(SELECT KodePemasok, Jumlah AS Debet, NULL AS Kredit
		FROM tbbg tbt 
		WHERE '#KODE1#'='#MU_DEFAULT#'
		  [IF_ONLY_KODE2_NOT_NULL:AND KodePemasok='#KODE2#']
		  AND JatuhTempo<'#TGLDARI#'
		  AND (bTolak='1' AND KodePemasok IS NOT NULL) #CABANG#)

		UNION ALL 
	  
		(SELECT tbt.KodePemasok, NULL AS Debet, JumlahBayar0+JumlahDiskon0 AS Kredit
		FROM tbfakturbeli AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		WHERE tbt.KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
		  AND tbt.TipeForm='FB'
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm
		  AND tbitem.NoFaktur=tbt.NoForm #CABANG#)
	  
		UNION ALL
	  
		(SELECT tbt.KodePemasok, -(JumlahBayar0+JumlahDiskon0) AS Debet, NULL AS Kredit
		FROM tbfakturbeli AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		WHERE tbt.KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
		  AND tbt.TipeForm='DN'
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm
		  AND tbitem.NoFaktur=tbt.NoForm #CABANG#)
	  
		UNION ALL 
	   
		(SELECT tbt.KodePemasok, NULL AS Debet, JumlahBayar0+JumlahDiskon0 AS Kredit
		FROM tbservispemasok AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		WHERE '#KODE1#'='#MU_DEFAULT#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm
		  AND tbitem.NoServis=tbt.NoForm) 
	  
		UNION ALL
		
		(SELECT tbt.KodePemasok, -(JumlahBayar0+JumlahDiskon0) AS Debet, NULL AS Kredit
		FROM tbreturbeli AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		WHERE tbt.KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm 
              AND tbt.SubTotal<>0 
		  AND tbitem.NoRetur=tbt.NoForm #CABANG#)

		UNION ALL

		(SELECT tbt.T_KodePemasok KodePemasok, NULL AS Debet, JumlahBayar0+JumlahDiskon0 AS Kredit
		FROM tbaset AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		WHERE tbt.T_KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.T_KodePemasok='#KODE2#']
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm
		  AND tbitem.KodeAset=tbt.Kode #CABANG#)

		UNION ALL 
	   
		(SELECT tbt.KodePemasok, NULL AS Debet, JumlahBayar0+JumlahDiskon0 AS Kredit
		FROM tbbg AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		WHERE '#KODE1#'='#MU_DEFAULT#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
		  AND (tbt.bTolak='1' AND tbt.KodePemasok IS NOT NULL)
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm
		  AND tbitem.NoGiro=tbt.NoForm #CABANG#) 
  ) AS tbawal

UNION ALL

  SELECT KodePemasok, 
		 0 Awal,
         IFNULL(Debet,0)-IFNULL(Kredit,0) AS Debet, 
	     0 AS Kredit  
  FROM
  (
		  (SELECT KodePemasok, TotalNET-(JumlahVia1+JumlahVia2-JumlahSaldo) AS Debet, NULL AS Kredit 
		  FROM tbfakturbeli tbt 
		  WHERE KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND KodePemasok='#KODE2#']
			AND TglForm>='#TGLDARI#'
			AND TglForm<='#TGLSAMPAI#'
			AND TipeForm='FB' #CABANG#
		  ORDER BY NoForm ASC)
		  
		  UNION ALL
		  
		  (SELECT KodePemasok, TotalBiaya-(JumlahVia1+JumlahVia2-JumlahSaldo) AS Debet, NULL AS Kredit 
		  FROM tbservispemasok
		  WHERE '#KODE1#'='#MU_DEFAULT#'
			[IF_ONLY_KODE2_NOT_NULL:AND KodePemasok='#KODE2#']
			AND TglSelesai>='#TGLDARI#'
			AND TglSelesai<='#TGLSAMPAI#' 
		  ORDER BY NoForm ASC)
		  
		  UNION ALL 
		  
		  (SELECT KodePemasok, NULL AS Debet, tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo) AS Kredit 
		  FROM tbfakturbeli tbt 
		  WHERE tbt.KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
			AND tbt.TglForm>='#TGLDARI#'
			AND tbt.TglForm<='#TGLSAMPAI#'
			AND tbt.TipeForm='DN'
			AND tbt.NoForm NOT IN (SELECT NoFormDN FROM tbfbdn WHERE tbfbdn.NoFormDN=tbt.NoForm) #CABANG# 
		  ORDER BY NoForm ASC)

		  UNION ALL
		  
		  (SELECT KodePemasok, NULL AS Debet, TotalNET-(JumlahVia1+JumlahVia2-JumlahSaldo) AS Kredit 
		  FROM tbreturbeli tbt 
		  WHERE KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND KodePemasok='#KODE2#']
			AND TglForm>='#TGLDARI#'
			AND TglForm<='#TGLSAMPAI#' 
			AND tbt.NoForm NOT IN (SELECT NoFormRB FROM tbfbdn WHERE tbfbdn.NoFormRB=tbt.NoForm) #CABANG# 
                  AND tbt.SubTotal<>0 
		  ORDER BY NoForm ASC)

		  UNION ALL

		  (SELECT T_KodePemasok KodePemasok, T_HargaBeli-(T_JumlahVia1+T_JumlahVia2-T_JumlahSaldo) AS Debet, NULL AS Kredit 
		  FROM tbaset tbt 
		  WHERE T_KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND T_KodePemasok='#KODE2#']
			AND T_TglRef>='#TGLDARI#'
			AND T_TglRef<='#TGLSAMPAI#' #CABANG#
		  ORDER BY Kode ASC)

		  UNION ALL
		  
		  (SELECT KodePemasok, Jumlah AS Debet, NULL AS Kredit 
		  FROM tbbg tbt 
		  WHERE '#KODE1#'='#MU_DEFAULT#'
			[IF_ONLY_KODE2_NOT_NULL:AND KodePemasok='#KODE2#']
			AND (bTolak='1' AND KodePemasok IS NOT NULL)
			AND JatuhTempo>='#TGLDARI#'
			AND JatuhTempo<='#TGLSAMPAI#' #CABANG#
		  ORDER BY NoForm ASC)
  ) AS tbdebet

UNION ALL

  SELECT KodePemasok, 
		 0 AS Awal,
		 0 AS Debet,
         IFNULL(Debet,0)-IFNULL(Kredit,0) AS Kredit 
  FROM
  (
		  (SELECT tbt.KodePemasok, NULL AS Debet, JumlahBayar0+JumlahDiskon0 AS Kredit 
		  FROM tbfakturbeli AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		  WHERE tbt.KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
			AND tbt.TipeForm='FB'
			AND tblj.TglForm>='#TGLDARI#'
			AND tblj.TglForm<='#TGLSAMPAI#'
			AND tblj.NoForm=tbitem.NoForm
			AND tbitem.NoFaktur=tbt.NoForm #CABANG#
		  ORDER BY NoForm ASC)
		  		  
		  UNION ALL 
		  
		  (SELECT tbt.KodePemasok, NULL AS Debet, JumlahBayar0+JumlahDiskon0 AS Kredit 
		  FROM tbservispemasok AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		  WHERE '#KODE1#'='#MU_DEFAULT#'
			[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
			AND tblj.TglForm>='#TGLDARI#'
			AND tblj.TglForm<='#TGLSAMPAI#'
			AND tblj.NoForm=tbitem.NoForm
			AND tbitem.NoServis=tbt.NoForm
		  ORDER BY NoForm ASC) 
		  
		  UNION ALL
		  
		  (SELECT tbt.KodePemasok, -(JumlahBayar0+JumlahDiskon0) AS Debet, NULL AS Kredit 
		  FROM tbfakturbeli AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		  WHERE tbt.KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
			AND tbt.TipeForm='DN'
			AND tblj.TglForm>='#TGLDARI#'
			AND tblj.TglForm<='#TGLSAMPAI#'
			AND tblj.NoForm=tbitem.NoForm
			AND tbitem.NoFaktur=tbt.NoForm #CABANG#
		  ORDER BY NoForm ASC)

		  UNION ALL
		  
		  (SELECT tbt.KodePemasok, -(JumlahBayar0+JumlahDiskon0) AS Debet, NULL AS Kredit 
		  FROM tbreturbeli AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		  WHERE tbt.KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
			AND tblj.TglForm>='#TGLDARI#'
			AND tblj.TglForm<='#TGLSAMPAI#'
			AND tblj.NoForm=tbitem.NoForm
			AND tbitem.NoRetur=tbt.NoForm #CABANG# 
                  AND tbt.SubTotal<>0 
		  ORDER BY NoForm ASC)

		  UNION ALL

		  (SELECT T_KodePemasok KodePemasok, NULL AS Debet, JumlahBayar0+JumlahDiskon0 AS Kredit 
		  FROM tbaset AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		  WHERE tbt.T_KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND tbt.T_KodePemasok='#KODE2#']
			AND tblj.TglForm>='#TGLDARI#'
			AND tblj.TglForm<='#TGLSAMPAI#'
			AND tblj.NoForm=tbitem.NoForm
			AND tbitem.KodeAset=tbt.Kode #CABANG#
		  ORDER BY NoForm ASC)

		  UNION ALL 
		  
		  (SELECT tbt.KodePemasok, NULL AS Debet, JumlahBayar0+JumlahDiskon0 AS Kredit 
		  FROM tbbg AS tbt, tblunasbeli AS tblj, tblunasbeli_item AS tbitem
		  WHERE '#KODE1#'='#MU_DEFAULT#'
			[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePemasok='#KODE2#']
			AND (tbt.bTolak='1' AND tbt.KodePemasok IS NOT NULL)
			AND tblj.TglForm>='#TGLDARI#'
			AND tblj.TglForm<='#TGLSAMPAI#'
			AND tblj.NoForm=tbitem.NoForm
			AND tbitem.NoGiro=tbt.NoForm #CABANG#
		  ORDER BY NoForm ASC) 
  ) AS tbkredit 
) AS tbl LEFT JOIN tbpemasok ON tbl.KodePemasok=tbpemasok.Kode 
GROUP BY KodePemasok 
ORDER BY KodePemasok ASC