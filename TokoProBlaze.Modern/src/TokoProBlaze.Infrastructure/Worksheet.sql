-- Query desktop Lap_NeracaLajur.qry tanpa pemisahan cabang; nilai dalam ribuan seperti aslinya.
-- Beda dari desktop: jurnal dijumlah per akun sebelum digabung (hasil sama, jauh lebih cepat).
SET @KodeLaba:=(SELECT IFNULL(KodeAkunLabaBerjalan,'') FROM tbumum LIMIT 1);
SET @AkunPrive:=IFNULL((SELECT IF(INSTR(Kode,'.')>0,MID(Kode,1,INSTR(Kode,'.')-1),Kode) FROM tbakun WHERE KodeTipeAkun='05' AND UCASE(Nama) LIKE 'PRIVE%' LIMIT 0,1),'-----');
SET @JumPrive:=(SELECT IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0.00)
	           FROM tbju, tbju_item 
	           WHERE tbju.NoForm=tbju_item.NoForm
	             AND tbju.TglForm<=@akhir
			 AND tbju_item.KodeAkun LIKE CONCAT(@AkunPrive,'%') 

      	    );

SELECT AwalDebet/1000 AwalDebet, AwalKredit/1000 AwalKredit, 		AwalDebet/1000 _AwalDebet, AwalKredit/1000 _AwalKredit,
	 MutasiDebet/1000 MutasiDebet, MutasiKredit/1000 MutasiKredit,	MutasiDebet/1000 _MutasiDebet, MutasiKredit/1000 _MutasiKredit,
	 AkhirDebet/1000 AkhirDebet, AkhirKredit/1000 AkhirKredit,		AkhirDebet/1000 _AkhirDebet, AkhirKredit/1000 _AkhirKredit,
	 LRDebet/1000 LRDebet, LRKredit/1000 LRKredit,				LRDebet/1000 _LRDebet, LRKredit/1000 _LRKredit,
	 ModalDebet/1000 ModalDebet, ModalKredit/1000 ModalKredit,		ModalDebet/1000 _ModalDebet, ModalKredit/1000 _ModalKredit,
	 NeracaDebet/1000 NeracaDebet, NeracaKredit/1000 NeracaKredit,	NeracaDebet/1000 _NeracaDebet, NeracaKredit/1000 _NeracaKredit,
	 LR/1000 LR,
	 t000.KodeAkun, t000.NamaAkun, t000.bMaster 
