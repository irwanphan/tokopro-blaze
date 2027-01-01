SELECT KodeBarang, tbbarang.Nama NamaBarang, 
	 IFNULL(SUM(tbsn.Qty),0) Ready_Qty,
	 tbsn.*,
	 tbbarang.*

FROM tbsn, tbbarang 
  [IF_ONLY_KODE2_NOT_NULL:, (SELECT tbsub.SN 
                             FROM tbsn AS tbsub 
                             WHERE tbsub.KodeBarang='#KODE2#'
                             GROUP BY tbsub.KodeBarang, tbsub.SN 
                             HAVING IFNULL(SUM(tbsub.Qty),0)>0) tbsub 
  ]
WHERE TglForm<='#TGLDARI#' 
  [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'] 
  [IF_ONLY_KODE2_NOT_NULL:AND KodeBarang='#KODE2#']
  AND tbsn.KodeBarang=tbbarang.Kode 
  AND tbbarang.bNonAktif='0' 
  [IF_ONLY_KODE2_NOT_NULL:AND tbSN.SN=tbsub.SN] 
GROUP BY KodeBarang 
HAVING IFNULL(SUM(Qty),0)>0 
ORDER BY KodeBarang ASC, SN ASC, KodeGudang ASC, TglForm DESC, Qty DESC;
