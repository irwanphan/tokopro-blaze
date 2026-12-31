namespace TokoProBlaze.Infrastructure;

/// <summary>
/// Perhitungan HPP dan harga beli, disalin dari <c>clsKSP.tHPP / UpdateHPP / UpdateHargaBeli</c>
/// (hasil dekompilasi), hanya untuk keadaan yang didukung: tanpa cabang dan tanpa approval.
/// Parameter: @noForm, @gudang, @mulai (awal periode), @perTgl (sehari sebelum faktur), @tgl.
/// Kalau rumus di TokoPro lama berubah, file ini harus ikut dibandingkan ulang.
/// </summary>
internal static class PurchaseHppSql
{
    /// <summary>Tabel transaksi yang sedang disimpan: tbfakturbeli atau tbterimabarang.</summary>
    private const string Invoice = "tbfakturbeli";
    private const string Assembling = "tbrepacking";
    private const string Consignment = "tbkonsinyasi";

    private static string ItemCodes(string table) => $"(SELECT KodeBarang FROM {table}_item WHERE NoForm=@noForm)";

    /// <summary>Baris pembelian/penerimaan terakhir tiap barang ("tHPP").</summary>
    private static string LastCost(bool untilYesterday, bool forPrice, bool excludeThisInvoice = false, string table = Invoice)
    {
        var exclude = excludeThisInvoice ? " AND t1.NoForm<>@noForm " : "";
        var other = table == Invoice ? exclude : "";
        var otherReceipt = table == Invoice ? "" : exclude;
        // Untuk harga beli, TokoPro juga memakai faktur yang berasal dari penerimaan.
        var fromReceipt = forPrice ? " AND t2.KN_Terproses IS NULL " : " AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL) ";
        var date = (untilYesterday ? " AND t1.TglForm<=@perTgl " : "") + " AND t1.TglForm>=@mulai ";
        var From = ", " + ItemCodes(table) + " t999 ";
        const string Match = " AND t2.KodeBarang=t999.KodeBarang ";
        var noZero = forPrice ? " AND JumlahHarga<>0 " : "";
        var priceDrop = forPrice ? "" : $"""
            UNION ALL
            (SELECT 'DN' TipeForm, CONCAT('1','') NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaNET, t2.JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.QtyK, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp
             FROM tbfakturbeli t1, tbfakturbeli_item t2 {From}
             WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='DN' AND t1.TipePilih='PD' {date} {Match})
            """;

        return $"""
            (SELECT * FROM
             (SELECT hpp2.*, IFNULL(PD_QtyK,0) PD_QtyK, IFNULL(PD_JumlahHargaNET,0) PD_JumlahHargaNET, IFNULL(PD_JumlahFBK,0) PD_JumlahFBK
              FROM (SELECT * FROM (SELECT * FROM (
                (SELECT '' TipeForm, CONCAT('0','') NoForm, CAST('2000-01-01' AS DATE) TglForm, t2.KodeBarang, t2.Init_JumlahHarga JumlahHargaNET, 0 JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t2.Init_KodeMU KodeMU, t2.Init_Kurs KursMU, t2.QtyAwal QtyK, t2.Init_Satuan1 Satuan, t2.Init_HargaSatuan HargaSatuan, '' Diskon, 0 DiskonRp
                 FROM tbqty t2 {From} WHERE t2.KodeGudang=@gudang {Match})
                UNION ALL
                (SELECT 'FB' TipeForm, CONCAT('9',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaNET, t2.JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.QtyK, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp
                 FROM tbfakturbeli t1, tbfakturbeli_item t2 {From}
                 WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='FB' {other} {date} AND (t1.TipeKirim='I' OR t1.TipeKirim='A') {fromReceipt} {noZero} {Match})
                UNION ALL
                (SELECT 'TB' TipeForm, CONCAT('8',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaNET, t2.JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.QtyK, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp
                 FROM tbterimabarang t1, tbterimabarang_item t2 {From}
                 WHERE t1.NoForm=t2.NoForm {otherReceipt} {date} {noZero} {Match})
                UNION ALL
                (SELECT 'R' TipeForm, CONCAT('7',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaVI JumlahHargaNET, 0 JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, @mataUang KodeMU, 1 KursMU, t2.QtyK, t2.SatuanIN, t2.HargaSatuan, '' Diskon, 0 DiskonRp
                 FROM tbrepacking t1, tbrepacking_item t2 {From}
                 WHERE t1.NoForm=t2.NoForm {date} AND t2.QtyR>0 {(table == Assembling ? exclude : "")} {Match})
                UNION ALL
                (SELECT 'KN' TipeForm, CONCAT('6',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaNET, 0 JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.QtyK, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp
                 FROM tbkonsinyasi t1, tbkonsinyasi_item t2 {From}
                 WHERE t1.NoForm=t2.NoForm {date} AND t1.TipeKonsinyasi='S' {(table == Consignment ? exclude : "")} {Match})
                {priceDrop}
              ) hpp0 ORDER BY TglForm DESC, NoForm DESC) hpp1 GROUP BY KodeBarang) hpp2
              LEFT JOIN (SELECT * FROM (SELECT tbPD.NoForm PD_NoForm, tbPD.TglForm PD_TglForm, itemPD.KodeBarang, itemPD.QtyK PD_QtyK, itemPD.JumlahHargaNET PD_JumlahHargaNET, itemPD.JumlahFBK PD_JumlahFBK
                                        FROM tbfakturbeli tbPD, tbfakturbeli_item itemPD
                                        WHERE tbPD.NoForm=itemPD.NoForm AND tbPD.TipeForm='DN'
                                        ORDER BY tbPD.TglForm DESC, tbPD.NoForm DESC) tbPD GROUP BY KodeBarang ASC) tbPriceDrop
                ON hpp2.TipeForm='FB' AND tbPriceDrop.PD_TglForm>=hpp2.TglForm AND tbPriceDrop.KodeBarang=hpp2.KodeBarang) tHPP0) tHPP
            """;
    }

