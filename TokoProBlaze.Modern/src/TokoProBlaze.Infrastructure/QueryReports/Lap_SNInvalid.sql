SELECT tbbarang.Kode KodeBarang, tbbarang.Nama NamaBarang, tbsn.SN, IFNULL(SUM(tbsn.Qty),0) Qty, tbsn.KodeGudang, bNonAktif  
FROM tbsn, tbbarang 
WHERE tbsn.KodeBarang=tbbarang.Kode 
GROUP BY tbsn.SN, tbsn.KodeGudang 
HAVING Qty<0;