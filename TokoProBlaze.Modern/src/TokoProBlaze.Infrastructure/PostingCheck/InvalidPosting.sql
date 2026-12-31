SELECT * 
FROM (

SELECT @nojas:=GROUP_CONCAT(NoForm SEPARATOR '|||') TNoForm, NULL TipeForm, NULL NoForm, NULL TglForm, NULL sKet
FROM (
	SELECT tbitem.NoForm, COUNT(DISTINCT(tbbarang.KodeTipeBarang)) AS cTipe, tbbarang.KodeTipeBarang AS sTipe 
	FROM tbrepacking_item tbitem, tbbarang  
	WHERE tbitem.KodeBarang=tbbarang.Kode 
	GROUP BY tbitem.NoForm 
	HAVING cTipe=1 AND sTipe<>'BRG'

	UNION ALL 

	SELECT tbitem.NoForm, COUNT(DISTINCT(tbbarang.KodeTipeBarang)) AS cTipe, tbbarang.KodeTipeBarang AS sTipe 
	FROM tbitemused_item tbitem, tbbarang  
	WHERE tbitem.KodeBarang=tbbarang.Kode 
	GROUP BY tbitem.NoForm 
	HAVING cTipe=1 AND sTipe<>'BRG'

	UNION ALL 

	SELECT tbitem.NoForm, COUNT(DISTINCT(tbbarang.KodeTipeBarang)) AS cTipe, tbbarang.KodeTipeBarang AS sTipe 
	FROM tbfakturbeli_item tbitem, tbbarang  
	WHERE tbitem.KodeBarang=tbbarang.Kode 
	GROUP BY tbitem.NoForm 
	HAVING cTipe=1 AND sTipe<>'BRG'

	UNION ALL 

	SELECT tbitem.NoForm, COUNT(DISTINCT(tbbarang.KodeTipeBarang)) AS cTipe, tbbarang.KodeTipeBarang AS sTipe 
	FROM tbfakturjual_item tbitem, tbbarang  
	WHERE tbitem.KodeBarang=tbbarang.Kode 
	GROUP BY tbitem.NoForm 
	HAVING cTipe=1 AND sTipe<>'BRG'

	UNION ALL 

	SELECT tbitem.NoForm, COUNT(DISTINCT(tbbarang.KodeTipeBarang)) AS cTipe, tbbarang.KodeTipeBarang AS sTipe 
	FROM tbterimabarang_item tbitem, tbbarang  
	WHERE tbitem.KodeBarang=tbbarang.Kode 
	GROUP BY tbitem.NoForm 
	HAVING cTipe=1 AND sTipe<>'BRG'

	UNION ALL 

	SELECT tbitem.NoForm, COUNT(DISTINCT(tbbarang.KodeTipeBarang)) AS cTipe, tbbarang.KodeTipeBarang AS sTipe 
	FROM tbkirimbarang_item tbitem, tbbarang  
	WHERE tbitem.KodeBarang=tbbarang.Kode 
	GROUP BY tbitem.NoForm 
	HAVING cTipe=1 AND sTipe<>'BRG'

	UNION ALL 

	SELECT tbitem.NoForm, COUNT(DISTINCT(tbbarang.KodeTipeBarang)) AS cTipe, tbbarang.KodeTipeBarang AS sTipe 
	FROM tbreturbeli_item tbitem, tbbarang  
	WHERE tbitem.KodeBarang=tbbarang.Kode 
	GROUP BY tbitem.NoForm 
	HAVING cTipe=1 AND sTipe<>'BRG'

	UNION ALL 

	SELECT tbitem.NoForm, COUNT(DISTINCT(tbbarang.KodeTipeBarang)) AS cTipe, tbbarang.KodeTipeBarang AS sTipe 
	FROM tbreturjual_item tbitem, tbbarang  
	WHERE tbitem.KodeBarang=tbbarang.Kode 
	GROUP BY tbitem.NoForm 
	HAVING cTipe=1 AND sTipe<>'BRG'
) AS xxx, (SELECT @nojas:='') AS yyy 

UNION ALL 

SELECT *
FROM 
(
(SELECT CONCAT(tbhpp.TipeForm,tbhpp.NoForm) AS TNoForm, tbhpp.TipeForm, tbhpp.NoForm, tbhpp.TglForm, CONCAT('Invalid Date: ',tbhpp.IDUrut) AS sKet
 FROM tbhpp
 WHERE MID(IDUrut,1,8)<>CAST(DATE_FORMAT(TglForm,'%Y%m%d') AS CHAR) 
   AND CONCAT(YEAR(TglForm),MID(CONCAT('0',MONTH(TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND IDUrut<>'' 
 GROUP BY TipeForm, NoForm)

UNION ALL

(SELECT * FROM (
(SELECT TNoForm, TipeForm, NoForm, TglForm, sKet
FROM (
(SELECT * FROM (
(SELECT CONCAT('FB',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'FB' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm 
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG'
   AND tbt.TipeForm='FB'
   AND tbt.bHutangAwal='0'
   AND (tbt.TipeKirim='I' OR (tbt.TipeKirim='A' AND (tbitem.KN_Terproses IS NULL AND tbitem.TB_Terproses IS NULL))))
UNION ALL
(SELECT CONCAT('FJ',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'FJ' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem, tbbarang  
 WHERE  tbt.NoForm=tbitem.NoForm 
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG'
   AND tbt.TipeForm='FJ'
   AND tbt.bPiutangAwal='0'
   AND (tbt.TipeKirim='I' OR tbt.TipeKirim='L' OR (tbt.TipeKirim='A' AND (tbt.TipePilih='KN' OR tbitem.KB_Terproses IS NULL))) 
   AND tbt.Catatan<>'PENDING')
UNION ALL
(SELECT CONCAT('U',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'U' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbitemused AS tbt, tbitemused_item AS tbitem, tbbarang
 WHERE tbt.NoForm=tbitem.NoForm
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG')
UNION ALL 
(SELECT CONCAT('KB',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'KB' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbkirimbarang AS tbt, tbkirimbarang_item AS tbitem, tbbarang
 WHERE tbt.NoForm=tbitem.NoForm
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG')
UNION ALL
(SELECT CONCAT('KN',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'KN' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbkonsinyasi AS tbt, tbkonsinyasi_item AS tbitem, tbbarang 
 WHERE tbt.NoForm=tbitem.NoForm
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG')
UNION ALL
(SELECT CONCAT('K',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'K' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbkoreksistok AS tbt, tbkoreksistok_item AS tbitem, tbbarang 
 WHERE tbt.NoForm=tbitem.NoForm
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG')
UNION ALL
(SELECT CONCAT('M',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'M' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbmutasigudang AS tbt, tbmutasigudang_item AS tbitem, tbbarang
 WHERE tbt.NoForm=tbitem.NoForm 
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG')
UNION ALL
(SELECT CONCAT('R',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'R' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbrepacking AS tbt, tbrepacking_item AS tbitem, tbbarang 
 WHERE tbt.NoForm=tbitem.NoForm 
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG')
UNION ALL
(SELECT CONCAT('RB',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'RB' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem, tbbarang 
 WHERE tbt.NoForm=tbitem.NoForm
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG')
UNION ALL
(SELECT CONCAT('RJ',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'RJ' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbreturjual AS tbt, tbreturjual_item AS tbitem, tbbarang   
WHERE tbt.NoForm=tbitem.NoForm 
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG'
AND tbt.Catatan<>'PENDING')
UNION ALL
(SELECT CONCAT('RN',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'RN' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbreturkonsinyasi AS tbt, tbreturkonsinyasi_item AS tbitem, tbbarang 
 WHERE tbt.NoForm=tbitem.NoForm
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG')
UNION ALL
(SELECT CONCAT('SP',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'SP' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbsampelproduk AS tbt, tbsampelproduk_item AS tbitem, tbbarang 
 WHERE tbt.NoForm=tbitem.NoForm
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG')
UNION ALL
(SELECT CONCAT('TB',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'TB' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbterimabarang AS tbt, tbterimabarang_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG')
UNION ALL
(SELECT CONCAT('NB',tbt.NoForm,tbitem.NoItem) AS TNoForm, 'NB' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Gagal Posting HPP' AS sKet
 FROM tbtukarbarang AS tbt, tbtukarbarang_item AS tbitem, tbbarang 
 WHERE tbt.NoForm=tbitem.NoForm
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG')) AS t0)

UNION ALL

(SELECT CONCAT(tbhpp.TipeForm,tbhpp.NoForm,tbhpp.NoItem) AS TNoForm, tbhpp.TipeForm, tbhpp.NoForm, tbhpp.TglForm, CONCAT('Form NOT FOUND: ',tbhpp.IDUrut) AS sKet
 FROM tbhpp
 WHERE tbhpp.IDUrut<>''
   AND CONCAT(YEAR(TglForm),MID(CONCAT('0',MONTH(TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
 GROUP BY TNoForm)

) AS t
GROUP BY TNoForm
HAVING COUNT(*)=1
ORDER BY TNoForm)) AS tttttt GROUP BY TipeForm, NoForm, sKet )

UNION ALL

(SELECT CONCAT(tbhpp.TipeForm,tbhpp.NoForm) AS TNoForm, tbhpp.TipeForm, tbhpp.NoForm, tbhpp.TglForm, CONCAT('Gudang IS NULL: ',tbhpp.IDUrut) AS sKet
 FROM tbhpp
 WHERE KodeGudang IS NULL
   AND CONCAT(YEAR(TglForm),MID(CONCAT('0',MONTH(TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
 GROUP BY TNoForm)

UNION ALL

(SELECT CONCAT(tbhpp.TipeForm,tbhpp.NoForm) AS TNoForm, TipeForm, NoForm, TglForm, 'Belum Posting GL' AS sKet 
 FROM tbhpp 
 WHERE IDUrut<>'' 
   AND CONCAT(YEAR(TglForm),MID(CONCAT('0',MONTH(TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND (TipeForm='FB' OR TipeForm='FJ' OR TipeForm='U' OR TipeForm='KN' 
     OR TipeForm='RB' OR TipeForm='RJ' OR TipeForm='RN' OR TipeForm='SP' OR TipeForm='TB' 
     OR (TipeForm='KB' AND (SELECT 1 FROM tbkirimbarang WHERE tbkirimbarang.NoForm=tbhpp.NoForm AND tbkirimbarang.TipePilih<>'FJ')) 
     OR (TipeForm='R' AND (SELECT 1 FROM tbrepacking WHERE tbrepacking.NoForm=tbhpp.NoForm AND tbrepacking.TotalBiaya<>0)) 
     OR (TipeForm='K' AND (SELECT 1 FROM tbkoreksistok WHERE tbkoreksistok.NoForm=tbhpp.NoForm AND tbkoreksistok.TotalBiaya<>0)) 
     OR (TipeForm='NB' AND (SELECT 1 FROM tbtukarbarang WHERE tbtukarbarang.NoForm=tbhpp.NoForm AND tbtukarbarang.TotalBiaya<>0))) 
   AND CONCAT(TipeForm,'/',NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT(tbhpp.TipeForm,'/',tbhpp.NoForm)) 
 GROUP BY TNoForm 
 ORDER BY TNoForm ASC)

UNION ALL 

(SELECT TNoForm, TipeForm, sNoForm AS NoForm, TglForm, sKet
FROM (
(SELECT NoForm AS TNoForm, MID(NoForm,1,INSTR(NoForm,'/')-1) AS TipeForm, MID(NoForm,INSTR(NoForm,'/')+1) AS sNoForm, TglForm,
        'GL: HPP NOT FOUND' AS sKet 
 FROM tbju
 WHERE bAuto='1'
   AND CONCAT(YEAR(TglForm),MID(CONCAT('0',MONTH(TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
 HAVING (
     (TipeForm='FB' AND (SELECT 1 FROM tbfakturbeli WHERE tbfakturbeli.NoForm=sNoForm AND tbfakturbeli.TipeKirim='I'))
     OR (TipeForm='FJ' AND (SELECT 1 FROM tbfakturjual WHERE tbfakturjual.NoForm=sNoForm AND (tbfakturjual.TipeKirim='I' OR tbfakturjual.TipeKirim='L' OR (tbfakturjual.TipeKirim='A' AND tbfakturjual.TipePilih='KN'))))
     OR (TipeForm='KB' AND (SELECT 1 FROM tbkirimbarang WHERE tbkirimbarang.NoForm=sNoForm AND tbkirimbarang.TipePilih<>'FJ'))
     OR TipeForm='U' OR TipeForm='KN'
     OR TipeForm='RB' OR TipeForm='RJ' OR TipeForm='RN' OR TipeForm='SP' OR TipeForm='TB'
     OR (TipeForm='R' AND (SELECT 1 FROM tbrepacking WHERE tbrepacking.NoForm=sNoForm AND tbrepacking.TotalBiaya<>0))
     OR (TipeForm='K' AND (SELECT 1 FROM tbkoreksistok WHERE tbkoreksistok.NoForm=sNoForm AND tbkoreksistok.TotalBiaya<>0))
     OR (TipeForm='NB' AND (SELECT 1 FROM tbtukarbarang WHERE tbtukarbarang.NoForm=sNoForm AND tbtukarbarang.TotalBiaya<>0)))
 AND INSTR(@nojas,sNoForm)=0) 

 UNION ALL

(SELECT CONCAT(tbhpp.TipeForm,'/',tbhpp.NoForm) AS TNoForm, tbhpp.TipeForm, tbhpp.NoForm AS sNoForm, tbhpp.TglForm,
        CONCAT('HPP (',tbhpp.IDUrut,'): GL NOT FOUND') AS sKet
 FROM tbhpp
 WHERE tbhpp.IDUrut<>''
   AND CONCAT(YEAR(TglForm),MID(CONCAT('0',MONTH(TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND ((TipeForm='FB' AND (SELECT COUNT(NoForm) FROM tbfakturbeli WHERE tbfakturbeli.NoForm=tbhpp.NoForm AND tbfakturbeli.TipeKirim='I'))
    OR (TipeForm='FJ' AND (SELECT COUNT(NoForm) FROM tbfakturjual WHERE tbfakturjual.NoForm=tbhpp.NoForm AND (tbfakturjual.TipeKirim='I' OR tbfakturjual.TipeKirim='L' OR (tbfakturjual.TipeKirim='A' AND tbfakturjual.TipePilih='KN')))) 
    OR (TipeForm='KB' AND (SELECT 1 FROM tbkirimbarang WHERE tbkirimbarang.NoForm=tbhpp.NoForm AND tbkirimbarang.TipePilih<>'FJ')) 
    OR TipeForm='U' OR TipeForm='KN'
    OR TipeForm='RB' OR TipeForm='RJ' OR TipeForm='RN' OR TipeForm='SP' OR TipeForm='TB'
    OR (TipeForm='R' AND (SELECT 1 FROM tbrepacking WHERE tbrepacking.NoForm=tbhpp.NoForm AND tbrepacking.TotalBiaya<>0))
    OR (TipeForm='K' AND (SELECT 1 FROM tbkoreksistok WHERE tbkoreksistok.NoForm=tbhpp.NoForm AND tbkoreksistok.TotalBiaya<>0))
    OR (TipeForm='NB' AND (SELECT 1 FROM tbtukarbarang WHERE tbtukarbarang.NoForm=tbhpp.NoForm AND tbtukarbarang.TotalBiaya<>0)))
 GROUP BY TNoForm)

) AS t
GROUP BY TNoForm
HAVING COUNT(*)=1
ORDER BY TNoForm)
) AS hhh 
HAVING sKet NOT LIKE '%GL NOT FOUND%' AND sKet NOT LIKE 'Belum Posting GL'


UNION ALL 

(SELECT CONCAT('FB/',tbt.NoForm) AS TNoForm, 'FB' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Belum Posting GL [A]' AS sKet 
 FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbbarang  
 WHERE tbt.NoForm=tbitem.NoForm 
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG'
   AND tbt.TipeForm='FB'
   AND tbt.bHutangAwal='0'
   AND (tbt.TipeKirim='A' OR tbt.TipeKirim='L') 
   AND CONCAT('FB/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('FB/',tbt.NoForm)) 
 GROUP BY TNoForm)

UNION ALL

(SELECT CONCAT('FJ/',tbt.NoForm) AS TNoForm, 'FJ' AS TipeForm, tbt.NoForm, tbt.TglForm, 'Belum Posting GL [A]' AS sKet 
 FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem, tbbarang  
 WHERE  tbt.NoForm=tbitem.NoForm 
   AND CONCAT(YEAR(tbt.TglForm),MID(CONCAT('0',MONTH(tbt.TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1')
   AND tbitem.KodeBarang=tbbarang.Kode 
   AND tbbarang.KodeTipeBarang='BRG'
   AND tbt.TipeForm='FJ'
   AND tbt.bPiutangAwal='0' 
   AND (tbt.TipeKirim='A' AND tbt.TipePilih='KB') 
   AND tbt.Catatan<>'PENDING' 
   AND CONCAT('FJ/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('FJ/',tbt.NoForm))
 GROUP BY TNoForm)


		UNION ALL 

		(SELECT CONCAT('R/',NoForm) AS TNoForm, 'R' AS TipeForm, NoForm, TglForm, 'Belum Posting GL [JAS]' AS sKet 
		 FROM 
		(SELECT tbt.*, GROUP_CONCAT(tbbarang.KodeTipeBarang SEPARATOR '-') AS sTipe 
		 FROM tbrepacking tbt, tbrepacking_item tbitem, tbbarang 
		 WHERE tbt.NoForm=tbitem.NoForm 
		   AND tbitem.KodeBarang=tbbarang.Kode 
		   AND CONCAT('R/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('R/',tbt.NoForm)) 
		 GROUP BY tbt.NoForm 
		 HAVING sTipe NOT LIKE '%BRG%') AS ttt) 

		UNION ALL 
		 
		(SELECT CONCAT('U/',NoForm) AS TNoForm, 'U' AS TipeForm, NoForm, TglForm, 'Belum Posting GL [JAS]' AS sKet 
		 FROM 
		(SELECT tbt.*, GROUP_CONCAT(tbbarang.KodeTipeBarang SEPARATOR '-') AS sTipe 
		 FROM tbitemused tbt, tbitemused_item tbitem, tbbarang 
		 WHERE tbt.NoForm=tbitem.NoForm 
		   AND tbitem.KodeBarang=tbbarang.Kode 
		   AND CONCAT('U/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('U/',tbt.NoForm)) 
		 GROUP BY tbt.NoForm 
		 HAVING sTipe NOT LIKE '%BRG%') AS ttt) 

		UNION ALL 

		(SELECT CONCAT('FB/',NoForm) AS TNoForm, 'FB' AS TipeForm, NoForm, TglForm, 'Belum Posting GL [JAS]' AS sKet 
		 FROM 
		(SELECT tbt.*, GROUP_CONCAT(tbbarang.KodeTipeBarang SEPARATOR '-') AS sTipe 
		 FROM tbfakturbeli tbt, tbfakturbeli_item tbitem, tbbarang 
		 WHERE tbt.NoForm=tbitem.NoForm 
		   AND tbt.TipeForm='FB' 
		   AND tbt.bHutangAwal='0' 
		   AND tbitem.KodeBarang=tbbarang.Kode 
		   AND CONCAT('FB/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('FB/',tbt.NoForm)) 
		 GROUP BY tbt.NoForm 
		 HAVING sTipe NOT LIKE '%BRG%') AS ttt) 
		 
		UNION ALL 
		 
		(SELECT CONCAT('FJ/',NoForm) AS TNoForm, 'FJ' AS TipeForm, NoForm, TglForm, 'Belum Posting GL [JAS]' AS sKet 
		 FROM 
		(SELECT tbt.*, GROUP_CONCAT(tbbarang.KodeTipeBarang SEPARATOR '-') AS sTipe 
		 FROM tbfakturjual tbt, tbfakturjual_item tbitem, tbbarang 
		 WHERE tbt.NoForm=tbitem.NoForm 
		   AND tbt.TipeForm='FJ' 
		   AND tbt.bPiutangAwal='0' 
		   AND tbitem.KodeBarang=tbbarang.Kode 
		   AND CONCAT('FJ/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('FJ/',tbt.NoForm)) 
		 GROUP BY tbt.NoForm 
		 HAVING sTipe NOT LIKE '%BRG%') AS ttt) 

		UNION ALL 
		 
		(SELECT CONCAT('TB/',NoForm) AS TNoForm, 'TB' AS TipeForm, NoForm, TglForm, 'Belum Posting GL [JAS]' AS sKet 
		 FROM 
		(SELECT tbt.*, GROUP_CONCAT(tbbarang.KodeTipeBarang SEPARATOR '-') AS sTipe 
		 FROM tbterimabarang tbt, tbterimabarang_item tbitem, tbbarang 
		 WHERE tbt.NoForm=tbitem.NoForm 
		   AND tbitem.KodeBarang=tbbarang.Kode 
		   AND CONCAT('TB/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('TB/',tbt.NoForm)) 
		 GROUP BY tbt.NoForm 
		 HAVING sTipe NOT LIKE '%BRG%') AS ttt) 

		UNION ALL 
		 
		(SELECT CONCAT('KB/',NoForm) AS TNoForm, 'KB' AS TipeForm, NoForm, TglForm, 'Belum Posting GL [JAS]' AS sKet 
		 FROM 
		(SELECT tbt.*, GROUP_CONCAT(tbbarang.KodeTipeBarang SEPARATOR '-') AS sTipe 
		 FROM tbkirimbarang tbt, tbkirimbarang_item tbitem, tbbarang 
		 WHERE tbt.NoForm=tbitem.NoForm 
		   AND tbitem.KodeBarang=tbbarang.Kode 
		   AND CONCAT('KB/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('KB/',tbt.NoForm)) 
		 GROUP BY tbt.NoForm 
		 HAVING sTipe NOT LIKE '%BRG%') AS ttt) 

		UNION ALL 
		 
		(SELECT CONCAT('RB/',NoForm) AS TNoForm, 'RB' AS TipeForm, NoForm, TglForm, 'Belum Posting GL [JAS]' AS sKet 
		 FROM 
		(SELECT tbt.*, GROUP_CONCAT(tbbarang.KodeTipeBarang SEPARATOR '-') AS sTipe 
		 FROM tbreturbeli tbt, tbreturbeli_item tbitem, tbbarang 
		 WHERE tbt.NoForm=tbitem.NoForm 
		   AND tbitem.KodeBarang=tbbarang.Kode 
		   AND CONCAT('RB/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('RB/',tbt.NoForm)) 
		 GROUP BY tbt.NoForm 
		 HAVING sTipe NOT LIKE '%BRG%') AS ttt) 

		UNION ALL 
		 
		(SELECT CONCAT('RJ/',NoForm) AS TNoForm, 'RJ' AS TipeForm, NoForm, TglForm, 'Belum Posting GL [JAS]' AS sKet 
		 FROM 
		(SELECT tbt.*, GROUP_CONCAT(tbbarang.KodeTipeBarang SEPARATOR '-') AS sTipe 
		 FROM tbreturjual tbt, tbreturjual_item tbitem, tbbarang 
		 WHERE tbt.NoForm=tbitem.NoForm 
		   AND tbitem.KodeBarang=tbbarang.Kode 
		   AND CONCAT('RJ/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('RJ/',tbt.NoForm)) 
		 GROUP BY tbt.NoForm 
		 HAVING sTipe NOT LIKE '%BRG%') AS ttt)
) yyy 
HAVING sKet IS NOT NULL 