FROM 
(
SELECT IFNULL(tbSaldoAwal.AwalDebet,0) AwalDebet, 
	 IFNULL(tbSaldoAwal.AwalKredit,0) AwalKredit,

(IF(tbakun.Kode=@KodeLaba,
          0,
          IFNULL(tbMutasi.MutasiDebet,0))) MutasiDebet, 

(IF(tbakun.Kode=@KodeLaba,
          IFNULL(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet,0),
          IFNULL(tbMutasi.MutasiKredit,0))) MutasiKredit, 

	 IF(tbakun.KolomNormal='D',IFNULL(tbSaldoAwal.AwalDebet,0)+IFNULL(tbMutasi.MutasiDebet-tbMutasi.MutasiKredit,0),0) AkhirDebet,
	 IF(tbakun.KolomNormal='K',IFNULL(tbSaldoAwal.AwalKredit,0)+IFNULL(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet,0),0) AkhirKredit,

	 IF(tbakun.KolomNormal='D' AND tbakun.KodeTipeAkun>='06',IFNULL(tbSaldoAwal.AwalDebet,0)+IFNULL(tbMutasi.MutasiDebet-tbMutasi.MutasiKredit,0),0) LRDebet,
	 IF(tbakun.KolomNormal='K' AND tbakun.KodeTipeAkun>='06',IFNULL(tbSaldoAwal.AwalKredit,0)+IFNULL(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet,0),0) LRKredit,

	 IF(tbakun.KolomNormal='D' AND tbakun.KodeTipeAkun='05',IFNULL(tbSaldoAwal.AwalDebet,0)+IFNULL(tbMutasi.MutasiDebet-tbMutasi.MutasiKredit,0),0) ModalDebet,
	 IF(tbakun.KolomNormal='K' AND tbakun.KodeTipeAkun='05',IFNULL(tbSaldoAwal.AwalKredit,0)+IFNULL(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet,0),0) ModalKredit,

IF(tbakun.Kode LIKE CONCAT(@AkunPrive,'%'),
	 0,
	 IF(tbakun.KolomNormal='D' AND tbakun.KodeTipeAkun<'06',IFNULL(tbSaldoAwal.AwalDebet,0)+IFNULL(tbMutasi.MutasiDebet-tbMutasi.MutasiKredit,0)
	 ,0)) NeracaDebet,

IF(tbakun.Kode LIKE CONCAT(@AkunPrive,'%'),
	 0,
	 IF(tbakun.KolomNormal='K' AND tbakun.KodeTipeAkun<'06',IFNULL(tbSaldoAwal.AwalKredit,0)
										 +IFNULL(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet,0)
										 +IF(tbakun.Kode=@KodeLaba,IFNULL(tbLR.LRKredit-tbLR.LRDebet+@JumPrive,0),0)
	 ,0)) NeracaKredit,

IF(tbakun.Kode=@KodeLaba,tbLR.LRKredit-tbLR.LRDebet,0) LR,

	 ttt.* 

FROM (
SELECT tbakun.Kode KodeAkun, tbakun.Nama NamaAkun, tbakun.KodeTipeAkun KodeMaster, tbakun.bMaster 
FROM tbakun 
) ttt 
   LEFT JOIN 	
	(SELECT tbakun.Kode AS KodeAkunII, 
	   IF(tbakun.KolomNormal='D',IFNULL(SUM(ttt.DebetIDR-ttt.KreditIDR),0.00),0.00) AS AwalDebet,
	   IF(tbakun.KolomNormal='K',IFNULL(SUM(ttt.KreditIDR-ttt.DebetIDR),0.00),0.00) 
	     +
	       IF(tbakun.Kode=@KodeLaba,
      	    (SELECT IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0.00)
	           FROM tbju, tbju_item, tbakun AS tb1
	           WHERE tbju.NoForm=tbju_item.NoForm
	             AND tbju.TglForm<=@awal
      	       AND tbju_item.KodeAkun=tb1.Kode
	             AND tb1.KodeTipeAkun>='06' 

      	    ), 0.00
	       ) AS AwalKredit 
     FROM tbakun LEFT JOIN (SELECT tbju_item.KodeAkun, SUM(tbju_item.DebetIDR) DebetIDR, SUM(tbju_item.KreditIDR) KreditIDR FROM tbju, tbju_item WHERE tbju.NoForm=tbju_item.NoForm AND tbju.TglForm<=@awal GROUP BY tbju_item.KodeAkun) ttt ON tbakun.Kode=ttt.KodeAkun 
	 WHERE tbakun.bMaster='0'
	   AND tbakun.KodeTipeAkun<'06'	
	 GROUP BY KodeAkunII) tbSaldoAwal 
   ON ttt.KodeAkun=tbSaldoAwal.KodeAkunII
   
   LEFT JOIN 
	((SELECT tbakun.Kode AS KodeAkunII, 
	   IFNULL(SUM(tbju_item.DebetIDR),0) AS MutasiDebet,
	   IFNULL(SUM(tbju_item.KreditIDR),0) AS MutasiKredit 
     FROM tbju, tbju_item, tbakun  
	 WHERE tbju.NoForm=tbju_item.NoForm
	   AND tbju.TglForm>@awal  
	   AND tbju.TglForm<=@akhir  
	   AND tbju_item.KodeAkun=tbakun.Kode 
	   AND tbakun.bMaster='0' 

	 GROUP BY KodeAkunII)) tbMutasi 
   ON ttt.KodeAkun=tbMutasi.KodeAkunII  
         
   LEFT JOIN 
      (SELECT @KodeLaba AS KodeAkunII, 
	   IFNULL(SUM(tbju_item.DebetIDR),0) AS LRDebet,
	   IFNULL(SUM(tbju_item.KreditIDR),0) AS LRKredit 
     FROM tbju, tbju_item, tbakun  
	 WHERE tbju.NoForm=tbju_item.NoForm
	   AND tbju.TglForm>@awal  
	   AND tbju.TglForm<=@akhir  
	   AND tbju_item.KodeAkun=tbakun.Kode 
	   AND tbakun.bMaster='0' 
	   AND tbakun.KodeTipeAkun>='06' 

	 GROUP BY KodeAkunII) tbLR 
   ON ttt.KodeAkun=tbLR.KodeAkunII

   LEFT JOIN 	
	(SELECT tbakun.Kode AS KodeAkunII, 
	   IF(tbakun.KolomNormal='D',IFNULL(SUM(ttt.DebetIDR-ttt.KreditIDR),0.00),0.00) AS ModalDebet,
	   IF(tbakun.KolomNormal='K',IFNULL(SUM(ttt.KreditIDR-ttt.DebetIDR),0.00),0.00) 
	     +
	       IF(tbakun.Kode=@KodeLaba,
      	    (SELECT IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0.00)
	           FROM tbju, tbju_item, tbakun AS tb1
	           WHERE tbju.NoForm=tbju_item.NoForm
	             AND tbju.TglForm<=@akhir
      	       AND tbju_item.KodeAkun=tb1.Kode
	             AND tb1.KodeTipeAkun>='06' 

      	    ), 0.00
	       ) AS ModalKredit 
     FROM tbakun LEFT JOIN (SELECT tbju_item.KodeAkun, SUM(tbju_item.DebetIDR) DebetIDR, SUM(tbju_item.KreditIDR) KreditIDR FROM tbju, tbju_item WHERE tbju.NoForm=tbju_item.NoForm AND tbju.TglForm<=@akhir GROUP BY tbju_item.KodeAkun) ttt ON tbakun.Kode=ttt.KodeAkun 
	 WHERE tbakun.bMaster='0' 
	   AND tbakun.KodeTipeAkun='05'	
	 GROUP BY KodeAkunII) tbModal 
   ON ttt.KodeAkun=tbModal.KodeAkunII

 , tbakun 