    /// <summary>HPP terakhir sampai @perTgl untuk barang di dokumen @noForm pada tabel lain, misalnya koreksi stok.</summary>
    public static string LastHpp(string table) =>
        $"SELECT tHPP.KodeBarang, tHPP.HPPK FROM {LastCost(untilYesterday: true, forPrice: false, table: table)}";

    /// <summary>
    /// Harga baris assembling ("ReCalcKURNB" tipe R): barang terpakai memakai HPP, barang terbentuk
    /// membagi rata total nilai terpakai.
    /// </summary>
    public static IEnumerable<string> AssemblingPrices()
    {
        const string Factor = "IF(tbitem.SatuanOUT=tbbarang.Satuan1,IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),IF(tbitem.SatuanOUT=tbbarang.Satuan2,IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),IF(tbitem.SatuanOUT=tbbarang.Satuan3,IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),1)))";
        return
        [
            $"""
            UPDATE tbrepacking_item tbitem, tbbarang, {LastCost(untilYesterday: true, forPrice: false, table: Assembling)}
            SET tbitem.HargaSatuan=TRUNCATE(tHPP.HPPK*{Factor},8), tbitem.HargaSatuanK=TRUNCATE(tHPP.AvgHargaBeliK*{Factor},8)
            WHERE tbitem.KodeBarang=tHPP.KodeBarang AND tbitem.KodeBarang=tbbarang.Kode AND tbbarang.KodeTipeBarang='BRG'
              AND tbitem.NoForm=@noForm AND tbitem.QtyOUT<>0
            """,
            "UPDATE tbrepacking_item SET JumlahHarga=-(QtyOUT*HargaSatuan), JumlahHargaNET=-(QtyOUT*HargaSatuan), JumlahHargaVI=-(QtyOUT*HargaSatuanK) WHERE NoForm=@noForm AND QtyOUT<>0",
            "SET @TotalTerpakai:=(SELECT SUM(JumlahHargaNET) FROM tbrepacking_item WHERE NoForm=@noForm AND QtyOUT<>0 GROUP BY NoForm)",
            "SET @TotalTerpakaiVI:=(SELECT SUM(JumlahHargaVI) FROM tbrepacking_item WHERE NoForm=@noForm AND QtyOUT<>0 GROUP BY NoForm)",
            "SET @QtyTerbentuk:=(SELECT SUM(QtyIN) FROM tbrepacking_item WHERE NoForm=@noForm AND QtyIN<>0 GROUP BY NoForm)",
            "SET @HPPTerbentuk:=IF(@QtyTerbentuk>0,ABS(@TotalTerpakai/@QtyTerbentuk),0)",
            "SET @HPPTerbentukVI:=IF(@QtyTerbentuk>0,ABS(@TotalTerpakaiVI/@QtyTerbentuk),0)",
            """
            UPDATE tbrepacking_item tbitem, tbbarang
            SET tbitem.HargaSatuan=@HPPTerbentuk, tbitem.JumlahHarga=tbitem.QtyIN*@HPPTerbentuk, tbitem.JumlahHargaNET=tbitem.QtyIN*@HPPTerbentuk,
                tbitem.JumlahHargaVI=tbitem.QtyIN*@HPPTerbentukVI, tbitem.HargaSatuanK=@HPPTerbentuk/(tbitem.QtyK/tbitem.QtyIN)
            WHERE tbitem.KodeBarang=tbbarang.Kode AND tbbarang.KodeTipeBarang='BRG' AND tbitem.NoForm=@noForm AND tbitem.QtyIN<>0
            """,
        ];
    }

