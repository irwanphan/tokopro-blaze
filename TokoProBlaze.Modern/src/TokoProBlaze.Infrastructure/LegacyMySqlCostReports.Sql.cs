// SQL di bawah ini disalin dari query laporan TokoPro desktop; hanya penanda #...# yang diganti parameter.
namespace TokoProBlaze.Infrastructure;

public sealed partial class LegacyMySqlCostReports
{
    private const string CostSql = """
        SELECT
        H1*Q1 AS HPPK,
        H6*Q1 AS AvgHargaBeliK,
        HargaBeli_I-HargaBeli_VI AS Selisih12,
        HargaBeli_VI-(H6*Q1) AS Selisih1HPP,
        HargaBeli_I-(H1*Q1) AS SelisihHB,
        tbl.*
        FROM
        (
         SELECT tbbarang.*, IF(tbbarang.DiskonRp_Beli>0,tbbarang.DiskonRp_Beli+'',IF(tbbarang.Diskon_Beli<>'',CONCAT(tbbarang.Diskon_Beli,'%'),'')) AS Diskon,
           tbbarang.Add1 AS Brg_Add1,
           tbbarang.Add2 AS Brg_Add2,
           tbbarang.Add3 AS Brg_Add3,
           tbbarang.Add4 AS Brg_Add4,
           tbbarang.Add5 AS Brg_Add5,
            tHPP.HPPK AS H1,
            tHPP.AvgHargaBeliK+tHPP.FBKK AS H6,
            IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1) AS Q1
        FROM tbbarang,
            (SELECT * FROM (
             SELECT * FROM (
                (SELECT CAST('1900-01-01' AS DATE) AS TglForm, CONCAT('0','') NoForm, KodeBarang, HPPK, FBKK, AvgHargaBeliK FROM tbqty {ONE:WHERE KodeBarang=@item} GROUP BY KodeBarang)
                UNION ALL
                (SELECT t1.TglForm, CONCAT('9',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='FB' AND t1.NoForm=t2.NoForm AND (t1.TipeKirim='I' OR t1.TipeKirim='A') AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL) {ONE:AND t2.KodeBarang=@item} AND t1.TglForm<=@date AND t1.TglForm>=@start)
                UNION ALL
                (SELECT t1.TglForm, CONCAT('8',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbterimabarang t1, tbterimabarang_item t2 WHERE t1.NoForm=t2.NoForm {ONE:AND t2.KodeBarang=@item} AND t1.TglForm<=@date AND t1.TglForm>=@start)
                UNION ALL
                (SELECT t1.TglForm, CONCAT('7',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbrepacking t1, tbrepacking_item t2 WHERE t1.NoForm=t2.NoForm AND t2.QtyT>0 {ONE:AND t2.KodeBarang=@item} AND t1.TglForm<=@date AND t1.TglForm>=@start)
                UNION ALL
                (SELECT t1.TglForm, CONCAT('6',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbkonsinyasi t1, tbkonsinyasi_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TipeKonsinyasi='S' {ONE:AND t2.KodeBarang=@item} AND t1.TglForm<=@date AND t1.TglForm>=@start)
                UNION ALL
                (SELECT t1.TglForm, CONCAT('1','') NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='DN' AND t1.TipePilih='PD' AND t1.NoForm=t2.NoForm {ONE:AND t2.KodeBarang=@item} AND t1.TglForm<=@date AND t1.TglForm>=@start)
            ) hpp0
            ORDER BY TglForm DESC, NoForm DESC) hpp1
            GROUP BY KodeBarang) tHPP
        WHERE tbbarang.KodeTipeBarang='BRG'
          AND tbbarang.bNonAktif='0'
          AND tbbarang.Kode=tHPP.KodeBarang
          {ONE:AND tbbarang.Kode=@item}
        ) AS tbl
        ORDER BY tbl.Kode
        """;

