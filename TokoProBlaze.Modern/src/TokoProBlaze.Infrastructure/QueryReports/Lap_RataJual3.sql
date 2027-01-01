SELECT 
    tb0.QtyReadyK / NULLIF(tb0.QtyBagi1,0) AS QtyReady1,
    tb0.QtyTotalK / NULLIF(tb0.QtyBagi1,0) AS QtyTotal1,
    tb0.QtyRataK  / NULLIF(tb0.QtyBagi1,0) AS QtyRata1,

    IF(tb0.SatuanReorder1=tb0.Satuan1 AND tb0.QtyBagi1<>0, 
       tb0.QtyReorder1*tb0.QtyBagi1,
       IF(tb0.SatuanReorder1=tb0.Satuan2 AND tb0.QtyBagi2<>0, 
          tb0.QtyReorder1*tb0.QtyBagi2,
          IF(tb0.SatuanReorder1=tb0.Satuan3 AND tb0.QtyBagi3<>0, 
             tb0.QtyReorder1*tb0.QtyBagi3, 
             tb0.QtyReorder1
          )
       )
    ) AS QtyReorder1,

    tb0.*,
    '0' AS bCek,
    '' AS QtyPesan,

    QTY_FORMAT(tb0.KodeBarang,tb0.QtyUtamaK,NULL,' ',',') AS QtyUtama,
    QTY_FORMAT(tb0.KodeBarang,tb0.QtyReadyK,NULL,' ',',') AS QtyReady,
    QTY_FORMAT(tb0.KodeBarang,tb0.QtyTotalK,NULL,' ',',') AS QtyTotal,
    QTY_FORMAT(tb0.KodeBarang,tb0.QtyRataK,NULL,' ',',') AS QtyRata,

    IF(IFNULL(tbPB.QtyPendingK,0)<>0,
       QTY_FORMAT(tb0.KodeBarang,tbPB.QtyPendingK,NULL,' ',','),'') AS PBPend,

    IF(IFNULL(tbPJ.QtyPendingK,0)<>0,
       QTY_FORMAT(tb0.KodeBarang,tbPJ.QtyPendingK,NULL,' ',','),'') AS PJPend,

    IF(IFNULL(tbPB.QtyPendingK,0)-IFNULL(tbPJ.QtyPendingK,0)<>0,
       QTY_FORMAT(
           tb0.KodeBarang,
           IFNULL(tbPB.QtyPendingK,0)-IFNULL(tbPJ.QtyPendingK,0),
           NULL,' ',','),'') AS PBPJPend,

    IFNULL(tbPB.QtyPendingK,0) AS PBPendK,
    IFNULL(tbPJ.QtyPendingK,0) AS PJPendK,
    IFNULL(tbPB.QtyPendingK,0)-IFNULL(tbPJ.QtyPendingK,0) AS PBPJPendK

