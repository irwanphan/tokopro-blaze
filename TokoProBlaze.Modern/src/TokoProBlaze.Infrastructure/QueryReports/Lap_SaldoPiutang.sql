SELECT IFNULL(SUM(Awal),0) SaldoAwal,
	 IFNULL(SUM(Debet),0) Debet,
	 IFNULL(SUM(-Kredit),0) Kredit,
	 IFNULL(SUM(Awal+Debet+Kredit),0) SaldoAkhir,
	 tbpelanggan.Nama NamaPelanggan, tbpelanggan.KodeTipePelanggan TipePelanggan, tbpelanggan.KodeAreaPelanggan AreaPelanggan, tbpelanggan.KodeRutePelanggan RutePelanggan,
	 tbpelanggan.Alamat, tbpelanggan.Kota, CONCAT(tbpelanggan.Telp,IF(tbpelanggan.NoHP<>'',CONCAT(' / ',tbpelanggan.NoHP),'')) TelpHP,
	 tbpelanggan.KodeSalesman, tbsalesman.Nama NamaSalesman, 

tbpelanggan.Add1 AS Pel_Add1,
tbpelanggan.Add2 AS Pel_Add2,
tbpelanggan.Add3 AS Pel_Add3,
tbpelanggan.Add4 AS Pel_Add4,
tbpelanggan.Add5 AS Pel_Add5,

	 tbl.*
