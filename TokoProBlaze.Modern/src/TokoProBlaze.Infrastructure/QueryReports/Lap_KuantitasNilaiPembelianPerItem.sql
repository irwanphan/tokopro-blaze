SELECT tb0.*,

       tbpemasok.Nama AS NamaPemasok,

tbpemasok.Add1 AS Pem_Add1,
tbpemasok.Add2 AS Pem_Add2,
tbpemasok.Add3 AS Pem_Add3,
tbpemasok.Add4 AS Pem_Add4,
tbpemasok.Add5 AS Pem_Add5,

       QTY_FORMAT(KodeBarang,QtyK,NULL,' ',',') AS Qty 
FROM
(
 SELECT tbbarang.Kode AS KodeBarang, tbbarang.Nama AS NamaBarang, 

tbbarang.Add1 AS Brg_Add1,
tbbarang.Add2 AS Brg_Add2,
tbbarang.Add3 AS Brg_Add3,
tbbarang.Add4 AS Brg_Add4,
tbbarang.Add5 AS Brg_Add5,

tbbarang.*, tbmu.Kode AS KodeMU, tb1.QtyK, tb1.Nilai, tb1.JumlahHargaNET, tb1.DPP, tb1.PPN  

 FROM tbbarang, tbmu,
	(SELECT KodeBarang, KodeMU, IFNULL(SUM(QtyK),0) QtyK, IFNULL(SUM(Nilai),0) Nilai, IFNULL(SUM(JumlahHargaNET),0) JumlahHargaNET, IFNULL(SUM(DPP),0) DPP, IFNULL(SUM(PPN),0) PPN 
	 FROM (
       (SELECT KodeBarang, KodeMU, QtyK, tbitem.HargaBeliNET Nilai, tbitem.JumlahHargaNET, tbitem.HargaBeliNET DPP, tbitem.JumlahHargaNET-tbitem.HargaBeliNET PPN  
        FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
          AND tbt.TipeForm='FB' 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#' 
#CABANG#) 
	  UNION ALL 
	 (SELECT KodeBarang, KodeMU, -QtyK, -(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)) Nilai, -tbitem.JumlahHargaNET JumlahHargaNET,
-(tbitem.JumlahHargaNET/((100+tbt.PersenPajak)/100)) DPP, 
-(tbitem.JumlahHargaNET*tbt.PersenPajak/(100+tbt.PersenPajak)) PPN  
        FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem 
        WHERE tbt.NoForm=tbitem.NoForm 
	    AND tbt.TB_Teretur IS NULL 
          AND tbt.TglForm>='#TGLDARI#'
          AND tbt.TglForm<='#TGLSAMPAI#' 
#CABANG#)) tb1x
	GROUP BY KodeBarang, KodeMU) AS tb1  

 WHERE tbbarang.Kode=tb1.KodeBarang 
   AND tbmu.Kode=tb1.KodeMU 
 HAVING QtyK<>0 OR Nilai<>0 
) AS tb0 
LEFT JOIN tbpemasok ON tb0.KodePemasok=tbpemasok.Kode 