SELECT * FROM (
(SELECT CONCAT('FJ',tbt.NoForm) AS TNoForm, 'FJ' AS TipeForm, tbt.NoForm, tbt.TglForm, CONCAT('-99999: ',tbitem.KodeBarang,' [',tbitem.Qty+'',']') AS sKet  
 FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbt.TipeForm='FJ' 
   AND tbt.Catatan<>'PENDING'  
   AND ABS(tbitem.QtyR)=99999
)
UNION ALL
(SELECT CONCAT('RJ',tbt.NoForm) AS TNoForm, 'RJ' AS TipeForm, tbt.NoForm, tbt.TglForm, CONCAT('-99999: ',tbitem.KodeBarang,' [',tbitem.Qty+'',']') AS sKet  
 FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbt.Catatan<>'PENDING'  
   AND ABS(tbitem.QtyR)=99999
)
UNION ALL 
(SELECT CONCAT('FB',tbt.NoForm) AS TNoForm, 'FB' AS TipeForm, tbt.NoForm, tbt.TglForm, CONCAT('Jml Hrg: ',tbitem.KodeBarang,' [',tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2,']') AS sKet  
 FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbt.TipeForm='FB' 
   AND tbitem.HargaSatuan<>0 
   AND (tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2)/(tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp))*100>1 
)
UNION ALL 
(SELECT CONCAT('FJ',tbt.NoForm) AS TNoForm, 'FJ' AS TipeForm, tbt.NoForm, tbt.TglForm, CONCAT('Jml Hrg: ',tbitem.KodeBarang,' [',tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2,']') AS sKet  
 FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#' 
   AND tbt.TipeForm='FJ' 
   AND tbitem.HargaSatuan<>0 
   AND (tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2)/(tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp))*100>1  
)
UNION ALL 
(SELECT CONCAT('RB',tbt.NoForm) AS TNoForm, 'RB' AS TipeForm, tbt.NoForm, tbt.TglForm, CONCAT('Jml Hrg: ',tbitem.KodeBarang,' [',tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2,']') AS sKet  
 FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.HargaSatuan<>0 
   AND (tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2)/(tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp))*100>1  
)
UNION ALL 
(SELECT CONCAT('RJ',tbt.NoForm) AS TNoForm, 'RJ' AS TipeForm, tbt.NoForm, tbt.TglForm, CONCAT('Jml Hrg: ',tbitem.KodeBarang,' [',tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2,']') AS sKet  
 FROM tbreturjual AS tbt, tbreturjual_item AS tbitem 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.HargaSatuan<>0 
   AND (tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2)/(tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp))*100>1  
)
UNION ALL 
(SELECT CONCAT('TB',tbt.NoForm) AS TNoForm, 'TB' AS TipeForm, tbt.NoForm, tbt.TglForm, CONCAT('Jml Hrg: ',tbitem.KodeBarang,' [',tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2,']') AS sKet  
 FROM tbterimabarang AS tbt, tbterimabarang_item AS tbitem 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.HargaSatuan<>0 
   AND (tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2)/(tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp))*100>1  
)
UNION ALL 
(SELECT CONCAT('KB',tbt.NoForm) AS TNoForm, 'KB' AS TipeForm, tbt.NoForm, tbt.TglForm, CONCAT('Jml Hrg: ',tbitem.KodeBarang,' [',tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2,']') AS sKet  
 FROM tbkirimbarang AS tbt, tbkirimbarang_item AS tbitem 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.HargaSatuan<>0 
   AND (tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2)/(tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp))*100>1  
)
UNION ALL 
(SELECT CONCAT('KN',tbt.NoForm) AS TNoForm, 'KN' AS TipeForm, tbt.NoForm, tbt.TglForm, CONCAT('Jml Hrg: ',tbitem.KodeBarang,' [',tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2,']') AS sKet  
 FROM tbkonsinyasi AS tbt, tbkonsinyasi_item AS tbitem 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.HargaSatuan<>0 
   AND (tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2)/(tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp))*100>1  
)
UNION ALL 
(SELECT CONCAT('DN',tbt.NoForm) AS TNoForm, 'DN' AS TipeForm, tbt.NoForm, tbt.TglForm, CONCAT('Jml Hrg: ',tbitem.KodeBarang,' [',tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2,']') AS sKet  
 FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbt.TipeForm='DN' 
   AND tbitem.HargaSatuan<>0 
   AND (tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2)/(tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp))*100>1  
)
UNION ALL 
(SELECT CONCAT('CN',tbt.NoForm) AS TNoForm, 'CN' AS TipeForm, tbt.NoForm, tbt.TglForm, CONCAT('Jml Hrg: ',tbitem.KodeBarang,' [',tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2,']') AS sKet  
 FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#' 
   AND tbt.TipeForm='CN' 
   AND tbitem.HargaSatuan<>0 
   AND (tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp)-tbitem.JumlahHarga-tbitem.DiskonRp2)/(tbitem.Qty*(tbitem.HargaSatuan-tbitem.DiskonRp))*100>1  
)
UNION ALL 



