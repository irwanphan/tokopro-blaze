SELECT SUM(NoFJ) AS JumFJ, SUM(NoRJ) AS JumRJ, SUM(NoFJ)+SUM(NoRJ) AS JumTT,
       SUM(TotFJ) AS TotFJ, SUM(TotRJ) AS TotRJ, SUM(TotFJ)-SUM(TotRJ) AS TotTT,

CONCAT(NamaAreaPelanggan,' [',KodeAreaPelanggan,']') AreaPelanggan,

       ttt.* 
FROM (

(SELECT tt0.*  
 FROM (
(SELECT 'FJ' AS TT, tbt.NoForm, 1 AS NoFJ, 0 AS NoRJ, 
       IF(tbt.DPP<>0, tbt.DPP/tbpajak.FaktorNilaiLain, tbt.TotalNET)-tbt.BiayaKirim AS TotFJ, 0 AS TotRJ,
       tbt.KodeSalesman, tbsalesman.Nama AS NamaSalesman,
	 tbArea.KodeAreaPelanggan, tbArea.NamaAreaPelanggan  

FROM (tbfakturjual AS tbt LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode) 
	LEFT JOIN (SELECT tbpelanggan.Kode KodePelanggan, tbareapelanggan.Kode KodeAreaPelanggan, tbareapelanggan.Nama NamaAreaPelanggan 
		     FROM tbpelanggan, tbareapelanggan 
		     WHERE tbpelanggan.KodeAreaPelanggan=tbareapelanggan.Kode) tbArea ON tbt.KodePelanggan=tbArea.KodePelanggan  
LEFT JOIN tbpajak ON tbt.KodePajak=tbpajak.Kode
, tbfakturjual_item AS tbitem 

WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.TipeForm='FJ'
  AND tbt.bPiutangAwal='0' 
  AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
GROUP BY tbt.NoForm, tbt.KodeSalesman, tbArea.KodeAreaPelanggan)) tt0 
GROUP BY NoForm, KodeSalesman)    

UNION ALL 

(SELECT tt0.* 
 FROM (
(SELECT 'RJ' AS TT, tbt.NoForm, 0 AS NoFJ, 1 AS NoRJ, 
       0 AS TotFJ, IF(tbt.DPP<>0, tbt.DPP/tbpajak.FaktorNilaiLain, tbt.TotalNET) AS TotRJ, 
       tbt.KodeSalesman, tbsalesman.Nama AS NamaSalesman,
	 tbArea.KodeAreaPelanggan, tbArea.NamaAreaPelanggan  

FROM (tbreturjual AS tbt LEFT JOIN tbsalesman ON tbt.KodeSalesman=tbsalesman.Kode)
	LEFT JOIN (SELECT tbpelanggan.Kode KodePelanggan, tbareapelanggan.Kode KodeAreaPelanggan, tbareapelanggan.Nama NamaAreaPelanggan 
		     FROM tbpelanggan, tbareapelanggan 
		     WHERE tbpelanggan.KodeAreaPelanggan=tbareapelanggan.Kode) tbArea ON tbt.KodePelanggan=tbArea.KodePelanggan 
LEFT JOIN tbpajak ON tbt.KodePajak=tbpajak.Kode
, tbreturjual_item AS tbitem 

WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.KB_Teretur IS NULL
  AND tbt.NoForm=tbitem.NoForm 
#CABANG# 
GROUP BY tbt.NoForm, tbt.KodeSalesman, tbArea.KodeAreaPelanggan)) tt0 
GROUP BY NoForm, KodeSalesman)

) AS ttt 
GROUP BY ttt.KodeSalesman, AreaPelanggan
ORDER BY ttt.KodeSalesman ASC, AreaPelanggan ASC;