SELECT TipeForm, MAX(NoLunas) NoLunas, MAX(TglLunas) TglLunas, NoForm, TglForm,
       TotalNET, DPP, PPN,
       FJ_Teretur, LamaHari, 

tbpelanggan.Add1 AS Pel_Add1,
tbpelanggan.Add2 AS Pel_Add2,
tbpelanggan.Add3 AS Pel_Add3,
tbpelanggan.Add4 AS Pel_Add4,
tbpelanggan.Add5 AS Pel_Add5,

       KodePelanggan, NamaPelanggan, 
       t0.KodeSalesman, NamaSalesman,
       t0.KodeKolektor, NamaKolektor 
FROM 
(
SELECT 'FJ' TipeForm, tbLJ.NoForm NoLunas, tbLJ.TglForm TglLunas, tbt.NoForm, tbt.TglForm, 
       tbt.TotalNET TotalNET, tbt.DPP, tbt.TotalPajak PPN,
       '' FJ_Teretur, DATEDIFF(tbLJ.TglForm,tbt.TglForm) LamaHari, 
       tbt.KodePelanggan, tbpelanggan.Nama NamaPelanggan, 
       IFNULL(tbt.KodeSalesman,'') KodeSalesman, IFNULL(tbsalesman.Nama,'') NamaSalesman,
       IFNULL(tbLJ.KodeKolektor,'') KodeKolektor, IFNULL(tbkolektor.Nama,'') NamaKolektor 
FROM tblunasjual tbLJ
     LEFT JOIN tblunasjual_item itemLJ ON itemLJ.NoForm=tbLJ.NoForm 
     LEFT JOIN tbfakturjual tbt ON tbt.NoForm=itemLJ.NoFaktur AND tbt.TipeForm='FJ' 
     LEFT JOIN tbpelanggan ON tbpelanggan.Kode=tbt.KodePelanggan 
     LEFT JOIN tbsalesman ON tbsalesman.Kode=tbt.KodeSalesman 
     LEFT JOIN tbkolektor ON tbkolektor.Kode=tbLJ.KodeKolektor 
WHERE tbLJ.TglForm>='#TGLDARI#' 
  AND tbLJ.TglForm<='#TGLSAMPAI#' 
  AND itemLJ.JumlahBayar+itemLJ.DiskonPlus>=itemLJ.JumlahPiutang 
  AND itemLJ.NoFaktur IS NOT NULL 

UNION ALL 

SELECT 'RJ' TipeForm, tbLJ.NoForm NoLunas, tbLJ.TglForm TglLunas, tbt.NoForm, tbt.TglForm, 
       -tbt.TotalNET TotalNET, -tbt.DPP DPP, -tbt.TotalPajak PPN,
       IFNULL(tbt.FJ_Teretur,'') FJ_Teretur, DATEDIFF(tbLJ.TglForm,tbt.TglForm) LamaHari, 
       tbt.KodePelanggan, tbpelanggan.Nama NamaPelanggan, 
       IFNULL(tbt.KodeSalesman,'') KodeSalesman, IFNULL(tbsalesman.Nama,'') NamaSalesman,
       IFNULL(tbLJ.KodeKolektor,'') KodeKolektor, IFNULL(tbkolektor.Nama,'') NamaKolektor 
FROM tblunasjual tbLJ
     LEFT JOIN tblunasjual_item itemLJ ON itemLJ.NoForm=tbLJ.NoForm 
     LEFT JOIN tbreturjual tbt ON tbt.NoForm=itemLJ.NoRetur 
     LEFT JOIN tbpelanggan ON tbpelanggan.Kode=tbt.KodePelanggan 
     LEFT JOIN tbsalesman ON tbsalesman.Kode=tbt.KodeSalesman 
     LEFT JOIN tbkolektor ON tbkolektor.Kode=tbLJ.KodeKolektor 
WHERE tbLJ.TglForm>='#TGLDARI#' 
  AND tbLJ.TglForm<='#TGLSAMPAI#' 
  AND itemLJ.JumlahBayar+itemLJ.DiskonPlus>=itemLJ.JumlahPiutang 
  AND itemLJ.NoRetur IS NOT NULL 

UNION ALL 

SELECT 'FJ' TipeForm, '' NoLunas, tbt.TglForm TglLunas, tbt.NoForm, tbt.TglForm, 
       tbt.TotalNET, tbt.DPP, tbt.TotalPajak PPN,
       '' FJ_Teretur, 0 LamaHari, 
       tbt.KodePelanggan, tbpelanggan.Nama NamaPelanggan, 
       IFNULL(tbt.KodeSalesman,'') KodeSalesman, IFNULL(tbsalesman.Nama,'') NamaSalesman,
       '' KodeKolektor, '' NamaKolektor 
FROM tbfakturjual tbt 
     LEFT JOIN tbpelanggan ON tbpelanggan.Kode=tbt.KodePelanggan 
     LEFT JOIN tbsalesman ON tbsalesman.Kode=tbt.KodeSalesman 
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.TipeForm='FJ' 
  AND tbt.JumlahVia1+tbt.JumlahVia2>=tbt.TotalNET

UNION ALL 

SELECT 'RJ' TipeForm, '' NoLunas, tbt.TglForm TglLunas, tbt.NoForm, tbt.TglForm, 
       -tbt.TotalNET TotalNET, -tbt.DPP DPP, -tbt.TotalPajak PPN,
       IFNULL(tbt.FJ_Teretur,'') FJ_Teretur, 0 LamaHari, 
       tbt.KodePelanggan, tbpelanggan.Nama NamaPelanggan, 
       IFNULL(tbt.KodeSalesman,'') KodeSalesman, IFNULL(tbsalesman.Nama,'') NamaSalesman,
       '' KodeKolektor, '' NamaKolektor 
FROM tbreturjual tbt 
     LEFT JOIN tbpelanggan ON tbpelanggan.Kode=tbt.KodePelanggan 
     LEFT JOIN tbsalesman ON tbsalesman.Kode=tbt.KodeSalesman 
WHERE tbt.TglForm>='#TGLDARI#' 
  AND tbt.TglForm<='#TGLSAMPAI#' 
  AND tbt.JumlahVia1+tbt.JumlahVia2>=tbt.TotalNET
) t0 LEFT JOIN tbpelanggan ON t0.KodePelanggan=tbpelanggan.Kode 
GROUP BY TipeForm, NoForm 