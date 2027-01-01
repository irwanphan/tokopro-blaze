SELECT ttt.KodeGudang, tbqty.Rak, ttt.KodeBarang, tbbarang.Nama NamaBarang, MAX(ttt.KodePemasok) KodePemasok, CatatanItem, CAST(MAX(IF(ttt.TglExpired='9999-12-31',NULL,ttt.TglExpired)) AS DATE) TglExpired, QTY_FORMAT(ttt.KodeBarang,IFNULL(SUM(QtyR),0),NULL,' ',',') AS QtySisa, IFNULL(SUM(QtyR),0) QtySisaK,  

tbbarang.Add1 Brg_Add1,
tbbarang.Add2 Brg_Add2,
tbbarang.Add3 Brg_Add3,
tbbarang.Add4 Brg_Add4,
tbbarang.Add5 Brg_Add5,

tbbarang.Satuan1, tbbarang.Satuan2, tbbarang.Satuan3, tbbarang.Satuan4 
    FROM (
    SELECT 'STOKAWAL' TipeForm, KodeBarang, KodeGudang, NoBatch CatatanItem, TglExpired, QtyK QtyR, '' KodePemasok FROM tbbatchawal tbitem [IF_ONLY_KODE1_NOT_NULL:WHERE tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'FB' TipeForm, KodeBarang, tbitem.KodeGudang, tbitem.CatatanItem, tbitem.TglExpired, tbitem.QtyR, tbt.KodePemasok FROM tbfakturbeli tbt, tbfakturbeli_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TipeForm='FB' AND tbitem.CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'FJ' TipeForm, KodeBarang, tbitem.KodeGudang, tbitem.CatatanItem, NULL TglExpired, tbitem.QtyR, '' KodePemasok FROM tbfakturjual tbt, tbfakturjual_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TipeForm='FJ' AND tbitem.CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'U' TipeForm, KodeBarang, KodeGudang, CatatanItem, NULL TglExpired, QtyR, '' KodePemasok FROM tbitemused_item tbitem WHERE CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'KB' TipeForm, KodeBarang, KodeGudang, CatatanItem, NULL TglExpired, QtyR, '' KodePemasok FROM tbkirimbarang_item tbitem WHERE CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'KN' TipeForm, KodeBarang, KodeGudang, CatatanItem, IF(tbitem.QtyR>0,tbitem.TglExpired,NULL) TglExpired, QtyR, '' KodePemasok FROM tbkonsinyasi_item tbitem WHERE CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'K' TipeForm, KodeBarang, tbt.KodeGudang, tbitem.CatatanItem, IF(tbitem.QtyR>0,tbitem.TglExpired,NULL) TglExpired, tbitem.QtyR, '' KodePemasok FROM tbkoreksistok tbt, tbkoreksistok_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeGudang='#KODE1#']
    UNION ALL 
    SELECT 'M' TipeForm, KodeBarang, tbt.KodeGudangTuju KodeGudang, tbitem.CatatanItem, tbitem.TglExpired, tbitem.QtyR, '' KodePemasok FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeGudangTuju='#KODE1#'] 
    UNION ALL 
    SELECT 'M' TipeForm, KodeBarang, tbt.KodeGudangDari KodeGudang, tbitem.CatatanItem, tbitem.TglExpired, -tbitem.QtyR, '' KodePemasok FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbt.KodeGudangDari='#KODE1#']
    UNION ALL 
    SELECT 'R' TipeForm, KodeBarang, KodeGudang, CatatanItem, IF(tbitem.QtyR>0,tbitem.TglExpired,NULL) TglExpired, QtyR, '' KodePemasok FROM tbrepacking_item tbitem WHERE CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'RB' TipeForm, KodeBarang, KodeGudang, CatatanItem, NULL TglExpired, QtyR, '' KodePemasok FROM tbreturbeli_item tbitem WHERE CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'RJ' TipeForm, KodeBarang, KodeGudang, CatatanItem, IF(tbitem.QtyR>0,tbitem.TglExpired,NULL) TglExpired, QtyR, '' KodePemasok FROM tbreturjual_item tbitem WHERE CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'RN' TipeForm, KodeBarang, KodeGudang, CatatanItem, NULL TglExpired, QtyR, '' KodePemasok FROM tbreturkonsinyasi_item tbitem WHERE CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'SP' TipeForm, KodeBarang, KodeGudang, CatatanItem, NULL TglExpired, QtyR, '' KodePemasokR FROM tbsampelproduk_item tbitem WHERE CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'TB' TipeForm, KodeBarang, KodeGudang, CatatanItem, TglExpired, QtyR, '' KodePemasok FROM tbterimabarang_item tbitem WHERE CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#'] 
    UNION ALL 
    SELECT 'NB' TipeForm, KodeBarang, KodeGudang, CatatanItem, IF(tbitem.QtyR>0,tbitem.TglExpired,NULL) TglExpired, QtyR, '' KodePemasok FROM tbtukarbarang_item tbitem WHERE CatatanItem<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND tbitem.KodeGudang='#KODE1#']
    UNION ALL 
    SELECT 'TP' TipeForm, KodeBarang, KodeGudang, Catatan, NULL TglExpired, QtyR, '' KodePemasok FROM tbtukarpoin WHERE Catatan<>'~~~@@@~~~' [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#']
) ttt, tbbarang, tbqty  
WHERE ttt.KodeBarang=tbbarang.Kode 
  AND ttt.KodeGudang=tbqty.KodeGudang 
  AND ttt.KodeBarang=tbqty.KodeBarang 
    GROUP BY ttt.KodeBarang, ttt.KodeGudang, ttt.CatatanItem 
    HAVING QtySisaK>0 
    ORDER BY TglExpired ASC