WHERE ttt.KodeAkun=tbakun.Kode 
GROUP BY KodeAkun 
HAVING (ABS(AwalDebet)+ABS(AwalKredit)+ABS(MutasiDebet)+ABS(MutasiKredit)+ABS(LRDebet)+ABS(LRKredit))<>0 OR KodeAkun=@KodeLaba  
ORDER BY KodeTipeAkun ASC, KodeAkun ASC 
)
t000




UNION ALL




SELECT AwalDebet/1000 AwalDebet, AwalKredit/1000 AwalKredit, 		0 _AwalDebet, 0 _AwalKredit, 
	 MutasiDebet/1000 MutasiDebet, MutasiKredit/1000 MutasiKredit, 	0 _MutasiDebet, 0 _MutasiKredit,
	 AkhirDebet/1000 AkhirDebet, AkhirKredit/1000 AkhirKredit, 		0 _AkhirDebet, 0 _AkhirKredit,
	 LRDebet/1000 LRDebet, LRKredit/1000 LRKredit, 				0 _LRDebet, 0 _LRKredit, 
	 ModalDebet/1000 ModalDebet, ModalKredit/1000 ModalKredit, 		0 _ModalDebet, 0 _ModalKredit,
	 NeracaDebet/1000 NeracaDebet, NeracaKredit/1000 NeracaKredit, 	0 _NeracaDebet, 0 _NeracaKredit,
	 0 LR,
	 t111.KodeAkun, t111.NamaAkun, t111.bMaster 
