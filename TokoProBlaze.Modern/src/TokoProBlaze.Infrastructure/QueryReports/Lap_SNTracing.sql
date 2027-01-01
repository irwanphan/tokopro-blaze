SELECT 
       IF(tbsn.Qty=1,'1','0') AS Masuk,
       IF(tbsn.Qty=-1,'1','0') AS Keluar,

tBeli.KodePemasok, tBeli.NamaPemasok, 

       tbsn.*, 
       tbbarang.Nama AS NamaBarang, tbbarang.*, 
       IF(tbsn.TipeForm='','Stok Awal',
          IF(tbsn.TipeForm='M','Mutasi Gudang',
             IF(tbsn.TipeForm='K','Koreksi Stok',
                IF(tbsn.TipeForm='R','Repacking',
                   IF(tbsn.TipeForm='U','Item Used',
                      IF(tbsn.TipeForm='NB','Penukaran Barang',
                         IF(tbsn.TipeForm='KN','Konsinyasi',
                            IF(tbsn.TipeForm='RN','Retur Konsinyasi',
                               IF(tbsn.TipeForm='FJ','Faktur Penjualan',
                                  IF(tbsn.TipeForm='KB','Pengiriman Barang',
                                     IF(tbsn.TipeForm='RJ','Retur Penjualan',
                                        IF(tbsn.TipeForm='SP','Sampel Produk',
                                           IF(tbsn.TipeForm='FB','Faktur Pembelian',
                                              IF(tbsn.TipeForm='TB','Penerimaan Barang',
                                                 IF(tbsn.TipeForm='RB','Retur Pembelian',
                                                   IF(tbsn.TipeForm='TP','Penukaran Poin','')))))))))))))))) AS strTipeForm 
FROM tbsn 
LEFT JOIN (SELECT tbsn.SN, tbSN.KodeBarang, tbt.KodePemasok, tbpemasok.Nama NamaPemasok 
	     FROM tbsn, tbfakturbeli tbt, tbpemasok 
	     WHERE tbt.KodePemasok=tbpemasok.Kode 
		 AND tbt.NoForm=tbsn.NoForm 
		 AND tbsn.TipeForm='FB'  
		 AND tbsn.SN='#KODE2#'

		UNION ALL 

	     SELECT tbsn.SN, tbSN.KodeBarang, tbt.KodePemasok, tbpemasok.Nama NamaPemasok 
	     FROM tbsn, tbkonsinyasi tbt, tbpemasok 
	     WHERE tbt.TipeKonsinyasi='S' 
		 AND tbt.KodePemasok=tbpemasok.Kode 
		 AND tbt.NoForm=tbsn.NoForm 
		 AND tbsn.TipeForm='KN'  
		 AND tbsn.SN='#KODE2#') tBeli ON tBeli.SN=tbsn.SN AND tBeli.KodeBarang=tbsn.KodeBarang 

, tbbarang 
WHERE tbsn.Qty<>0 
  AND tbsn.KodeBarang=tbbarang.Kode 
  [IF_ONLY_KODE1_NOT_NULL:AND tbsn.KodeBarang='#KODE1#']
  AND tbsn.SN='#KODE2#' 
GROUP BY IFNULL(tbsn.NoForm,''), tbsn.NoItem, tbsn.Qty 
ORDER BY tbsn.TglForm ASC, tbsn.NoItem ASC, tbsn.Qty ASC;