    /// <summary>HPP rata-rata bergerak per tanggal, ditulis ke item faktur.</summary>
    public static IEnumerable<string> UpdateHpp(string table = Invoice) =>
    [
        "SET @KursMU:=1",
        table == Assembling ? "SET @KursMU:=1" : $"SET @KursMU:=(SELECT KursMU FROM {table} AS tbt WHERE NoForm=@noForm)",
        $"""
        UPDATE {table}_item tbitem,
          (SELECT tbbarang.Kode KodeBarang,
                  @LastHPP:=IFNULL(tHPP.HPPK,0), @LastFBK:=IFNULL(tHPP.FBKK,0), @LastHB:=IFNULL(tHPP.AvgHargaBeliK,0),
                  @QtySisa:=IFNULL(fQtyK(tbbarang.Kode,'','R',@perTgl),0), @FBKSisa:=IFNULL(@QtySisa,0),
                  @FBKSisa:=IF(@FBKSisa<0,0,@FBKSisa),
                  IFNULL(tBaru.HargaBeliNET,0) HargaBeliNET, IFNULL(tBaru.JumlahFBK,0) JumlahFBK, IFNULL(tBaru.JumlahHargaNET,0) JumlahHargaNET,
                  IFNULL(IF(@QtySisa+IFNULL(tBaru.QtyR,0)<>0,(@LastHPP*@QtySisa+IFNULL(tBaru.HargaBeliNET,0)*@KursMU)/(@QtySisa+IFNULL(tBaru.QtyR,0)),@LastHPP),0) AS HPPK,
                  IFNULL(IF(@FBKSisa+IFNULL(tBaru.QtyR,0)<>0,(@LastFBK*@FBKSisa+IFNULL(tBaru.JumlahFBK,0)*@KursMU)/(@FBKSisa+IFNULL(tBaru.QtyR,0)),@LastFBK),0) AS FBKK,
                  IFNULL(IF(@QtySisa+IFNULL(tBaru.QtyR,0)<>0,(@LastHB*@QtySisa+IFNULL(tBaru.JumlahHargaNET,0)*@KursMU)/(@QtySisa+IFNULL(tBaru.QtyR,0)),@LastHB),0) AS AvgHargaBeliK
           FROM tbbarang
           LEFT JOIN (SELECT KodeBarang, IFNULL(SUM(QtyR),0) QtyR, IFNULL(SUM(HargaBeliNET),0) HargaBeliNET, IFNULL(SUM(JumlahFBK),0) JumlahFBK, IFNULL(SUM(JumlahHargaNET),0) JumlahHargaNET
                      FROM (
                        (SELECT t2.KodeBarang, t2.QtyR, t2.HargaBeliNET, t2.JumlahFBK, t2.JumlahHargaNET FROM tbfakturbeli t1, tbfakturbeli_item t2
                          WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='FB' AND t1.TglForm=@tgl AND (t1.TipeKirim='I' OR t1.TipeKirim='A') AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL))
                        UNION ALL
                        (SELECT t2.KodeBarang, t2.QtyR, t2.HargaBeliNET, t2.JumlahFBK, t2.JumlahHargaNET FROM tbterimabarang t1, tbterimabarang_item t2
                          WHERE t1.NoForm=t2.NoForm AND t1.TglForm=@tgl)
                        UNION ALL
                        (SELECT t2.KodeBarang, t2.QtyR, ((t2.JumlahHargaNET/t2.QtyR)-(IFNULL(t3.Ongkos,0)/t4.QtyTerbentuk))*t2.QtyR HargaBeliNET, 0 JumlahFBK, t2.JumlahHargaVI JumlahHargaNET
                           FROM tbrepacking t1
                           LEFT JOIN (SELECT NoForm, IFNULL(SUM(QtyK),0) QtyTerbentuk FROM tbrepacking_item WHERE QtyK>0 GROUP BY NoForm) t4 ON t1.NoForm=t4.NoForm,
                                tbrepacking_item t2
                           LEFT JOIN (SELECT NoForm, -IFNULL(SUM(JumlahHargaNET),0) Ongkos FROM tbrepacking_item itemA, tbbarang
                                       WHERE itemA.KodeBarang=tbbarang.Kode AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') AND itemA.QtyK<0 AND itemA.QtyR=0 GROUP BY itemA.NoForm) t3 ON t2.NoForm=t3.NoForm
                          WHERE t1.NoForm=t2.NoForm AND t1.TglForm=@tgl AND t2.QtyR>0)
                        UNION ALL
                        (SELECT t2.KodeBarang, t2.QtyR, t2.HargaBeliNET, 0 JumlahFBK, t2.JumlahHargaNET FROM tbkonsinyasi t1, tbkonsinyasi_item t2
                          WHERE t1.NoForm=t2.NoForm AND t1.TglForm=@tgl AND t1.TipeKonsinyasi='S')
                        UNION ALL
                        (SELECT t2.KodeBarang, t2.QtyR, 0 HargaBeliNET, 0 JumlahFBK, -t2.JumlahHargaNET FROM tbfakturbeli t1, tbfakturbeli_item t2
                          WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='DN' AND t1.TipePilih='PD' AND t1.TglForm=@tgl)
                      ) baru0 GROUP BY KodeBarang) tBaru ON tbbarang.Kode=tBaru.KodeBarang
           LEFT JOIN {LastCost(untilYesterday: true, forPrice: false, table: table)} ON tbbarang.Kode=tHPP.KodeBarang
          WHERE tbbarang.KodeTipeBarang='BRG' AND tbbarang.Kode IN {ItemCodes(table)}) tbtmp
        SET tbitem.HPPK=tbtmp.HPPK, tbitem.FBKK=tbtmp.FBKK, tbitem.AvgHargaBeliK=tbtmp.AvgHargaBeliK
        WHERE tbitem.NoForm=@noForm {(table == Invoice ? "AND (tbitem.TB_Terproses IS NULL AND tbitem.KN_Terproses IS NULL)" : table == Assembling ? "AND tbitem.QtyR>0" : "")}
          AND tbitem.KodeBarang=tbtmp.KodeBarang
        """,
    ];