    private const string ValueSql = """
        SELECT
           QtyK0+'' AS QtyK, QtyTotK0+'' AS QtyTotK,
           tbl.*,
           (QtyK0/IF(QtyBagi1=0,1,QtyBagi1))+'' AS QtyB,
           (QtyTotK0/IF(QtyBagi1=0,1,QtyBagi1))+'' AS QtyTotB,
           QTY_FORMAT(Kode,QtyK0,NULL,' ',',') AS Ready_Qty,
           QTY_FORMAT(Kode,QtyTotK0,NULL,' ',',') AS Total_Qty,
           H1*Q1 AS HPPK,
           H6*Q1 AS AvgHargaBeliK,
           H1 AS HPPK_K,
           H6 AS AvgHargaBeliK_K,
           H1*QtyK0 AS Ready_HPPK,
           H1*QtyTotK0 AS Total_HPPK,
           H6*QtyK0 AS Ready_NilaiPersediaan,
           H6*QtyTotK0 AS Total_NilaiPersediaan,
           IF(QtyBagi1<>0,TRUNCATE(QtyK0/QtyBagi1,0),QtyK0) QtyR1,
           IF(QtyBagi2<>0,TRUNCATE((QtyK0 MOD QtyBagi1)/QtyBagi2,0),QtyK0 MOD QtyBagi1) QtyR2,
           IF(QtyBagi3<>0,TRUNCATE(((QtyK0 MOD QtyBagi1) MOD QtyBagi2)/QtyBagi3,0),(QtyK0 MOD QtyBagi1) MOD QtyBagi2) QtyR3,
           IF(QtyBagi3<>0,((QtyK0 MOD QtyBagi1) MOD QtyBagi2) MOD QtyBagi3,NULL) QtyR4,
           IF(QtyBagi1<>0,TRUNCATE(QtyTotK0/QtyBagi1,0),QtyTotK0) QtyT1,
           IF(QtyBagi2<>0,TRUNCATE((QtyTotK0 MOD QtyBagi1)/QtyBagi2,0),QtyTotK0 MOD QtyBagi1) QtyT2,
           IF(QtyBagi3<>0,TRUNCATE(((QtyTotK0 MOD QtyBagi1) MOD QtyBagi2)/QtyBagi3,0),(QtyTotK0 MOD QtyBagi1) MOD QtyBagi2) QtyT3,
           IF(QtyBagi3<>0,((QtyTotK0 MOD QtyBagi1) MOD QtyBagi2) MOD QtyBagi3,NULL) QtyT4,
           Satuan1 SatuanR1, Satuan2 SatuanR2, Satuan3 SatuanR3, Satuan4 SatuanR4,
           Satuan1 SatuanT1, Satuan2 SatuanT2, Satuan3 SatuanT3, Satuan4 SatuanT4
        FROM
        (
         SELECT tbbarang.*,
              tbpemasok.Nama NamaPemasok,
                tbbarang.Add1 AS Brg_Add1,
                tbbarang.Add2 AS Brg_Add2,
                tbbarang.Add3 AS Brg_Add3,
                tbbarang.Add4 AS Brg_Add4,
                tbbarang.Add5 AS Brg_Add5,
              QtyR QtyK0,
                  QtyT QtyTotK0,
              MAX(TglForm),
                tHPP.HPPK AS H1,
                tHPP.AvgHargaBeliK+tHPP.FBKK AS H6,
                IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1) AS Q1
        FROM tbbarang LEFT JOIN tbpemasok ON tbbarang.KodePemasok=tbpemasok.Kode,
             (SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(QtyT),0) QtyT
              FROM (
                (SELECT KodeBarang, QtyAwal QtyR, QtyAwal QtyT FROM tbqty WHERE @start<=@date AND tbqty.KodeGudang IN ({GUDANG}))
                 UNION ALL
                     (SELECT KodeBarang, QtyR, QtyT FROM tbfakturbeli tbt, tbfakturbeli_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}) )
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbfakturjual tbt, tbfakturjual_item tbitem WHERE tbt.TipeForm='FJ' AND tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}) AND tbt.Catatan<>'PENDING')
                   UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbitemused tbt, tbitemused_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}))
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbkirimbarang tbt, tbkirimbarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}))
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbkonsinyasi tbt, tbkonsinyasi_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}))
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbt.KodeGudangTuju IN ({GUDANG}) )
                 UNION ALL
                (SELECT KodeBarang, -QtyR, -QtyT FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbt.KodeGudangDari IN ({GUDANG}) )
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbkoreksistok tbt, tbkoreksistok_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbt.KodeGudang IN ({GUDANG}))
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbrepacking tbt, tbrepacking_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}))
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbreturbeli tbt, tbreturbeli_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}))
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbreturjual tbt, tbreturjual_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}) AND tbt.Catatan<>'PENDING')
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbreturkonsinyasi tbt, tbreturkonsinyasi_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}))
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbsampelproduk tbt, tbsampelproduk_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}))
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbterimabarang tbt, tbterimabarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}) )
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbtukarbarang tbt, tbtukarbarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm<=@date AND tbitem.KodeGudang IN ({GUDANG}))
                 UNION ALL
                (SELECT KodeBarang, QtyR, QtyT FROM tbtukarpoin tbt WHERE tbt.TglForm<=@date AND tbt.KodeGudang IN ({GUDANG}))
            ) tt0
            GROUP BY KodeBarang
             ) ttt,
            (SELECT * FROM (
            (SELECT * FROM (
                (SELECT CAST('1900-01-01' AS DATE) AS TglForm, CONCAT('0','') NoForm, KodeBarang, HPPK, FBKK, AvgHargaBeliK FROM tbqty GROUP BY KodeBarang)
                UNION ALL
                (SELECT t1.TglForm, CONCAT('9',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='FB' AND t1.NoForm=t2.NoForm AND (t1.TipeKirim='I' OR t1.TipeKirim='A') AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL) AND t1.TglForm<=@date AND t1.TglForm>=@start )
                UNION ALL
                (SELECT t1.TglForm, CONCAT('8',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbterimabarang t1, tbterimabarang_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TglForm<=@date AND t1.TglForm>=@start )
                UNION ALL
                (SELECT t1.TglForm, CONCAT('7',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbrepacking t1, tbrepacking_item t2 WHERE t1.NoForm=t2.NoForm AND t2.QtyT>0 AND t1.TglForm<=@date AND t1.TglForm>=@start)
                UNION ALL
                (SELECT t1.TglForm, CONCAT('6',t1.NoForm) NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbkonsinyasi t1, tbkonsinyasi_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TipeKonsinyasi='S' AND t1.TglForm<=@date AND t1.TglForm>=@start)
                UNION ALL
                (SELECT t1.TglForm, CONCAT('1','') NoForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='DN' AND TipePilih='PD' AND t1.NoForm=t2.NoForm AND t1.TglForm<=@date AND t1.TglForm>=@start)
            ) hpp0
            ORDER BY TglForm DESC, NoForm DESC) tHPP0) GROUP BY KodeBarang) tHPP
        WHERE tbbarang.KodeTipeBarang='BRG'
          AND tbbarang.Kode=ttt.KodeBarang
          AND tbbarang.Kode=tHPP.KodeBarang
          AND @date>=tHPP.TglForm
        GROUP BY tbbarang.Kode
        ) AS tbl
        WHERE QtyK0<>0 OR QtyTotK0<>0
        ORDER BY tbl.Kode
        """;

