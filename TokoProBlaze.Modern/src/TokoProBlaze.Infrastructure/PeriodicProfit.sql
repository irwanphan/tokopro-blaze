-- Query desktop Lap_LabaRugiPeriodik.qry tanpa pemisahan cabang; tanggal jadi parameter.
SET @KodeAkunHPP:=(SELECT KodeAkunHPP FROM tbumum);
SET @KodeTipeAkunHPP:='06';
SET @KodeSubKelompokHPP:='03';
SET @NamaTipeAkunHPP:=(SELECT Nama FROM tbtipeakun WHERE Kode=@KodeTipeAkunHPP);
SET @NamaSubKelompokHPP:=(SELECT Nama FROM tbtipelr WHERE Kode=@KodeSubKelompokHPP);
SET @LabelSubKelompokHPP:=(SELECT Label FROM tbtipelr WHERE Kode=@KodeSubKelompokHPP);

SET @KodeAkunPersediaan:=(SELECT KodeAkunInventori FROM tbumum);
SET @KodeAkunBarangKonsinyasiKePelanggan:=(SELECT IFNULL(NULLIF(TRIM(KodeAkunBarangKonsinyasiKePelanggan),''),'----') FROM tbumum);
SET @KodeAkunBarangLain:='----';
SET @KodeAkunBiayaEkspedisi:='----';
SET @KodeAkunBeaMasuk:='----';
SET @KodeAkunKNCust:='----';
SET @KodeAkunDiscPembelian:=(SELECT Kode FROM tbakun WHERE (Nama LIKE 'diskon pembelian%' OR Nama LIKE 'disc pembelian%') AND KodeTipeAkun>='06' LIMIT 0,1);
SET @KodeAkunPenjualan:=(SELECT KodeAkunPenjualan FROM tbumum);
SET @KodeAkunPPNKeluaran:='----';
SET @BarangTersedia:=0.00;

SELECT tbju_item.KodeAkun AS Kode, 
	 tbakun.Nama, 

	 'Normal' TipeKode, -999 PosL, 
       tbakun.KodeTipeAkun,
       tbtipeakun.Nama AS NamaTipeAkun,

	 IFNULL(tbtipelr.Kode,'') KodeTipeLR,
	 IFNULL(tbtipelr.Nama,'') NamaTipeLR,
	 IFNULL(tbtipelr.Label,'') LabelTipeLR,
	 IFNULL(ttt.LabelUrut,'09 - ZZZ') LabelUrut,

	 0 AS JumlahHPP, 

       IF(tbakun.KodeTipeAkun LIKE '06%',
		IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0),
            -IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0)) AS Jumlah, 

       IF(tbakun.KodeTipeAkun LIKE '06%',
		IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0),
            -IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0)) AS JumlahHidden, 

       IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0) AS JumlahTOT,
0 BarangTersedia 

FROM tbju, tbju_item, tbtipeakun, 
     tbakun LEFT JOIN tbtipelr ON tbakun.KodeTipeLR=tbtipelr.Kode 
            LEFT JOIN
            (SELECT @no:=@no+1, CONCAT(LPAD(CAST(@no AS CHAR),2,'0'),' - ',Label) LabelUrut, Label
 	       FROM (SELECT DISTINCT Label FROM tbtipelr ORDER BY Kode ASC) tt0, (SELECT @no:=0) tt1) ttt
            ON tbtipelr.Label=ttt.Label

WHERE tbju.NoForm=tbju_item.NoForm
  AND tbju.TglForm>=@dari
  AND tbju.TglForm<=@sampai
  AND tbju_item.KodeAkun=tbakun.Kode
  AND tbakun.KodeTipeAkun=tbtipeakun.Kode 
  AND tbakun.KodeTipeAkun>='06' 
  AND (LCASE(tbtipelr.Nama) NOT LIKE 'harga pokok penjualan%' AND LCASE(tbtipelr.Nama) NOT LIKE 'hpp%') 

GROUP BY Kode 
HAVING ROUND(Jumlah)<>0


UNION ALL 


SELECT Kode, Nama, 

	 'HPP' TipeKode, PosL, 
       @KodeTipeAkunHPP KodeTipeAkun,
       @NamaTipeAkunHPP NamaTipeAkun,

	 @KodeSubKelompokHPP KodeTipeLR,
	 @NamaSubKelompokHPP NamaTipeLR,
	 @LabelSubKelompokHPP LabelTipeLR,
	 IFNULL(ttt.LabelUrut,'09 - ZZZ') LabelUrut,

	  IFNULL(SUM(JumlahHPP),0) AS JumlahHPP, 
	  IFNULL(SUM(Jumlah),0) AS Jumlah, 
	  IFNULL(SUM(JumlahHidden),0) AS JumlahHidden, 
        IFNULL(SUM(JumlahTOT),0) AS JumlahTOT, 
        IFNULL(SUM(BarangTersedia),0) AS BarangTersedia 

