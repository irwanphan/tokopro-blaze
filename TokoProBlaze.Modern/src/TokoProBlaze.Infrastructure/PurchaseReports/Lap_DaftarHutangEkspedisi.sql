SELECT 'TB' TipeForm, tbt.NoForm, tbt.TglForm, 
	 IF(tbt.KodePemasok IS NULL,'{multi pemasok}',tbt.KodePemasok) KodePemasok,
	 IF(tbt.KodePemasok IS NULL,'{multi pemasok}',tbpemasok.Nama) NamaPemasok,

tbpemasok.Add1 AS Pem_Add1,
tbpemasok.Add2 AS Pem_Add2,
tbpemasok.Add3 AS Pem_Add3,
tbpemasok.Add4 AS Pem_Add4,
tbpemasok.Add5 AS Pem_Add5,

	 tbt.KodeJasaKirim, tbjasakirim.Nama NamaJasaKirim,
	 tbt.TotalFBK,
	 IFNULL(SUM(tbitem.Kubikasi),0) TotalKubikasi,
	 tbt.TotalFBK-IFNULL(itemKK.Jumlah,0) Terutang 

FROM tbterimabarang tbt 
	LEFT JOIN tbterimabarang_item tbitem ON tbt.NoForm=tbitem.NoForm 
      LEFT JOIN (SELECT IFNULL(SUM(itemKK.Jumlah),0) Jumlah, itemKK.NoFormTB 
                 FROM tbkaskeluar tbKK, tbkaskeluar_item itemKK 
                 WHERE tbKK.NoForm=itemKK.NoForm
                   AND tbKK.TglForm<='#TGLDARI#'
                   AND itemKK.KodeAkun=(SELECT _value FROM tbextra WHERE _key='KodeAkunHutangEkspedisi') 
                   AND itemKK.NoFormTB IS NOT NULL 
                 GROUP BY itemKK.NoFormTB) itemKK ON itemKK.NoFormTB=tbt.NoForm 
	LEFT JOIN tbpemasok ON tbpemasok.Kode=tbt.KodePemasok 
	LEFT JOIN tbjasakirim ON tbjasakirim.Kode=tbt.KodeJasaKirim 
WHERE tbt.bPostingHutangEkspedisi='1' 
  AND tbt.TglForm<='#TGLDARI#' 
GROUP BY tbt.NoForm 
HAVING Terutang>0 

UNION ALL

SELECT 'FB' TipeForm, tbt.NoForm, tbt.TglForm, 
	 tbt.KodePemasok,
	 tbpemasok.Nama NamaPemasok,

tbpemasok.Add1 AS Pem_Add1,
tbpemasok.Add2 AS Pem_Add2,
tbpemasok.Add3 AS Pem_Add3,
tbpemasok.Add4 AS Pem_Add4,
tbpemasok.Add5 AS Pem_Add5,

	 tbt.KodeJasaKirim, tbjasakirim.Nama NamaJasaKirim,
	 tbt.TotalFBK,
	 IFNULL(SUM(tbitem.Kubikasi),0) TotalKubikasi,
	 tbt.TotalFBK-IFNULL(itemKK.Jumlah,0) Terutang 

FROM tbfakturbeli tbt 
	LEFT JOIN tbfakturbeli_item tbitem ON tbt.NoForm=tbitem.NoForm 
      LEFT JOIN (SELECT IFNULL(SUM(itemKK.Jumlah),0) Jumlah, itemKK.NoFormFB 
                 FROM tbkaskeluar tbKK, tbkaskeluar_item itemKK 
                 WHERE tbKK.NoForm=itemKK.NoForm
                   AND tbKK.TglForm<='#TGLDARI#'
                   AND itemKK.KodeAkun=(SELECT _value FROM tbextra WHERE _key='KodeAkunHutangEkspedisi') 
                   AND itemKK.NoFormFB IS NOT NULL 
                 GROUP BY itemKK.NoFormFB) itemKK ON itemKK.NoFormFB=tbt.NoForm 
	LEFT JOIN tbpemasok ON tbpemasok.Kode=tbt.KodePemasok 
	LEFT JOIN tbjasakirim ON tbjasakirim.Kode=tbt.KodeJasaKirim 
WHERE tbt.bPostingHutangEkspedisi='1' 
  AND tbt.TglForm<='#TGLDARI#'
GROUP BY tbt.NoForm 
HAVING Terutang>0 