    private const string TableHistorySql = """
        CREATE TEMPORARY TABLE tmp_tabel_hpp
        SELECT * FROM (
            (SELECT CAST('1900-01-01' AS DATE) AS TglForm, CONCAT('0','') NoForm, KodeBarang, HPPK, FBKK, AvgHargaBeliK FROM tbqty, tbgudang WHERE KodeBarang=@item AND tbqty.KodeGudang=tbgudang.Kode  GROUP BY KodeBarang)
            UNION ALL
            (SELECT tbt.TglForm, CONCAT('9',tbt.NoForm) NoForm, tbitem.KodeBarang, tbitem.HPPK, tbitem.FBKK, tbitem.AvgHargaBeliK FROM tbfakturbeli tbt, tbfakturbeli_item tbitem WHERE tbt.TipeForm='FB' AND tbt.NoForm=tbitem.NoForm  AND (tbt.TipeKirim='I' OR tbt.TipeKirim='A') AND (tbitem.TB_Terproses IS NULL AND tbitem.KN_Terproses IS NULL) AND tbt.TglForm>=@start AND tbt.TglForm<=@to AND tbitem.KodeBarang=@item  )
            UNION ALL
            (SELECT tbt.TglForm, CONCAT('8',tbt.NoForm) NoForm, tbitem.KodeBarang, tbitem.HPPK, tbitem.FBKK, tbitem.AvgHargaBeliK FROM tbterimabarang tbt, tbterimabarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TglForm>=@start AND tbt.TglForm<=@to AND tbitem.KodeBarang=@item  )
            UNION ALL
            (SELECT tbt.TglForm, CONCAT('7',tbt.NoForm) NoForm, tbitem.KodeBarang, tbitem.HPPK, tbitem.FBKK, tbitem.AvgHargaBeliK FROM tbrepacking tbt, tbrepacking_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.QtyT>0 AND tbt.TglForm>=@start AND tbt.TglForm<=@to AND tbitem.KodeBarang=@item )
            UNION ALL
            (SELECT tbt.TglForm, CONCAT('6',tbt.NoForm) NoForm, tbitem.KodeBarang, tbitem.HPPK, tbitem.FBKK, tbitem.AvgHargaBeliK FROM tbkonsinyasi tbt, tbkonsinyasi_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbt.TipeKonsinyasi='S' AND tbt.TglForm>=@start AND tbt.TglForm<=@to AND tbitem.KodeBarang=@item )
            UNION ALL
            (SELECT tbt.TglForm, CONCAT('1','') NoForm, tbitem.KodeBarang, tbitem.HPPK, tbitem.FBKK, tbitem.AvgHargaBeliK FROM tbfakturbeli tbt, tbfakturbeli_item tbitem WHERE tbt.TipeForm='DN' AND tbt.TipePilih='PD' AND tbt.NoForm=tbitem.NoForm  AND tbt.TglForm>=@start AND tbt.TglForm<=@to AND tbitem.KodeBarang=@item )
        ) hpp0
        ORDER BY TglForm DESC, NoForm DESC
        """;