(SELECT CONCAT('FB',tbt.NoForm) AS TNoForm, 'FB' AS TipeForm, tbt.NoForm, tbt.TglForm, 'JumlahHarga <> SubTotal' AS sKet 
 FROM tbfakturbeli tbt 
 WHERE tbt.TipeForm='FB' AND tbt.TglForm>='#TGLDARI#' AND tbt.TglForm<='#TGLSAMPAI#' AND ROUND(tbt.SubTotal)<>(SELECT ROUND(IFNULL(SUM(tbitem.JumlahHarga-tbitem.DiskonRp2),0)) FROM tbfakturbeli_item tbitem WHERE tbitem.NoForm=tbt.NoForm))
UNION ALL
(SELECT CONCAT('FJ',tbt.NoForm) AS TNoForm, 'FJ' AS TipeForm, tbt.NoForm, tbt.TglForm, 'JumlahHarga <> SubTotal' AS sKet 
 FROM tbfakturjual tbt 
 WHERE tbt.TipeForm='FJ' AND tbt.TglForm>='#TGLDARI#' AND tbt.TglForm<='#TGLSAMPAI#' AND ROUND(tbt.SubTotal)<>(SELECT ROUND(IFNULL(SUM(tbitem.JumlahHarga-tbitem.DiskonRp2),0)) FROM tbfakturjual_item tbitem WHERE tbitem.NoForm=tbt.NoForm))
UNION ALL
(SELECT CONCAT('RB',tbt.NoForm) AS TNoForm, 'RB' AS TipeForm, tbt.NoForm, tbt.TglForm, 'JumlahHarga <> SubTotal' AS sKet 
 FROM tbreturbeli tbt 
 WHERE tbt.TglForm>='#TGLDARI#' AND tbt.TglForm<='#TGLSAMPAI#' AND ROUND(tbt.SubTotal)<>(SELECT ROUND(IFNULL(SUM(tbitem.JumlahHarga-tbitem.DiskonRp2),0)) FROM tbreturbeli_item tbitem WHERE tbitem.NoForm=tbt.NoForm))
UNION ALL
(SELECT CONCAT('RJ',tbt.NoForm) AS TNoForm, 'RJ' AS TipeForm, tbt.NoForm, tbt.TglForm, 'JumlahHarga <> SubTotal' AS sKet 
 FROM tbreturjual tbt 
 WHERE tbt.TglForm>='#TGLDARI#' AND tbt.TglForm<='#TGLSAMPAI#' AND ROUND(tbt.SubTotal)<>(SELECT ROUND(IFNULL(SUM(tbitem.JumlahHarga-tbitem.DiskonRp2),0)) FROM tbreturjual_item tbitem WHERE tbitem.NoForm=tbt.NoForm))