    private static string InThisInvoice(string table) =>
        $"tbbarang.Kode IN (SELECT tItem1.KodeBarang FROM {table}_item tItem1 WHERE tItem1.NoForm=@noForm AND tItem1.KodeBarang=tbbarang.Kode)";

    /// <summary>Harga beli terakhir di master barang dan saldo awal gudang yang masih kosong.</summary>
    /// <param name="excludeThisInvoice">Saat ubah dan hapus: kembali ke harga dari pembelian lain.</param>
    public static IEnumerable<string> UpdatePurchasePrice(bool excludeThisInvoice = false, string table = Invoice) =>
    [
        $"""
        UPDATE tbbarang, {LastCost(untilYesterday: false, forPrice: true, excludeThisInvoice, table)}
        SET tbbarang.KodeMUHargaBeli=tHPP.KodeMU,
            tbbarang.HargaBeli_I=IF(tHPP.Satuan=tbbarang.Satuan4,tHPP.HargaSatuan*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),IF(tHPP.Satuan=tbbarang.Satuan3,tHPP.HargaSatuan*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),IF(tHPP.Satuan=tbbarang.Satuan2,tHPP.HargaSatuan*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),tHPP.HargaSatuan))),
            tbbarang.Diskon_Beli=tHPP.Diskon,
            tbbarang.DiskonRp_Beli=IF(tHPP.Diskon='',IF(tHPP.Satuan=tbbarang.Satuan4,tHPP.DiskonRp*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),IF(tHPP.Satuan=tbbarang.Satuan3,tHPP.DiskonRp*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),IF(tHPP.Satuan=tbbarang.Satuan2,tHPP.DiskonRp*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),tHPP.DiskonRp))),0)
        WHERE tbbarang.Kode=tHPP.KodeBarang AND tHPP.HargaSatuan<>0 AND {InThisInvoice(table)}
        """,
        $"""
        UPDATE tbbarang, {LastCost(untilYesterday: false, forPrice: true, excludeThisInvoice, table)}
        SET tbbarang.HargaBeli_NET=((tHPP.JumlahHargaNET/tHPP.QtyK)-IF(tHPP.PD_QtyK>0,(tHPP.PD_JumlahHargaNET/tHPP.PD_QtyK),0))*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),
            tbbarang.HargaBeli_FBK=(((tHPP.JumlahHargaNET+tHPP.JumlahFBK)/tHPP.QtyK)-IF(tHPP.PD_QtyK>0,((tHPP.PD_JumlahHargaNET+tHPP.PD_JumlahFBK)/tHPP.PD_QtyK),0))*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)
        WHERE tbbarang.Kode=tHPP.KodeBarang AND tHPP.HargaSatuan<>0 AND {InThisInvoice(table)}
        """,
        $"""
        UPDATE tbbarang, {LastCost(untilYesterday: false, forPrice: false, excludeThisInvoice, table)}
        SET tbbarang.HargaBeli_VI=IFNULL(tHPP.AvgHargaBeliK+tHPP.FBKK,0)*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/tHPP.KursMU
        WHERE tbbarang.Kode=tHPP.KodeBarang AND {InThisInvoice(table)}
        """,
        $"""
        UPDATE tbbarang,
          (SELECT itemPaket.KodeBarang, IFNULL(SUM(itemPaket.Qty*tbbarang.HargaBeli_VI/IF(itemPaket.Satuan=tbbarang.Satuan1,1,IF(itemPaket.Satuan=tbbarang.Satuan2,tbbarang.Qty2,IF(itemPaket.Satuan=tbbarang.Satuan3,(tbbarang.Qty2*tbbarang.Qty3),(tbbarang.Qty2*tbbarang.Qty3*tbbarang.Qty4))))),0) HPPK
             FROM tbbarang, (SELECT * FROM tbpaket WHERE KodeBarang IN (SELECT tbpaket.KodeBarang FROM tbpaket, {table}_item itemFB WHERE itemFB.NoForm=@noForm AND itemFB.KodeBarang=tbpaket.KodeItem)) itemPaket
            WHERE tbbarang.Kode=itemPaket.KodeItem GROUP BY itemPaket.KodeBarang) tbpaket
        SET tbbarang.HargaBeli_I=HPPK, tbbarang.HargaBeli_VI=HPPK
        WHERE tbbarang.Kode=tbpaket.KodeBarang
        """,
        $"""
        UPDATE tbqty
          INNER JOIN (SELECT KodeBarang, IFNULL(SUM(QtyAwal),0) TotQtyAwal FROM tbqty
                       WHERE KodeBarang=(SELECT tItem1.KodeBarang FROM {table}_item tItem1 WHERE tItem1.NoForm=@noForm AND tItem1.KodeBarang=tbqty.KodeBarang GROUP BY KodeBarang)
                       GROUP BY KodeBarang) t1
            ON tbqty.KodeBarang=t1.KodeBarang AND TotQtyAwal=0 AND tbqty.Init_HargaSatuan=0,
          tbbarang
        SET tbqty.Init_KodeMU=tbbarang.KodeMUHargaBeli,
            tbqty.Init_HargaSatuan=tbbarang.HargaBeli_I,
            tbqty.HPPK=fDiskon((fDiskon(tbbarang.HargaBeli_I, tbbarang.Diskon_Beli)-tbbarang.DiskonRp_Beli)/IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),TRUNCATE((SELECT TotalDiskon2/SubTotal*100 FROM {(table == Assembling || table == Consignment ? Invoice : table)} WHERE NoForm=@noForm),6)),
            tbqty.FBKK=0,
            {(table == Assembling ? "" : $"tbqty.KodePajak=(SELECT KodePajak FROM {table} WHERE NoForm=@noForm), tbqty.PersenPajak=(SELECT PersenPajak FROM {table} WHERE NoForm=@noForm),")}
            tbqty.AvgHargaBeliK=tbbarang.HargaBeli_NET/IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)
        WHERE tbbarang.Kode=tbqty.KodeBarang AND tbbarang.Kode IN (SELECT tItem1.KodeBarang FROM {table}_item tItem1 WHERE tItem1.NoForm=@noForm AND tItem1.KodeBarang=tbbarang.Kode)
        """,
    ];
}