    private const string TableSql = """
        SELECT CONCAT(IF((QtyR<>QtyT),'***',''),Keterangan) Keterangan,
               TglForm TglUrut,
               CAST(IF(TipeForm='---',NULL,TglForm) AS DATE) TglForm,
               HPPK*(SELECT IF(QtyBagi1=0,1,QtyBagi1) FROM tbbarang WHERE Kode=@item) AS HPPK,
               HPPK*(SELECT IF(Qty2>0,IF(QtyBagi2=0,1,QtyBagi2),0) FROM tbbarang WHERE Kode=@item) AS HPPK_2,
               HPPK*(SELECT IF(Qty3>0,IF(QtyBagi3=0,1,QtyBagi3),0) FROM tbbarang WHERE Kode=@item) AS HPPK_3,
               HPPK*(SELECT IF(Qty4>0,1,0) FROM tbbarang WHERE Kode=@item) AS HPPK_4,
               HPPK HPPK_K,
               FBKK*(SELECT IF(QtyBagi1=0,1,QtyBagi1) FROM tbbarang WHERE Kode=@item) AS FBKK,
               FBKK*(SELECT IF(Qty2>0,IF(QtyBagi2=0,1,QtyBagi2),0) FROM tbbarang WHERE Kode=@item) AS FBKK_2,
               FBKK*(SELECT IF(Qty3>0,IF(QtyBagi3=0,1,QtyBagi3),0) FROM tbbarang WHERE Kode=@item) AS FBKK_3,
               FBKK*(SELECT IF(Qty4>0,1,0) FROM tbbarang WHERE Kode=@item) AS FBKK_4,
               FBKK FBKK_K,
               AvgHargaBeliK*(SELECT IF(QtyBagi1=0,1,QtyBagi1) FROM tbbarang WHERE Kode=@item) AS AvgHargaBeliK,
               AvgHargaBeliK*(SELECT IF(Qty2>0,IF(QtyBagi2=0,1,QtyBagi2),0) FROM tbbarang WHERE Kode=@item) AS AvgHargaBeliK_2,
               AvgHargaBeliK*(SELECT IF(Qty3>0,IF(QtyBagi3=0,1,QtyBagi3),0) FROM tbbarang WHERE Kode=@item) AS AvgHargaBeliK_3,
               AvgHargaBeliK*(SELECT IF(Qty4>0,1,0) FROM tbbarang WHERE Kode=@item) AS AvgHargaBeliK_4,
               AvgHargaBeliK AvgHargaBeliK_K,
           tbbarang.Add1 AS Brg_Add1,
           tbbarang.Add2 AS Brg_Add2,
           tbbarang.Add3 AS Brg_Add3,
           tbbarang.Add4 AS Brg_Add4,
           tbbarang.Add5 AS Brg_Add5,
               tbl1.*,
               @QtyReady:=@QtyReady+QtyR,
               @QtyTotal:=@QtyTotal+QtyT,
               QTY_FORMAT(@item,@QtyReady,NULL,' ',',') AS QtyReady,
               QTY_FORMAT(@item,@QtyTotal,NULL,' ',',') AS QtyTotal
        FROM (
            (SELECT 0 urut, 'FB' TipeForm, 'Faktur Pembelian' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                    CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanIN, '' QtySatuanOUT,
                    tbitem.QtyR, tbitem.QtyT, tbitem.HargaBeliNET/tbitem.Qty HargaSatuan,
                    CONCAT('Faktur Pembelian dari ',tbpemasok.Nama) Keterangan,
                    tbitem.HPPK, tbitem.FBKK, tbitem.AvgHargaBeliK+tbitem.FBKK AvgHargaBeliK
             FROM tbfakturbeli tbt, tbfakturbeli_item tbitem, tbpemasok
             WHERE tbt.NoForm=tbitem.NoForm
               AND tbt.TipeForm='FB'
               AND tbt.TglForm>=@from
               AND tbt.TglForm<=@to
               AND tbitem.KodeBarang=@item
               AND tbt.KodePemasok=tbpemasok.Kode
               AND (tbitem.QtyR+tbitem.QtyT)<>0  )
            UNION ALL
            (SELECT 0 urut, 'TB' TipeForm, 'Penerimaan Barang' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                    CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanIN, '' QtySatuanOUT,
                    tbitem.QtyR, tbitem.QtyT, tbitem.HargaBeliNET/tbitem.Qty HargaSatuan,
                    CONCAT('Terima Barang dari ',CONCAT(IFNULL(tbpemasok.Nama,''),IFNULL(tbpemasokitem.Nama,''),IF(tbpemasok.Nama IS NULL AND tbpemasokitem.Nama IS NULL,'?',''))) Keterangan,
                    tbitem.HPPK, tbitem.FBKK, tbitem.AvgHargaBeliK+tbitem.FBKK AvgHargaBeliK
             FROM tbterimabarang tbt LEFT JOIN tbpemasok ON tbt.KodePemasok=tbpemasok.Kode, tbterimabarang_item tbitem LEFT JOIN tbpemasok tbpemasokitem ON tbitem.DariPemasok=tbpemasokitem.Kode
             WHERE tbt.NoForm=tbitem.NoForm
               AND tbt.TglForm>=@from
               AND tbt.TglForm<=@to
               AND tbitem.KodeBarang=@item
                 AND tbt.Status='P'
                )
            UNION ALL
            (SELECT 0 urut, 'KN' TipeForm, 'Konsinyasi' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                    CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanIN, '' QtySatuanOUT,
                    tbitem.QtyR, tbitem.QtyT, tbitem.HargaBeliNET/tbitem.Qty HargaSatuan,
                    CONCAT('Konsinyasi dari ',tbpemasok.Nama) Keterangan,
                    tbitem.HPPK, tbitem.FBKK, tbitem.AvgHargaBeliK+tbitem.FBKK AvgHargaBeliK
             FROM tbkonsinyasi tbt, tbkonsinyasi_item tbitem, tbpemasok
             WHERE tbt.NoForm=tbitem.NoForm
               AND tbt.TglForm>=@from
               AND tbt.TglForm<=@to
               AND tbitem.KodeBarang=@item
               AND tbt.KodePemasok=tbpemasok.Kode
               AND tbt.TipeKonsinyasi='S' )
            UNION ALL
            (SELECT 0 urut, 'R' TipeForm, 'Assembling' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                    CONCAT(REPLACE(tbitem.QtyIN+'','.',','),' ',tbitem.SatuanIN) QtySatuanIN, '' QtySatuanOUT,
                    tbitem.QtyR, tbitem.QtyT, ((tbitem.JumlahHargaNET/tbitem.QtyR)-(IFNULL(t3.Ongkos,0)/t4.QtyTerbentuk)) HargaSatuan,
                    'Assembling' Keterangan,
                    tbitem.HPPK, tbitem.FBKK, tbitem.AvgHargaBeliK+tbitem.FBKK AvgHargaBeliK
             FROM tbrepacking tbt, tbrepacking_item tbitem LEFT JOIN (SELECT NoForm, -IFNULL(SUM(JumlahHargaNET),0) Ongkos FROM tbrepacking_item itemA, tbbarang WHERE itemA.KodeBarang=tbbarang.Kode AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') AND itemA.QtyK<0 AND itemA.QtyR=0 GROUP BY itemA.NoForm) t3 ON tbitem.NoForm=t3.NoForm,
        (SELECT NoForm, IFNULL(SUM(QtyK),0) QtyTerbentuk FROM tbrepacking_item WHERE QtyK>0 GROUP BY NoForm) t4
             WHERE tbt.NoForm=tbitem.NoForm
               AND tbt.TglForm>=@from
               AND tbt.TglForm<=@to
               AND tbitem.KodeBarang=@item
               AND tbt.NoForm=t4.NoForm
               AND tbitem.QtyR>0 )
            UNION ALL
            (SELECT 0 urut, 'DN' TipeForm, 'Debet Note (Price Drop)' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                    CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanIN, '' QtySatuanOUT,
                    0 AS QtyR, 0 AS QtyT, tbitem.HargaBeliNET/tbitem.Qty HargaSatuan,
                    CONCAT('Debet Note (Price Drop) dari ',tbpemasok.Nama) Keterangan,
                    tbitem.HPPK, tbitem.FBKK, tbitem.AvgHargaBeliK+tbitem.FBKK AvgHargaBeliK
             FROM tbfakturbeli tbt, tbfakturbeli_item tbitem, tbpemasok
             WHERE tbt.NoForm=tbitem.NoForm
               AND tbt.TipeForm='DN'
               AND tbt.TipePilih='PD'
               AND tbt.TglForm>=@from
               AND tbt.TglForm<=@to
               AND tbitem.KodeBarang=@item
               AND tbt.KodePemasok=tbpemasok.Kode
               AND tbitem.QtyK<>0 )
            UNION ALL
            (
                (SELECT * FROM
                    (SELECT t0.*,
                            tHPP.HPPK, tHPP.FBKK, tHPP.AvgHargaBeliK+tHPP.FBKK AvgHargaBeliK
                         FROM (
                            (SELECT 0 urut, '---' TipeForm, '---' strTipeForm, '' NoForm, MAX(TglForm) TglForm, @item KodeBarang, '' NamaBarang, 0 NoItem,
                                    '' QtySatuanIN, '' QtySatuanOUT,
                                    IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(QtyT),0) QtyT, 0 HargaSatuan,
                                    @label AS Keterangan
                             FROM (
                                (SELECT CAST('1900-01-01' AS DATE) TglForm, SUM(QtyAwal) QtyR, SUM(QtyAwal) QtyT FROM tbqty, tbgudang WHERE KodeBarang=@item AND tbqty.KodeGudang=tbgudang.Kode  GROUP BY KodeBarang)
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbfakturbeli tbt, tbfakturbeli_item tbitem WHERE tbt.TipeForm='FB' AND tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from  )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbfakturjual tbt, tbfakturjual_item tbitem WHERE tbt.TipeForm='FJ' AND tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from AND tbt.Catatan<>'PENDING' )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbitemused tbt, tbitemused_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbkirimbarang tbt, tbkirimbarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbkonsinyasi tbt, tbkonsinyasi_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbkoreksistok tbt, tbkoreksistok_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, -tbitem.QtyR, -tbitem.QtyT FROM tbmutasigudang tbt, tbmutasigudang_item tbitem, tbgudang WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from AND tbt.KodeGudangDari=tbgudang.Kode  )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbmutasigudang tbt, tbmutasigudang_item tbitem, tbgudang WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from AND tbt.KodeGudangTuju=tbgudang.Kode  )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbrepacking tbt, tbrepacking_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbreturbeli tbt, tbreturbeli_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbreturjual tbt, tbreturjual_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from AND tbt.Catatan<>'PENDING' )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbreturkonsinyasi tbt, tbreturkonsinyasi_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbsampelproduk tbt, tbsampelproduk_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbterimabarang tbt, tbterimabarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from  )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbitem.QtyR, tbitem.QtyT FROM tbtukarbarang tbt, tbtukarbarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.KodeBarang=@item AND tbt.TglForm<@from )
                                UNION ALL
                                (SELECT CAST(@prev AS DATE) TglForm, tbt.QtyR, tbt.QtyT FROM tbtukarpoin tbt WHERE tbt.KodeBarang=@item AND tbt.TglForm<@from )) ttt GROUP BY KodeBarang
                            )
                            UNION ALL
                            (SELECT 1 urut, 'M' TipeForm, 'Mutasi antar Gudang' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem+100000,
                                    CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanIN, '' QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, 0 HargaSatuan,
                                    CONCAT('Mutasi antar Gudang ke ',tbt.KodeGudangTuju,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbmutasigudang tbt, tbmutasigudang_item tbitem, tbgudang
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item
                               AND tbitem.QtyK <> 0
                               AND tbt.KodeGudangTuju=tbgudang.Kode )
                            UNION ALL
                            (SELECT 2 urut, 'M' TipeForm, 'Mutasi antar Gudang' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    '' QtySatuanIN, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanOUT,
                                    -tbitem.QtyR, -tbitem.QtyT, 0 HargaSatuan,
                                    CONCAT('Mutasi antar Gudang dari ',tbt.KodeGudangDari,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbmutasigudang tbt, tbmutasigudang_item tbitem, tbgudang
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item
                               AND tbitem.QtyK <> 0
                               AND tbt.KodeGudangDari=tbgudang.Kode )
                            UNION ALL
                            (SELECT IF(QtyR>0,3,4) urut, 'K' TipeForm, 'Koreksi Stok' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                IF(tbitem.Qty>0,CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan),'') QtySatuanIN,
                                IF(tbitem.Qty<0,CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan),'') QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, tbitem.JumlahHargaNET/tbitem.Qty HargaSatuan,
                                    CONCAT('Koreksi Stok',IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbkoreksistok tbt, tbkoreksistok_item tbitem
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item )
                            UNION ALL
                            (SELECT IF(QtyR>0,3,4) urut, 'NB' TipeForm, 'Penukaran Barang' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    IF(QtyIN>0,CONCAT(REPLACE(tbitem.QtyIN+'','.',','),' ',tbitem.SatuanIN),'') QtySatuanIN,
                                    IF(QtyOUT>0,CONCAT(REPLACE(tbitem.QtyOUT+'','.',','),' ',tbitem.SatuanOUT),'') QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, tbitem.JumlahHargaNET/(tbitem.QtyIN+tbitem.QtyOUT) HargaSatuan,
                                    CONCAT('Penukaran ',IF(tbt.TipeTukar='C',
                                                           (SELECT CONCAT('dari ',tbpelanggan.Nama) FROM tbpelanggan WHERE tbpelanggan.Kode=tbt.KodePelanggan),
                                                           (SELECT CONCAT('ke ',tbpemasok.Nama) FROM tbpemasok WHERE tbpemasok.Kode=tbt.KodePemasok)),IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbtukarbarang tbt, tbtukarbarang_item tbitem
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item )
                            UNION ALL
                            (SELECT 3 urut, 'RJ' TipeForm, 'Retur Penjualan' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanIN, '' QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, tbitem.JumlahHargaNET/tbitem.Qty HargaSatuan,
                                    CONCAT('Retur Penjualan dari ',tbpelanggan.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbreturjual tbt, tbreturjual_item tbitem, tbpelanggan
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item
                               AND tbt.Catatan<>'PENDING'
                               AND tbt.KodePelanggan=tbpelanggan.Kode
                               AND (tbitem.QtyR<>0)
                               )
                            UNION ALL
                            (SELECT IF(QtyR>0,3,4) urut, 'RN' TipeForm, 'Retur Konsinyasi' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanIN, '' QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, 0 HargaSatuan,
                                    CONCAT('Retur Konsinyasi dari ',tbpelanggan.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbreturkonsinyasi tbt, tbreturkonsinyasi_item tbitem, tbpelanggan
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item
                               AND tbt.KodePelanggan=tbpelanggan.Kode
                               AND tbt.TipeKonsinyasi='C' )
                            UNION ALL
                            (SELECT 4 urut, 'FJ' TipeForm, 'Faktur Penjualan' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    '' QtySatuanIN, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, tbitem.JumlahHargaNET/tbitem.Qty HargaSatuan,
                                    CONCAT('Faktur Penjualan kpd ',tbpelanggan.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbfakturjual tbt, tbfakturjual_item tbitem, tbpelanggan
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TipeForm='FJ'
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item
                               AND tbt.Catatan<>'PENDING'
                               AND tbt.KodePelanggan=tbpelanggan.Kode
                               AND (tbitem.QtyR+tbitem.QtyT)<>0 )
                            UNION ALL
                            (SELECT 4 urut, 'KB' TipeForm, 'Pengiriman Barang' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    '' QtySatuanIN, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, tbitem.JumlahHargaNET/tbitem.Qty HargaSatuan,
                                    CONCAT('Pengiriman Barang kpd ',tbpelanggan.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbkirimbarang tbt, tbkirimbarang_item tbitem, tbpelanggan
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item
                               AND tbt.KodePelanggan=tbpelanggan.Kode )
                            UNION ALL
                            (SELECT IF(QtyR>0,3,4) urut, 'KN' TipeForm, 'Konsinyasi' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    '' QtySatuanIN, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, tbitem.JumlahHargaNET/tbitem.Qty HargaSatuan,
                                    CONCAT('Konsinyasi ke ',tbpelanggan.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbkonsinyasi tbt, tbkonsinyasi_item tbitem, tbpelanggan
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item
                               AND tbt.KodePelanggan=tbpelanggan.Kode
                               AND tbt.TipeKonsinyasi='C' )
                            UNION ALL
                            (SELECT 4 urut, 'RB' TipeForm, 'Retur Pembelian' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    '' QtySatuanIN, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, tbitem.JumlahHargaNET/tbitem.Qty HargaSatuan,
                                    CONCAT('Retur Pembelian ke ',tbpemasok.Nama) Keterangan
                             FROM tbreturbeli tbt, tbreturbeli_item tbitem, tbpemasok
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item
                               AND tbt.KodePemasok=tbpemasok.Kode
                               AND (tbitem.QtyR<>0)
                               )
                            UNION ALL
                            (SELECT IF(QtyR>0,3,4) urut, 'RN' TipeForm, 'Retur Konsinyasi' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    '' QtySatuanIN, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, 0 HargaSatuan,
                                    CONCAT('Retur Konsinyasi ke ',tbpemasok.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbreturkonsinyasi tbt, tbreturkonsinyasi_item tbitem, tbpemasok
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item
                               AND tbt.KodePemasok=tbpemasok.Kode
                               AND tbt.TipeKonsinyasi='S' )
                            UNION ALL
                            (SELECT 4 urut, 'SP' TipeForm, 'Sampel Produk' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    '' QtySatuanIN, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, tbitem.JumlahHargaNET/tbitem.Qty HargaSatuan,
                                    CONCAT('Sampel Produk kpd ',tbpelanggan.Nama,IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbsampelproduk tbt, tbsampelproduk_item tbitem, tbpelanggan
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item
                               AND tbt.KodePelanggan=tbpelanggan.Kode )
                            UNION ALL
                            (SELECT 4 urut, 'U' TipeForm, 'Item Used' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    '' QtySatuanIN, CONCAT(REPLACE(tbitem.Qty+'','.',','),' ',tbitem.Satuan) QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, tbitem.JumlahHargaNET/tbitem.Qty HargaSatuan,
                                    CONCAT('Item Used',IF(tbitem.KodePaket IS NOT NULL,CONCAT(' *Paket ',tbitem.KodePaket),'')) Keterangan
                             FROM tbitemused tbt, tbitemused_item tbitem
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item )
                            UNION ALL
                            (SELECT 4 urut, 'R' TipeForm, 'Assembling' strTipeForm, tbt.NoForm, tbt.TglForm, tbitem.KodeBarang, tbitem.NamaBarang, tbitem.NoItem,
                                    '' QtySatuanIN, CONCAT(REPLACE(tbitem.QtyOUT+'','.',','),' ',tbitem.SatuanOUT) QtySatuanOUT,
                                    tbitem.QtyR, tbitem.QtyT, tbitem.JumlahHargaNET/tbitem.QtyOUT HargaSatuan,
                                    'Assembling' Keterangan
                             FROM tbrepacking tbt, tbrepacking_item tbitem
                             WHERE tbt.NoForm=tbitem.NoForm
                               AND tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbitem.KodeBarang=@item
                               AND tbitem.QtyR<0 )
                            UNION ALL
                            (SELECT 4 urut, 'TP' TipeForm, 'Penukaran Poin' strTipeForm, tbt.NoForm, tbt.TglForm, tbt.KodeBarang, tbbarang.Nama NamaBarang, '0' NoItem,
                                    '' QtySatuanIN, CONCAT(REPLACE(tbt.Qty+'','.',','),' ',tbt.Satuan) QtySatuanOUT,
                                    tbt.QtyR, tbt.QtyT, 0 HargaSatuan,
                                    'Penukaran Poin' Keterangan
                             FROM tbtukarpoin tbt, tbbarang
                             WHERE tbt.TglForm>=@from
                               AND tbt.TglForm<=@to
                               AND tbt.KodeBarang=@item
                               AND tbt.KodeBarang=tbbarang.Kode )
                         ) t0, tmp_tabel_hpp tHPP
                     WHERE t0.KodeBarang=tHPP.KodeBarang
                       AND t0.TglForm>=tHPP.TglForm
                     ORDER BY tHPP.TglForm DESC, tHPP.NoForm DESC) ttt
                 GROUP BY TipeForm, NoForm, KodeBarang, NoItem
                 ORDER BY NoForm, NoItem)
            )
        ) AS tbl1, tbbarang, (SELECT @QtyReady:=0, @QtyTotal:=0) AS tl
        WHERE tbl1.KodeBarang=tbbarang.Kode
          AND tbbarang.Kode=@item
        ORDER BY TglUrut ASC, urut ASC, NoForm ASC, NoItem ASC
        """;