UNION ALL
(SELECT CONCAT('TB',tbt.NoForm) AS TNoForm, 'TB' AS TipeForm, tbt.NoForm, tbt.TglForm, 'JumlahHarga <> SubTotal' AS sKet 
 FROM tbterimabarang tbt 
 WHERE tbt.TglForm>='#TGLDARI#' AND tbt.TglForm<='#TGLSAMPAI#' AND ROUND(tbt.SubTotal)<>(SELECT ROUND(IFNULL(SUM(tbitem.JumlahHarga-tbitem.DiskonRp2),0)) FROM tbterimabarang_item tbitem WHERE tbitem.NoForm=tbt.NoForm))
UNION ALL
(SELECT CONCAT('KB',tbt.NoForm) AS TNoForm, 'KB' AS TipeForm, tbt.NoForm, tbt.TglForm, 'JumlahHarga <> SubTotal' AS sKet 
 FROM tbkirimbarang tbt 
 WHERE tbt.TglForm>='#TGLDARI#' AND tbt.TglForm<='#TGLSAMPAI#' AND ROUND(tbt.SubTotal)<>(SELECT ROUND(IFNULL(SUM(tbitem.JumlahHarga-tbitem.DiskonRp2),0)) FROM tbkirimbarang_item tbitem WHERE tbitem.NoForm=tbt.NoForm))
UNION ALL
(SELECT CONCAT('KN',tbt.NoForm) AS TNoForm, 'KN' AS TipeForm, tbt.NoForm, tbt.TglForm, 'JumlahHarga <> SubTotal' AS sKet 
 FROM tbkonsinyasi tbt 
 WHERE tbt.TglForm>='#TGLDARI#' AND tbt.TglForm<='#TGLSAMPAI#' AND ROUND(tbt.SubTotal)<>(SELECT ROUND(IFNULL(SUM(tbitem.JumlahHarga-tbitem.DiskonRp2),0)) FROM tbkonsinyasi_item tbitem WHERE tbitem.NoForm=tbt.NoForm))
UNION ALL
(SELECT CONCAT('DN',tbt.NoForm) AS TNoForm, 'DN' AS TipeForm, tbt.NoForm, tbt.TglForm, 'JumlahHarga <> SubTotal' AS sKet 
 FROM tbfakturbeli tbt 
 WHERE tbt.TglForm>='#TGLDARI#' AND tbt.TglForm<='#TGLSAMPAI#' AND tbt.TipeForm='DN' AND ROUND(tbt.SubTotal)<>(SELECT ROUND(IFNULL(SUM(tbitem.JumlahHarga-tbitem.DiskonRp2),0)) FROM tbfakturbeli_item tbitem WHERE tbitem.NoForm=tbt.NoForm))
UNION ALL
(SELECT CONCAT('CN',tbt.NoForm) AS TNoForm, 'CN' AS TipeForm, tbt.NoForm, tbt.TglForm, 'JumlahHarga <> SubTotal' AS sKet 
 FROM tbfakturjual tbt 
 WHERE tbt.TglForm>='#TGLDARI#' AND tbt.TglForm<='#TGLSAMPAI#' AND tbt.TipeForm='CN' AND ROUND(tbt.SubTotal)<>(SELECT ROUND(IFNULL(SUM(tbitem.JumlahHarga-tbitem.DiskonRp2),0)) FROM tbfakturjual_item tbitem WHERE tbitem.NoForm=tbt.NoForm))





