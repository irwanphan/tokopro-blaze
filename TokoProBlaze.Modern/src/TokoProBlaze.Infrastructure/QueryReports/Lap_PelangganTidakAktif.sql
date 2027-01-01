SELECT tbt.*, 
       IF(LastBuy>120,'P','') AS Hari120,
       IF(LastBuy>90 AND LastBuy<=120,'P','') AS Hari90,
       IF(LastBuy>60 AND LastBuy<=90,'P','') AS Hari60,
       IF(LastBuy>30 AND LastBuy<=60,'P','') AS Hari30 
 
FROM 
(SELECT tbpelanggan.*, tbsalesman.Nama NamaSalesman,

        tbpelanggan.Add1 AS Pel_Add1,  tbpelanggan.Add2 AS Pel_Add2,  tbpelanggan.Add3 AS Pel_Add3,  tbpelanggan.Add4 AS Pel_Add4,  tbpelanggan.Add5 AS Pel_Add5,

        DATEDIFF('#TGLDARI#',tbt.TglForm) AS LastBuy 

FROM tbpelanggan LEFT JOIN tbsalesman ON tbpelanggan.KodeSalesman=tbsalesman.Kode 
     LEFT JOIN (SELECT KodePelanggan, TglForm 
                FROM (SELECT KodePelanggan, TglForm
                      FROM tbfakturjual  
                      ORDER BY TglForm DESC) t0 
                GROUP BY KodePelanggan) tbt ON tbpelanggan.Kode=tbt.KodePelanggan 
WHERE (tbpelanggan.bNonAktif='0') 
ORDER BY tbpelanggan.Kode ASC) AS tbt 
HAVING CONCAT(Hari120,Hari90,Hari60,Hari30)<>'';