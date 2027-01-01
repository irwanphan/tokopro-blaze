SELECT DATE_FORMAT(TglForm,'%d/%m/%Y') Tanggal, 
       @Saldo:=@Saldo+(IFNULL(Tambah,0)+IFNULL(Retur,0)-IFNULL(Kurang,0)) Saldo,
       IF(TglForm IS NULL,NULL,Tambah) Tambah,
       IF(TglForm IS NULL,NULL,Retur) Retur,
       tbl.*
FROM
(
  SELECT '' TipeForm, '' NoForm, NULL TglForm, '00' NoUrut, 
         CONCAT('Saldo Poin per ','#STRTGLDARI-1#') Keterangan,
         IFNULL(SUM(IFNULL(Tambah,0)-IFNULL(Kurang,0)),0) Tambah, NULL Retur, NULL Kurang 
  FROM
  (
    (SELECT JumlahPoin Tambah, NULL Retur, NULL Kurang
    FROM tbtambahpoin 
    WHERE KodePelanggan='#KODE1#'
      AND TglForm<'#TGLDARI#')

    UNION ALL 
    
    (SELECT NULL Tambah, NULL Retur, PakaiPoin Kurang 
    FROM tbtukarpoin 
    WHERE KodePelanggan='#KODE1#'
      AND TglForm<'#TGLDARI#')
  ) AS tbawal

  UNION ALL

  (SELECT '' TipeForm, '' NoForm, TglForm, '01' NoUrut, 
         Catatan Keterangan,
         JumlahPoin Tambah, NULL Retur, NULL Kurang 
  FROM tbtambahpoin 
  WHERE KodePelanggan='#KODE1#'
    AND TglForm>='#TGLDARI#'
    AND TglForm<='#TGLSAMPAI#' 
    AND NoFormFJ IS NULL 
    AND NoFormRJ IS NULL 
  ORDER BY NoForm ASC)

  UNION ALL

  (SELECT 'FJ' TipeForm, NoFormFJ NoForm, TglForm, '02' NoUrut, 
         CONCAT('Penambahan Poin dari Faktur ',NoFormFJ) Keterangan,
         JumlahPoin Tambah, NULL Retur, NULL Kurang 
  FROM tbtambahpoin 
  WHERE KodePelanggan='#KODE1#'
    AND TglForm>='#TGLDARI#'
    AND TglForm<='#TGLSAMPAI#' 
    AND NoFormFJ IS NOT NULL 
  ORDER BY NoForm ASC)

  UNION ALL

  (SELECT 'RJ' TipeForm, NoFormRJ NoForm, TglForm, '03' NoUrut, 
         CONCAT('Pengurangan Poin dari Retur ',NoFormRJ) Keterangan,
         NULL Tambah, JumlahPoin Retur, NULL Kurang 
  FROM tbtambahpoin 
  WHERE KodePelanggan='#KODE1#'
    AND TglForm>='#TGLDARI#'
    AND TglForm<='#TGLSAMPAI#' 
    AND NoFormRJ IS NOT NULL 
  ORDER BY NoForm ASC)

  UNION ALL 
  
  (SELECT IF(NoFormFJ IS NULL, 'TP', 'FJ') TipeForm, NoForm, TglForm, '04' NoUrut,  
         CONCAT(IF(NoFormFJ IS NULL, 'Penukaran Poin sebanyak ', 'Pakai Poin '), PakaiPoin+'',' untuk ',Qty+'',' ',Satuan,' ',tbbarang.Nama) Keterangan,
         NULL Tambah, NULL Retur, PakaiPoin Kurang 
  FROM tbtukarpoin, tbbarang 
  WHERE KodePelanggan='#KODE1#'
    AND TglForm>='#TGLDARI#'
    AND TglForm<='#TGLSAMPAI#'
    AND tbtukarpoin.KodeBarang=tbbarang.Kode 
  ORDER BY NoForm ASC)
  
) AS tbl, (SELECT @Saldo:=0) AS tb1 
ORDER BY TglForm ASC, NoForm ASC 