FROM ( 
		(SELECT 'HPP-00' Kode, CONCAT('Persediaan Awal ',REPLACE(tbakun.Nama,'Persediaan ','')) Nama, -1 PosL, 
				IFNULL(SUM(ttt.DebetIDR-ttt.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT,

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(ttt.DebetIDR-ttt.KreditIDR),0.00) BarangTersedia 

		FROM tbakun INNER JOIN (SELECT IFNULL(SUM(tbju_item.DebetIDR),0) DebetIDR, IFNULL(SUM(tbju_item.KreditIDR),0) KreditIDR, tbju_item.KodeAkun 
						FROM tbju, tbju_item 
						WHERE tbju.NoForm=tbju_item.NoForm 
						  AND (tbju.TglForm<@dari OR (tbju.NoForm LIKE '%--HISTBALANCE--' AND tbju.TglForm>=@awalbuku AND @dari>=@awalbuku))
						  AND (tbju_item.KodeAkun LIKE CONCAT(@KodeAkunPersediaan,'.%') OR tbju_item.KodeAkun=@KodeAkunPersediaan) 

						GROUP BY tbju_item.KodeAkun
						ORDER BY tbju_item.KodeAkun ASC) ttt 
		ON tbakun.Kode=ttt.KodeAkun 
		WHERE (tbakun.Kode LIKE CONCAT(@KodeAkunPersediaan,'.%') OR tbakun.Kode=@KodeAkunPersediaan)
		GROUP BY PosL)

		UNION ALL 

		(SELECT 'HPP-00b' Kode, 'Barang Konsinyasi ke Pelanggan' Nama, -1 PosL, 
				IFNULL(SUM(ttt.DebetIDR-ttt.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT,

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(ttt.DebetIDR-ttt.KreditIDR),0.00) BarangTersedia 

		FROM tbakun INNER JOIN (SELECT IFNULL(SUM(tbju_item.DebetIDR),0) DebetIDR, IFNULL(SUM(tbju_item.KreditIDR),0) KreditIDR, tbju_item.KodeAkun 
						FROM tbju, tbju_item 
						WHERE tbju.NoForm=tbju_item.NoForm 
						  AND (tbju.TglForm<@dari OR (tbju.NoForm LIKE '%--HISTBALANCE--' AND tbju.TglForm>=@awalbuku AND @dari>=@awalbuku))
						  AND (tbju_item.KodeAkun LIKE CONCAT(@KodeAkunBarangKonsinyasiKePelanggan,'.%') OR tbju_item.KodeAkun=@KodeAkunBarangKonsinyasiKePelanggan) 

						GROUP BY tbju_item.KodeAkun
						ORDER BY tbju_item.KodeAkun ASC) ttt 
		ON tbakun.Kode=ttt.KodeAkun 
		WHERE (tbakun.Kode LIKE CONCAT(@KodeAkunBarangKonsinyasiKePelanggan,'.%') OR tbakun.Kode=@KodeAkunBarangKonsinyasiKePelanggan)
		GROUP BY PosL)

		UNION ALL 

		(SELECT 'HPP-01' Kode, '     Pembelian Persediaan' Nama, -1 PosL,
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT, 

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0.00) BarangTersedia 

		FROM tbju, tbju_item, tbakun
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbakun.Kode
		  AND ((tbju.NoForm LIKE 'FB/%' AND (tbakun.Kode LIKE CONCAT(@KodeAkunPersediaan,'.%') OR tbakun.Kode=@KodeAkunPersediaan)) 
			  OR (tbju.NoForm LIKE 'TB/%' AND (tbakun.Kode LIKE CONCAT(@KodeAkunPersediaan,'.%') OR tbakun.Kode=@KodeAkunPersediaan))) 

		GROUP BY PosL) 

		UNION ALL 

		(SELECT 'HPP-01b' Kode, '     Mutasi antar Gudang' Nama, -1 PosL,
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT, 

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0.00) BarangTersedia 

		FROM tbju, tbju_item, tbakun
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbakun.Kode
		  AND tbju.NoForm LIKE 'M/%'
		  AND (tbakun.Kode LIKE CONCAT(@KodeAkunPersediaan,'.%') OR tbakun.Kode=@KodeAkunPersediaan) 

		GROUP BY PosL) 

		UNION ALL 

		(SELECT 'HPP-02' Kode, '     Pembelian Barang Dagangan Lain' Nama, -1 PosL,
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT, 

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0.00) BarangTersedia  

		FROM tbju, tbju_item, tbakun
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbakun.Kode
		  AND ((tbju.NoForm LIKE 'FB/%' AND tbakun.Kode LIKE CONCAT(@KodeAkunBarangLain,'%'))) 

		GROUP BY PosL) 

		UNION ALL 

		(SELECT 'HPP-03' Kode, CONCAT('     ',tbakun.Nama) Nama, -1 PosL,
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT,

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0.00) BarangTersedia  

		FROM tbju, tbju_item, tbakun, tbtipeakun 
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbakun.Kode
		  AND tbakun.KodeTipeAkun=tbtipeakun.Kode 
		  AND (tbju_item.KodeAkun LIKE CONCAT(@KodeAkunBiayaEkspedisi,'.%') OR tbju_item.KodeAkun=@KodeAkunBiayaEkspedisi) 

		GROUP BY tbju_item.KodeAkun) 

		UNION ALL 

		(SELECT 'HPP-03' Kode, CONCAT('     ',tbakun.Nama) Nama, -1 PosL,
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT,

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0.00) BarangTersedia  

		FROM tbju, tbju_item, tbakun, tbtipeakun 
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbakun.Kode
		  AND tbakun.KodeTipeAkun=tbtipeakun.Kode 
		  AND (tbju_item.KodeAkun LIKE CONCAT(@KodeAkunBeaMasuk,'.%') OR tbju_item.KodeAkun=@KodeAkunBeaMasuk) 

		GROUP BY tbju_item.KodeAkun) 

		UNION ALL 

		(SELECT 'HPP-04' Kode, CONCAT('     ',tbakun.Nama) Nama, -1 PosL,
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT, 

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0.00) BarangTersedia  

		FROM tbju, tbju_item, tbakun, tbtipelr, tbtipeakun 
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbakun.Kode
		  AND tbakun.KodeTipeAkun=tbtipeakun.Kode 
		  AND tbju_item.KodeAkun=@KodeAkunDiscPembelian 
		  AND tbakun.KodeTipeLR=tbtipelr.Kode 
		  AND (LCASE(tbtipelr.Nama) LIKE 'harga pokok penjualan%' OR LCASE(tbtipelr.Nama) LIKE 'hpp%') 

		GROUP BY tbju_item.KodeAkun) 

		UNION ALL 

		(SELECT 'HPP-05' Kode, '     Koreksi Stok' Nama, -1 PosL,
				IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT,

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0.00) BarangTersedia  

		FROM tbju, tbju_item, tbkoreksistok tbt, tbakun  
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbt.KodeAkunBiaya 
		  AND tbju.NoForm LIKE 'K/%' 
		  AND tbju.NoForm=CONCAT('K/',tbt.NoForm) 
		  AND (tbt.KodeAkunBiaya NOT LIKE CONCAT(@KodeAkunHPP,'.%') AND tbt.KodeAkunBiaya<>@KodeAkunHPP)
		  AND tbt.KodeAkunBiaya=tbakun.Kode 

		GROUP BY PosL) 

		UNION ALL 

		(SELECT 'HPP-06' Kode, '     Penukaran Barang' Nama, -1 PosL, 
				-IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT,

@BarangTersedia:=@BarangTersedia-IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0.00) BarangTersedia  

		FROM tbju, tbju_item, tbtukarbarang tbt, tbakun   
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju.NoForm LIKE 'NB/%' 
		  AND tbju.NoForm=CONCAT('NB/',tbt.NoForm)
		  AND tbju_item.KodeAkun=tbakun.Kode
		  AND (tbakun.Kode LIKE CONCAT(@KodeAkunPersediaan,'.%') OR tbakun.Kode=@KodeAkunPersediaan)
		  AND (tbt.KodeAkunBiaya NOT LIKE CONCAT(@KodeAkunHPP,'.%') AND tbt.KodeAkunBiaya<>@KodeAkunHPP)

		GROUP BY PosL) 

		UNION ALL 

		(SELECT 'HPP-07' Kode, '     Konsinyasi dari Pemasok' Nama, -1 PosL, 
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT,

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0.00) BarangTersedia  

		FROM tbju, tbju_item, tbakun   
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju.NoForm LIKE 'KN/%' 
		  AND tbju.NoForm IN (SELECT CONCAT('KN/',NoForm) FROM tbkonsinyasi WHERE TipeKonsinyasi='S')
		  AND (tbju_item.KodeAkun LIKE CONCAT(@KodeAkunPersediaan,'.%') OR tbju_item.KodeAkun=@KodeAkunPersediaan)
		  AND tbju_item.KodeAkun=tbakun.Kode 

		GROUP BY PosL)  

		UNION ALL 

		(SELECT 'HPP-08' Kode, '     Retur Pembelian' Nama, -1 PosL, 
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT,

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0.00) BarangTersedia  

		FROM tbju, tbju_item, tbakun
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbakun.Kode
		  AND (tbakun.Kode LIKE CONCAT(@KodeAkunPersediaan,'.%') OR tbakun.Kode=@KodeAkunPersediaan OR tbakun.Kode LIKE CONCAT(@KodeAkunHPP,'.%') OR tbakun.Kode=@KodeAkunHPP)
		  AND tbju.NoForm LIKE 'RB/%' 

		GROUP BY PosL) 

		UNION ALL 

		(SELECT 'HPP-09' Kode, '     Sampel Produk' Nama, -1 PosL, 
				IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT,

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0.00) BarangTersedia  

		FROM tbju, tbju_item, tbsampelproduk tbt, tbakun  
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbt.KodeAkunBiaya 
		  AND tbju.NoForm LIKE 'SP/%' 
		  AND tbju.NoForm=CONCAT('SP/',tbt.NoForm) 
		  AND (tbt.KodeAkunBiaya NOT LIKE CONCAT(@KodeAkunHPP,'.%') AND tbt.KodeAkunBiaya<>@KodeAkunHPP)
		  AND tbt.KodeAkunBiaya=tbakun.Kode 

		GROUP BY tbt.KodeAkunBiaya)

		UNION ALL 

		(SELECT 'HPP-10' Kode, CONCAT('     Item Used: ', tbakun.Nama) Nama, -1 PosL, 
				IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT, 

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0.00) BarangTersedia 

		FROM tbju, tbju_item, tbitemused tbt, tbakun  
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbt.KodeAkunBiaya 
		  AND tbju.NoForm LIKE 'U/%' 
		  AND tbju.NoForm=CONCAT('U/',tbt.NoForm) 
		  AND (tbt.KodeAkunBiaya NOT LIKE CONCAT(@KodeAkunHPP,'.%') AND tbt.KodeAkunBiaya<>@KodeAkunHPP)
		  AND tbt.KodeAkunBiaya=tbakun.Kode 

		GROUP BY tbt.KodeAkunBiaya)

		UNION ALL 

		(SELECT 'HPP-11' Kode, '     Jurnal Persediaan' Nama, -1 PosL,
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT,

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0.00) BarangTersedia 

		FROM tbju, tbju_item 
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND (tbju_item.KodeAkun LIKE CONCAT(@KodeAkunPersediaan,'.%') OR tbju_item.KodeAkun=@KodeAkunPersediaan)
		  AND tbju.bAuto='0' 

		GROUP BY PosL) 

		UNION ALL 

		(SELECT 'HPP-12' Kode, '     Jurnal Barang Dagang Lain' Nama, -1 PosL,
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT,

@BarangTersedia:=@BarangTersedia+IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0.00) BarangTersedia  

		FROM tbju, tbju_item 
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=@KodeAkunBarangLain 
		  AND tbju.bAuto='0' 

		GROUP BY PosL) 