FROM
(
SELECT IFNULL(tbSaldoAwal.AwalDebet,0) AwalDebet, 
	 IFNULL(tbSaldoAwal.AwalKredit,0) AwalKredit,

(IF(tbakun.Kode=MID(@KodeLaba,1,INSTR(@KodeLaba,'.')-1),
          IF(SUM(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet)<0,SUM(tbMutasi.MutasiDebet-tbMutasi.MutasiKredit),0),
          IFNULL(SUM(tbMutasi.MutasiDebet),0))) MutasiDebet, 

(IF(tbakun.Kode=MID(@KodeLaba,1,INSTR(@KodeLaba,'.')-1),
          IF(SUM(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet)>=0,SUM(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet),0),
          IFNULL(SUM(tbMutasi.MutasiKredit),0))) MutasiKredit, 

IF(tbakun.Kode=MID(@KodeLaba,1,INSTR(@KodeLaba,'.')-1),
	 IFNULL(tbSaldoAwal.AwalDebet,0),
	 IF(tbakun.KolomNormal='D',IFNULL(tbSaldoAwal.AwalDebet,0)+IFNULL(SUM(tbMutasi.MutasiDebet-tbMutasi.MutasiKredit),0),0)) AkhirDebet,

IF(tbakun.Kode=MID(@KodeLaba,1,INSTR(@KodeLaba,'.')-1),
	 IFNULL(tbSaldoAwal.AwalKredit,0),
	 IF(tbakun.KolomNormal='K',IFNULL(tbSaldoAwal.AwalKredit,0)+IFNULL(SUM(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet),0),0)) AkhirKredit,

	 IF(tbakun.KolomNormal='D' AND tbakun.KodeTipeAkun>='06',IFNULL(tbSaldoAwal.AwalDebet,0)+IFNULL(SUM(tbMutasi.MutasiDebet-tbMutasi.MutasiKredit),0),0) LRDebet,
	 IF(tbakun.KolomNormal='K' AND tbakun.KodeTipeAkun>='06',IFNULL(tbSaldoAwal.AwalKredit,0)+IFNULL(SUM(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet),0),0) LRKredit,

	 IF(tbakun.KolomNormal='D' AND tbakun.KodeTipeAkun='05',IFNULL(tbSaldoAwal.AwalDebet,0)+IFNULL(SUM(tbMutasi.MutasiDebet-tbMutasi.MutasiKredit),0),0) ModalDebet,
	 IF(tbakun.KolomNormal='K' AND tbakun.KodeTipeAkun='05',IFNULL(tbSaldoAwal.AwalKredit,0)+IFNULL(SUM(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet),0),0) ModalKredit,

IF(tbakun.Kode LIKE CONCAT(@AkunPrive,'%'),
	 0,
	 IF(tbakun.KolomNormal='D' AND tbakun.KodeTipeAkun<'06',IFNULL(tbSaldoAwal.AwalDebet,0)+IFNULL(SUM(tbMutasi.MutasiDebet-tbMutasi.MutasiKredit),0)
	 ,0)) NeracaDebet,

IF(tbakun.Kode LIKE CONCAT(@AkunPrive,'%'),
	 0,
	 IF(tbakun.KolomNormal='K' AND tbakun.KodeTipeAkun<'06',IFNULL(tbSaldoAwal.AwalKredit,0)
										 +IFNULL(SUM(tbMutasi.MutasiKredit-tbMutasi.MutasiDebet),0)
										 +IF(tbakun.Kode=MID(@KodeLaba,1,INSTR(@KodeLaba,'.')-1),IFNULL(SUM(tbLR.LRKredit-tbLR.LRDebet)+@JumPrive,0),0)
	 ,0)) NeracaKredit,

	 0 LR,
	 ttt.* 

FROM (
SELECT tbakun.Kode KodeAkun, tbakun.Nama NamaAkun, tbakun.KodeTipeAkun KodeMaster, tbakun.bMaster 
FROM tbakun 
) ttt 
   LEFT JOIN 	
	(SELECT tbakun.Kode AS KodeAkunII, 
	   IF(tbakun.KolomNormal='D',IFNULL(SUM(ttt.DebetIDR-ttt.KreditIDR),0.00),0.00) AS AwalDebet,
	   IF(tbakun.KolomNormal='K',IFNULL(SUM(ttt.KreditIDR-ttt.DebetIDR),0.00),0.00) 
	     +
	       IF(tbakun.Kode=MID(@KodeLaba,1,INSTR(@KodeLaba,'.')-1),
      	    (SELECT IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0.00)
	           FROM tbju, tbju_item, tbakun AS tb1
	           WHERE tbju.NoForm=tbju_item.NoForm
	             AND tbju.TglForm<=@awal
      	       AND tbju_item.KodeAkun=tb1.Kode
	             AND tb1.KodeTipeAkun>='06' 

      	    ), 0.00
	       ) AS AwalKredit 
     FROM tbakun LEFT JOIN (SELECT tbju_item.KodeAkun, SUM(tbju_item.DebetIDR) DebetIDR, SUM(tbju_item.KreditIDR) KreditIDR FROM tbju, tbju_item WHERE tbju.NoForm=tbju_item.NoForm AND tbju.TglForm<=@awal GROUP BY tbju_item.KodeAkun) ttt ON ttt.KodeAkun LIKE CONCAT(tbakun.Kode,'.%')
	 WHERE tbakun.bMaster='1'
	   AND tbakun.KodeTipeAkun<'06'	
	 GROUP BY KodeAkunII) tbSaldoAwal 
   ON ttt.KodeAkun=tbSaldoAwal.KodeAkunII
   
   LEFT JOIN 
	((SELECT tbakun.Kode AS KodeAkunII, 
	   IFNULL(SUM(tbju_item.DebetIDR),0) AS MutasiDebet,
	   IFNULL(SUM(tbju_item.KreditIDR),0) AS MutasiKredit 
     FROM tbju, tbju_item, tbakun  
	 WHERE tbju.NoForm=tbju_item.NoForm
	   AND tbju.TglForm>@awal  
	   AND tbju.TglForm<=@akhir  
	   AND tbju_item.KodeAkun=tbakun.Kode 
	   AND tbakun.bMaster='0' 

	 GROUP BY KodeAkunII)) tbMutasi 
   ON ttt.KodeAkun=MID(tbMutasi.KodeAkunII,1,INSTR(tbMutasi.KodeAkunII,'.')-1)
         
   LEFT JOIN 
      (SELECT MID(@KodeLaba,1,INSTR(@KodeLaba,'.')-1) AS KodeAkunII, 
	   IFNULL(SUM(tbju_item.DebetIDR),0) AS LRDebet,
	   IFNULL(SUM(tbju_item.KreditIDR),0) AS LRKredit 
     FROM tbju, tbju_item, tbakun  
	 WHERE tbju.NoForm=tbju_item.NoForm
	   AND tbju.TglForm>@awal  
	   AND tbju.TglForm<=@akhir  
	   AND tbju_item.KodeAkun=tbakun.Kode 
	   AND tbakun.bMaster='0' 
	   AND tbakun.KodeTipeAkun>='06' 

	 GROUP BY KodeAkunII) tbLR 
   ON ttt.KodeAkun=MID(tbLR.KodeAkunII,1,INSTR(tbLR.KodeAkunII,'.')-1)

   LEFT JOIN 	
	(SELECT tbakun.Kode AS KodeAkunII, 
	   IF(tbakun.KolomNormal='D',IFNULL(SUM(ttt.DebetIDR-ttt.KreditIDR),0.00),0.00) AS ModalDebet,
	   IF(tbakun.KolomNormal='K',IFNULL(SUM(ttt.KreditIDR-ttt.DebetIDR),0.00),0.00) 
	     +
	       IF(tbakun.Kode=MID(@KodeLaba,1,INSTR(@KodeLaba,'.')-1),
      	    (SELECT IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0.00)
	           FROM tbju, tbju_item, tbakun AS tb1
	           WHERE tbju.NoForm=tbju_item.NoForm
	             AND tbju.TglForm<=@akhir
      	       AND tbju_item.KodeAkun=tb1.Kode
	             AND tb1.KodeTipeAkun>='06' 

      	    ), 0.00
	       ) AS ModalKredit 
     FROM tbakun LEFT JOIN (SELECT tbju_item.KodeAkun, SUM(tbju_item.DebetIDR) DebetIDR, SUM(tbju_item.KreditIDR) KreditIDR FROM tbju, tbju_item WHERE tbju.NoForm=tbju_item.NoForm AND tbju.TglForm<=@akhir GROUP BY tbju_item.KodeAkun) ttt ON ttt.KodeAkun LIKE CONCAT(tbakun.Kode,'.%')
	 WHERE tbakun.bMaster='0' 
	   AND tbakun.KodeTipeAkun='05'	
	 GROUP BY KodeAkunII) tbModal 
   ON ttt.KodeAkun=MID(tbModal.KodeAkunII,1,INSTR(tbModal.KodeAkunII,'.')-1)

 , tbakun 
WHERE ttt.KodeAkun=tbakun.Kode 
  AND ttt.bMaster='1' 
GROUP BY KodeAkun 
HAVING (ABS(AwalDebet)+ABS(AwalKredit)+ABS(MutasiDebet)+ABS(MutasiKredit)+ABS(LRDebet)+ABS(LRKredit))<>0 OR KodeAkun=MID(@KodeLaba,1,INSTR(@KodeLaba,'.')-1)  
ORDER BY KodeTipeAkun ASC, KodeAkun ASC 
)
t111

ORDER BY KodeAkun ASC