UNION ALL
(SELECT CONCAT('FB',tbt.NoForm) AS TNoForm, 'FB' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('FJ',tbt.NoForm) AS TNoForm, 'FJ' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('U',tbt.NoForm) AS TNoForm, 'U' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbitemused AS tbt, tbitemused_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('KB',tbt.NoForm) AS TNoForm, 'KB' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet 
 FROM tbkirimbarang AS tbt, tbkirimbarang_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('KN',tbt.NoForm) AS TNoForm, 'KN' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbkonsinyasi AS  tbt, tbkonsinyasi_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('K',tbt.NoForm) AS TNoForm, 'K' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbkoreksistok AS tbt, tbkoreksistok_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('M',tbt.NoForm) AS TNoForm, 'M' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet 
 FROM tbmutasigudang AS  tbt, tbmutasigudang_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('RB',tbt.NoForm) AS TNoForm, 'RB' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbreturbeli AS  tbt, tbreturbeli_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('RJ',tbt.NoForm) AS TNoForm, 'RJ' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbreturjual AS  tbt, tbreturjual_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('RN',tbt.NoForm) AS TNoForm, 'RN' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbreturkonsinyasi AS  tbt, tbreturkonsinyasi_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('SP',tbt.NoForm) AS TNoForm, 'SP' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbsampelproduk AS  tbt, tbsampelproduk_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('TB',tbt.NoForm) AS TNoForm, 'TB' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbterimabarang AS  tbt, tbterimabarang_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyK<>IF(tbitem.Satuan=tbbarang.Satuan1,tbitem.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.Satuan=tbbarang.Satuan2,tbitem.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.Satuan=tbbarang.Satuan3,tbitem.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.Qty)))
)
UNION ALL
(SELECT CONCAT('NB',tbt.NoForm) AS TNoForm, 'NB' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbtukarbarang AS  tbt, tbtukarbarang_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyIN<>0 
   AND tbitem.QtyK<>IF(tbitem.SatuanIN=tbbarang.Satuan1,tbitem.QtyIN*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.SatuanIN=tbbarang.Satuan2,tbitem.QtyIN*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.SatuanIN=tbbarang.Satuan3,tbitem.QtyIN*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.QtyIN)))
)
UNION ALL 
(SELECT CONCAT('NB',tbt.NoForm) AS TNoForm, 'NB' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbtukarbarang AS  tbt, tbtukarbarang_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyOUT<>0 
   AND tbitem.QtyK<>-IF(tbitem.SatuanOUT=tbbarang.Satuan1,tbitem.QtyOUT*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                     IF(tbitem.SatuanOUT=tbbarang.Satuan2,tbitem.QtyOUT*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                     IF(tbitem.SatuanOUT=tbbarang.Satuan3,tbitem.QtyOUT*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.QtyOUT)))
)
UNION ALL
(SELECT CONCAT('R',tbt.NoForm) AS TNoForm, 'R' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbrepacking AS  tbt, tbrepacking_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyIN<>0 
   AND tbitem.QtyK<>IF(tbitem.SatuanIN=tbbarang.Satuan1,tbitem.QtyIN*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                    IF(tbitem.SatuanIN=tbbarang.Satuan2,tbitem.QtyIN*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                    IF(tbitem.SatuanIN=tbbarang.Satuan3,tbitem.QtyIN*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.QtyIN)))
)
UNION ALL
(SELECT CONCAT('R',tbt.NoForm) AS TNoForm, 'R' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbrepacking AS  tbt, tbrepacking_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbitem.QtyOUT<>0 
   AND tbitem.QtyK<>-IF(tbitem.SatuanOUT=tbbarang.Satuan1,tbitem.QtyOUT*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                     IF(tbitem.SatuanOUT=tbbarang.Satuan2,tbitem.QtyOUT*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                     IF(tbitem.SatuanOUT=tbbarang.Satuan3,tbitem.QtyOUT*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbitem.QtyOUT)))
)
UNION ALL
(SELECT CONCAT('TP',tbt.NoForm) AS TNoForm, 'TP' AS TipeForm, tbt.NoForm, tbt.TglForm, '' AS sKet  
 FROM tbtukarpoin AS tbt, tbbarang  
 WHERE tbt.KodeBarang=tbbarang.Kode 
   AND tbt.TglForm>='#TGLDARI#'
   AND tbt.TglForm<='#TGLSAMPAI#'
   AND tbt.QtyK<>IF(tbt.Satuan=tbbarang.Satuan1,tbt.Qty*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
                 IF(tbt.Satuan=tbbarang.Satuan2,tbt.Qty*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),
                 IF(tbt.Satuan=tbbarang.Satuan3,tbt.Qty*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),tbt.Qty)))
)
) AS ttt GROUP BY ttt.TNoForm