FROM
(
    SELECT 
        tbbarang.Kode AS KodeBarang,
        tbbarang.Nama AS NamaBarang,
        tbbarang.*,

        tbpemasok.Nama AS NamaPemasok,

        lastFB.KodePemasok AS LastFB_KodePemasok,
        lastFB.NamaPemasok AS LastFB_NamaPemasok,

        qtyReady.QtyReady AS QtyReadyK,
        qtyReady.QtyTotal AS QtyTotalK,

        tbbarang.QtyReorder_Qty AS QtyReorder1,
        tbbarang.QtyReorder_Satuan AS SatuanReorder1,

        qtyUtama.QtyReady AS QtyUtamaK,

        tbbarang.Add1 AS Brg_Add1,
        tbbarang.Add2 AS Brg_Add2,
        tbbarang.Add3 AS Brg_Add3,
        tbbarang.Add4 AS Brg_Add4,
        tbbarang.Add5 AS Brg_Add5,

        IF(
            tbbarang.KodeTipeBarang='BRG',
            QTY_FORMAT(
                tbbarang.Kode,
                tbbarang.QtyMin_Qty,
                tbbarang.QtyMin_Satuan,
                ' ', ','
            ),
            '---'
        ) AS QtyMin,

        IF(
            tbbarang.KodeTipeBarang='BRG',
            QTY_FORMAT(
                tbbarang.Kode,
                tbbarang.QtyReorder_Qty,
                tbbarang.QtyReorder_Satuan,
                ' ', ','
            ),
            '---'
        ) AS QtyReorder,

        IFNULL(qtyRata.QtyRataK,0) AS QtyRataK

    FROM tbbarang

    LEFT JOIN tbpemasok
        ON tbpemasok.Kode=tbbarang.KodePemasok


    /* ==========================================================
       PEMASOK PEMBELIAN TERAKHIR
       ========================================================== */
    LEFT JOIN
    (
        SELECT 
            lastKey.KodeBarang,
            fb.KodePemasok,
            p.Nama AS NamaPemasok

        FROM
        (
            SELECT 
                lastDate.KodeBarang,
                MAX(fb2.NoForm) AS NoForm

            FROM
            (
                SELECT 
                    i1.KodeBarang,
                    MAX(fb1.TglForm) AS TglForm

                FROM tbfakturbeli_item i1

                INNER JOIN tbfakturbeli fb1
                    ON fb1.NoForm=i1.NoForm

                GROUP BY i1.KodeBarang
            ) lastDate

            INNER JOIN tbfakturbeli_item i2
                ON i2.KodeBarang=lastDate.KodeBarang

            INNER JOIN tbfakturbeli fb2
                ON fb2.NoForm=i2.NoForm
               AND fb2.TglForm=lastDate.TglForm

            GROUP BY lastDate.KodeBarang
        ) lastKey

        INNER JOIN tbfakturbeli fb
            ON fb.NoForm=lastKey.NoForm

        LEFT JOIN tbpemasok p
            ON p.Kode=fb.KodePemasok

    ) lastFB
        ON lastFB.KodeBarang=tbbarang.Kode


    /* ==========================================================
       STOCK CABANG
       ========================================================== */
    LEFT JOIN
    (
        SELECT 
            tbqty.KodeBarang,

            IFNULL(
                SUM(
                    IF(tbgudang.bTidakReady='1',
                       0,
                       tbqty.QtyReady)
                ),0
            ) AS QtyReady,

            IFNULL(SUM(tbqty.Qty),0) AS QtyTotal

        FROM tbqty

        INNER JOIN tbgudang
            ON tbgudang.Kode=tbqty.KodeGudang

        WHERE 1=1
        #CABANG_GUDANG#

        GROUP BY tbqty.KodeBarang

    ) qtyReady
        ON qtyReady.KodeBarang=tbbarang.Kode


    /* ==========================================================
       STOCK GUDANG UTAMA
       ========================================================== */
    LEFT JOIN
    (
        SELECT 
            tbqty.KodeBarang,
            IFNULL(SUM(tbqty.QtyReady),0) AS QtyReady,
            IFNULL(SUM(tbqty.Qty),0) AS QtyTotal

        FROM tbqty

        INNER JOIN tbumum
            ON tbumum.KodeGudang=tbqty.KodeGudang

        GROUP BY tbqty.KodeBarang

    ) qtyUtama
        ON qtyUtama.KodeBarang=tbbarang.Kode


    /* ==========================================================
       RATA-RATA PENJUALAN 90 HARI

       Dulu:
       2 correlated subquery untuk SETIAP tbbarang.

       Sekarang:
       scan FJ sekali + retur sekali, aggregate per barang.
       ========================================================== */
    LEFT JOIN
    (
        SELECT 
            q.KodeBarang,
            SUM(q.QtyK) / 3 AS QtyRataK

        FROM
        (
            SELECT 
                tbitem.KodeBarang,
                SUM(tbitem.QtyK) AS QtyK

            FROM tbfakturjual tbt

            INNER JOIN tbfakturjual_item tbitem
                ON tbitem.NoForm=tbt.NoForm

            WHERE tbt.TipeForm='FJ'
              AND tbt.TglForm<='#TGLDARI#'
              AND tbt.TglForm>=DATE_SUB('#TGLDARI#', INTERVAL 90 DAY)
              AND tbitem.KodePaket IS NULL

            #CABANG#

            GROUP BY tbitem.KodeBarang


            UNION ALL


            SELECT 
                tbitem.KodeBarang,
                -SUM(tbitem.QtyK) AS QtyK

            FROM tbreturjual tbt

            INNER JOIN tbreturjual_item tbitem
                ON tbitem.NoForm=tbt.NoForm

            WHERE tbt.KB_Teretur IS NULL
              AND tbt.TglForm<='#TGLDARI#'
              AND tbt.TglForm>=DATE_SUB('#TGLDARI#', INTERVAL 90 DAY)
              AND tbitem.KodePaket IS NULL

            #CABANG#

            GROUP BY tbitem.KodeBarang

        ) q

        GROUP BY q.KodeBarang

    ) qtyRata
        ON qtyRata.KodeBarang=tbbarang.Kode

) tb0


/* ==============================================================
   PENDING PEMBELIAN
   ============================================================== */
LEFT JOIN
(
    SELECT 
        x.KodeBarang,
        SUM(x.QtyPendingK) AS QtyPendingK

    FROM
    (
        /* PO belum diproses */
        SELECT 
            tbitem.KodeBarang,
            SUM(tbitem.QtyK-tbitem.QtyTerprosesK) AS QtyPendingK

        FROM tbpesanbeli tbt

        INNER JOIN tbpesanbeli_item tbitem
            ON tbitem.NoForm=tbt.NoForm

        WHERE tbitem.QtyK>tbitem.QtyTerprosesK
          AND tbt.Status<>'P'
          AND tbt.Status<>'C'
          AND tbt.Status NOT LIKE 'X%'

        #CABANG#

        GROUP BY tbitem.KodeBarang


        UNION ALL


        /* Faktur beli masih dalam pengiriman */
        SELECT 
            tbitem.KodeBarang,
            SUM(tbitem.QtyK-tbitem.QtyTerimaK) AS QtyPendingK

        FROM tbfakturbeli tbt

        INNER JOIN tbfakturbeli_item tbitem
            ON tbitem.NoForm=tbt.NoForm

        WHERE tbitem.QtyK>tbitem.QtyTerimaK
          AND tbt.TipeKirim='L'
          AND tbt.StatusKirim<>'P'
          AND tbt.TipeKirim NOT LIKE 'X%'

        #CABANG#

        GROUP BY tbitem.KodeBarang

    ) x

    GROUP BY x.KodeBarang

) tbPB
    ON tbPB.KodeBarang=tb0.KodeBarang


/* ==============================================================
   PENDING PENJUALAN
   ============================================================== */
LEFT JOIN
(
    SELECT 
        tbitem.KodeBarang,
        SUM(tbitem.QtyK-tbitem.QtyTerprosesK) AS QtyPendingK

    FROM tbpesanjual tbt

    INNER JOIN tbpesanjual_item tbitem
        ON tbitem.NoForm=tbt.NoForm

    WHERE tbitem.QtyK>tbitem.QtyTerprosesK
      AND tbt.Status<>'P'
      AND tbt.Status<>'C'
      AND tbt.Status NOT LIKE 'X%'

    #CABANG#

    GROUP BY tbitem.KodeBarang

) tbPJ
    ON tbPJ.KodeBarang=tb0.KodeBarang;