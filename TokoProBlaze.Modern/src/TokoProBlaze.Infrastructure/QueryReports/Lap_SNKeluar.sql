SELECT 
       tbbarang.Kode AS KodeBarang, tbbarang.Nama AS NamaBarang,
       tbbarang.*, tbsn.*,
(SELECT tbpemasok.Nama FROM tbpemasok WHERE tbpemasok.Kode=tbbarang.KodePemasok) AS NamaPemasok, 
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
FROM tbbarang, tbsn
WHERE (tbbarang.KodeTipeBarang='BRG' OR tbbarang.KodeTipeBarang='NON')
  AND tbbarang.bNonAktif='0'
  AND tbbarang.bSerialNumber='1'
  AND tbbarang.Kode=tbsn.KodeBarang 
  AND tbsn.Qty=-1 
  AND tbsn.TglForm>='#TGLDARI#'
  AND tbsn.TglForm<='#TGLSAMPAI#'
  [IF_ONLY_KODE1_NOT_NULL:AND tbsn.KodeGudang='#KODE1#']
  [IF_ONLY_KODE2_NOT_NULL:AND tbsn.KodeBarang='#KODE2#'] 
ORDER BY tbsn.TglForm ASC, tbsn.SN ASC;