FROM
(
  SELECT KodePelanggan, 
         IFNULL(Debet,0)-IFNULL(Kredit,0) AS Awal, 
	     0 AS Debet,
	     0 AS Kredit  
  FROM
  (
		(SELECT tbt.KodePelanggan, 
			tbt.TotalNET-IF(tbpelanggan.KodeTipePajak='02' OR tbpelanggan.KodeTipePajak='03',tbt.TotalPajak,0)
					    -(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo) AS Debet, 
			NULL AS Kredit
		FROM tbfakturjual tbt, tbpelanggan 
		WHERE tbt.KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		  AND tbt.TglForm<'#TGLDARI#'
		  AND tbt.TipeForm='FJ'
		AND tbt.KodePelanggan=tbpelanggan.Kode
 #CABANG# )
		
		UNION ALL 
		
		(SELECT tbt.KodePelanggan, 
			NULL AS Debet, 
			tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo) AS Kredit
		FROM tbfakturjual tbt 
		WHERE tbt.KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		  AND tbt.TglForm<'#TGLDARI#'
		  AND tbt.TipeForm='CN'
		AND tbt.NoForm NOT IN (SELECT NoFormCN FROM tbfjcn WHERE tbfjcn.NoFormCN=tbt.NoForm)
 #CABANG# )
		
		UNION ALL
		
		(SELECT KodePelanggan, 
			TotalBiaya-(JumlahVia1+JumlahVia2-JumlahSaldo) AS Debet, 
			NULL AS Kredit
		FROM tbservispelanggan
		WHERE '#KODE1#'='#MU_DEFAULT#'
		  [IF_ONLY_KODE2_NOT_NULL:AND KodePelanggan='#KODE2#']
		  AND TglSelesai<'#TGLDARI#')
	  
		UNION ALL
	  
		(SELECT KodePelanggan,
			NULL AS Debet, 
			TotalNET-(JumlahVia1+JumlahVia2-JumlahSaldo) AS Kredit
		FROM tbreturjual tbt 
		WHERE KodeMU='#KODE1#' 
		  [IF_ONLY_KODE2_NOT_NULL:AND KodePelanggan='#KODE2#']
		  AND TglForm<'#TGLDARI#'
		  AND tbt.NoForm NOT IN (SELECT NoFormRJ FROM tbfjcn WHERE tbfjcn.NoFormRJ=tbt.NoForm)
 #CABANG# )
	  
		UNION ALL 

		(SELECT K_KodePelanggan KodePelanggan,
			K_HargaJual-(K_JumlahVia1+K_JumlahVia2-K_JumlahSaldo) AS Debet, 
			NULL AS Kredit
		FROM tbaset tbt 
		WHERE K_KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND K_KodePelanggan='#KODE2#']
		  AND K_TglRef<'#TGLDARI#'
		  AND K_Status='J'
 #CABANG# )

		UNION ALL
		
		(SELECT KodePelanggan, 
			Jumlah AS Debet, 
			NULL AS Kredit
		FROM tbbg tbt 
		WHERE '#KODE1#'='#MU_DEFAULT#'
		  [IF_ONLY_KODE2_NOT_NULL:AND KodePelanggan='#KODE2#']
		  AND JatuhTempo<'#TGLDARI#'
		  AND (bTolak='1' AND KodePelanggan IS NOT NULL)
 #CABANG# )

		UNION ALL 
	  
		(SELECT tbt.KodePelanggan,
			NULL AS Debet, 
			JumlahBayar0+JumlahDiskon0 AS Kredit
		FROM tbfakturjual AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
		WHERE tbt.KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		  AND tbt.TipeForm='FJ'
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm
		  AND tbitem.NoFaktur=tbt.NoForm
		  #APPROVAL#
 #CABANG# )
	  
		UNION ALL
	  
		(SELECT tbt.KodePelanggan,
			-(JumlahBayar0+JumlahDiskon0) AS Debet, 
			NULL AS Kredit
		FROM tbfakturjual AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
		WHERE tbt.KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		  AND tbt.TipeForm='CN'
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm
		  AND tbitem.NoFaktur=tbt.NoForm
		  #APPROVAL#
 #CABANG# )
	  
		UNION ALL 
	   
		(SELECT tbt.KodePelanggan,
			NULL AS Debet, 
			JumlahBayar0+JumlahDiskon0 AS Kredit
		FROM tbservispelanggan AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
		WHERE '#KODE1#'='#MU_DEFAULT#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm
		  AND tbitem.NoServis=tbt.NoForm
		  #APPROVAL#) 
	  
		UNION ALL
		
		(SELECT tbt.KodePelanggan,
			-(JumlahBayar0+JumlahDiskon0) AS Debet, 
			NULL AS Kredit
		FROM tbreturjual AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
		WHERE tbt.KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm
		  AND tbitem.NoRetur=tbt.NoForm
		  #APPROVAL#
 #CABANG# )

		UNION ALL

		(SELECT tbt.K_KodePelanggan KodePelanggan,
			NULL AS Debet, 
			JumlahBayar0+JumlahDiskon0 AS Kredit
		FROM tbaset AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
		WHERE tbt.K_KodeMU='#KODE1#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.K_KodePelanggan='#KODE2#']
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm
		  AND tbitem.KodeAset=tbt.Kode
		  AND tbt.K_Status='J'
		  #APPROVAL#
 #CABANG# )

		UNION ALL 
	   
		(SELECT tbt.KodePelanggan,
			NULL AS Debet, 
			JumlahBayar0+JumlahDiskon0 AS Kredit
		FROM tbbg AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
		WHERE '#KODE1#'='#MU_DEFAULT#'
		  [IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		  AND (tbt.bTolak='1' AND tbt.KodePelanggan IS NOT NULL)
		  AND tblj.TglForm<'#TGLDARI#'
		  AND tblj.NoForm=tbitem.NoForm
		  AND tbitem.NoGiro=tbt.NoForm
		  #APPROVAL#
 #CABANG# ) 
  ) AS tbawal

UNION ALL

  SELECT KodePelanggan, 
		 0 Awal,
         IFNULL(Debet,0)-IFNULL(Kredit,0) AS Debet, 
	     0 AS Kredit  
  FROM
  (
		  (SELECT tbt.KodePelanggan,
				  tbt.TotalNET-IF(tbpelanggan.KodeTipePajak='02' OR tbpelanggan.KodeTipePajak='03',tbt.TotalPajak,0)
						  -(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo) AS Debet, 
				NULL AS Kredit 
		  FROM tbfakturjual tbt, tbpelanggan 
		  WHERE tbt.KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
			AND tbt.TglForm>='#TGLDARI#'
			AND tbt.TglForm<='#TGLSAMPAI#'
			AND tbt.TipeForm='FJ'
			AND tbt.KodePelanggan=tbpelanggan.Kode 
 #CABANG# 
		  ORDER BY NoForm ASC)
		  
		  UNION ALL 
		  
		  (SELECT tbt.KodePelanggan,
				  NULL AS Debet, 
				tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo) AS Kredit 
		  FROM tbfakturjual tbt 
		  WHERE tbt.KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
			AND tbt.TglForm>='#TGLDARI#'
			AND tbt.TglForm<='#TGLSAMPAI#'
			AND tbt.TipeForm='CN'
			AND tbt.NoForm NOT IN (SELECT NoFormCN FROM tbfjcn WHERE tbfjcn.NoFormCN=tbt.NoForm)
 #CABANG# 
		  ORDER BY NoForm ASC)
		  
		  UNION ALL
		  
		  (SELECT KodePelanggan,
				  TotalBiaya-(JumlahVia1+JumlahVia2-JumlahSaldo) AS Debet, 
				NULL AS Kredit 
		  FROM tbservispelanggan
		  WHERE '#KODE1#'='#MU_DEFAULT#'
			[IF_ONLY_KODE2_NOT_NULL:AND KodePelanggan='#KODE2#']
			AND TglSelesai>='#TGLDARI#'
			AND TglSelesai<='#TGLSAMPAI#'
		  ORDER BY NoForm ASC)
		  
		  UNION ALL
		  
		  (SELECT KodePelanggan,
				NULL AS Debet, 
				TotalNET-(JumlahVia1+JumlahVia2-JumlahSaldo) AS Kredit 
		  FROM tbreturjual tbt 
		  WHERE KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND KodePelanggan='#KODE2#']
			AND TglForm>='#TGLDARI#'
			AND TglForm<='#TGLSAMPAI#'
			AND tbt.NoForm NOT IN (SELECT NoFormRJ FROM tbfjcn WHERE tbfjcn.NoFormRJ=tbt.NoForm)
 #CABANG# 
		  ORDER BY NoForm ASC)
		  
		  UNION ALL

		  (SELECT K_KodePelanggan KodePelanggan,
				K_HargaJual-(K_JumlahVia1+K_JumlahVia2-K_JumlahSaldo) AS Debet, 
				NULL AS Kredit 
		  FROM tbaset tbt 
		  WHERE K_KodeMU='#KODE1#'
			[IF_ONLY_KODE2_NOT_NULL:AND K_KodePelanggan='#KODE2#']
			AND K_TglRef>='#TGLDARI#'
			AND K_TglRef<='#TGLSAMPAI#'
			AND K_Status='J'
 #CABANG# 
		  ORDER BY Kode ASC)

		  UNION ALL
		  
		  (SELECT KodePelanggan,
				Jumlah AS Debet, 
				NULL AS Kredit 
		  FROM tbbg tbt 
		  WHERE '#KODE1#'='#MU_DEFAULT#'
			[IF_ONLY_KODE2_NOT_NULL:AND KodePelanggan='#KODE2#']
			AND (bTolak='1' AND KodePelanggan IS NOT NULL)
			AND JatuhTempo>='#TGLDARI#'
			AND JatuhTempo<='#TGLSAMPAI#' 
 #CABANG# 
		  ORDER BY NoForm ASC)
  ) AS tbdebet 
  
UNION ALL

  SELECT KodePelanggan, 
		 0 Awal,
		 0 AS Debet,  
         IFNULL(Debet,0)-IFNULL(Kredit,0) AS Kredit 
  FROM
  (    
	  (SELECT tbt.KodePelanggan,
			  NULL AS Debet, 
			JumlahBayar0+JumlahDiskon0 AS Kredit 
	  FROM tbfakturjual AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
	  WHERE tbt.KodeMU='#KODE1#'
		[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		AND tbt.TipeForm='FJ'
		AND tblj.TglForm>='#TGLDARI#'
		AND tblj.TglForm<='#TGLSAMPAI#'
		AND tblj.NoForm=tbitem.NoForm
		AND tbitem.NoFaktur=tbt.NoForm 
		#APPROVAL# 
 #CABANG# 
	  ORDER BY NoForm ASC)
	  
	  UNION ALL
	  
	  (SELECT tbt.KodePelanggan,
			-(JumlahBayar0+JumlahDiskon0) AS Debet, 
			NULL AS Kredit 
	  FROM tbfakturjual AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
	  WHERE tbt.KodeMU='#KODE1#'
		[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		AND tbt.TipeForm='CN'
		AND tblj.TglForm>='#TGLDARI#'
		AND tblj.TglForm<='#TGLSAMPAI#'
		AND tblj.NoForm=tbitem.NoForm
		AND tbitem.NoFaktur=tbt.NoForm 
		#APPROVAL# 
 #CABANG# 
	  ORDER BY NoForm ASC)
	  
	  UNION ALL 
	  
	  (SELECT tbt.KodePelanggan,
			NULL AS Debet, 
			JumlahBayar0+JumlahDiskon0 AS Kredit 
	  FROM tbservispelanggan AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
	  WHERE '#KODE1#'='#MU_DEFAULT#'
		[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		AND tblj.TglForm>='#TGLDARI#'
		AND tblj.TglForm<='#TGLSAMPAI#'
		AND tblj.NoForm=tbitem.NoForm
		AND tbitem.NoServis=tbt.NoForm  
	      #APPROVAL#
	  ORDER BY NoForm ASC) 
	  
	  UNION ALL
	  
	  (SELECT tbt.KodePelanggan,
			-(JumlahBayar0+JumlahDiskon0) AS Debet, 
			NULL AS Kredit 
	  FROM tbreturjual AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
	  WHERE tbt.KodeMU='#KODE1#'
		[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		AND tblj.TglForm>='#TGLDARI#'
		AND tblj.TglForm<='#TGLSAMPAI#'
		AND tblj.NoForm=tbitem.NoForm
		AND tbitem.NoRetur=tbt.NoForm 
  	      #APPROVAL# 
 #CABANG# 
	  ORDER BY NoForm ASC)

	  UNION ALL

	  (SELECT tbt.K_KodePelanggan KodePelanggan,
			  NULL AS Debet, 
			JumlahBayar0+JumlahDiskon0 AS Kredit 
	  FROM tbaset AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
	  WHERE tbt.K_KodeMU='#KODE1#'
		[IF_ONLY_KODE2_NOT_NULL:AND tbt.K_KodePelanggan='#KODE2#']
		AND tblj.TglForm>='#TGLDARI#'
		AND tblj.TglForm<='#TGLSAMPAI#'
		AND tblj.NoForm=tbitem.NoForm
		AND tbitem.KodeAset=tbt.Kode
		AND tbt.K_Status='J' 
		#APPROVAL# 
 #CABANG# 
	  ORDER BY NoForm ASC)

	  UNION ALL 
	  
	  (SELECT tbt.KodePelanggan,
			NULL AS Debet, 
			JumlahBayar0+JumlahDiskon0 AS Kredit 
	  FROM tbbg AS tbt, tblunasjual AS tblj, tblunasjual_item AS tbitem
	  WHERE '#KODE1#'='#MU_DEFAULT#'
		[IF_ONLY_KODE2_NOT_NULL:AND tbt.KodePelanggan='#KODE2#']
		AND (tbt.bTolak='1' AND tbt.KodePelanggan IS NOT NULL)
		AND tblj.TglForm>='#TGLDARI#'
		AND tblj.TglForm<='#TGLSAMPAI#'
		AND tblj.NoForm=tbitem.NoForm
		AND tbitem.NoGiro=tbt.NoForm 
		#APPROVAL# 
 #CABANG# 
	  ORDER BY NoForm ASC) 
  ) AS tbkredit 
) AS tbl, tbpelanggan LEFT JOIN tbsalesman ON tbpelanggan.KodeSalesman=tbsalesman.Kode 
WHERE tbl.KodePelanggan=tbpelanggan.Kode 
GROUP BY KodePelanggan 
ORDER BY KodePelanggan ASC