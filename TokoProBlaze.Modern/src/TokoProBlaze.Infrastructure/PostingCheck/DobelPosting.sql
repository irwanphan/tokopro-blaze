SELECT IDUrut, TipeForm, NoForm, NoItem, KodeBarang, KodeGudang, COUNT(NoForm) AS JumlahPosting , 'HPP' AS Tabel  
FROM tbhpp
WHERE TglForm>='#TGLDARI#'
   AND TglForm<='#TGLSAMPAI#'
GROUP BY IDUrut, TipeForm, NoForm, NoItem, KodeBarang, KodeGudang 
HAVING JumlahPosting>1

UNION ALL
 
SELECT '' AS IDUrut, MID(NoForm,1,INSTR(NoForm,'/')-1), MID(NoForm,INSTR(NoForm,'/')+1), 1 AS NoItem, '' AS KodeBarang, '' AS KodeGudang, COUNT(NoForm) AS JumlahPosting, 'GL' AS Tabel 
FROM tbju
WHERE TglForm>='#TGLDARI#'
   AND TglForm<='#TGLSAMPAI#'
GROUP BY NoForm
HAVING JumlahPosting>1