    private const string Value2Sql = """
        SELECT b.Kode, b.Nama, b.RumusanSatuan, b.KodeGrup, b.QtyBagi1, t.QtyR QtyK, QTY_FORMAT(b.Kode,t.QtyR,NULL,' ',',') Ready_Qty
        FROM tbbarang b, (SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR FROM (
        SELECT q.KodeBarang, q.QtyAwal QtyR, q.QtyAwal QtyT FROM tbqty q JOIN tbgudang g ON g.Kode=q.KodeGudang WHERE @start<=@date AND (@wh='' OR q.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbfakturbeli h JOIN tbfakturbeli_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbfakturjual h JOIN tbfakturjual_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh) AND h.TipeForm='FJ' AND h.Catatan<>'PENDING'
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbitemused h JOIN tbitemused_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkirimbarang h JOIN tbkirimbarang_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkonsinyasi h JOIN tbkonsinyasi_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbmutasigudang h JOIN tbmutasigudang_item i ON h.NoForm=i.NoForm JOIN tbgudang g ON g.Kode=h.KodeGudangTuju WHERE h.TglForm<=@date AND (@wh='' OR h.KodeGudangTuju=@wh)
        UNION ALL SELECT i.KodeBarang, -i.QtyR QtyR, -i.QtyT QtyT FROM tbmutasigudang h JOIN tbmutasigudang_item i ON h.NoForm=i.NoForm JOIN tbgudang g ON g.Kode=h.KodeGudangDari WHERE h.TglForm<=@date AND (@wh='' OR h.KodeGudangDari=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbkoreksistok h JOIN tbkoreksistok_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR h.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbrepacking h JOIN tbrepacking_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturbeli h JOIN tbreturbeli_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturjual h JOIN tbreturjual_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh) AND h.Catatan<>'PENDING'
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbreturkonsinyasi h JOIN tbreturkonsinyasi_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbsampelproduk h JOIN tbsampelproduk_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbterimabarang h JOIN tbterimabarang_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT i.KodeBarang, i.QtyR QtyR, i.QtyT QtyT FROM tbtukarbarang h JOIN tbtukarbarang_item i ON h.NoForm=i.NoForm WHERE h.TglForm<=@date AND (@wh='' OR i.KodeGudang=@wh)
        UNION ALL SELECT h.KodeBarang, h.QtyR, h.QtyT FROM tbtukarpoin h WHERE h.TglForm<=@date AND (@wh='' OR h.KodeGudang=@wh)
        ) x GROUP BY KodeBarang) t
        WHERE b.KodeTipeBarang='BRG' AND b.Kode=t.KodeBarang AND t.QtyR<>-9876543210
        ORDER BY b.Kode
        """;

