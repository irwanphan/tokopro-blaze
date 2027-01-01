SELECT SUM(NoFJ) AS JumFJ, SUM(NoRJ) AS JumRJ, SUM(NoFJ)+SUM(NoRJ) AS JumTT,
       SUM(TotFJ) AS TotFJ, SUM(TotRJ) AS TotRJ, SUM(TotFJ)-SUM(TotRJ) AS TotTT,
       SUM(NilaiFJ) AS NilaiFJ, SUM(NilaiRJ) AS NilaiRJ, SUM(NilaiFJ)-SUM(NilaiRJ) AS NilaiTT,
       ttt.* 
FROM
((
SELECT 'FJ' AS TT, 1 AS NoFJ, 0 AS NoRJ, tbt.KodePelanggan,
       IF(tbt.DPP<>0, tbt.DPP/tbpajak.FaktorNilaiLain, tbt.TotalNET)-tbt.BiayaKirim AS TotFJ, 0 AS TotRJ,
       tbpelanggan.Nama AS NamaPelanggan, tbpelanggan.KodeTipePelanggan, tbpelanggan.Alamat, tbpelanggan.Kota, 

CONCAT(tbpelanggan.Telp,IF(tbpelanggan.Telp<>'' AND tbpelanggan.NoHP<>'',' / ',''),tbpelanggan.NoHP) Telp, 

       tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, 
       tbt.KodeSalesman, tbsalesman.Nama AS NamaSalesman, 
       tbpelanggan.Add1 AS Pel_Add1, tbpelanggan.Add2 AS Pel_Add2, tbpelanggan.Add3 AS Pel_Add3, tbpelanggan.Add4 AS Pel_Add4, tbpelanggan.Add5 AS Pel_Add5,
       (IF(tbt.DPP<>0, tbt.DPP/tbpajak.FaktorNilaiLain, tbt.TotalNET)-tbt.BiayaKirim)*tbt.KursMU AS NilaiFJ, 0 AS NilaiRJ 

FROM ((tbfakturjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode)
       LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode) LEFT JOIN tbpajak ON tbt.KodePajak=tbpajak.Kode, tbfakturjual_item AS tbitem 
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.TipeForm='FJ'
  AND tbt.bPiutangAwal='0'
  AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
GROUP BY tbt.NoForm, tbt.KodePelanggan, tbt.KodeSalesman 
) 
UNION ALL 
(
SELECT 'RJ' AS TT, 0 AS NoFJ, 1 AS NoRJ, tbt.KodePelanggan,
       0 AS TotFJ, IF(tbt.DPP<>0, tbt.DPP/tbpajak.FaktorNilaiLain, tbt.TotalNET) AS TotRJ, 
       tbpelanggan.Nama AS NamaPelanggan, tbpelanggan.KodeTipePelanggan, tbpelanggan.Alamat, tbpelanggan.Kota, 

CONCAT(tbpelanggan.Telp,IF(tbpelanggan.Telp<>'' AND tbpelanggan.NoHP<>'',' / ',''),tbpelanggan.NoHP) Telp, 

       tbpelanggan.KodeAreaPelanggan, tbpelanggan.KodeRutePelanggan, 
       tbt.KodeSalesman, tbsalesman.Nama AS NamaSalesman, 
       tbpelanggan.Add1 AS Pel_Add1, tbpelanggan.Add2 AS Pel_Add2, tbpelanggan.Add3 AS Pel_Add3, tbpelanggan.Add4 AS Pel_Add4, tbpelanggan.Add5 AS Pel_Add5,
       0 AS NilaiFJ, IF(tbt.DPP<>0, tbt.DPP/tbpajak.FaktorNilaiLain, tbt.TotalNET)*tbt.KursMU AS NilaiRJ 

FROM ((tbreturjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode) 
       LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode) LEFT JOIN tbpajak ON tbt.KodePajak=tbpajak.Kode, tbreturjual_item AS tbitem 
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.KB_Teretur IS NULL
  AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
GROUP BY tbt.NoForm, tbt.KodePelanggan, tbt.KodeSalesman  
)) AS ttt 
GROUP BY ttt.KodePelanggan, ttt.KodeSalesman  
ORDER BY ttt.KodePelanggan ASC;