SELECT KodeBarang, SN, KodeGudang, TipeForm, NoForm, TglForm,
       IF(TipeForm='','Stok Awal',
          IF(TipeForm='FB','Faktur Pembelian',
             IF(TipeForm='TB','Penerimaan Barang',
                IF(TipeForm='KN','Konsinyasi',
                   IF(TipeForm='RJ','Retur Penjualan',
                      IF(TipeForm='R','Assembling',
                         IF(TipeForm='K','Koreksi Stok',
                            IF(TipeForm='NB','Penukaran Barang',
                               IF(TipeForm='RN','Retur Konsinyasi',
                                 IF(TipeForm='FJ','Faktur Penjualan',
				   	     IF(TipeForm='TP','Penukaran Poin',''))))))))))) AS strTipeForm 
FROM tbsn, tbbarang  
     [IF_ONLY_KODE2_NOT_NULL:, (SELECT tbsub.SN SN1  
                                FROM tbsn AS tbsub 
                                WHERE tbsub.KodeBarang='#KODE2#'
                                GROUP BY tbsub.KodeBarang, tbsub.SN 
                                HAVING IFNULL(SUM(tbsub.Qty),0)>0) tbsub
     ] 
WHERE TglForm<='#TGLDARI#' 
  [IF_ONLY_KODE1_NOT_NULL:AND KodeGudang='#KODE1#'] 
  [IF_ONLY_KODE2_NOT_NULL:AND KodeBarang='#KODE2#'
                          AND tbsn.SN=tbsub.SN1 
  ]
  AND tbsn.KodeBarang=tbbarang.Kode AND tbbarang.bNonAktif='0' 
GROUP BY KodeBarang, SN, KodeGudang 
HAVING IFNULL(SUM(Qty),0)>0 
ORDER BY KodeBarang ASC, SN ASC, KodeGudang ASC, TglForm DESC, Qty DESC;