    private const string Value2CostSql = """
        (SELECT CAST('1900-01-01' AS DATE) TglForm, CONCAT('0','') NoForm, KodeBarang, IFNULL(AvgHargaBeliK,0) AvgHargaBeliK FROM tbqty GROUP BY KodeBarang)
        UNION ALL (SELECT h.TglForm, CONCAT('9',h.NoForm) NoForm, i.KodeBarang, IFNULL(i.AvgHargaBeliK,0) AvgHargaBeliK FROM tbfakturbeli h, tbfakturbeli_item i WHERE h.NoForm=i.NoForm AND h.TglForm<=@date AND h.TipeForm='FB' AND (h.TipeKirim='I' OR h.TipeKirim='A') AND i.TB_Terproses IS NULL AND i.KN_Terproses IS NULL)
        UNION ALL (SELECT h.TglForm, CONCAT('8',h.NoForm) NoForm, i.KodeBarang, IFNULL(i.AvgHargaBeliK,0) AvgHargaBeliK FROM tbterimabarang h, tbterimabarang_item i WHERE h.NoForm=i.NoForm AND h.TglForm<=@date)
        UNION ALL (SELECT h.TglForm, CONCAT('7',h.NoForm) NoForm, i.KodeBarang, IFNULL(i.AvgHargaBeliK,0) AvgHargaBeliK FROM tbrepacking h, tbrepacking_item i WHERE h.NoForm=i.NoForm AND h.TglForm<=@date AND i.QtyT>0)
        UNION ALL (SELECT h.TglForm, CONCAT('6',h.NoForm) NoForm, i.KodeBarang, IFNULL(i.AvgHargaBeliK,0) AvgHargaBeliK FROM tbkonsinyasi h, tbkonsinyasi_item i WHERE h.NoForm=i.NoForm AND h.TglForm<=@date AND h.TipeKonsinyasi='S')
        UNION ALL (SELECT h.TglForm, CONCAT('1','') NoForm, i.KodeBarang, IFNULL(i.AvgHargaBeliK,0) AvgHargaBeliK FROM tbfakturbeli h, tbfakturbeli_item i WHERE h.NoForm=i.NoForm AND h.TglForm<=@date AND h.TipeForm='DN' AND h.TipePilih='PD')
        """;
}