UNION ALL 

(SELECT tsub.*,
	  @BarangTersedia:=@BarangTersedia+JumlahHPP BarangTersedia  
 FROM (
       (SELECT CONCAT('HPP-13 ',tbju_item.KodeAkun) AS Kode, CONCAT('     ',tbakun.Nama) Nama, -1 PosL, 
 	         IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHPP, 
               0 AS Jumlah,
	         0 AS JumlahHidden,
  	         0 AS JumlahTOT 

        FROM tbju, tbju_item, tbakun, tbtipelr 

        WHERE tbju.NoForm=tbju_item.NoForm
          AND tbju.TglForm>=@dari
          AND tbju.TglForm<=@sampai
          AND tbju_item.KodeAkun=tbakun.Kode
          AND tbakun.KodeTipeLR=tbtipelr.Kode 
          AND tbakun.KodeTipeAkun >= '06' 
          AND (LCASE(tbtipelr.Nama) LIKE 'harga pokok penjualan%' OR LCASE(tbtipelr.Nama) LIKE 'hpp%')
          AND (LCASE(tbakun.Nama) NOT LIKE 'harga pokok penjualan%' AND LCASE(tbakun.Nama) NOT LIKE 'hpp%') 
          AND (tbju_item.KodeAkun<>@KodeAkunBiayaEkspedisi AND tbju_item.KodeAkun<>@KodeAkunBeaMasuk AND tbju_item.KodeAkun<>@KodeAkunDiscPembelian) 

        GROUP BY PosL, tbakun.Kode) 
        ) tsub 
)



		UNION ALL

		(SELECT 'HPP-20' Kode, '---' Nama, -2 PosL, 
				0 AS JumlahHPP, 
				0 AS Jumlah,
				0 AS JumlahHidden,
				0 AS JumlahTOT, 0 BarangTersedia )

		UNION ALL 

		(SELECT 'HPP-21' Kode, 'Barang tersedia untuk dijual' Nama, 2 PosL, 
				0 JumlahHPP,
				@BarangTersedia AS Jumlah, 
				@BarangTersedia AS JumlahHidden,
				-@BarangTersedia AS JumlahTOT, 0 BarangTersedia )

		UNION ALL 

		(SELECT 'HPP-22' Kode, CONCAT('Persediaan Akhir ',REPLACE(tbakun.Nama,'Persediaan ','')) Nama, 0 PosL, 
				0 JumlahHPP,
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS Jumlah, 
				-IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHidden, 
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahTOT, 
0.00 BarangTersedia 

		FROM tbju, tbju_item, tbakun
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbakun.Kode
		  AND (tbakun.Kode LIKE CONCAT(@KodeAkunPersediaan,'.%') OR tbakun.Kode=@KodeAkunPersediaan) 

		GROUP BY PosL) 

		UNION ALL 

		(SELECT 'HPP-22b' Kode, 'Barang Konsinyasi ke Pelanggan' Nama, 0 PosL, 
				0 JumlahHPP,
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS Jumlah, 
				-IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHidden, 
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahTOT, 
0.00 BarangTersedia 

		FROM tbju, tbju_item, tbakun
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbakun.Kode
		  AND (tbakun.Kode LIKE CONCAT(@KodeAkunBarangKonsinyasiKePelanggan,'.%') OR tbakun.Kode=@KodeAkunBarangKonsinyasiKePelanggan) 

		GROUP BY PosL) 

		UNION ALL 

		(SELECT 'HPP-23' Kode, 'Barang Dagangan Lain Akhir' Nama, 0 PosL, 
				0 JUmlahHPP,
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS Jumlah, 
				-IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahHidden, 
				IFNULL(SUM(tbju_item.DebetIDR-tbju_item.KreditIDR),0) AS JumlahTOT, 

0.00 BarangTersedia  

		FROM tbju, tbju_item, tbakun
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm<=@sampai
		  AND tbju_item.KodeAkun=tbakun.Kode
		  AND (tbakun.Kode LIKE CONCAT(@KodeAkunBarangLain,'.%') OR tbakun.Kode=@KodeAkunBarangLain) 

		GROUP BY PosL) 

		UNION ALL

		(SELECT 'HPP-25' Kode, CONCAT('+ HPP ',tbakun.Nama) Nama, -1 PosL, 
				0 JumlahHPP,
				-IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0) AS Jumlah, 
				-IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0) AS JumlahHidden, 
				IFNULL(SUM(tbju_item.KreditIDR-tbju_item.DebetIDR),0) AS JumlahTOT, 

0.00 BarangTersedia 

		FROM tbju, tbju_item, tbfakturjual tbt, tbakun  
		WHERE tbju.NoForm=tbju_item.NoForm
		  AND tbju.TglForm>=@dari
		  AND tbju.TglForm<=@sampai
		  AND tbju.NoForm LIKE 'FJ/%' 
		  AND tbju.NoForm=CONCAT('FJ/',tbt.NoForm) 
		  AND tbt.TipePilih='KN'
		  AND tbju_item.KodeAkun=@KodeAkunKNCust  
		  AND tbju_item.KodeAkun=tbakun.Kode 

		GROUP BY tbju_item.KodeAkun)

) t00000 LEFT JOIN (SELECT @no:=@no+1, CONCAT(LPAD(CAST(@no AS CHAR),2,'0'),' - ',Label) LabelUrut, Label
                    FROM (SELECT DISTINCT Label FROM tbtipelr ORDER BY Kode ASC) tt0, (SELECT @no:=0) tt1
			 ) ttt ON @LabelSubKelompokHPP=ttt.Label 
GROUP BY Kode

ORDER BY Kode ASC
