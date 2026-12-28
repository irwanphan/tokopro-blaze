' Disalin dari Program Kecil/_key/Module/clsKSP (2026-02-24). Rumus tidak diubah.
'Imports Microsoft.Win32

Public Class clsKSP
    Public QTYPemisahDecimal As String = vbNullString
    Public MataUang As String = vbNullString
    Public KodeGudang As String = vbNullString
    Public KodeAkunBG As String = vbNullString
    Public KodeAkunLRKurs As String = vbNullString
    Public KodeAkunLRPembulatan As String = vbNullString
    Public KodeAkunCN As String = vbNullString
    Public KodeAkunDN As String = vbNullString
    Public KodeAkunBarangKonsinyasiKePelanggan As String = vbNullString
    Public KodeAkunBarangKonsinyasiDariPemasok As String = vbNullString
    Public KodeAkunPurchaseOnShipping As String = vbNullString
    Public KodeAkunPendapatanKirim As String = vbNullString
    Public KodeAkunBiayaKirim As String = vbNullString
    Public KodeAkunDPPelanggan As String = vbNullString
    Public KodeAkunDPPemasok As String = vbNullString
    Public KodeAkunOverpayPemasok As String = vbNullString
    Public KodeAkunOverpayPelanggan As String = vbNullString
    Public KodeAkunPiutangTemp As String = vbNullString
    Public KodeAkunHutangTemp As String = vbNullString
    Public KodeAkunPendapatanTemp As String = vbNullString
    Public KodeAkunDiskonPenjualan As String = vbNullString
    Public KodeAkunDiskonPembelian As String = vbNullString
    Public KodeAkunHPP As String = vbNullString
    Public KodeAkunPendapatanServis As String = vbNullString
    Public KodeAkunPendapatanVisitServis As String = vbNullString
    Public KodeAkunPendapatanParts As String = vbNullString
    Public KodeAkunBiayaServis As String = vbNullString
    Public KodeAkunHutangBiayaAssembling As String = vbNullString
    Public KodeAkunDiskonLunasPiutang As String = vbNullString
    Public KodeAkunDiskonLunasHutang As String = vbNullString
    Public KodeAkunHistoricalBalance As String = vbNullString
    Public KodeAkunPPNDipungutBendaharawan As String = vbNullString
    Public KodeAkunPPNDibebaskan As String = vbNullString
    Public KodeAkunPoinTukarBarang As String = vbNullString
    Public KodeAkunMutasiGudang As String = vbNullString
    Public sIpServer As String = vbNullString
    Public sPort As String = vbNullString
    Public sUsername As String = vbNullString
    Public sPassword As String = vbNullString
    Public sDatabase As String = vbNullString
    Private isDaftar As Boolean = False
    Private isCekRegistrasi As Boolean = False
    Public isUnlimited As Boolean = False
    Public KalkulasiHPP_bStokMinusJadiNol As Boolean = False
    Public bHPPFBK As Boolean = True
    Public bFJLTidakKurangiQtyReady As Boolean = False
    Public bPakaiCabang As Boolean = False
    Public PindahDB_Dari As String = vbNullString
    Public dtStartingPeriode As Date
    Public bHitungHPPAbaikanHargaBeliNol As Boolean = False

    'Indomina / CAN : FB, M, LJ
    Public bPAKAIAPPROVAL As Boolean = False

    '-----------------------------------------------------------------------------------------
    'Sistem hutang ongkir yg dipakai APM (TB > FB > LB) ---> tbUser.HakAkses=|ONGKIR=KodeAkun|
    'TB posting GL kosong, dihapus
    'FB posting GL kosong, dihapus
    'LB posting HUTANGONGKIR
    Public HUTANGONGKIR As String = vbNullString
    '-----------------------------------------------------------------------------------------

    ' Registrasi desktop ditunda untuk versi web (keputusan pemilik produk, 2026-12-28).
    Public Sub New()
        isDaftar = True
        isCekRegistrasi = True
    End Sub

    Public Function QTY_CALC(ByVal pTabel As String, ByVal pNoForm As String) As String
        Dim sTmp As String = vbNullString
        If LCase(pTabel) = "tbmutasigudang" Then
            If bPAKAIAPPROVAL Then
                sTmp = "UPDATE tbqty, (SELECT tbt.KodeGudangDari, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm AND tbt.IDApproval IS NOT NULL GROUP BY tbitem.KodeBarang) t1 " & _
                       "SET tbqty.Qty=tbqty.Qty-t1.QtyT, " & _
                       "    tbqty.QtyReady=tbqty.QtyReady-t1.QtyR " & _
                       "WHERE tbqty.KodeGudang=t1.KodeGudangDari " & _
                       "  AND tbqty.KodeBarang=t1.KodeBarang;"
                sTmp = sTmp & "UPDATE tbqty, (SELECT tbt.KodeGudangTuju, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm AND tbt.IDApproval IS NOT NULL GROUP BY tbitem.KodeBarang) t1 " & _
                              "SET tbqty.Qty=tbqty.Qty+t1.QtyT, " & _
                              "    tbqty.QtyReady=tbqty.QtyReady+t1.QtyR " & _
                              "WHERE tbqty.KodeGudang=t1.KodeGudangTuju " & _
                              "  AND tbqty.KodeBarang=t1.KodeBarang;"
            Else
                sTmp = "UPDATE tbqty, (SELECT tbt.KodeGudangDari, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm GROUP BY tbitem.KodeBarang) t1 " & _
                       "SET tbqty.Qty=tbqty.Qty-t1.QtyT, " & _
                       "    tbqty.QtyReady=tbqty.QtyReady-t1.QtyR " & _
                       "WHERE tbqty.KodeGudang=t1.KodeGudangDari " & _
                       "  AND tbqty.KodeBarang=t1.KodeBarang;"
                sTmp = sTmp & "UPDATE tbqty, (SELECT tbt.KodeGudangTuju, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm GROUP BY tbitem.KodeBarang) t1 " & _
                              "SET tbqty.Qty=tbqty.Qty+t1.QtyT, " & _
                              "    tbqty.QtyReady=tbqty.QtyReady+t1.QtyR " & _
                              "WHERE tbqty.KodeGudang=t1.KodeGudangTuju " & _
                              "  AND tbqty.KodeBarang=t1.KodeBarang;"
            End If
        ElseIf LCase(pTabel) = "tbkoreksistok" Then
            sTmp = "UPDATE tbqty, (SELECT tbt.KodeGudang, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM tbkoreksistok tbt, tbkoreksistok_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm GROUP BY tbitem.KodeBarang) t1 " & _
                   "SET tbqty.Qty=tbqty.Qty+t1.QtyT, " & _
                   "    tbqty.QtyReady=tbqty.QtyReady+t1.QtyR " & _
                   "WHERE tbqty.KodeGudang=t1.KodeGudang " & _
                   "  AND tbqty.KodeBarang=t1.KodeBarang;"
        ElseIf LCase(pTabel) = "tbtukarpoin" Then
            sTmp = "UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM " & pTabel & " WHERE NoForm='" & Valid(pNoForm) & "' GROUP BY KodeGudang, KodeBarang) t1 " & _
                   "SET tbqty.Qty=tbqty.Qty+t1.QtyT, " & _
                   "    tbqty.QtyReady=tbqty.QtyReady+t1.QtyR " & _
                   "WHERE tbqty.KodeGudang=t1.KodeGudang " & _
                   "  AND tbqty.KodeBarang=t1.KodeBarang;"
        Else
            If bPAKAIAPPROVAL And (pTabel = "tbfakturbeli" Or pTabel = "tbterimabarang") Then
                sTmp = "UPDATE tbqty, (SELECT tbitem.KodeGudang, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM " & pTabel & " tbt, " & pTabel & "_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm AND tbt.IDApproval IS NOT NULL GROUP BY tbitem.KodeGudang, tbitem.KodeBarang) t1 " & _
                       "SET tbqty.Qty=tbqty.Qty+t1.QtyT, " & _
                       "    tbqty.QtyReady=tbqty.QtyReady+t1.QtyR " & _
                       "WHERE tbqty.KodeGudang=t1.KodeGudang " & _
                       "  AND tbqty.KodeBarang=t1.KodeBarang;"
            Else
                sTmp = "UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM " & pTabel & "_item WHERE NoForm='" & Valid(pNoForm) & "' GROUP BY KodeGudang, KodeBarang) t1 " & _
                       "SET tbqty.Qty=tbqty.Qty+t1.QtyT, " & _
                       "    tbqty.QtyReady=tbqty.QtyReady+t1.QtyR " & _
                       "WHERE tbqty.KodeGudang=t1.KodeGudang " & _
                       "  AND tbqty.KodeBarang=t1.KodeBarang;"
            End If
        End If

        Return sTmp
    End Function
    Public Function QTY_RETURN(ByVal pTabel As String, ByVal pNoForm As String) As String
        Dim sTmp As String = vbNullString
        If LCase(pTabel) = "tbmutasigudang" Then
            If bPAKAIAPPROVAL Then
                sTmp = "UPDATE tbqty, (SELECT tbt.KodeGudangDari, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm AND tbt.IDApproval IS NOT NULL GROUP BY tbitem.KodeBarang) t1 " & _
                       "SET tbqty.Qty=tbqty.Qty+t1.QtyT, " & _
                       "    tbqty.QtyReady=tbqty.QtyReady+t1.QtyR " & _
                       "WHERE tbqty.KodeGudang=t1.KodeGudangDari " & _
                       "  AND tbqty.KodeBarang=t1.KodeBarang;"
                sTmp = sTmp & "UPDATE tbqty, (SELECT tbt.KodeGudangTuju, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm AND tbt.IDApproval IS NOT NULL GROUP BY tbitem.KodeBarang) t1 " & _
                              "SET tbqty.Qty=tbqty.Qty-t1.QtyT, " & _
                              "    tbqty.QtyReady=tbqty.QtyReady-t1.QtyR " & _
                              "WHERE tbqty.KodeGudang=t1.KodeGudangTuju " & _
                              "  AND tbqty.KodeBarang=t1.KodeBarang;"
            Else
                sTmp = "UPDATE tbqty, (SELECT tbt.KodeGudangDari, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm GROUP BY tbitem.KodeBarang) t1 " & _
                       "SET tbqty.Qty=tbqty.Qty+t1.QtyT, " & _
                       "    tbqty.QtyReady=tbqty.QtyReady+t1.QtyR " & _
                       "WHERE tbqty.KodeGudang=t1.KodeGudangDari " & _
                       "  AND tbqty.KodeBarang=t1.KodeBarang;"
                sTmp = sTmp & "UPDATE tbqty, (SELECT tbt.KodeGudangTuju, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM tbmutasigudang tbt, tbmutasigudang_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm GROUP BY tbitem.KodeBarang) t1 " & _
                              "SET tbqty.Qty=tbqty.Qty-t1.QtyT, " & _
                              "    tbqty.QtyReady=tbqty.QtyReady-t1.QtyR " & _
                              "WHERE tbqty.KodeGudang=t1.KodeGudangTuju " & _
                              "  AND tbqty.KodeBarang=t1.KodeBarang;"
            End If
        ElseIf LCase(pTabel) = "tbkoreksistok" Then
            sTmp = "UPDATE tbqty, (SELECT tbt.KodeGudang, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM tbkoreksistok tbt, tbkoreksistok_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm GROUP BY tbitem.KodeBarang) t1 " & _
                   "SET tbqty.Qty=tbqty.Qty-t1.QtyT, " & _
                   "    tbqty.QtyReady=tbqty.QtyReady-t1.QtyR " & _
                   "WHERE tbqty.KodeGudang=t1.KodeGudang " & _
                   "  AND tbqty.KodeBarang=t1.KodeBarang;"
        ElseIf LCase(pTabel) = "tbtukarpoin" Then
            sTmp = "UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM " & pTabel & " WHERE NoForm='" & Valid(pNoForm) & "' GROUP BY KodeGudang, KodeBarang) t1 " & _
                   "SET tbqty.Qty=tbqty.Qty-t1.QtyT, " & _
                   "    tbqty.QtyReady=tbqty.QtyReady-t1.QtyR " & _
                   "WHERE tbqty.KodeGudang=t1.KodeGudang " & _
                   "  AND tbqty.KodeBarang=t1.KodeBarang;"
        Else
            If bPAKAIAPPROVAL And (pTabel = "tbfakturbeli" Or pTabel = "tbterimabarang") Then
                sTmp = "UPDATE tbqty, (SELECT tbitem.KodeGudang, tbitem.KodeBarang, IFNULL(SUM(tbitem.QtyT),0) QtyT, IFNULL(SUM(tbitem.QtyR),0) QtyR FROM " & pTabel & " tbt, " & pTabel & "_item tbitem WHERE tbt.NoForm='" & Valid(pNoForm) & "' AND tbt.NoForm=tbitem.NoForm AND tbt.IDApproval IS NOT NULL GROUP BY tbitem.KodeGudang, tbitem.KodeBarang) t1 " & _
                       "SET tbqty.Qty=tbqty.Qty-t1.QtyT, " & _
                       "    tbqty.QtyReady=tbqty.QtyReady-t1.QtyR " & _
                       "WHERE tbqty.KodeGudang=t1.KodeGudang " & _
                       "  AND tbqty.KodeBarang=t1.KodeBarang;"
            Else
                sTmp = "UPDATE tbqty, (SELECT KodeGudang, KodeBarang, IFNULL(SUM(QtyT),0) QtyT, IFNULL(SUM(QtyR),0) QtyR FROM " & pTabel & "_item WHERE NoForm='" & Valid(pNoForm) & "' GROUP BY KodeGudang, KodeBarang) t1 " & _
                       "SET tbqty.Qty=tbqty.Qty-t1.QtyT, " & _
                       "    tbqty.QtyReady=tbqty.QtyReady-t1.QtyR " & _
                       "WHERE tbqty.KodeGudang=t1.KodeGudang " & _
                       "  AND tbqty.KodeBarang=t1.KodeBarang;"
            End If
        End If

        Return sTmp
    End Function


    Public Function tHPP(ByVal pTgl As Date, Optional ByVal pWHEREKodeBarang As String = vbNullString, Optional ByVal pOperator As String = "", Optional ByVal pExTipeForm As String = vbNullString, Optional ByVal pExNoForm As String = "", Optional ByVal bNOTQueryPriceDrop As Boolean = False, Optional ByVal bExclTBforUpdateHrgBeli As Boolean = False, Optional ByVal bExclJumlahHargaNol As Boolean = False) As String
        Dim sTgl As String = vbNullString
        If pTgl = DateSerial(9999, 12, 31) Then
        Else
            sTgl = " AND t1.TglForm" & IIf(pOperator <> vbNullString, pOperator, "<=") & "'" & cDateDB(pTgl) & "' "
        End If
        sTgl = sTgl & " AND t1.TglForm>='" & cDateDB(dtStartingPeriode) & "' "

        If pExNoForm <> vbNullString Then
            pExNoForm = " AND t1.NoForm<>'" & pExNoForm & "'"
        End If
        Dim pWHERE2 As String = vbNullString
        If Mid(pWHEREKodeBarang, 1, 7) = "(SELECT" Then
            pWHEREKodeBarang = ", " & pWHEREKodeBarang & " t999 "
            pWHERE2 = " AND t2.KodeBarang=t999.KodeBarang "
        ElseIf Mid(pWHEREKodeBarang, 1, 11) = "KodeBarang=" Then
            'NB, R, K ---> pWHEREKodeBarang="KodeBarang=...
            pWHERE2 = " AND " & pWHEREKodeBarang
            pWHEREKodeBarang = vbNullString
        End If
        'Return "(SELECT * FROM (" & _
        '           "SELECT * FROM (" & _
        '              "(SELECT CONCAT('0','') NoForm, CAST('2000-01-01' AS DATE) TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t2.Init_KodeMU KodeMU, t2.Init_Kurs KursMU, t2.Init_Satuan1 Satuan, t2.Init_HargaSatuan HargaSatuan, '' Diskon, 0 DiskonRp FROM tbqty t2 " & pWHEREKodeBarang & " WHERE t2.KodeGudang='" & Valid(KodeGudang) & "' " & pWHERE2 & ") " & _
        '              "UNION ALL " & _
        '              "(SELECT CONCAT('9',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp FROM tbfakturbeli t1, tbfakturbeli_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='FB' " & sTgl & " AND (t1.TipeKirim='I' OR t1.TipeKirim='A') " & IIf(bExclTBforUpdateHrgBeli, vbNullString, " AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL) ") & IIf(pExTipeForm = "FB", pExNoForm, "") & " " & pWHERE2 & ") " & _
        '              IIf(bExclTBforUpdateHrgBeli, vbNullString, _
        '                  "UNION ALL " & _
        '                  "(SELECT CONCAT('8',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp FROM tbterimabarang t1, tbterimabarang_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm " & sTgl & " " & IIf(pExTipeForm = "TB", pExNoForm, "") & " " & pWHERE2 & ") ") & _
        '              " UNION ALL " & _
        '              "(SELECT CONCAT('7',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, '" & Valid(MataUang) & "' KodeMU, 1 KursMU, t2.SatuanIN, t2.HargaSatuan, '' Diskon, 0 DiskonRp FROM tbrepacking t1, tbrepacking_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm " & sTgl & " AND t2.QtyR>0 " & IIf(pExTipeForm = "R", pExNoForm, "") & " " & pWHERE2 & ") " & _
        '              "UNION ALL " & _
        '              "(SELECT CONCAT('6',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp FROM tbkonsinyasi t1, tbkonsinyasi_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm " & sTgl & " AND t1.TipeKonsinyasi='S' " & IIf(pExTipeForm = "KN", pExNoForm, "") & " " & pWHERE2 & ") " & _
        '              IIf(bNOTQueryPriceDrop, "", "UNION ALL (SELECT CONCAT('1','') NoForm, t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp FROM tbfakturbeli t1, tbfakturbeli_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='DN' AND t1.TipePilih='PD' " & sTgl & " " & IIf(pExTipeForm = "DN", pExNoForm, "") & " " & pWHERE2 & ") ") & _
        '           ") hpp0 " & _
        '           "ORDER BY TglForm DESC, NoForm DESC) hpp1 " & _
        '        "GROUP BY KodeBarang) tHPP "

        Dim sL As String = "(SELECT * " & _
                            "FROM " & _
                            "(SELECT hpp2.*, IFNULL(PD_QtyK,0) PD_QtyK, IFNULL(PD_JumlahHargaNET,0) PD_JumlahHargaNET, IFNULL(PD_JumlahFBK,0) PD_JumlahFBK " & _
                             "FROM " & _
                              "(SELECT * FROM (" & _
                               "SELECT * FROM (" & _
                                  "(SELECT '' TipeForm, CONCAT('0','') NoForm, CAST('2000-01-01' AS DATE) TglForm, t2.KodeBarang, t2.Init_JumlahHarga JumlahHargaNET, 0 JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t2.Init_KodeMU KodeMU, t2.Init_Kurs KursMU, t2.QtyAwal QtyK, t2.Init_Satuan1 Satuan, t2.Init_HargaSatuan HargaSatuan, '' Diskon, 0 DiskonRp FROM tbqty t2 " & pWHEREKodeBarang & " WHERE t2.KodeGudang='" & Valid(KodeGudang) & "' " & pWHERE2 & ") " & _
                                  "UNION ALL " & _
                                  "(SELECT 'FB' TipeForm, CONCAT('9',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaNET, t2.JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.QtyK, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp FROM tbfakturbeli t1, tbfakturbeli_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='FB' #APPROVAL# " & sTgl & " AND (t1.TipeKirim='I' OR t1.TipeKirim='A') " & IIf(bExclTBforUpdateHrgBeli, " AND (t2.KN_Terproses IS NULL) ", " AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL) ") & IIf(bExclJumlahHargaNol, " AND JumlahHarga<>0 ", "") & IIf(pExTipeForm = "FB", pExNoForm, "") & " " & pWHERE2 & ") " & _
                                  "UNION ALL " & _
                                  "(SELECT 'TB' TipeForm, CONCAT('8',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaNET, t2.JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.QtyK, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp FROM tbterimabarang t1, tbterimabarang_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm #APPROVAL# " & sTgl & " " & IIf(pExTipeForm = "TB", pExNoForm, "") & IIf(bExclJumlahHargaNol, " AND JumlahHarga<>0 ", "") & pWHERE2 & ") " & _
                                  "UNION ALL " & _
                                  "(SELECT 'R' TipeForm, CONCAT('7',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaVI JumlahHargaNET, 0 JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, '" & Valid(MataUang) & "' KodeMU, 1 KursMU, t2.QtyK, t2.SatuanIN, t2.HargaSatuan, '' Diskon, 0 DiskonRp FROM tbrepacking t1, tbrepacking_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm " & sTgl & " AND t2.QtyR>0 " & IIf(pExTipeForm = "R", pExNoForm, "") & " " & pWHERE2 & ") " & _
                                  "UNION ALL " & _
                                  "(SELECT 'KN' TipeForm, CONCAT('6',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaNET, 0 JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.QtyK, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp FROM tbkonsinyasi t1, tbkonsinyasi_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm " & sTgl & " AND t1.TipeKonsinyasi='S' " & IIf(pExTipeForm = "KN", pExNoForm, "") & " " & pWHERE2 & ") " & _
                                  IIf(bNOTQueryPriceDrop, "", "UNION ALL (SELECT 'DN' TipeForm, CONCAT('1','') NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaNET, t2.JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.QtyK, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp FROM tbfakturbeli t1, tbfakturbeli_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='DN' AND t1.TipePilih='PD' " & sTgl & " " & IIf(pExTipeForm = "DN", pExNoForm, "") & " " & pWHERE2 & ") ") & _
                                ") hpp0 " & _
                                "ORDER BY TglForm DESC, NoForm DESC) hpp1 " & _
                             "GROUP BY KodeBarang) hpp2 LEFT JOIN (SELECT * FROM (SELECT tbPD.NoForm PD_NoForm, tbPD.TglForm PD_TglForm, itemPD.KodeBarang, itemPD.QtyK PD_QtyK, itemPD.JumlahHargaNET PD_JumlahHargaNET, itemPD.JumlahFBK PD_JumlahFBK FROM tbfakturbeli tbPD, tbfakturbeli_item itemPD WHERE tbPD.NoForm=itemPD.NoForm AND tbPD.TipeForm='DN' ORDER BY tbPD.TglForm DESC, tbPD.NoForm DESC) tbPD GROUP BY KodeBarang ASC) tbPriceDrop ON hpp2.TipeForm='FB' AND tbPriceDrop.PD_TglForm>=hpp2.TglForm AND tbPriceDrop.KodeBarang=hpp2.KodeBarang) tHPP0) " & _
                           "tHPP "
        If bPAKAIAPPROVAL Then
            sL = Replace(sL, "#APPROVAL#", " AND IDApproval IS NOT NULL ")
        Else
            sL = Replace(sL, "#APPROVAL#", "")
        End If
        Return sL

        'bNOTQueryPriceDrop:
        'FALSE = digunakan oleh PostingGL untuk mendapatkan HPP terakhir ---> DN juga memegang info HPP terakhir
        'TRUE = digunakan oleh UpdateHargaBeli, di mana Harga Satuan jangan dibaca dari DN yang merupakan potongan harga
    End Function
    'Public Function tPD(ByVal pTgl As Date, Optional ByVal pWHEREKodeBarang As String = vbNullString, Optional ByVal pOperator As String = "", Optional ByVal pExTipeForm As String = vbNullString, Optional ByVal pExNoForm As String = "", Optional ByVal bNOTQueryPriceDrop As Boolean = False, Optional ByVal bExclTBforUpdateHrgBeli As Boolean = False, Optional ByVal bExclJumlahHargaNol As Boolean = False) As String
    '    Dim sTgl As String = vbNullString
    '    If pTgl = DateSerial(9999, 12, 31) Then
    '    Else
    '        sTgl = " AND t1.TglForm>='" & cDateDB(pTgl) & "' "
    '    End If
    '    Dim pWHERE2 As String = vbNullString
    '    If Mid(pWHEREKodeBarang, 1, 7) = "(SELECT" Then
    '        pWHEREKodeBarang = ", " & pWHEREKodeBarang & " t999 "
    '        pWHERE2 = " AND t2.KodeBarang=t999.KodeBarang "
    '    ElseIf Mid(pWHEREKodeBarang, 1, 11) = "KodeBarang=" Then
    '        'NB, R, K ---> pWHEREKodeBarang="KodeBarang=...
    '        pWHERE2 = " AND " & pWHEREKodeBarang
    '        pWHEREKodeBarang = vbNullString
    '    End If
    '    'Return "(SELECT * FROM (" & _
    '    '           "SELECT * FROM (" & _
    '    '              "(SELECT t1.NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaNET, t2.JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.QtyK, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp FROM tbfakturbeli t1, tbfakturbeli_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='DN' AND t1.TipePilih='PD' " & sTgl & " " & " " & pWHERE2 & ") " & _
    '    '           ") hpp0 " & _
    '    '           "ORDER BY TglForm DESC, NoForm DESC) hpp1 " & _
    '    '        "GROUP BY KodeBarang) tPD "
    '    Return "(SELECT * FROM (" & _
    '               "SELECT * FROM (" & _
    '                  "(SELECT CONCAT('9',t1.NoForm) NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaNET, t2.JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.QtyK, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp FROM tbfakturbeli t1, tbfakturbeli_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='FB' " & sTgl & " AND (t1.TipeKirim='I' OR t1.TipeKirim='A') " & IIf(bExclTBforUpdateHrgBeli, vbNullString, " AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL) ") & IIf(bExclJumlahHargaNol, " AND JumlahHarga<>0 ", "") & IIf(pExTipeForm = "FB", pExNoForm, "") & " " & pWHERE2 & ") " & _
    '                  "(SELECT t1.NoForm, t1.TglForm, t2.KodeBarang, t2.JumlahHargaNET, t2.JumlahFBK, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK, t1.KodeMU, t1.KursMU, t2.QtyK, t2.Satuan, t2.HargaSatuan, t2.Diskon, t2.DiskonRp FROM tbfakturbeli t1, tbfakturbeli_item t2 " & pWHEREKodeBarang & " WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='DN' AND t1.TipePilih='PD' " & sTgl & " " & " " & pWHERE2 & ") " & _
    '               ") hpp0 " & _
    '               "ORDER BY TglForm DESC, NoForm DESC) hpp1 " & _
    '            "GROUP BY KodeBarang) tPD "
    'End Function
    Public Function UpdateHargaBeli(ByVal pTabel As String, ByVal pNoForm As String, Optional ByVal pExTipeForm As String = vbNullString, Optional ByVal pExNoForm As String = vbNullString)
        Dim res As String = vbNullString
        If pTabel = "_PRICEDROP_" Then pTabel = "tbfakturbeli"

        '
        If bPAKAIAPPROVAL Then
            If pTabel = "tbfakturbeli" Or pTabel = "tbterimabarang" Then
                Dim DB As New clsDB
                Dim tbl As New DataTable
                tbl = DB.ExecuteQuery("SELECT NoForm FROM " & pTabel & " WHERE NoForm='" & Valid(pNoForm) & "' AND IDApproval IS NOT NULL")
                If tbl Is Nothing Then
                Else
                    If tbl.Rows.Count = 0 Then
                        Return vbNullString
                    End If
                End If
            End If
        End If

        res = res & "UPDATE tbbarang, " & tHPP(DateSerial(9999, 12, 31), pWHEREKodeBarang:="(SELECT KodeBarang FROM " & pTabel & "_item WHERE NoForm='" & Valid(pNoForm) & "')", pExTipeForm:=pExTipeForm, pExNoForm:=pExNoForm, bNOTQueryPriceDrop:=True, bExclTBforUpdateHrgBeli:=True, bExclJumlahHargaNol:=True) & " " & _
                    "SET tbbarang.KodeMUHargaBeli=tHPP.KodeMU, " & _
                        "tbbarang.HargaBeli_I=IF(tHPP.Satuan=tbbarang.Satuan4,tHPP.HargaSatuan*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),IF(tHPP.Satuan=tbbarang.Satuan3,tHPP.HargaSatuan*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),IF(tHPP.Satuan=tbbarang.Satuan2,tHPP.HargaSatuan*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),tHPP.HargaSatuan))), " & _
                        "tbbarang.Diskon_Beli=tHPP.Diskon, " & _
                        "tbbarang.DiskonRp_Beli=IF(tHPP.Diskon='',IF(tHPP.Satuan=tbbarang.Satuan4,tHPP.DiskonRp*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),IF(tHPP.Satuan=tbbarang.Satuan3,tHPP.DiskonRp*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),IF(tHPP.Satuan=tbbarang.Satuan2,tHPP.DiskonRp*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),tHPP.DiskonRp))),0) " & _
                    "WHERE tbbarang.Kode=tHPP.KodeBarang " & _
                    "  AND tHPP.HargaSatuan<>0 " & _
                    "  AND tbbarang.Kode IN (SELECT tItem1.KodeBarang FROM " & pTabel & "_item tItem1 WHERE tItem1.NoForm='" & Valid(pNoForm) & "' AND tItem1.KodeBarang=tbbarang.Kode);"
        ' ''"SET tbbarang.HargaBeli_NET=IF(tHPP.Satuan=tbbarang.Satuan1,tHPP.JumlahHargaNET/tHPP.QtyK*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)," & _
        ' ''                            "IF(tHPP.Satuan=tbbarang.Satuan2,tHPP.JumlahHargaNET/tHPP.QtyK*IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2)," & _
        ' ''                             "IF(tHPP.Satuan=tbbarang.Satuan3,tHPP.JumlahHargaNET/tHPP.QtyK*IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3)," & _
        ' ''                              "tHPP.JumlahHargaNET/tHPP.QtyK))), " & _
        ' ''    "tbbarang.HargaBeli_FBK=IF(tHPP.Satuan=tbbarang.Satuan4,(tHPP.JumlahHargaNET+tHPP.JumlahFBK)/tHPP.QtyK*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)," & _
        ' ''                            "IF(tHPP.Satuan=tbbarang.Satuan3,(tHPP.JumlahHargaNET+tHPP.JumlahFBK)/tHPP.QtyK*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3)," & _
        ' ''                             "IF(tHPP.Satuan=tbbarang.Satuan2,(tHPP.JumlahHargaNET+tHPP.JumlahFBK)/tHPP.QtyK*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2)," & _
        ' ''                              "(tHPP.JumlahHargaNET+tHPP.JumlahFBK)/tHPP.QtyK))) " & _
        res = res & "UPDATE tbbarang, " & tHPP(DateSerial(9999, 12, 31), pWHEREKodeBarang:="(SELECT KodeBarang FROM " & pTabel & "_item WHERE NoForm='" & Valid(pNoForm) & "')", pExTipeForm:=pExTipeForm, pExNoForm:=pExNoForm, bNOTQueryPriceDrop:=True, bExclTBforUpdateHrgBeli:=True, bExclJumlahHargaNol:=True) & " " & _
                    "SET tbbarang.HargaBeli_NET=((tHPP.JumlahHargaNET/tHPP.QtyK)-IF(tHPP.PD_QtyK>0,(tHPP.PD_JumlahHargaNET/tHPP.PD_QtyK),0))*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1), " & _
                        "tbbarang.HargaBeli_FBK=(((tHPP.JumlahHargaNET+tHPP.JumlahFBK)/tHPP.QtyK)-IF(tHPP.PD_QtyK>0,((tHPP.PD_JumlahHargaNET+tHPP.PD_JumlahFBK)/tHPP.PD_QtyK),0))*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1) " & _
                    "WHERE tbbarang.Kode=tHPP.KodeBarang " & _
                    "  AND tHPP.HargaSatuan<>0 " & _
                    "  AND tbbarang.Kode IN (SELECT tItem1.KodeBarang FROM " & pTabel & "_item tItem1 WHERE tItem1.NoForm='" & Valid(pNoForm) & "' AND tItem1.KodeBarang=tbbarang.Kode);"
        'res = res & "UPDATE tbbarang, " & tPD(DateSerial(9999, 12, 31), pWHEREKodeBarang:="(SELECT KodeBarang FROM " & pTabel & "_item WHERE NoForm='" & Valid(pNoForm) & "')") & " " & _
        '            "SET tbbarang.HargaBeli_NET=tbbarang.HargaBeli_NET-tPD.JumlahHargaNET/tPD.QtyK*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1), " & _
        '                "tbbarang.HargaBeli_FBK=tbbarang.HargaBeli_FBK-(tPD.JumlahHargaNET+tPD.JumlahFBK)/tPD.QtyK*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1) " & _
        '            "WHERE tbbarang.Kode=tPD.KodeBarang " & _
        '            "  AND tPD.HargaSatuan<>0 " & _
        '            "  AND tbbarang.Kode IN (SELECT tItem1.KodeBarang FROM " & pTabel & "_item tItem1 WHERE tItem1.NoForm='" & Valid(pNoForm) & "' AND tItem1.KodeBarang=tbbarang.Kode);"

        'karena TTB bisa nol (berupa bonus barang), maka...
        'biarlah HargaBeli_VI diupdate sajalah
        '"  AND tHPP.HargaSatuan<>0 " & _
        res = res & "UPDATE tbbarang, " & tHPP(DateSerial(9999, 12, 31), pWHEREKodeBarang:="(SELECT KodeBarang FROM " & pTabel & "_item WHERE NoForm='" & Valid(pNoForm) & "')", pExTipeForm:=pExTipeForm, pExNoForm:=pExNoForm, bExclJumlahHargaNol:=False) & " " & _
                    "SET tbbarang.HargaBeli_VI=IFNULL(tHPP.AvgHargaBeliK+tHPP.FBKK,0)*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/tHPP.KursMU " & _
                    "WHERE tbbarang.Kode=tHPP.KodeBarang " & _
                    "  AND tbbarang.Kode IN (SELECT tItem1.KodeBarang FROM " & pTabel & "_item tItem1 WHERE tItem1.NoForm='" & Valid(pNoForm) & "' AND tItem1.KodeBarang=tbbarang.Kode);"
        'ITEM PAKET----------------------------------------------------------------------------
        'Dim sQL As String = "SELECT tbpaket.*, tbpaket.KodeItem KodeInput, " & _
        '                    "tbbarang.HargaBeli_VI/IF(tbpaket.Satuan=tbbarang.Satuan1,1,IF(tbpaket.Satuan=tbbarang.Satuan2,tbbarang.Qty2,IF(tbpaket.Satuan=tbbarang.Satuan3,(tbbarang.Qty2*tbbarang.Qty3),(tbbarang.Qty2*tbbarang.Qty3*tbbarang.Qty4)))) HPPFBK, " & _
        '                    "Qty*tbbarang.HargaBeli_VI/IF(tbpaket.Satuan=tbbarang.Satuan1,1,IF(tbpaket.Satuan=tbbarang.Satuan2,tbbarang.Qty2,IF(tbpaket.Satuan=tbbarang.Satuan3,(tbbarang.Qty2*tbbarang.Qty3),(tbbarang.Qty2*tbbarang.Qty3*tbbarang.Qty4)))) Jumlah, " & _
        '                    "tbbarang.Nama NamaItem, tbbarang.* " & _
        '                    "FROM tbpaket, tbbarang " & _
        '                    "WHERE tbpaket.KodeItem=tbbarang.Kode " & _
        '                    "  AND tbpaket.KodeItem IN (SELECT KodeBarang FROM " & pTabel & "_item WHERE NoForm='" & Valid(pNoForm) & "') " & _
        '                    "GROUP BY tbpaket.KodeBarang;"
        'res = res & "UPDATE tbbarang, tbpaket, " & _
        '                   "(SELECT tbpaket.KodeItem, IFNULL(SUM(tbpaket.Qty*tbbarang.HargaBeli_VI/IF(tbpaket.Satuan=tbbarang.Satuan1,1,IF(tbpaket.Satuan=tbbarang.Satuan2,tbbarang.Qty2,IF(tbpaket.Satuan=tbbarang.Satuan3,(tbbarang.Qty2*tbbarang.Qty3),(tbbarang.Qty2*tbbarang.Qty3*tbbarang.Qty4))))),0) HPPK " & _
        '                    "FROM tbbarang, tbpaket " & _
        '                    "WHERE tbpaket.KodeItem=tbbarang.Kode " & _
        '                    "GROUP BY tbpaket.KodeBarang " & _
        '                   ") itemPaket " & _
        '            "SET tbbarang.HargaBeli_I=HPPK, " & _
        '                "tbbarang.HargaBeli_VI=HPPK " & _
        '            "WHERE tbbarang.Kode=tbpaket.KodeBarang " & _
        '              "AND tbpaket.KodeItem IN (SELECT tItem1.KodeBarang FROM " & pTabel & "_item tItem1 WHERE tItem1.NoForm='" & Valid(pNoForm) & "' AND tItem1.KodeBarang=tbpaket.KodeItem) " & _
        '              "AND tbpaket.KodeItem=itemPaket.KodeItem;"
        res = res & "UPDATE tbbarang, " & _
                    "      (SELECT itemPaket.KodeBarang, IFNULL(SUM(itemPaket.Qty*tbbarang.HargaBeli_VI/IF(itemPaket.Satuan=tbbarang.Satuan1,1,IF(itemPaket.Satuan=tbbarang.Satuan2,tbbarang.Qty2,IF(itemPaket.Satuan=tbbarang.Satuan3,(tbbarang.Qty2*tbbarang.Qty3),(tbbarang.Qty2*tbbarang.Qty3*tbbarang.Qty4))))),0) HPPK " & _
                    "	    FROM tbbarang, (SELECT * FROM tbpaket WHERE KodeBarang IN (SELECT tbpaket.KodeBarang FROM tbpaket, tbfakturbeli_item itemFB WHERE itemFB.NoForm='" & Valid(pNoForm) & "' AND itemFB.KodeBarang=tbpaket.KodeItem)) itemPaket " & _
                    "   	WHERE tbbarang.Kode=itemPaket.KodeItem " & _
                    "	    GROUP BY itemPaket.KodeBarang) tbpaket " & _
                    "SET tbbarang.HargaBeli_I=HPPK, " & _
                    "    tbbarang.HargaBeli_VI=HPPK " & _
                    "WHERE tbbarang.Kode=tbpaket.KodeBarang;"

        '---//ITEM PAKET//

        'Update harga pada tbqty jika tidak ada Stok Awal...
        res = res & "UPDATE tbqty " & _
                           "INNER JOIN (SELECT KodeBarang, IFNULL(SUM(QtyAwal),0) TotQtyAwal " & _
                                      "FROM tbqty " & _
                                      "WHERE KodeBarang=(SELECT tItem1.KodeBarang FROM " & pTabel & "_item tItem1 WHERE tItem1.NoForm='" & Valid(pNoForm) & "' AND tItem1.KodeBarang=tbqty.KodeBarang GROUP BY KodeBarang) " & _
                                      "GROUP BY KodeBarang) t1 " & _
                           "ON tbqty.KodeBarang=t1.KodeBarang AND TotQtyAwal=0, " & _
                           "tbbarang " & _
                    "SET tbqty.Init_KodeMU=tbbarang.KodeMUHargaBeli, " & _
                        "tbqty.Init_HargaSatuan=tbbarang.HargaBeli_I, " & _
                        "tbqty.HPPK=fDiskon((fDiskon(tbbarang.HargaBeli_I, tbbarang.Diskon_Beli)-tbbarang.DiskonRp_Beli)/IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),TRUNCATE((SELECT TotalDiskon2/SubTotal*100 FROM tbfakturbeli WHERE NoForm='" & Valid(pNoForm) & "'),6)), " & _
                        "tbqty.FBKK=0, " & _
                        IIf(pTabel = "tbfakturbeli" Or pTabel = "tbterimabarang" Or pTabel = "tbkonsinyasi", "tbqty.KodePajak=(SELECT KodePajak FROM " & pTabel & " WHERE NoForm='" & Valid(pNoForm) & "'),", vbNullString) & _
                        IIf(pTabel = "tbfakturbeli" Or pTabel = "tbterimabarang" Or pTabel = "tbkonsinyasi", "tbqty.PersenPajak=(SELECT PersenPajak FROM " & pTabel & " WHERE NoForm='" & Valid(pNoForm) & "'),", vbNullString) & _
                        "tbqty.AvgHargaBeliK=tbbarang.HargaBeli_NET/IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1) " & _
                    "WHERE tbbarang.Kode=tbqty.KodeBarang " & _
                    "  AND tbbarang.Kode IN (SELECT tItem1.KodeBarang FROM " & pTabel & "_item tItem1 WHERE tItem1.NoForm='" & Valid(pNoForm) & "' AND tItem1.KodeBarang=tbbarang.Kode);"

        'Dim s0 As String = vbNullString
        's0 = s0 & "SET @TOTQtyAwal:=0;" & _
        '          "SELECT @TOTQtyAwal:=IFNULL(SUM(QtyAwal),0) FROM tbqty WHERE KodeBarang='" & Valid(txtKode2.Text) & "' GROUP BY KodeBarang; " & _
        '          " " & _
        '          "UPDATE tbqty " & _
        '          "SET Init_HargaSatuan='" & cCurDB(fDiskon(SpinVALUE(curHargaBeli_I) - SpinVALUE(curDiskonRpBeli), txtDiskonBeli.Text)) & "' " & _
        '          "WHERE KodeBarang='" & Valid(txtKode2.Text) & "' " & _
        '          "  AND @TOTQtyAwal=0;"
        's0 = s0 & "SET @Init0:=0;"
        's0 = s0 & "SELECT @Init0:=Init_HargaSatuan FROM tbqty WHERE KodeBarang='" & Valid(txtKode2.Text) & "' AND Init_HargaSatuan<>0 ORDER BY Init_HargaSatuan DESC;"
        's0 = s0 & "UPDATE tbqty " & _
        '          "SET Init_HargaSatuan=@Init0 " & _
        '          "WHERE KodeBarang='" & Valid(txtKode2.Text) & "' " & _
        '          "  AND Init_HargaSatuan=0;"
        's0 = s0 & "UPDATE tbqty, tbbarang " & _
        '          "SET tbqty.Init_JumlahHarga=(Init_Qty1*Init_HargaSatuan)+" & _
        '                                      "IF(tbbarang.Qty2<>0,(Init_Qty2*Init_HargaSatuan/tbbarang.Qty2),0)+" & _
        '                                      "IF(tbbarang.Qty3<>0,(Init_Qty3*Init_HargaSatuan/tbbarang.Qty2/tbbarang.Qty3),0)+" & _
        '                                      "IF(tbbarang.Qty4<>0,(Init_Qty4*Init_HargaSatuan/tbbarang.Qty2/tbbarang.Qty3/tbbarang.Qty4),0) " & _
        '          "WHERE tbqty.KodeBarang=tbbarang.Kode " & _
        '          "  AND tbqty.KodeBarang='" & Valid(txtKode2.Text) & "';"
        's0 = s0 & "UPDATE tbqty, tbbarang " & _
        '          "SET tbqty.Init_JumlahHargaIDR=Init_JumlahHarga*IFNULL(Init_Kurs,1) " & _
        '          "WHERE tbqty.KodeBarang=tbbarang.Kode " & _
        '          "  AND tbqty.KodeBarang='" & Valid(txtKode2.Text) & "';"
        's0 = s0 & "SET @SUMJumlahHarga=(SELECT IFNULL(SUM(Init_JumlahHargaIDR),0) FROM tbqty WHERE KodeBarang='" & Valid(txtKode2.Text) & "');" & _
        '          "SET @SUMQtyAwal=(SELECT IFNULL(SUM(QtyAwal),0) FROM tbqty WHERE KodeBarang='" & Valid(txtKode2.Text) & "');" & _
        '          "UPDATE tbqty, tbbarang " & _
        '          "SET tbqty.HPPK=IF(@SUMQtyAwal=0,tbqty.Init_HargaSatuan/IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),(@SUMJumlahHarga/@SUMQtyAwal)) " & _
        '          "WHERE tbqty.KodeBarang='" & Valid(txtKode2.Text) & "' " & _
        '          "  AND tbqty.KodeBarang=tbbarang.Kode;" & _
        '          "UPDATE tbqty " & _
        '          "SET AvgHargaBeliK=HPPK*IF(@SUMQtyAwal=0,1,1.,1) " & _
        '          "WHERE KodeBarang='" & Valid(txtKode2.Text) & "';"
        Return res
    End Function
    Public Function UpdateHargaBeliKodeBarang(ByVal pKodeBarang As String)
        Dim res As String = vbNullString
        res = res & "UPDATE tbbarang, " & tHPP(DateSerial(9999, 12, 31), pWHEREKodeBarang:="KodeBarang='" & Valid(pKodeBarang) & "'", bNOTQueryPriceDrop:=True, bExclTBforUpdateHrgBeli:=True, bExclJumlahHargaNol:=True) & " " & _
                    "SET tbbarang.KodeMUHargaBeli=tHPP.KodeMU, " & _
                        "tbbarang.HargaBeli_I=IF(tHPP.Satuan=tbbarang.Satuan4,tHPP.HargaSatuan*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),IF(tHPP.Satuan=tbbarang.Satuan3,tHPP.HargaSatuan*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),IF(tHPP.Satuan=tbbarang.Satuan2,tHPP.HargaSatuan*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),tHPP.HargaSatuan))), " & _
                        "tbbarang.Diskon_Beli=tHPP.Diskon, " & _
                        "tbbarang.DiskonRp_Beli=IF(tHPP.Diskon='',IF(tHPP.Satuan=tbbarang.Satuan4,tHPP.DiskonRp*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1),IF(tHPP.Satuan=tbbarang.Satuan3,tHPP.DiskonRp*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),IF(tHPP.Satuan=tbbarang.Satuan2,tHPP.DiskonRp*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2),tHPP.DiskonRp))),0) " & _
                    "WHERE tbbarang.Kode=tHPP.KodeBarang " & _
                    "  AND tHPP.HargaSatuan<>0 " & _
                    "  AND tbbarang.Kode='" & Valid(pKodeBarang) & "';"
        res = res & "UPDATE tbbarang, " & tHPP(DateSerial(9999, 12, 31), pWHEREKodeBarang:="KodeBarang='" & Valid(pKodeBarang) & "'", bNOTQueryPriceDrop:=True, bExclTBforUpdateHrgBeli:=True, bExclJumlahHargaNol:=True) & " " & _
                    "SET tbbarang.HargaBeli_NET=tHPP.JumlahHargaNET/tHPP.QtyK*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1), " & _
                        "tbbarang.HargaBeli_FBK=(tHPP.JumlahHargaNET+tHPP.JumlahFBK)/tHPP.QtyK*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1) " & _
                    "WHERE tbbarang.Kode=tHPP.KodeBarang " & _
                    "  AND tHPP.HargaSatuan<>0 " & _
                    "  AND tbbarang.Kode='" & Valid(pKodeBarang) & "';"
        'res = res & "UPDATE tbbarang, " & tPD(DateSerial(9999, 12, 31), pWHEREKodeBarang:="KodeBarang='" & Valid(pKodeBarang) & "'") & " " & _
        '            "SET tbbarang.HargaBeli_NET=tbbarang.HargaBeli_NET-tPD.JumlahHargaNET/tPD.QtyK*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1), " & _
        '                "tbbarang.HargaBeli_FBK=tbbarang.HargaBeli_FBK-(tPD.JumlahHargaNET+tPD.JumlahFBK)/tPD.QtyK*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1) " & _
        '            "WHERE tbbarang.Kode=tPD.KodeBarang " & _
        '            "  AND tPD.HargaSatuan<>0 " & _
        '            "  AND tbbarang.Kode='" & Valid(pKodeBarang) & "';"
        '"  AND tHPP.HargaSatuan<>0 " & _
        res = res & "UPDATE tbbarang, " & tHPP(DateSerial(9999, 12, 31), pWHEREKodeBarang:="KodeBarang='" & Valid(pKodeBarang) & "'", bExclJumlahHargaNol:=True) & " " & _
                    "SET tbbarang.HargaBeli_VI=IFNULL(tHPP.AvgHargaBeliK+tHPP.FBKK,0)*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/tHPP.KursMU " & _
                    "WHERE tbbarang.Kode=tHPP.KodeBarang " & _
                    "  AND tbbarang.Kode='" & Valid(pKodeBarang) & "';"
        'ITEM PAKET----------------------------------------------------------------------------
        'res = res & "UPDATE tbbarang, tbpaket, " & _
        '                   "(SELECT tbpaket.KodeItem, IFNULL(SUM(tbpaket.Qty*tbbarang.HargaBeli_VI/IF(tbpaket.Satuan=tbbarang.Satuan1,1,IF(tbpaket.Satuan=tbbarang.Satuan2,tbbarang.Qty2,IF(tbpaket.Satuan=tbbarang.Satuan3,(tbbarang.Qty2*tbbarang.Qty3),(tbbarang.Qty2*tbbarang.Qty3*tbbarang.Qty4))))),0) HPPK " & _
        '                    "FROM tbbarang, tbpaket " & _
        '                    "WHERE tbpaket.KodeItem=tbbarang.Kode " & _
        '                    "GROUP BY tbpaket.KodeBarang " & _
        '                   ") itemPaket " & _
        '            "SET tbbarang.HargaBeli_I=HPPK, " & _
        '                "tbbarang.HargaBeli_VI=HPPK " & _
        '            "WHERE tbbarang.Kode=tbpaket.KodeBarang " & _
        '              "AND tbpaket.KodeItem='" & Valid(pKodeBarang) & "' " & _
        '              "AND tbpaket.KodeItem=itemPaket.KodeItem;"
        res = res & "UPDATE tbbarang, " & _
                    "      (SELECT itemPaket.KodeBarang, IFNULL(SUM(itemPaket.Qty*tbbarang.HargaBeli_VI/IF(itemPaket.Satuan=tbbarang.Satuan1,1,IF(itemPaket.Satuan=tbbarang.Satuan2,tbbarang.Qty2,IF(itemPaket.Satuan=tbbarang.Satuan3,(tbbarang.Qty2*tbbarang.Qty3),(tbbarang.Qty2*tbbarang.Qty3*tbbarang.Qty4))))),0) HPPK " & _
                    "	    FROM tbbarang, (SELECT * FROM tbpaket WHERE KodeBarang IN (SELECT KodeBarang FROM tbpaket WHERE KodeItem='" & Valid(pKodeBarang) & "')) itemPaket " & _
                    "   	WHERE tbbarang.Kode=itemPaket.KodeItem " & _
                    "	    GROUP BY itemPaket.KodeBarang) tbpaket " & _
                    "SET tbbarang.HargaBeli_I=HPPK, " & _
                    "    tbbarang.HargaBeli_VI=HPPK " & _
                    "WHERE tbbarang.Kode=tbpaket.KodeBarang;"
        '---//ITEM PAKET//

        Return res
    End Function
    Public Function UpdateHPP(ByVal pTipeForm As String, ByVal pNoForm As String, ByVal pTglForm As Date) As String
        If isDaftar And isCekRegistrasi Then
        Else
            MsgBox(Decrypt("AzJG6lJnuAVs7TTDMBEQixwEKDuHHzo8okcvGllf3i+B/QabvJa3/2QDa6o5MLsU"), MsgBoxStyle.Critical + MsgBoxStyle.OkOnly, Decrypt("+SRYI6xDUi0lNx1aHQC/nA=="))
            UpdateHPP = vbNullString
            Exit Function
        End If

        Dim sHPP As String = vbNullString
        Dim sTabel As String = vbNullString
        Dim sParam As String = vbNullString

        If pTipeForm = "FB" Then
            sTabel = "tbfakturbeli"
            sParam = " AND (tbitem.TB_Terproses IS NULL AND tbitem.KN_Terproses IS NULL) "
        ElseIf pTipeForm = "KN" Then
            sTabel = "tbkonsinyasi"
        ElseIf pTipeForm = "R" Then
            sTabel = "tbrepacking"
            sParam = " AND tbitem.QtyR>0 "
        ElseIf pTipeForm = "TB" Then
            sTabel = "tbterimabarang"
        ElseIf pTipeForm = "DN" Then
            sTabel = "tbfakturbeli"
        End If

        '
        Dim sfQtyK As String = "fQtyK"
        If bPAKAIAPPROVAL Then
            sfQtyK = "fQtyKApproval"
            If sTabel = "tbfakturbeli" Or sTabel = "tbterimabarang" Then
                Dim DB As New clsDB
                Dim tbl As New DataTable
                tbl = DB.ExecuteQuery("SELECT NoForm FROM " & sTabel & " WHERE NoForm='" & Valid(pNoForm) & "' AND IDApproval IS NOT NULL")
                If tbl Is Nothing Then
                Else
                    If tbl.Rows.Count = 0 Then
                        Return vbNullString
                    End If
                End If
            End If
        End If

        'HPP tidak dikurangi Price Drop
        'HPP+FBK ada dikurangi Price Drop
        sHPP = sHPP & IIf(sTabel = "tbrepacking", "SET @KursMU:=1;", "SET @KursMU:=(SELECT KursMU FROM " & sTabel & " AS tbt WHERE NoForm='" & Valid(pNoForm) & "');") & _
                      "UPDATE " & sTabel & "_item tbitem, " & _
                          "(SELECT tbbarang.Kode KodeBarang, " & _
                          "        @LastHPP:=IFNULL(tHPP.HPPK,0), " & _
                          "        @LastFBK:=IFNULL(tHPP.FBKK,0), " & _
                          "        @LastHB:=IFNULL(tHPP.AvgHargaBeliK,0), " & _
                          "        @QtySisa:=IFNULL(" & sfQtyK & "(tbbarang.Kode,'','R','" & cDateDB(DateAdd(DateInterval.Day, -1, pTglForm)) & "'),0), " & _
                          "        @FBKSisa:=IFNULL(@QtySisa,0), " & _
                          IIf(KalkulasiHPP_bStokMinusJadiNol, "@QtySisa:=IF(@QtySisa<0,0,@QtySisa), ", "") & _
                          "        @FBKSisa:=IF(@FBKSisa<0,0,@FBKSisa), " & _
                          IIf(pTipeForm = "DN", "@LastHPP AS HPPK, ", "IFNULL(IF(@QtySisa+IFNULL(tBaru.QtyR,0)<>0,(@LastHPP*@QtySisa+IFNULL(tBaru.HargaBeliNET,0)*@KursMU)/(@QtySisa+IFNULL(tBaru.QtyR,0)),@LastHPP),0) AS HPPK, ") & _
                          IIf(pTipeForm = "DN", "@LastFBK AS FBKK, ", "IFNULL(IF(@FBKSisa+IFNULL(tBaru.QtyR,0)<>0,(@LastFBK*@FBKSisa+IFNULL(tBaru.JumlahFBK,0)*@KursMU)/(@FBKSisa+IFNULL(tBaru.QtyR,0)),@LastFBK),0) AS FBKK, ") & _
                          "        IFNULL(IF(@QtySisa+IFNULL(tBaru.QtyR,0)<>0,(@LastHB*@QtySisa+IFNULL(tBaru.JumlahHargaNET,0)*@KursMU)/(@QtySisa+IFNULL(tBaru.QtyR,0)),@LastHB),0) AS AvgHargaBeliK " & _
                          " FROM tbbarang " & _
                                "LEFT JOIN " & _
                                "(SELECT KodeBarang, " & _
                                        "IFNULL(SUM(QtyR),0) QtyR, " & _
                                        "IFNULL(SUM(HargaBeliNET),0) HargaBeliNET, " & _
                                        "IFNULL(SUM(JumlahFBK),0) JumlahFBK, " & _
                                        "IFNULL(SUM(JumlahHargaNET),0) JumlahHargaNET " & _
                                 "FROM (" & _
                                   "(SELECT t2.KodeBarang, t2.QtyR, t2.HargaBeliNET, t2.JumlahFBK, t2.JumlahHargaNET FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='FB' #APPROVAL# AND t1.TglForm='" & cDateDB(pTglForm) & "' AND (t1.TipeKirim='I' OR t1.TipeKirim='A') AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL) " & IIf(bHitungHPPAbaikanHargaBeliNol, " AND t2.JumlahHargaNET<>0 ", "") & ") " & _
                                   "UNION ALL " & _
                                   "(SELECT t2.KodeBarang, t2.QtyR, t2.HargaBeliNET, t2.JumlahFBK, t2.JumlahHargaNET FROM tbterimabarang t1, tbterimabarang_item t2 WHERE t1.NoForm=t2.NoForm #APPROVAL# AND t1.TglForm='" & cDateDB(pTglForm) & "' " & IIf(bHitungHPPAbaikanHargaBeliNol, " AND t2.JumlahHargaNET<>0 ", "") & ") " & _
                                   "UNION ALL " & _
                                   "(SELECT t2.KodeBarang, t2.QtyR, ((t2.JumlahHargaNET/t2.QtyR)-(IFNULL(t3.Ongkos,0)/t4.QtyTerbentuk))*t2.QtyR HargaBeliNET, 0 JumlahFBK, t2.JumlahHargaVI JumlahHargaNET FROM tbrepacking t1 LEFT JOIN (SELECT NoForm, IFNULL(SUM(QtyK),0) QtyTerbentuk FROM tbrepacking_item WHERE QtyK>0 GROUP BY NoForm) t4 ON t1.NoForm=t4.NoForm, tbrepacking_item t2 LEFT JOIN (SELECT NoForm, -IFNULL(SUM(JumlahHargaNET),0) Ongkos FROM tbrepacking_item itemA, tbbarang WHERE itemA.KodeBarang=tbbarang.Kode AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') AND itemA.QtyK<0 AND itemA.QtyR=0 GROUP BY itemA.NoForm) t3 ON t2.NoForm=t3.NoForm WHERE t1.NoForm=t2.NoForm AND t1.TglForm='" & cDateDB(pTglForm) & "' AND t2.QtyR>0) " & _
                                   "UNION ALL " & _
                                   "(SELECT t2.KodeBarang, t2.QtyR, t2.HargaBeliNET, 0 JumlahFBK, t2.JumlahHargaNET FROM tbkonsinyasi t1, tbkonsinyasi_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TglForm='" & cDateDB(pTglForm) & "' AND t1.TipeKonsinyasi='S' " & IIf(bHitungHPPAbaikanHargaBeliNol, " AND t2.JumlahHargaNET<>0 ", "") & ") " & _
                                   "UNION ALL " & _
                                   "(SELECT t2.KodeBarang, t2.QtyR, 0 HargaBeliNET, 0 JumlahFBK, -t2.JumlahHargaNET FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TipeForm='DN' AND t1.TipePilih='PD' AND t1.TglForm='" & cDateDB(pTglForm) & "') " & _
                                ") baru0 " & _
                                "GROUP BY KodeBarang) tBaru ON tbbarang.Kode=tBaru.KodeBarang, " & _
                                tHPP(DateAdd(DateInterval.Day, -1, pTglForm), pWHEREKodeBarang:="(SELECT KodeBarang FROM " & sTabel & "_item tbitem WHERE NoForm='" & Valid(pNoForm) & "' " & sParam & ")") & " " & _
                            "WHERE tbbarang.Kode=tHPP.KodeBarang " & _
                            "  AND tbbarang.KodeTipeBarang='BRG') tbtmp " & _
                  "SET tbitem.HPPK=tbtmp.HPPK, " & _
                  "    tbitem.FBKK=tbtmp.FBKK, " & _
                  "    tbitem.AvgHargaBeliK=tbtmp.AvgHargaBeliK " & _
                  " WHERE tbitem.NoForm='" & Valid(pNoForm) & "' " & _
                  sParam & _
                  "   AND tbitem.KodeBarang=tbtmp.KodeBarang;"
        If bPAKAIAPPROVAL Then
            sHPP = Replace(sHPP, "#APPROVAL#", " AND IDApproval IS NOT NULL ")
        Else
            sHPP = Replace(sHPP, "#APPROVAL#", "")
        End If
        Return sHPP

        '"(SELECT t2.KodeBarang, t2.QtyR, t2.JumlahHargaNET-(IFNULL(t3.Ongkos,0)/t4.QtyTerbentuk) HargaBeliNET, (IFNULL(t3.Ongkos,0)/t4.QtyTerbentuk) JumlahFBK, t2.JumlahHargaNET-(IFNULL(t3.Ongkos,0)/t4.QtyTerbentuk) FROM tbrepacking t1, tbrepacking_item t2 LEFT JOIN (SELECT NoForm, -IFNULL(SUM(JumlahHargaNET),0) Ongkos FROM tbrepacking_item WHERE QtyK<0 AND QtyR=0 GROUP BY NoForm) t3 ON t2.NoForm=t3.NoForm, (SELECT NoForm, IFNULL(SUM(QtyK),0) QtyTerbentuk FROM tbrepacking_item WHERE QtyK>0 GROUP BY NoForm) t4 WHERE t1.NoForm=t2.NoForm AND t1.NoForm=t4.NoForm AND t1.TglForm='" & cDateDB(pTglForm) & "' AND t2.QtyR>0) " & _
    End Function
    Public Function PostingGL(ByVal pKodeCabang As String, ByVal pTipeForm As String, ByVal pNewNoForm As String, ByVal pOldNoForm As String, ByVal pTglForm As Date, Optional ByVal pParam1 As String = vbNullString, Optional ByVal pParam2 As String = vbNullString, Optional ByVal pFJRJPostingPaymentOnly As Boolean = False, Optional ByVal pAuto As Integer = 1) As String
        If isDaftar And isCekRegistrasi Then
        Else
            MsgBox(Decrypt("AzJG6lJnuAVs7TTDMBEQixwEKDuHHzo8okcvGllf3i+B/QabvJa3/2QDa6o5MLsU"), MsgBoxStyle.Critical + MsgBoxStyle.OkOnly, Decrypt("+SRYI6xDUi0lNx1aHQC/nA=="))
            PostingGL = vbNullString
            Exit Function
        End If

        '
        Dim iAuto As Integer = 1
        If pAuto <> 1 Then iAuto = pAuto

        Dim sGL As String = vbNullString
        Dim _NoGL As String = vbNullString
        If pTipeForm = "CN" Then
            'DIUBAH KEMBALI ADA POSTING!!!
            'CN JADI 2 MODE: DIPAKAI OLEH PELUNASAN ATAU POTONG KE FAKTUR
            '---CN tidak posting lagi semenjak versi "CN langsung potong Faktur"
            '---koding berikut ini memang tidak dihapus untuk posting CN yg terdapat dalam Pelunasan.
            '---CN yg terdapat dalam Pelunasan artinya CN versi lama, 
            '---harus diposting ulang jika Tutup Buku.
            '---Hati-hati, jangan menggunakan posting GL "CN" ini secara bebas.
            '---Harus ingat untuk cek dahulu apakah CN tersebut ada dalam Pelunasan atau tidak.
            Dim sNoGL As String = "CN/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "CN/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @JumlahSaldo:=0, @noAdjustSelisih:=0, @jumSelisih:=0;"
            sGL = sGL & "SET @jumSaldo:=0, @noItemSaldo:=0, @noItemLRKurs:=0, @Selisih:=0, @SelisihIDR:=0, @TotLRKurs:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            sGL = sGL & "SET @KodeAkunPenjualan:=(SELECT KodeAkunPenjualan FROM tbumum);"
            sGL = sGL & "SET @noAdjustSelisih:=@no+1;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunCN) & "', '', " & _
            '                "(tbt.TotalNET-tbt.TotalPajak)*tbt.KursMU, 0, " & _
            '                "(tbt.TotalNET-tbt.TotalPajak)*tbt.KursMU, 0 " & _
            '            "FROM tbfakturjual AS tbt " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunCN) & "', '', " & _
                            "(tbt.TotalNET-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)))*tbt.KursMU, 0, " & _
                            "(tbt.TotalNET-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)))*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbfakturjual_item tbitem, tbbarang LEFT JOIN tbbarang_detppn ON tbbarang.Kode=tbbarang_detppn.KodeBarang " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "GROUP BY tbt.NoForm;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbpajak.KodeAkunPajakKeluaran IS NULL,@KodeAkunPenjualan,tbpajak.KodeAkunPajakKeluaran), '', " & _
                            "tbt.TotalPajak*tbt.KursMU, 0, " & _
                            "tbt.TotalPajak*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbpajak " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePajak=tbpajak.Kode " & _
                        "  AND tbt.TotalPajak>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbpajak.KodeAkunPajakKeluaran IS NULL,@KodeAkunInventori,tbpajak.KodeAkunPajakKeluaran), '', " & _
                            "0, tbt.TotalPajak*tbt.KursMU, " & _
                            "0, tbt.TotalPajak*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbfakturjual_item tbitem, tbbarang_detppn, tbpelanggan, tbpajak " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.KodePajak=tbpajak.Kode " & _
                        "  AND tbt.TotalPajak<>0 " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tbbarang_detppn.KodeBarang " & _
                        "  AND tbbarang_detppn.bPPNDibebaskan='1' " & _
                        "  AND @bukanPPNDibebaskan='0' " & _
                        "GROUP BY tbt.NoForm;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                            "tbt.JumlahSaldo, 0, " & _
                            "tbt.JumlahSaldo*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.JumlahSaldo<>0 " & _
                        "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
            sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tbfakturjual WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"

            'sGL = sGL & "SELECT @JumlahSaldo:=tbt.JumlahSaldo/IF(tbt.KodeMU<>tbakun.Init_KodeMU AND tbakun.bRekeningKas='1',tbt.KursMU,1) " & _
            '             "FROM tbfakturjual AS tbt, tbakun " & _
            '             "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '             "  AND tbt.KodeAkunSaldo=tbakun.Kode " & _
            '             "  AND tbt.JumlahSaldo<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, '', " & _
                            "0, (tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)), " & _
                            "0, (tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)>0;"
            ''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia1, '', " & _
                            "0, tbt.JumlahVia1, " & _
                            "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='CN' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                            "tbt.JumlahVia1*tbt.KursMU) " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.JumlahVia1<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='CN' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                            "0) " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.JumlahVia1<>0 " & _
                        "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia2, '', " & _
                            "0, tbt.JumlahVia2, " & _
                            "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='CN' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                            "tbt.JumlahVia2*tbt.KursMU) " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.JumlahVia2<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='CN' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                            "0) " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.JumlahVia2<>0 " & _
                        "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "');"
            ''''''
            'Seimbangkan Selisih
            sGL = sGL & "SET @noItemLRKurs:=0;"
            sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                               "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "ORDER BY NoItem ASC LIMIT 0,1;"
            sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                             "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                             "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                             "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "  AND NoItem=@noItemLRKurs;"
            '''''TOTALKAN LR KURS DLM 1 BARIS
            sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "GROUP BY KodeAkun;"
            sGL = sGL & "DELETE FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0), " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"


            'LR KURS
            sGL = sGL & "SELECT @jumSelisih:=IFNULL(SUM(KreditIDR-DebetIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=KreditIDR-@jumSelisih, Kredit=Kredit-@jumSelisih WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noAdjustSelisih AND @noItemLRKurs<>0;"


            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET Debet=@jumSaldo, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "DN" Then
            'Begitu juga sama halnya dengan DN. Begitulah kura-kura.
            Dim sNoGL As String = "DN/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "DN/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @JumlahSaldo:=0, @noAdjustSelisih:=0, @jumSelisih:=0;"
            sGL = sGL & "SET @jumSaldo:=0, @noItemSaldo:=0, @noItemLRKurs:=0, @Selisih:=0, @SelisihIDR:=0, @TotLRKurs:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            'sGL = sGL & "SELECT @JumlahSaldo:=tbt.JumlahSaldo/IF(tbt.KodeMU<>tbakun.Init_KodeMU AND tbakun.bRekeningKas='1',tbt.KursMU,1) " & _
            '             "FROM tbfakturbeli AS tbt, tbakun " & _
            '             "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '             "  AND tbt.KodeAkunSaldo=tbakun.Kode " & _
            '             "  AND tbt.JumlahSaldo<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpemasok.KodeAkunHutang, '', " & _
                            "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)), 0, " & _
                            "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))*tbt.KursMU, 0 " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND IF(tbt.TotalNET>=0,tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo),-tbt.TotalNET+(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))>0;"
            sGL = sGL & "SET @noAdjustSelisih:=@no+1;"

            'PRICE DROP
            '--------------------------------------------------------------------------------------------
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
            '                    "0, IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), " & _
            '                    "0, IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0) " & _
            '                "FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbbarang, tbakun " & _
            '                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '                "  AND tbt.NoForm=tbitem.NoForm " & _
            '                "  AND tbt.TipeForm='DN' AND tbt.TipePilih='PD' " & _
            '                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '                "  AND tbbarang.KodeTipeBarang='BRG' " & _
            '                "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
            '                "GROUP BY tbbarang.KodeAkunInventori " & _
            '                "ORDER BY tbbarang.KodeAkunInventori;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunBiayaServis, '', " & _
            '                    "0, IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), " & _
            '                    "0, IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0) " & _
            '                "FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbbarang, tbakun " & _
            '                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '                "  AND tbt.NoForm=tbitem.NoForm " & _
            '                "  AND tbt.TipeForm='DN' AND tbt.TipePilih='PD' " & _
            '                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '                "  AND tbbarang.KodeTipeBarang<>'BRG' " & _
            '                "  AND tbbarang.KodeAkunBiayaServis=tbakun.Kode " & _
            '                "GROUP BY tbbarang.KodeAkunBiayaServis " & _
            '                "ORDER BY tbbarang.KodeAkunBiayaServis;"
            '--------------------------------------------------------------------------------------------
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunDN) & "', '', " & _
            '                "0, (tbt.TotalNET-tbt.TotalPajak)*tbt.KursMU, " & _
            '                "0, (tbt.TotalNET-tbt.TotalPajak)*tbt.KursMU " & _
            '            "FROM tbfakturbeli AS tbt " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.TipePilih='';"

            'DI SINI
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunDN) & "', '', " & _
            '                "0, (tbt.TotalNET-tbt.TotalPajak)*tbt.KursMU, " & _
            '                "0, (tbt.TotalNET-tbt.TotalPajak)*tbt.KursMU " & _
            '            "FROM tbfakturbeli AS tbt " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunDN) & "', '', " & _
                            "0, (tbt.TotalNET-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)))*tbt.KursMU, " & _
                            "0, (tbt.TotalNET-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)))*tbt.KursMU " & _
                        "FROM tbfakturbeli AS tbt, tbfakturbeli_item tbitem, tbbarang LEFT JOIN tbbarang_detppn ON tbbarang.Kode=tbbarang_detppn.KodeBarang " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "GROUP BY tbt.NoForm;"

            sGL = sGL & "SET @KodeAkunInventori:=(SELECT KodeAkunInventori FROM tbumum);"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbpajak.KodeAkunPajakKeluaran IS NULL,@KodeAkunInventori,tbpajak.KodeAkunPajakKeluaran), '', " & _
                            "0, tbt.TotalPajak*tbt.KursMU, " & _
                            "0, tbt.TotalPajak*tbt.KursMU " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok, tbpajak " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.KodePajak=tbpajak.Kode " & _
                        "  AND IF(tbt.TotalNET>=0,tbt.TotalPajak,-tbt.TotalPajak)>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), " & _
                                "IF(tbpajak.KodeAkunPajakKeluaran IS NULL,@KodeAkunInventori,tbpajak.KodeAkunPajakKeluaran), " & _
                                "'', " & _
                            "tbt.TotalPajak*tbt.KursMU, 0, " & _
                            "tbt.TotalPajak*tbt.KursMU, 0 " & _
                        "FROM tbfakturbeli AS tbt, tbfakturbeli_item tbitem, tbbarang_detppn, tbpemasok, tbpajak " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.KodePajak=tbpajak.Kode " & _
                        "  AND tbt.TotalPajak<>0 " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tbbarang_detppn.KodeBarang " & _
                        "  AND tbbarang_detppn.bPPNDibebaskan='1' " & _
                        "  AND @bukanPPNDibebaskan='0' " & _
                        "GROUP BY tbt.NoForm;"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia1, '', " & _
                            "tbt.JumlahVia1, 0, " & _
                            "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='DN' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                            "tbt.JumlahVia1*tbt.KursMU), 0 " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia1<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='DN' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                            "0), 0 " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia1<>0 " & _
                        "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia2, '', " & _
                            "tbt.JumlahVia2, 0, " & _
                            "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='DN' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                            "tbt.JumlahVia2*tbt.KursMU), 0 " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia2<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='DN' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                            "0), 0 " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia2<>0 " & _
                        "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "');"

            'KreditIDR
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                            "0, tbt.JumlahSaldo, " & _
                            "0, tbt.JumlahSaldo*tbt.KursMU " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahSaldo<>0 " & _
                        "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
            sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tbfakturbeli WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"


            ''''''
            'Seimbangkan Selisih
            sGL = sGL & "SET @noItemLRKurs:=0;"
            sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                               "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "ORDER BY NoItem ASC LIMIT 0,1;"
            sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                             "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                             "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                             "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "  AND NoItem=@noItemLRKurs;"
            '''''TOTALKAN LR KURS DLM 1 BARIS
            sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "GROUP BY KodeAkun;"
            sGL = sGL & "DELETE FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0), " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"


            'LR KURS
            sGL = sGL & "SELECT @jumSelisih:=IFNULL(SUM(KreditIDR-DebetIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=KreditIDR-@jumSelisih, Kredit=Kredit-@jumSelisih WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noAdjustSelisih AND @noItemLRKurs<>0;"


            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET Debet=0, Kredit=@jumSaldo WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "FB" Then
            'Faktur Pembelian dipotong Debet Note.
            'Debet Note tersebut tidak ada posting tersendiri karena sudah mengurangi akun Persediaan
            'secara langsung, sama kayak Diskon Faktur.
            Dim sNoGL As String = "FB/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "FB/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @JumlahSaldo:=0, @noAdjustSelisih:=0, @jumSelisih:=0;"
            sGL = sGL & "SET @jumSaldo:=0, @noItemSaldo:=0, @noItemLRKurs:=0, @Selisih:=0, @SelisihIDR:=0, @TotLRKurs:=0;"
            sGL = sGL & "SET @bukanPPNDibebaskan:=IFNULL((SELECT '1' bAda " & _
                                                            "FROM tbfakturbeli_item tbitem " & _
                                                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                                            "  AND tbitem.KodeBarang NOT IN (SELECT KodeBarang FROM tbbarang_detppn WHERE tbitem.KodeBarang=tbbarang_detppn.KodeBarang AND tbbarang_detppn.bPPNDibebaskan='1') " & _
                                                            "LIMIT 0,1 " & _
                                                         "),0);"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            sGL = sGL & "SET @noAdjustSelisih:=@no+1;"
            If pParam1 = "L" Or pParam1 = "XL" Then
                '"IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), 0, " & _
                '"IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), 0 " & _
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPurchaseOnShipping) & "', '', " & _
                                "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0, " & _
                                "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0 " & _
                            "FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "GROUP BY tbt.NoForm;"
            ElseIf pParam1 = "A" Then
                'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPurchaseOnShipping) & "', '', " & _
                '                "IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), 0, " & _
                '                "IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), 0 " & _
                '            "FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem " & _
                '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                '            "  AND tbt.NoForm=tbitem.NoForm " & _
                '            "GROUP BY tbt.NoForm;"
                If pParam2 = "TB" Then
                    ''!!!!
                    ''jika ada PindahDB_Dari maka baca juga nominal Hutang Temp dari jurnal "--- DBLAMA ---" baris bernomor Penerimaan tsb
                    'If PindahDB_Dari <> vbNullString Then
                    '    'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '    '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunHutangTemp) & "', '', " & _
                    '    '                "IFNULL(SUM(tbitem.Kredit),0), 0, " & _
                    '    '                "IFNULL(SUM(tbitem.KreditIDR),0), 0 " & _
                    '    '            "FROM tbju, tbju_item tbitem " & _
                    '    '            "WHERE tbju.NoForm=tbitem.NoForm " & _
                    '    '            "  AND tbju.bAuto='1' " & _
                    '    '            "  AND tbju.NoForm LIKE '%DBLAMA--' " & _
                    '    '            "  AND tbitem.Keterangan IN (SELECT CONCAT('TB/',NoForm) FROM tbterimabarang_item WHERE FB_Pemroses='" & Valid(pNewNoForm) & "' GROUP BY NoForm) " & _
                    '    '            "  AND tbitem.KodeAkun='" & Valid(KodeAkunHutangTemp) & "' " & _
                    '    '            "GROUP BY tbitem.KodeAkun;"

                    '    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunHutangTemp) & "', '', " & _
                    '                    "IFNULL(SUM(itemTB.HargaBeliNET/itemTB.QtyK*tbitem.QtyK),0), 0, " & _
                    '                    "IFNULL(SUM(itemTB.HargaBeliNET/itemTB.QtyK*tbitem.QtyK*tbTB.KursMU),0), 0 " & _
                    '                "FROM tbfakturbeli tbt, tbfakturbeli_item AS tbitem, tbterimabarang tbTB, tbterimabarang_item itemTB " & _
                    '                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                    '                "  AND tbt.NoForm=tbitem.NoForm " & _
                    '                "  AND tbitem.TB_Terproses IS NOT NULL " & _
                    '                "  AND tbitem.TB_Terproses=tbTB.NoForm " & _
                    '                "  AND tbitem.TB_Terproses=itemTB.NoForm " & _
                    '                "  AND tbitem.TB_NoItem=itemTB.NoItem;"
                    'End If

                    'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunHutangTemp) & "', '', " & _
                    '                "IFNULL(SUM(IFNULL(tbju_item.Kredit,0)-IFNULL((SELECT SUM(itemJU.DebetIDR-itemJU.KreditIDR) FROM tbreturbeli tbRB, tbju_item itemJU WHERE tbRB.TB_Teretur=itemTB.NoForm AND CONCAT('RB/',tbRB.NoForm)=itemJU.NoForm AND itemJU.KodeAkun='" & Valid(KodeAkunHutangTemp) & "'),0)),0), 0, " & _
                    '                "IFNULL(SUM(IFNULL(tbju_item.KreditIDR,0)-IFNULL((SELECT SUM(itemJU.DebetIDR-itemJU.KreditIDR) FROM tbreturbeli tbRB, tbju_item itemJU WHERE tbRB.TB_Teretur=itemTB.NoForm AND CONCAT('RB/',tbRB.NoForm)=itemJU.NoForm AND itemJU.KodeAkun='" & Valid(KodeAkunHutangTemp) & "'),0)),0), 0 " & _
                    '            "FROM tbterimabarang_item itemTB, tbju_item " & _
                    '            "WHERE itemTB.FB_Pemroses='" & Valid(pNewNoForm) & "' " & _
                    '            "  AND tbju_item.NoForm=CONCAT('TB/',itemTB.NoForm) " & _
                    '            "  AND tbju_item.KodeAkun='" & Valid(KodeAkunHutangTemp) & "' " & _
                    '            "GROUP BY tbju_item.KodeAkun;"

                    'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunHutangTemp) & "', '', " & _
                    '                "IFNULL(SUM(tbju_item.Kredit),0), 0, " & _
                    '                "IFNULL(SUM(tbju_item.KreditIDR),0), 0 " & _
                    '            "FROM tbju_item " & _
                    '            "WHERE NoForm IN (SELECT CONCAT('TB/',NoForm) FROM tbterimabarang_item WHERE FB_Pemroses='" & Valid(pNewNoForm) & "' GROUP BY NoForm) " & _
                    '            "  AND KodeAkun='" & Valid(KodeAkunHutangTemp) & "' " & _
                    '            "GROUP BY KodeAkun;"

                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunHutangTemp) & "', '', " & _
                                    "IFNULL(SUM(itemTB.HargaBeliNET/itemTB.QtyK*tbitem.QtyK),0), 0, " & _
                                    "IFNULL(SUM(itemTB.HargaBeliNET/itemTB.QtyK*tbitem.QtyK*tbTB.KursMU),0), 0 " & _
                                "FROM tbfakturbeli tbt, tbfakturbeli_item AS tbitem, tbterimabarang tbTB, tbterimabarang_item itemTB " & _
                                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbt.NoForm=tbitem.NoForm " & _
                                "  AND tbitem.TB_Terproses IS NOT NULL " & _
                                "  AND tbitem.TB_Terproses=tbTB.NoForm " & _
                                "  AND tbitem.TB_Terproses=itemTB.NoForm " & _
                                "  AND tbitem.TB_NoItem=itemTB.NoItem;"

                    '- - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - 
                    ''--> Jika selisih dengan Penerimaan Barang, sisanya masuk ke Persediaan
                    ''--> misal TB Rp500, FB Rp2000, Hutang Temp -Rp500, Persediaan +Rp1500
                    'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                    '                    "IFNULL((SELECT SUM(itemJU.Kredit-itemJU.Debet) FROM tbreturbeli tbRB, tbju_item itemJU WHERE tbRB.TB_Teretur=tbterimabarang.NoForm AND CONCAT('RB/',tbRB.NoForm)=itemJU.NoForm AND itemJU.KodeAkun=tbakun.Kode),0), 0, " & _
                    '                    "IFNULL((SELECT SUM(itemJU.KreditIDR-itemJU.DebetIDR) FROM tbreturbeli tbRB, tbju_item itemJU WHERE tbRB.TB_Teretur=tbterimabarang.NoForm AND CONCAT('RB/',tbRB.NoForm)=itemJU.NoForm AND itemJU.KodeAkun=tbakun.Kode),0), 0 " & _
                    '                "FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbbarang, tbakun, tbterimabarang " & _
                    '                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                    '                "  AND tbt.NoForm=tbitem.NoForm " & _
                    '                "  AND tbitem.TB_Terproses=tbterimabarang.NoForm " & _
                    '                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                    '                "  AND tbbarang.KodeTipeBarang='BRG' " & _
                    '                "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                    '                "GROUP BY tbbarang.KodeAkunInventori " & _
                    '                "ORDER BY tbbarang.KodeAkunInventori;"
                    'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '                 "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunBiayaServis, '', " & _
                    '                     "IFNULL((SELECT SUM(itemJU.Kredit-itemJU.Debet) FROM tbreturbeli tbRB, tbju_item itemJU WHERE tbRB.TB_Teretur=tbterimabarang.NoForm AND CONCAT('RB/',tbRB.NoForm)=itemJU.NoForm AND itemJU.KodeAkun=tbakun.Kode),0), 0, " & _
                    '                     "IFNULL((SELECT SUM(itemJU.KreditIDR-itemJU.DebetIDR) FROM tbreturbeli tbRB, tbju_item itemJU WHERE tbRB.TB_Teretur=tbterimabarang.NoForm AND CONCAT('RB/',tbRB.NoForm)=itemJU.NoForm AND itemJU.KodeAkun=tbakun.Kode),0), 0 " & _
                    '                 "FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbbarang, tbakun, tbterimabarang " & _
                    '                 "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                    '                 "  AND tbt.NoForm=tbitem.NoForm " & _
                    '                 "  AND tbitem.TB_Terproses=tbterimabarang.NoForm " & _
                    '                 "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                    '                 "  AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') " & _
                    '                 "  AND tbbarang.KodeAkunBiayaServis=tbakun.Kode " & _
                    '                 "GROUP BY tbbarang.KodeAkunBiayaServis " & _
                    '                 "ORDER BY tbbarang.KodeAkunBiayaServis;"
                    '- - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - - 
                    'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbju_item.KodeAkun, '', " & _
                    '                "0, IFNULL(SUM(tbju_item.Debet),0), " & _
                    '                "0, IFNULL(SUM(tbju_item.DebetIDR),0) " & _
                    '            "FROM tbterimabarang AS tbt, tbju_item, tbpemasok " & _
                    '            "WHERE tbt.FB_Pemroses='" & Valid(pNewNoForm) & "' " & _
                    '            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                    '            "  AND tbju_item.NoForm=CONCAT('TB/',tbt.NoForm) " & _
                    '            "  AND tbju_item.KodeAkun<>'" & Valid(KodeAkunHutangTemp) & "' " & _
                    '            "GROUP BY tbju_item.KodeAkun;"
                ElseIf pParam2 = "KN" Then
                    ''sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    ''            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunBarangKonsinyasiDariPemasok) & "', '', " & _
                    ''                "IFNULL(SUM(tbitem.QtyK*IFNULL(xhpp.HPPK,0)),0), 0, " & _
                    ''                "IFNULL(SUM(tbitem.QtyK*IFNULL(xhpp.HPPK,0)),0), 0 " & _
                    ''            "FROM tbfakturbeli_item AS tbitem, xhpp " & _
                    ''            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                    ''            "  AND tbitem.KN_Terproses=xhpp.NoForm " & _
                    ''            "  AND tbitem.KN_NoItem=xhpp.NoItem " & _
                    ''            "  AND xhpp.TipeForm='KN';"

                    ''"IFNULL(SUM(tbitem.QtyK*IFNULL(tbitem.HargaSatuanK,0)),0), 0, " & _
                    ''"IFNULL(SUM(tbitem.QtyK*IFNULL(tbitem.HargaSatuanK,0)),0), 0 " & _
                    ''sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    ''            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunBarangKonsinyasiDariPemasok) & "', '', " & _
                    ''                "IFNULL(SUM(tbitem.HargaBeliNET),0), 0, " & _
                    ''                "IFNULL(SUM(tbitem.HargaBeliNET),0), 0 " & _
                    ''            "FROM tbfakturbeli_item AS tbitem, xhpp " & _
                    ''            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                    ''            "  AND tbitem.KN_Terproses=xhpp.NoForm " & _
                    ''            "  AND tbitem.KN_NoItem=xhpp.NoItem " & _
                    ''            "  AND xhpp.TipeForm='KN';"
                    'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunBarangKonsinyasiDariPemasok) & "', '', " & _
                    '                "IFNULL(SUM(tbitem.HargaBeliNET),0), 0, " & _
                    '                "IFNULL(SUM(tbitem.HargaBeliNET*tbKN.KursMU),0), 0 " & _
                    '            "FROM tbfakturbeli tbt, tbfakturbeli_item AS tbitem, tbkonsinyasi tbKN " & _
                    '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                    '            "  AND tbt.NoForm=tbitem.NoForm " & _
                    '            "  AND tbitem.KN_Terproses IS NOT NULL " & _
                    '            "  AND tbitem.KN_Terproses=tbKN.NoForm;"
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunBarangKonsinyasiDariPemasok) & "', '', " & _
                                    "IFNULL(SUM(itemKN.HargaBeliNET/itemKN.QtyK*tbitem.QtyK),0), 0, " & _
                                    "IFNULL(SUM(itemKN.HargaBeliNET/itemKN.QtyK*tbitem.QtyK*tbKN.KursMU),0), 0 " & _
                                "FROM tbfakturbeli tbt, tbfakturbeli_item AS tbitem, tbkonsinyasi tbKN, tbkonsinyasi_item itemKN " & _
                                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbt.NoForm=tbitem.NoForm " & _
                                "  AND tbitem.KN_Terproses IS NOT NULL " & _
                                "  AND tbitem.KN_Terproses=tbKN.NoForm " & _
                                "  AND tbitem.KN_Terproses=itemKN.NoForm " & _
                                "  AND tbitem.KN_NoItem=itemKN.NoItem;"
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunDiskonPembelian) & "', '', " & _
                                    "IFNULL(SUM(tbitem.HargaBeliNET-itemKN.HargaBeliNET/itemKN.QtyK*tbitem.QtyK),0), 0, " & _
                                    "IFNULL(SUM((tbitem.HargaBeliNET-itemKN.HargaBeliNET/itemKN.QtyK*tbitem.QtyK)*tbKN.KursMU),0), 0 " & _
                                "FROM tbfakturbeli tbt, tbfakturbeli_item AS tbitem, tbkonsinyasi tbKN, tbkonsinyasi_item itemKN " & _
                                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbt.NoForm=tbitem.NoForm " & _
                                "  AND tbitem.KN_Terproses IS NOT NULL " & _
                                "  AND tbitem.KN_Terproses=tbKN.NoForm " & _
                                "  AND tbitem.KN_Terproses=itemKN.NoForm " & _
                                "  AND tbitem.KN_NoItem=itemKN.NoItem;"
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                    "IFNULL(SUM(tbitem.HargaBeliNET),0), 0, " & _
                                    "IFNULL(SUM(tbitem.HargaBeliNET*(tbt.KursMU-tbKN.KursMU)),0), 0 " & _
                                "FROM tbfakturbeli tbt, tbfakturbeli_item AS tbitem, tbkonsinyasi tbKN " & _
                                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbt.NoForm=tbitem.NoForm " & _
                                "  AND tbitem.KN_Terproses IS NOT NULL " & _
                                "  AND tbitem.KN_Terproses=tbKN.NoForm;"
                End If
            Else
                '"IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), 0, " & _
                '"IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), 0 " & _

                'UPDATE_2014-11-01
                'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                '                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                '                    "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0, " & _
                '                    "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0 " & _
                '                "FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbbarang, tbakun " & _
                '                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                '                "  AND tbt.NoForm=tbitem.NoForm " & _
                '                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                '                "  AND tbbarang.KodeTipeBarang='BRG' " & _
                '                "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                '                "GROUP BY tbbarang.KodeAkunInventori " & _
                '                "ORDER BY tbbarang.KodeAkunInventori;"
                'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                '             "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunBiayaServis, '', " & _
                '                 "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0, " & _
                '                 "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0 " & _
                '             "FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbbarang, tbakun " & _
                '             "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                '             "  AND tbt.NoForm=tbitem.NoForm " & _
                '             "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                '             "  AND tbbarang.KodeTipeBarang<>'BRG' " & _
                '             "  AND tbbarang.KodeAkunBiayaServis=tbakun.Kode " & _
                '             "GROUP BY tbbarang.KodeAkunBiayaServis " & _
                '             "ORDER BY tbbarang.KodeAkunBiayaServis;"
            End If
            If pParam1 = "I" Or pParam1 = "A" Then
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                    "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0, " & _
                                    "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0 " & _
                                "FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbbarang, tbakun " & _
                                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbt.NoForm=tbitem.NoForm " & _
                                "  AND (tbitem.TB_Terproses IS NULL AND tbitem.KN_Terproses IS NULL) " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbbarang.KodeTipeBarang='BRG' " & _
                                "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                                "GROUP BY tbbarang.KodeAkunInventori " & _
                                "ORDER BY tbbarang.KodeAkunInventori;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                 "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunBiayaServis, '', " & _
                                     "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0, " & _
                                     "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0 " & _
                                 "FROM tbfakturbeli AS tbt, tbfakturbeli_item AS tbitem, tbbarang, tbakun " & _
                                 "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                                 "  AND tbt.NoForm=tbitem.NoForm " & _
                                 "  AND (tbitem.TB_Terproses IS NULL AND tbitem.KN_Terproses IS NULL) " & _
                                 "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                 "  AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') " & _
                                 "  AND tbbarang.KodeAkunBiayaServis=tbakun.Kode " & _
                                 "GROUP BY tbbarang.KodeAkunBiayaServis " & _
                                 "ORDER BY tbbarang.KodeAkunBiayaServis;"
            End If

            sGL = sGL & "SET @KodeAkunInventori:=(SELECT KodeAkunInventori FROM tbumum);"
            '--------------------------------------------------------------------------------------------------
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbpajak.KodeAkunPajakMasukan IS NULL,@KodeAkunInventori,tbpajak.KodeAkunPajakMasukan), '', " & _
                            "tbt.TotalPajak*tbt.KursMU, 0, " & _
                            "tbt.TotalPajak*tbt.KursMU, 0 " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok, tbpajak " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.KodePajak=tbpajak.Kode " & _
                        "  AND tbt.TotalPajak>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), " & _
                                "IF(tbpajak.KodeAkunPajakMasukan IS NULL,@KodeAkunInventori,tbpajak.KodeAkunPajakMasukan), " & _
                                "'', " & _
                            "0, tbt.TotalPajak*tbt.KursMU, " & _
                            "0, tbt.TotalPajak*tbt.KursMU " & _
                        "FROM tbfakturbeli AS tbt, tbfakturbeli_item tbitem, tbbarang_detppn, tbpemasok, tbpajak " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.KodePajak=tbpajak.Kode " & _
                        "  AND tbt.TotalPajak>0 " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tbbarang_detppn.KodeBarang " & _
                        "  AND tbbarang_detppn.bPPNDibebaskan='1' " & _
                        "  AND @bukanPPNDibebaskan='0' " & _
                        "GROUP BY tbt.NoForm;"
            '--------------------------------------------------------------------------------------------------
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunBiayaKirim) & "', '', " & _
                            "tbt.BiayaKirim*tbt.KursMU, 0, " & _
                            "tbt.BiayaKirim*tbt.KursMU, 0 " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.BiayaKirim<>0 " & _
                        "  AND (SELECT COUNT(NoForm) FROM tbfbbiaya WHERE NoForm='" & Valid(pNewNoForm) & "')=0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbfbbiaya.KodeAkun, '', " & _
                            "tbfbbiaya.Jumlah*tbt.KursMU, 0, " & _
                            "tbfbbiaya.Jumlah*tbt.KursMU, 0 " & _
                        "FROM tbfakturbeli AS tbt, tbfbbiaya " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbfbbiaya.NoForm " & _
                        "  AND tbt.BiayaKirim<>0;"

            'sGL = sGL & "SELECT @JumlahSaldo:=tbt.JumlahSaldo/IF(tbt.KodeMU<>tbakun.Init_KodeMU AND tbakun.bRekeningKas='1',tbt.KursMU,1) " & _
            '             "FROM tbfakturbeli AS tbt, tbakun " & _
            '             "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '             "  AND tbt.KodeAkunSaldo=tbakun.Kode " & _
            '             "  AND tbt.JumlahSaldo<>0;"

            '"IFNULL(IFNULL(SUM(tbju_item.Kredit),0)-IFNULL((SELECT SUM(itemJU.DebetIDR-itemJU.KreditIDR) FROM tbreturbeli tbRB, tbju_item itemJU WHERE tbRB.TB_Teretur=tbt.NoForm AND CONCAT('RB/',tbRB.NoForm)=itemJU.NoForm AND itemJU.KodeAkun='" & Valid(KodeAkunHutangTemp) & "'),0),0), 0, " & _
            '"IFNULL(IFNULL(SUM(tbju_item.KreditIDR),0)-IFNULL((SELECT SUM(itemJU.DebetIDR-itemJU.KreditIDR) FROM tbreturbeli tbRB, tbju_item itemJU WHERE tbRB.TB_Teretur=tbt.NoForm AND CONCAT('RB/',tbRB.NoForm)=itemJU.NoForm AND itemJU.KodeAkun='" & Valid(KodeAkunHutangTemp) & "'),0),0), 0 " & _

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpemasok.KodeAkunHutang, '', " & _
                            "0, (tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)), " & _
                            "0, (tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))*tbt.KursMU " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)>0 " & _
                        "  AND tbpemasok.KodeAkunHutang IS NOT NULL;"

            'DEBET NOTE
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunDN) & "', '', " & _
            '                "0, FBDN.TotalDN/IF(tbt.bInclusive='1',(tbt.PersenPajak+100)/100,1)*tbt.KursMU, " & _
            '                "0, FBDN.TotalDN/IF(tbt.bInclusive='1',(tbt.PersenPajak+100)/100,1)*tbt.KursMU " & _
            '            "FROM tbfakturbeli AS tbt, (SELECT tbfbdn.NoFormFB, IFNULL(SUM(tbDN.TotalNET),0) TotalDN FROM tbfakturbeli tbDN, tbfbdn WHERE tbfbdn.NoFormFB='" & Valid(pNewNoForm) & "' AND tbDN.NoForm=tbfbdn.NoFormDN GROUP BY tbfbdn.NoFormFB) FBDN " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.NoForm=FBDN.NoFormFB " & _
            '            "  AND FBDN.TotalDN>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpemasok.KodeAkunHutang, 'Potong Debet Note', " & _
                            "0, FBDN.TotalDN/IF(tbt.bInclusive='1',(tbt.PersenPajak+100)/100,1)*tbt.KursMU, " & _
                            "0, FBDN.TotalDN/IF(tbt.bInclusive='1',(tbt.PersenPajak+100)/100,1)*tbt.KursMU " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok, (SELECT tbfbdn.NoFormFB, IFNULL(SUM(tbDN.TotalNET),0) TotalDN FROM tbfakturbeli tbDN, tbfbdn WHERE tbfbdn.NoFormFB='" & Valid(pNewNoForm) & "' AND tbDN.NoForm=tbfbdn.NoFormDN GROUP BY tbfbdn.NoFormFB) FBDN " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=FBDN.NoFormFB " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND FBDN.TotalDN>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpemasok.KodeAkunHutang, 'Potong Retur Pembelian', " & _
                            "0, FBDN.TotalRB/IF(tbt.bInclusive='1',(tbt.PersenPajak+100)/100,1)*tbt.KursMU, " & _
                            "0, FBDN.TotalRB/IF(tbt.bInclusive='1',(tbt.PersenPajak+100)/100,1)*tbt.KursMU " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok, (SELECT tbfbdn.NoFormFB, IFNULL(SUM(tbRB.TotalNET),0) TotalRB FROM tbreturbeli tbRB, tbfbdn WHERE tbfbdn.NoFormFB='" & Valid(pNewNoForm) & "' AND tbRB.NoForm=tbfbdn.NoFormRB GROUP BY tbfbdn.NoFormFB) FBDN " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=FBDN.NoFormFB " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND FBDN.TotalRB>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                            "tbt.JumlahSaldo, 0, " & _
                            "tbt.JumlahSaldo*tbt.KursMU, 0 " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahSaldo<>0 " & _
                        "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
            sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tbfakturbeli WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "',tbpemasok.KodeAkunUangMuka,tbt.KodeAkunVia1), '', " & _
                            "0, tbt.JumlahVia1, " & _
                            "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='FB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "'," & _
                                     "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='FB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                     "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*tbfb.KursMU),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='FB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tblb.JumlahOverpay*tblb.KursMU),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='FB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tbsvb.JumlahOverpay),0) FROM tbservispemasok AS tbsvb WHERE tbsvb.TipeFormUseOverpay='FB' AND tbsvb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*tba.T_KursMU),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='FB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                        "tbt.JumlahVia1*tbt.KursMU" & _
                                     ") " & _
                                  ") " & _
                               ") " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia1<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='FB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                   "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='FB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                      "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                         "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*IF(tbfb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfb.KodeMU,'='),-1),';',1)-tbfb.KursMU),0)),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='FB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tblb.JumlahOverpay*IF(tblb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblb.KodeMU,'='),-1),';',1)-tblb.KursMU),0)),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='FB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*IF(tba.T_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.T_KodeMU,'='),-1),';',1)-tba.T_KursMU),0)),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='FB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                      "0 " & _
                                   ") " & _
                               ") " & _
                            ") " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia1<>0 " & _
                        "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "' " & _
                        "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "',tbpemasok.KodeAkunUangMuka,tbt.KodeAkunVia2), '', " & _
                            "0, tbt.JumlahVia2, " & _
                            "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='FB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "'," & _
                                     "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='FB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                     "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*tbfb.KursMU),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='FB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tblb.JumlahOverpay*tblb.KursMU),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='FB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tbsvb.JumlahOverpay),0) FROM tbservispemasok AS tbsvb WHERE tbsvb.TipeFormUseOverpay='FB' AND tbsvb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*tba.T_KursMU),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='FB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                        "tbt.JumlahVia2*tbt.KursMU" & _
                                     ") " & _
                                  ") " & _
                               ") " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia2<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='FB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                   "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='FB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                      "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                         "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*IF(tbfb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfb.KodeMU,'='),-1),';',1)-tbfb.KursMU),0)),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='FB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tblb.JumlahOverpay*IF(tblb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblb.KodeMU,'='),-1),';',1)-tblb.KursMU),0)),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='FB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*IF(tba.T_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.T_KodeMU,'='),-1),';',1)-tba.T_KursMU),0)),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='FB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                      "0 " & _
                                   ") " & _
                               ") " & _
                            ") " & _
                        "FROM tbfakturbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia2<>0 " & _
                        "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "' " & _
                        "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "');"

            'Hutang Ekspedisi dari FBK
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), (SELECT _value FROM tbextra WHERE _key='KodeAkunBiayaEkspedisi'), '', " & _
                            "tbt.TotalFBK, 0, " & _
                            "tbt.TotalFBK, 0 " & _
                        "FROM tbfakturbeli AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.TipeKirim='I' " & _
                        "  AND tbt.TotalFBK<>0 " & _
                        "  AND tbt.bPostingHutangEkspedisi='1';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), (SELECT _value FROM tbextra WHERE _key='KodeAkunHutangEkspedisi'), '', " & _
                            "0, tbt.TotalFBK, " & _
                            "0, tbt.TotalFBK " & _
                        "FROM tbfakturbeli AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.TipeKirim='I' " & _
                        "  AND tbt.TotalFBK<>0 " & _
                        "  AND tbt.bPostingHutangEkspedisi='1';"
            ''''''
            'Seimbangkan Selisih
            sGL = sGL & "SET @noItemLRKurs:=0;"
            sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                               "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "ORDER BY NoItem ASC LIMIT 0,1;"
            sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                             "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                             "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                             "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "  AND NoItem=@noItemLRKurs;"

            '''''TOTALKAN LR KURS DLM 1 BARIS
            sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "GROUP BY KodeAkun;"
            sGL = sGL & "DELETE FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0), " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"


            'LR KURS
            sGL = sGL & "SELECT @jumSelisih:=IFNULL(SUM(KreditIDR-DebetIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=KreditIDR-@jumSelisih, Kredit=Kredit-@jumSelisih WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noAdjustSelisih AND @noItemLRKurs<>0;"


            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET Debet=@jumSaldo, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            'HUTANGONGKIR--->Posting ju_item kosong
            'KodeAkunHutang=NULL
            If HUTANGONGKIR <> vbNullString Then
                sGL = sGL & "DELETE FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND 1=(SELECT IF(tbpemasok.KodeAkunHutang IS NULL,1,0) FROM tbfakturbeli tbt, tbpemasok WHERE tbt.KodePemasok=tbpemasok.Kode AND tbt.NoForm='" & Valid(pNewNoForm) & "');"
            End If
        ElseIf pTipeForm = "FJ" Then
            '-----------------------------------------------------------------------------------------------------
            '-----------------------------------------------------------------------------------------------------
            '-----------------------------------------------------------------------------------------------------
            Dim sNoGL As String = "FJ/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "FJ/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @JumlahSaldo:=0, @noAdjustSelisih:=0, @jumSelisih:=0;"
            sGL = sGL & "SET @jumSaldo:=0, @noItemSaldo:=0, @noItemLRKurs:=0, @Selisih:=0, @SelisihIDR:=0, @TotLRKurs:=0;"
            sGL = sGL & "SET @bukanPPNDibebaskan:=IFNULL((SELECT '1' bAda " & _
                                                            "FROM tbfakturjual_item tbitem " & _
                                                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                                            "  AND tbitem.KodeBarang NOT IN (SELECT KodeBarang FROM tbbarang_detppn WHERE tbitem.KodeBarang=tbbarang_detppn.KodeBarang AND tbbarang_detppn.bPPNDibebaskan='1') " & _
                                                            "LIMIT 0,1 " & _
                                                         "),0);"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            'sGL = sGL & "SELECT @JumlahSaldo:=tbt.JumlahSaldo/IF(tbt.KodeMU<>tbakun.Init_KodeMU AND tbakun.bRekeningKas='1',tbt.KursMU,1) " & _
            '              "FROM tbfakturjual AS tbt, tbakun " & _
            '              "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '              "  AND tbt.KodeAkunSaldo=tbakun.Kode " & _
            '              "  AND tbt.JumlahSaldo<>0;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, '', " & _
            '                "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)-IF(tbpelanggan.KodeTipePajak='05' OR tbpelanggan.KodeTipePajak='06',tbt.TotalPajak,0)), 0, " & _
            '                "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)-IF(tbpelanggan.KodeTipePajak='05' OR tbpelanggan.KodeTipePajak='06',tbt.TotalPajak,0))*tbt.KursMU, 0 " & _
            '            "FROM tbfakturjual AS tbt, tbpelanggan " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
            '            "  AND tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, '', " & _
                            "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)-IF(@bukanPPNDibebaskan='1' AND (tbpelanggan.KodeTipePajak='05' OR tbpelanggan.KodeTipePajak='06'),tbt.TotalPajak,0)), 0, " & _
                            "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)-IF(@bukanPPNDibebaskan='1' AND (tbpelanggan.KodeTipePajak='05' OR tbpelanggan.KodeTipePajak='06'),tbt.TotalPajak,0))*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "',tbpelanggan.KodeAkunUangMuka,tbt.KodeAkunVia1), '', " & _
                            "tbt.JumlahVia1, 0, " & _
                            "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='FJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                               "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                  "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='FJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                    "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*tbfj.KursMU),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='FJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tblj.JumlahOverpay*tblj.KursMU),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='FJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tbsvj.JumlahOverpay),0) FROM tbservispelanggan AS tbsvj WHERE tbsvj.TipeFormUseOverpay='FJ' AND tbsvj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*tba.K_KursMU),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='FJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                    "tbt.JumlahVia1*tbt.KursMU" & _
                                  ") " & _
                               ") " & _
                            "), 0 " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.JumlahVia1<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='FJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                               "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                  "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='FJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                  "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                    "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*IF(tbfj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfj.KodeMU,'='),-1),';',1)-tbfj.KursMU),0)),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='FJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                    " (SELECT IFNULL(SUM(tblj.JumlahOverpay*IF(tblj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblj.KodeMU,'='),-1),';',1)-tblj.KursMU),0)),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='FJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                    " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*IF(tba.K_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.K_KodeMU,'='),-1),';',1)-tba.K_KursMU),0)),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='FJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                    "0 " & _
                                  ") " & _
                               ") " & _
                            "), 0 " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.JumlahVia1<>0 " & _
                        "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "' " & _
                        "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "',tbpelanggan.KodeAkunUangMuka,tbt.KodeAkunVia2), '', " & _
                            "tbt.JumlahVia2, 0, " & _
                            "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='FJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                               "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                  "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='FJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                    "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*tbfj.KursMU),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='FJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tblj.JumlahOverpay*tblj.KursMU),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='FJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tbsvj.JumlahOverpay),0) FROM tbservispelanggan AS tbsvj WHERE tbsvj.TipeFormUseOverpay='FJ' AND tbsvj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*tba.K_KursMU),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='FJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                    "tbt.JumlahVia2*tbt.KursMU" & _
                                  ") " & _
                               ") " & _
                            "), 0 " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.JumlahVia2<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='FJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                               "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                  "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='FJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                  "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                    "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*IF(tbfj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfj.KodeMU,'='),-1),';',1)-tbfj.KursMU),0)),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='FJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                    " (SELECT IFNULL(SUM(tblj.JumlahOverpay*IF(tblj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblj.KodeMU,'='),-1),';',1)-tblj.KursMU),0)),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='FJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                    " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*IF(tba.K_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.K_KodeMU,'='),-1),';',1)-tba.K_KursMU),0)),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='FJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                    "0 " & _
                                  ") " & _
                               ") " & _
                            "), 0 " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.JumlahVia2<>0 " & _
                        "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "' " & _
                        "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunDiskonPenjualan) & "', '', " & _
                            "tbt.TotalDiskon2*tbt.KursMU, 0, " & _
                            "tbt.TotalDiskon2*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.TotalDiskon2<>0;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunCN) & "', '', " & _
            '                "FJCN.TotalCN*tbt.KursMU, 0, " & _
            '                "FJCN.TotalCN*tbt.KursMU, 0 " & _
            '            "FROM tbfakturjual AS tbt, (SELECT tbfjcn.NoFormFJ, IFNULL(SUM(tbCN.TotalNET),0) TotalCN FROM tbfakturjual tbCN, tbfjcn WHERE tbfjcn.NoFormFJ='" & Valid(pNewNoForm) & "' AND tbCN.NoForm=tbfjcn.NoFormCN GROUP BY tbfjcn.NoFormFJ) FJCN " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.NoForm=FJCN.NoFormFJ " & _
            '            "  AND FJCN.TotalCN>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, 'Potong Credit Note', " & _
                            "FJCN.TotalCN*tbt.KursMU, 0, " & _
                            "FJCN.TotalCN*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan, (SELECT tbfjcn.NoFormFJ, IFNULL(SUM(tbCN.TotalNET),0) TotalCN FROM tbfakturjual tbCN, tbfjcn WHERE tbfjcn.NoFormFJ='" & Valid(pNewNoForm) & "' AND tbCN.NoForm=tbfjcn.NoFormCN GROUP BY tbfjcn.NoFormFJ) FJCN " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=FJCN.NoFormFJ " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND FJCN.TotalCN>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, 'Potong Retur Penjualan', " & _
                            "FJCN.TotalRJ*tbt.KursMU, 0, " & _
                            "FJCN.TotalRJ*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan, (SELECT tbfjcn.NoFormFJ, IFNULL(SUM(tbRJ.TotalNET),0) TotalRJ FROM tbreturjual tbRJ, tbfjcn WHERE tbfjcn.NoFormFJ='" & Valid(pNewNoForm) & "' AND tbRJ.NoForm=tbfjcn.NoFormRJ GROUP BY tbfjcn.NoFormFJ) FJCN " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=FJCN.NoFormFJ " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND FJCN.TotalRJ>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPendapatanKirim) & "', '', " & _
                            "0, tbt.BiayaKirim*tbt.KursMU, " & _
                            "0, tbt.BiayaKirim*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.BiayaKirim<>0 " & _
                        "  AND (SELECT COUNT(NoForm) FROM tbfjbiaya WHERE NoForm='" & Valid(pNewNoForm) & "')=0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbfjbiaya.KodeAkun, '', " & _
                            "0, tbfjbiaya.Jumlah*tbt.KursMU, " & _
                            "0, tbfjbiaya.Jumlah*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbfjbiaya " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbfjbiaya.NoForm " & _
                        "  AND tbt.BiayaKirim<>0;"

            sGL = sGL & "SET @KodeAkunPenjualan:=(SELECT KodeAkunPenjualan FROM tbumum);"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPPNDipungutBendaharawan) & "', '', " & _
                            "tbt.TotalPajak*tbt.KursMU, 0, " & _
                            "tbt.TotalPajak*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan, tbpajak " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.KodePajak=tbpajak.Kode " & _
                        "  AND tbt.TotalPajak>0 " & _
                        "  AND @bukanPPNDibebaskan='1' " & _
                        "  AND (tbpelanggan.KodeTipePajak='05' OR tbpelanggan.KodeTipePajak='06');"
            '-----------------------------------------------------------------------------------------------------------------
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), " & _
                                "'" & Valid(KodeAkunPPNDibebaskan) & "', " & _
                                "'', " & _
                            "tbt.TotalPajak*tbt.KursMU, 0, " & _
                            "tbt.TotalPajak*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbfakturjual_item tbitem, tbbarang_detppn, tbpelanggan, tbpajak " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.KodePajak=tbpajak.Kode " & _
                        "  AND tbt.TotalPajak>0 " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tbbarang_detppn.KodeBarang " & _
                        "  AND tbbarang_detppn.bPPNDibebaskan='1' " & _
                        "  AND @bukanPPNDibebaskan='0' " & _
                        "GROUP BY tbt.NoForm;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), " & _
                                "IF(tbpajak.KodeAkunPajakKeluaran IS NULL,@KodeAkunPenjualan,tbpajak.KodeAkunPajakKeluaran), " & _
                                "'', " & _
                            "0, tbt.TotalPajak*tbt.KursMU, " & _
                            "0, tbt.TotalPajak*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan, tbpajak " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.KodePajak=tbpajak.Kode " & _
                        "  AND tbt.TotalPajak>0;"
            '-----------------------------------------------------------------------------------------------------------------
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                            "0, tbt.JumlahSaldo, " & _
                            "0, tbt.JumlahSaldo*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbpelanggan, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.JumlahSaldo<>0 " & _
                        "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
            sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tbfakturjual WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunDiskonPenjualan, '', " & _
                            "IFNULL(SUM(tbitem.NETDiskonItem),0)*tbt.KursMU AS NETDiskonItem, 0, " & _
                            "IFNULL(SUM(tbitem.NETDiskonItem),0)*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem, tbbarang, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND (tbbarang.KodeTipeBarang='BRG' OR tbbarang.KodeTipeBarang='PKT') " & _
                        "  AND tbbarang.KodeAkunDiskonPenjualan=tbakun.Kode " & _
                        "  AND tbt.TotalNET<>0 " & _
                        "GROUP BY tbbarang.KodeAkunDiskonPenjualan " & _
                        "HAVING NETDiskonItem>0 " & _
                        "ORDER BY tbbarang.KodeAkunDiskonPenjualan;"
            '-----------------------------------------------------------------------------------------------------------------
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, '', " & _
            '                "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)-IF(tbpelanggan.KodeTipePajak='05' OR tbpelanggan.KodeTipePajak='06',tbt.TotalPajak,0)), 0, " & _
            '                "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)-IF(tbpelanggan.KodeTipePajak='05' OR tbpelanggan.KodeTipePajak='06',tbt.TotalPajak,0))*tbt.KursMU, 0 " & _
            '            "FROM tbfakturjual AS tbt, tbfakturjual_item tbitem, tbpelanggan " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
            '            "  AND tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)>0 " & _
            '            "  AND tbt.NoForm=tbitem.NoForm " & _
            '            "  AND tbitem.KodeBarang NOT IN (SELECT KodeBarang FROM tbbarang_detppn WHERE KodeBarang=tbitem.KodeBarang) " & _
            '            "GROUP BY tbt.NoForm;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, '', " & _
            '                "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)-tbt.TotalPajak), 0, " & _
            '                "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)-tbt.TotalPajak)*tbt.KursMU, 0 " & _
            '            "FROM tbfakturjual AS tbt, tbfakturjual_item tbitem, tbbarang_detppn, tbpelanggan " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
            '            "  AND tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)>0 " & _
            '            "  AND tbt.NoForm=tbitem.NoForm " & _
            '            "  AND tbitem.KodeBarang=tbbarang_detppn.KodeBarang " & _
            '            "  AND tbbarang_detppn.bPPNDibebaskan='1' " & _
            '            "GROUP BY tbt.NoForm;"
            '-----------------------------------------------------------------------------------------------------------------
            'PPN Dibebaskan
            ''"0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU, " & _
            ''"0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU " & _
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunPenjualan, '', " & _
            '                "0, IFNULL(SUM(tbitem.HargaJualDPP+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU, " & _
            '                "0, IFNULL(SUM(tbitem.HargaJualDPP+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU " & _
            '            "FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem, tbbarang, tbakun " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.NoForm=tbitem.NoForm " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND (tbbarang.KodeTipeBarang='BRG' OR tbbarang.KodeTipeBarang='PKT') " & _
            '            "  AND tbbarang.KodeAkunPenjualan=tbakun.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunPenjualan " & _
            '            "ORDER BY tbbarang.KodeAkunPenjualan;"
            ''"0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, " & _
            ''"0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU " & _
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunPenjualanServis, '', " & _
            '                "0, IFNULL(SUM(tbitem.HargaJualDPP+tbitem.NETDiskonFaktur),0)*tbt.KursMU, " & _
            '                "0, IFNULL(SUM(tbitem.HargaJualDPP+tbitem.NETDiskonFaktur),0)*tbt.KursMU " & _
            '            "FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem, tbbarang, tbakun " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.NoForm=tbitem.NoForm " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') " & _
            '            "  AND tbbarang.KodeAkunPenjualanServis=tbakun.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunPenjualanServis " & _
            '            "ORDER BY tbbarang.KodeAkunPenjualanServis;"

            '"0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU, " & _
            '"0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU " & _
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunPenjualan, '', " & _
                            "0, IFNULL(SUM(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',tbitem.JumlahHargaNET,tbitem.HargaJualDPP)+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU, " & _
                            "0, IFNULL(SUM(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',tbitem.JumlahHargaNET,tbitem.HargaJualDPP)+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem, tbbarang LEFT JOIN tbbarang_detppn ON tbbarang.Kode=tbbarang_detppn.KodeBarang, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND (tbbarang.KodeTipeBarang='BRG' OR tbbarang.KodeTipeBarang='PKT') " & _
                        "  AND tbbarang.KodeAkunPenjualan=tbakun.Kode " & _
                        "  AND tbt.TotalNET<>0 " & _
                        "GROUP BY tbbarang.KodeAkunPenjualan " & _
                        "ORDER BY tbbarang.KodeAkunPenjualan;"
            '"0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, " & _
            '"0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU " & _
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunPenjualanServis, '', " & _
                            "0, IFNULL(SUM(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',tbitem.JumlahHargaNET,tbitem.HargaJualDPP)+tbitem.NETDiskonFaktur),0)*tbt.KursMU, " & _
                            "0, IFNULL(SUM(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',tbitem.JumlahHargaNET,tbitem.HargaJualDPP)+tbitem.NETDiskonFaktur),0)*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbfakturjual_item AS tbitem, tbbarang LEFT JOIN tbbarang_detppn ON tbbarang.Kode=tbbarang_detppn.KodeBarang, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') " & _
                        "  AND tbbarang.KodeAkunPenjualanServis=tbakun.Kode " & _
                        "  AND tbt.TotalNET<>0 " & _
                        "GROUP BY tbbarang.KodeAkunPenjualanServis " & _
                        "ORDER BY tbbarang.KodeAkunPenjualanServis;"


            'KARTU_EDC
            '''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia1, 'EDC Charge Customer', " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, 0, " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='FJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunPendapatan, 'EDC Charge Customer', " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='FJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia2, 'EDC Charge Customer', " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, 0, " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='FJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunPendapatan, 'EDC Charge Customer', " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='FJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunBiaya, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, 0, " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='FJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbayaredc.KodeAkunVia, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='FJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunBiaya, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, 0, " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, 0 " & _
                        "FROM tbfakturjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='FJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbayaredc.KodeAkunVia, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU " & _
                        "FROM tbfakturjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='FJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia;"
            '''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''

            sGL = sGL & "SET @noAdjustSelisih:=@no;"

            If pParam2 = "KB" Then
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPendapatanTemp) & "', '', " & _
                                "IFNULL(SUM(IFNULL(tbju_item.Kredit,0)-IFNULL((SELECT SUM(itemJU.Debet-itemJU.Kredit) FROM tbreturjual tbRJ, tbju_item itemJU WHERE tbRJ.KB_Teretur=tbt.NoForm AND CONCAT('RJ/',tbRJ.NoForm)=itemJU.NoForm AND itemJU.KodeAkun='" & Valid(KodeAkunPendapatanTemp) & "'),0)),0), 0, " & _
                                "IFNULL(SUM(IFNULL(tbju_item.KreditIDR,0)-IFNULL((SELECT SUM(itemJU.DebetIDR-itemJU.KreditIDR) FROM tbreturjual tbRJ, tbju_item itemJU WHERE tbRJ.KB_Teretur=tbt.NoForm AND CONCAT('RJ/',tbRJ.NoForm)=itemJU.NoForm AND itemJU.KodeAkun='" & Valid(KodeAkunPendapatanTemp) & "'),0)),0), 0 " & _
                            "FROM tbkirimbarang AS tbt, tbju_item, tbpelanggan " & _
                            "WHERE tbt.FJ_Pemroses='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbju_item.NoForm=CONCAT('KB/',tbt.NoForm) " & _
                            "  AND tbju_item.KodeAkun='" & Valid(KodeAkunPendapatanTemp) & "' " & _
                            "GROUP BY tbju_item.KodeAkun;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPiutangTemp) & "', '', " & _
                                "0, IFNULL(SUM(IFNULL(tbju_item.Debet,0)-IFNULL((SELECT SUM(itemJU.Kredit-itemJU.Debet) FROM tbreturjual tbRJ, tbju_item itemJU WHERE tbRJ.KB_Teretur=tbt.NoForm AND CONCAT('RJ/',tbRJ.NoForm)=itemJU.NoForm AND itemJU.KodeAkun='" & Valid(KodeAkunPiutangTemp) & "'),0)),0), " & _
                                "0, IFNULL(SUM(IFNULL(tbju_item.DebetIDR,0)-IFNULL((SELECT SUM(itemJU.KreditIDR-itemJU.DebetIDR) FROM tbreturjual tbRJ, tbju_item itemJU WHERE tbRJ.KB_Teretur=tbt.NoForm AND CONCAT('RJ/',tbRJ.NoForm)=itemJU.NoForm AND itemJU.KodeAkun='" & Valid(KodeAkunPiutangTemp) & "'),0)),0) " & _
                            "FROM tbkirimbarang AS tbt, tbju_item, tbpelanggan " & _
                            "WHERE tbt.FJ_Pemroses='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbju_item.NoForm=CONCAT('KB/',tbt.NoForm) " & _
                            "  AND tbju_item.KodeAkun='" & Valid(KodeAkunPiutangTemp) & "' " & _
                            "GROUP BY tbju_item.KodeAkun;"
            ElseIf pParam2 = "KN" Then
                If Not pFJRJPostingPaymentOnly Then
                    'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
                    '                "IFNULL(SUM(tbitem.QtyK*IFNULL(" & IIf(bHPPFBK, "xhpp.AvgHargaBeliK", "xhpp.HPPK") & ",0)),0), 0, " & _
                    '                "IFNULL(SUM(tbitem.QtyK*IFNULL(" & IIf(bHPPFBK, "xhpp.AvgHargaBeliK", "xhpp.HPPK") & ",0)),0), 0 " & _
                    '            "FROM tbfakturjual_item AS tbitem, xhpp, tbbarang, tbakun " & _
                    '            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                    '            "  AND tbitem.KN_Terproses=xhpp.NoForm " & _
                    '            "  AND tbitem.KN_NoItem=xhpp.NoItem " & _
                    '            "  AND xhpp.TipeForm='KN' " & _
                    '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                    '            "  AND xhpp.KodeBarang=tbbarang.Kode " & _
                    '            "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
                    '            "GROUP BY tbbarang.KodeAkunHPP " & _
                    '            "ORDER BY tbbarang.KodeAkunHPP;"
                    Dim sHPP_KN As String = vbNullString
                    sHPP_KN = "(SELECT * FROM (" & _
                                    "SELECT tbt.NoForm, tbt.TglForm, hpp1.TglForm TglHPP, tbitem.KodeBarang, tbitem.NoItem, hpp1.HPPK, hpp1.FBKK, hpp1.AvgHargaBeliK " & _
                                    "FROM tbkonsinyasi tbt " & _
                                    "LEFT JOIN tbkonsinyasi_item tbitem ON tbt.NoForm=tbitem.NoForm " & _
                                    "LEFT JOIN " & _
                                         "(SELECT * FROM (" & _
                                             "(SELECT CAST('2000-01-01' AS DATE) TglForm, KodeBarang, HPPK, FBKK, AvgHargaBeliK FROM tbqty WHERE KodeGudang='" & Valid(KodeGudang) & "') " & _
                                             "UNION ALL " & _
                                             "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='FB' AND t1.NoForm=t2.NoForm  AND (t1.TipeKirim='I' OR t1.TipeKirim='A') AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL)) " & _
                                             "UNION ALL " & _
                                             "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbterimabarang t1, tbterimabarang_item t2 WHERE t1.NoForm=t2.NoForm) " & _
                                             "UNION ALL " & _
                                             "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbrepacking t1, tbrepacking_item t2 WHERE t1.NoForm=t2.NoForm AND t2.QtyR>0) " & _
                                             "UNION ALL " & _
                                             "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbkonsinyasi t1, tbkonsinyasi_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TipeKonsinyasi='S') " & _
                                             "UNION ALL " & _
                                             "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='DN' AND t1.TipePilih='PD' AND t1.NoForm=t2.NoForm) " & _
                                             ") hpp0 " & _
                                         "ORDER BY TglForm DESC) hpp1 " & _
                                         "ON tbitem.KodeBarang=hpp1.KodeBarang AND tbt.TglForm>=hpp1.TglForm " & _
                                    "WHERE tbt.NoForm IN (SELECT tItem1.KN_Terproses FROM tbfakturjual_item tItem1 WHERE tItem1.NoForm='" & Valid(pNewNoForm) & "' AND tItem1.KN_Terproses=tbt.NoForm GROUP BY tItem1.KN_Terproses)" & _
                                    "ORDER BY TglHPP DESC) ttt " & _
                                    "GROUP BY NoForm, KodeBarang, NoItem " & _
                                "ORDER BY NoForm, NoItem) tHPP "

                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
                                    "IFNULL(SUM(tbitem.QtyK*IFNULL(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & ",0)),0), 0, " & _
                                    "IFNULL(SUM(tbitem.QtyK*IFNULL(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & ",0)),0), 0 " & _
                                "FROM tbfakturjual_item AS tbitem, tbbarang, tbakun, " & _
                                      sHPP_KN & " " & _
                                "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbitem.KN_Terproses=tHPP.NoForm " & _
                                "  AND tbitem.KN_NoItem=tHPP.NoItem " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
                                "GROUP BY tbbarang.KodeAkunHPP " & _
                                "ORDER BY tbbarang.KodeAkunHPP;"
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunBarangKonsinyasiKePelanggan) & "', '', " & _
                                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                                "FROM tbfakturjual_item AS tbitem, " & _
                                      sHPP_KN & " " & _
                                "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbitem.KN_Terproses=tHPP.NoForm " & _
                                "  AND tbitem.KN_NoItem=tHPP.NoItem;"
                End If
            Else
                'UPDATE_2014-11-01
                'PINDAH KE BAWAH
            End If

            'UPDATE_2014-11-01
            'Kasus: FJ pilih KB, tapi ada item lain yg diinput sebagai tambahan
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
            '                "IFNULL(SUM(tbitem.QtyK*IFNULL((SELECT " & IIf(bHPPFBK, "xhpp.AvgHargaBeliK", "xhpp.HPPK") & " FROM xhpp WHERE xhpp.KodeBarang=tbitem.KodeBarang AND xhpp.IDUrut='" & pIDUrut & "' AND xhpp.TipeForm='FJ' AND xhpp.NoForm=tbitem.NoForm AND xhpp.NoItem=tbitem.NoItem),0)),0), 0, " & _
            '                "IFNULL(SUM(tbitem.QtyK*IFNULL((SELECT " & IIf(bHPPFBK, "xhpp.AvgHargaBeliK", "xhpp.HPPK") & " FROM xhpp WHERE xhpp.KodeBarang=tbitem.KodeBarang AND xhpp.IDUrut='" & pIDUrut & "' AND xhpp.TipeForm='FJ' AND xhpp.NoForm=tbitem.NoForm AND xhpp.NoItem=tbitem.NoItem),0)),0), 0 " & _
            '            "FROM tbfakturjual_item AS tbitem, tbbarang, tbakun " & _
            '            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND (tbitem.KB_Terproses IS NULL AND tbitem.KN_Terproses IS NULL) " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunHPP " & _
            '            "ORDER BY tbbarang.KodeAkunHPP;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
            '                "0, IFNULL(SUM(tbitem.QtyK*IFNULL((SELECT " & IIf(bHPPFBK, "xhpp.AvgHargaBeliK", "xhpp.HPPK") & " FROM xhpp WHERE xhpp.KodeBarang=tbitem.KodeBarang AND xhpp.IDUrut='" & pIDUrut & "' AND xhpp.TipeForm='FJ' AND xhpp.NoForm=tbitem.NoForm AND xhpp.NoItem=tbitem.NoItem),0)),0), " & _
            '                "0, IFNULL(SUM(tbitem.QtyK*IFNULL((SELECT " & IIf(bHPPFBK, "xhpp.AvgHargaBeliK", "xhpp.HPPK") & " FROM xhpp WHERE xhpp.KodeBarang=tbitem.KodeBarang AND xhpp.IDUrut='" & pIDUrut & "' AND xhpp.TipeForm='FJ' AND xhpp.NoForm=tbitem.NoForm AND xhpp.NoItem=tbitem.NoItem),0)),0) " & _
            '            "FROM tbfakturjual_item AS tbitem, tbbarang, tbakun " & _
            '            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND (tbitem.KB_Terproses IS NULL AND tbitem.KN_Terproses IS NULL) " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunInventori " & _
            '            "ORDER BY tbbarang.KodeAkunInventori;"

            If pParam1 = "L" _
            And bFJLTidakKurangiQtyReady _
            Then
            Else
                If Not pFJRJPostingPaymentOnly Then
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
                                    "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
                                    "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
                                "FROM tbfakturjual_item AS tbitem, tbbarang, tbakun, " & _
                                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbfakturjual_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                                "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND (tbitem.KB_Terproses IS NULL AND tbitem.KN_Terproses IS NULL) " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                                "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
                                "GROUP BY tbbarang.KodeAkunHPP " & _
                                "ORDER BY tbbarang.KodeAkunHPP;"
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                                "FROM tbfakturjual_item AS tbitem, tbbarang, tbakun, " & _
                                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbfakturjual_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                                "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND (tbitem.KB_Terproses IS NULL AND tbitem.KN_Terproses IS NULL) " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                                "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                                "GROUP BY tbbarang.KodeAkunInventori " & _
                                "ORDER BY tbbarang.KodeAkunInventori;"
                End If
            End If

            ''''''
            'Seimbangkan Selisih
            sGL = sGL & "SET @noItemLRKurs:=0;"
            sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                               "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "ORDER BY NoItem ASC LIMIT 0,1;"
            sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                             "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                             "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                             "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "  AND NoItem=@noItemLRKurs;"
            '''''TOTALKAN LR KURS DLM 1 BARIS
            sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "GROUP BY KodeAkun;"
            sGL = sGL & "DELETE FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0), " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"


            'LR KURS
            sGL = sGL & "SELECT @jumSelisih:=IFNULL(SUM(KreditIDR-DebetIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=KreditIDR-@jumSelisih, Kredit=Kredit-@jumSelisih WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noAdjustSelisih AND @noItemLRKurs<>0;"


            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET Debet=0, Kredit=@jumSaldo WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            '-----------------------------------------------------------------------------------------------------
            '-----------------------------------------------------------------------------------------------------
            '-----------------------------------------------------------------------------------------------------
        ElseIf pTipeForm = "M" Then
            Dim sNoGLDari As String = "M/" & pNewNoForm & "/K"
            Dim sNoGLTuju As String = "M/" & pNewNoForm & "/T"
            _NoGL = sNoGLDari
            Dim sOldGLDari As String = "M/" & pOldNoForm & "/K"
            Dim sOldGLTuju As String = "M/" & pOldNoForm & "/T"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGLDari) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGLDari) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGLTuju) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGLTuju) & "';"

            '
            DB_IPSERVER = sIpServer
            DB_PORT = sPort
            DB_USERNAME = sUsername
            DB_PASSWORD = sPassword
            DB_DATABASE = sDatabase

            Dim DB As New clsDB
            Dim tbl As New DataTable
            Dim sKet As String = vbNullString
            tbl = DB.ExecuteQuery("SELECT KodeGudangDari, KodeGudangTuju FROM tbmutasigudang WHERE NoForm='" & Valid(pNewNoForm) & "'")
            'MsgBox("SELECT KodeGudangDari, KodeGudangTuju FROM tbmutasigudang WHERE NoForm='" & Valid(pNewNoForm) & "'")
            If tbl Is Nothing Then
            Else
                If tbl.Rows.Count = 0 Then
                Else
                    sKet = "Mutasi dari " & tbl.Rows(0).Item("KodeGudangDari").ToString & " ke " & tbl.Rows(0).Item("KodeGudangTuju").ToString
                End If
            End If

            If bPakaiCabang Then
                'KIRIM
                sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGLDari) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
                sGL = sGL & "UPDATE tbju, tbmutasigudang, tbgudang " & _
                            "SET tbju.KodeCabang=tbgudang.KodeCabang " & _
                            "WHERE tbju.NoForm='" & Valid(sNoGLDari) & "' " & _
                            "  AND tbmutasigudang.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbmutasigudang.KodeGudangDari=tbgudang.Kode;"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGLDari) & "', (@no:=@no+1), '" & Valid(KodeAkunMutasiGudang) & "', '" & Valid(sKet) & "', " & _
                                "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
                                "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
                            "FROM tbmutasigudang_item AS tbitem, tbbarang, " & _
                                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbmutasigudang_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND tbbarang.KodeTipeBarang='BRG' " & _
                            "GROUP BY tbitem.NoForm;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGLDari) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '" & Valid(sKet) & "', " & _
                                "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                                "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                            "FROM tbmutasigudang_item AS tbitem, tbbarang, tbakun, " & _
                                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbmutasigudang_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                            "GROUP BY tbbarang.KodeAkunInventori " & _
                            "ORDER BY tbbarang.KodeAkunInventori;"

                'LR PEMBULATAN
                sGL = sGL & "SET @jumBulat:=0;"
                sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGLDari) & "';"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "VALUES ('" & Valid(sNoGLDari) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '" & Valid(sKet) & "', " & _
                                    "0, @jumBulat, 0, @jumBulat);"


                sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGLDari) & "' AND Debet<0;"
                sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGLDari) & "' AND Kredit<0;"
                sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGLDari) & "' AND DebetIDR<0;"
                sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGLDari) & "' AND KreditIDR<0;"

                sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                            "WHERE tbju.NoForm='" & Valid(sNoGLDari) & "';"
                sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGLDari) & "';"
                sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=KreditIDR AND NoForm='" & Valid(sNoGLDari) & "';"
                '-----------------------------------------------------------------------------------------------------------
                'TERIMA
                sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGLTuju) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
                'sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGLTuju) & "';"
                sGL = sGL & "UPDATE tbju, tbmutasigudang, tbgudang " & _
                            "SET tbju.KodeCabang=tbgudang.KodeCabang " & _
                            "WHERE tbju.NoForm='" & Valid(sNoGLTuju) & "' " & _
                            "  AND tbmutasigudang.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbmutasigudang.KodeGudangTuju=tbgudang.Kode;"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGLTuju) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '" & Valid(sKet) & "', " & _
                                "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
                                "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
                            "FROM tbmutasigudang_item AS tbitem, tbbarang, tbakun, " & _
                                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbmutasigudang_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                            "GROUP BY tbbarang.KodeAkunInventori " & _
                            "ORDER BY tbbarang.KodeAkunInventori;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGLTuju) & "', (@no:=@no+1), '" & Valid(KodeAkunMutasiGudang) & "', '" & Valid(sKet) & "', " & _
                                "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                                "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                            "FROM tbmutasigudang_item AS tbitem, tbbarang, " & _
                                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbmutasigudang_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND tbbarang.KodeTipeBarang='BRG' " & _
                            "GROUP BY tbitem.NoForm;"

                'LR PEMBULATAN
                sGL = sGL & "SET @jumBulat:=0;"
                sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGLTuju) & "';"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "VALUES ('" & Valid(sNoGLTuju) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '" & Valid(sKet) & "', " & _
                                    "0, @jumBulat, 0, @jumBulat);"

                sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGLTuju) & "' AND Debet<0;"
                sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGLTuju) & "' AND Kredit<0;"
                sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGLTuju) & "' AND DebetIDR<0;"
                sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGLTuju) & "' AND KreditIDR<0;"

                sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                            "WHERE tbju.NoForm='" & Valid(sNoGLTuju) & "';"
                sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGLTuju) & "';"
                sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=KreditIDR AND NoForm='" & Valid(sNoGLTuju) & "';"
            End If
        ElseIf pTipeForm = "U" Then
            Dim sNoGL As String = "U/" & pNewNoForm
            _NoGL = sNoGL
            Dim sOldGL As String = "U/" & pOldNoForm
            sGL = sGL & "SET @KodeBiaya:='" & Valid(KodeAkunHPP) & "', @DebetBiaya:='', @no:=0;"
            sGL = sGL & "SELECT @KodeBiaya:=KodeAkunBiaya FROM tbitemused WHERE NoForm='" & Valid(pNewNoForm) & "' AND bCentangHPP='0';"
            sGL = sGL & "SELECT @DebetBiaya:=TotalBiaya FROM tbitemused WHERE NoForm='" & Valid(pNewNoForm) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            'sGL = sGL & "INSERT INTO tbju_item VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), @KodeBiaya, '', @DebetBiaya, 0, @DebetBiaya, 0);"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', 0, IFNULL(SUM(tbitem.JumlahHargaNET),0), 0, IFNULL(SUM(tbitem.JumlahHargaNET),0) " & _
            '            "FROM tbitemused_item AS tbitem, tbbarang, tbakun " & _
            '            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunInventori " & _
            '            "ORDER BY tbbarang.KodeAkunInventori;"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), @KodeBiaya, '', " & _
                            "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
                            "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
                        "FROM tbitemused_item AS tbitem, tbbarang, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbitemused_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeTipeBarang='BRG' " & _
                        "GROUP BY tbitem.NoForm;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                            "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                            "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                        "FROM tbitemused_item AS tbitem, tbbarang, tbakun, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbitemused_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                        "GROUP BY tbbarang.KodeAkunInventori " & _
                        "ORDER BY tbbarang.KodeAkunInventori;"

            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "KB" Then
            Dim sNoGL As String = "KB/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "KB/" & pOldNoForm
            sGL = sGL & "SET @no:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"

            'If pParam1 = "FJ" Then
            '    If bFJLTidakKurangiQtyReady Then
            '        sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"

            '        Dim sHPP_FJ As String = vbNullString
            '        sHPP_FJ = "(SELECT * FROM (" & _
            '                        "SELECT tbt.NoForm, tbt.TglForm, hpp1.TglForm TglHPP, tbitem.KodeBarang, tbitem.NoItem, hpp1.HPPK, hpp1.FBKK, hpp1.AvgHargaBeliK " & _
            '                        "FROM tbfakturjual tbt, tbfakturjual_item tbitem, " & _
            '                             "(SELECT * FROM (" & _
            '                                 "(SELECT CAST('2000-01-01' AS DATE) TglForm, KodeBarang, HPPK, FBKK, AvgHargaBeliK FROM tbqty WHERE KodeGudang='" & valid(kodegudang) & "') " & _
            '                                 "UNION ALL " & _
            '                                 "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='FB' AND t1.NoForm=t2.NoForm  AND (t1.TipeKirim='I' OR t1.TipeKirim='A') AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL)) " & _
            '                                 "UNION ALL " & _
            '                                 "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbterimabarang t1, tbterimabarang_item t2 WHERE t1.NoForm=t2.NoForm) " & _
            '                                 "UNION ALL " & _
            '                                 "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbrepacking t1, tbrepacking_item t2 WHERE t1.NoForm=t2.NoForm AND t2.QtyR>0) " & _
            '                                 "UNION ALL " & _
            '                                 "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbkonsinyasi t1, tbkonsinyasi_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TipeKonsinyasi='S') " & _
            '                                 "UNION ALL " & _
            '                                 "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='DN' AND t1.TipePilih='PD' AND t1.NoForm=t2.NoForm) " & _
            '                                 ") hpp0 " & _
            '                             "ORDER BY TglForm DESC) hpp1 " & _
            '                        "WHERE tbt.NoForm=tbitem.NoForm " & _
            '                          "AND tbitem.KodeBarang=hpp1.KodeBarang " & _
            '                          "AND tbt.TglForm>=hpp1.TglForm " & _
            '                          "AND tbt.NoForm IN (SELECT tItem1.FJ_Terproses FROM tbkirimbarang_item tItem1 WHERE tItem1.NoForm='" & Valid(pNewNoForm) & "' AND tItem1.FJ_Terproses=tbt.NoForm GROUP BY tItem1.FJ_Terproses)" & _
            '                        "ORDER BY TglHPP DESC) ttt " & _
            '                        "GROUP BY NoForm, KodeBarang, NoItem " & _
            '                    "ORDER BY NoForm, NoItem) tHPP "

            '        sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                    "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
            '                        "IFNULL(SUM(tbitem.QtyK*IFNULL(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & ",0)),0), 0, " & _
            '                        "IFNULL(SUM(tbitem.QtyK*IFNULL(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & ",0)),0), 0 " & _
            '                    "FROM tbkirimbarang_item AS tbitem, tbbarang, tbakun, " & _
            '                          sHPP_FJ & " " & _
            '                    "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '                    "  AND tbitem.FJ_Terproses=tHPP.NoForm " & _
            '                    "  AND tbitem.FJ_NoItem=tHPP.NoItem " & _
            '                    "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '                    "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
            '                    "GROUP BY tbbarang.KodeAkunHPP " & _
            '                    "ORDER BY tbbarang.KodeAkunHPP;"
            '        sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                    "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
            '                        "0, IFNULL(SUM(tbitem.QtyK*IFNULL(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & ",0)),0), " & _
            '                        "0, IFNULL(SUM(tbitem.QtyK*IFNULL(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & ",0)),0) " & _
            '                    "FROM tbkirimbarang_item AS tbitem, tbbarang, tbakun, " & _
            '                          sHPP_FJ & " " & _
            '                    "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '                    "  AND tbitem.FJ_Terproses=tHPP.NoForm " & _
            '                    "  AND tbitem.FJ_NoItem=tHPP.NoItem " & _
            '                    "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '                    "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
            '                    "GROUP BY tbbarang.KodeAkunInventori " & _
            '                    "ORDER BY tbbarang.KodeAkunInventori;"

            '        'LR PEMBULATAN
            '        sGL = sGL & "SET @jumBulat:=0;"
            '        sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
            '                    "FROM tbju_item " & _
            '                    "WHERE NoForm='" & Valid(sNoGL) & "';"
            '        sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                    "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
            '                            "0, @jumBulat, 0, @jumBulat);"


            '        sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            '        sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            '        sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            '        sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            '        sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
            '                                    "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
            '                                    "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
            '                                    "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
            '                    "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            '        sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            '    End If
            'Else
            '    sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"

            '    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPiutangTemp) & "', '', " & _
            '                    "IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0, " & _
            '                    "IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0 " & _
            '                "FROM tbkirimbarang AS tbt, tbkirimbarang_item AS tbitem, tbpelanggan " & _
            '                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '                "  AND tbt.NoForm=tbitem.NoForm " & _
            '                "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
            '                "GROUP BY tbt.NoForm;"
            '    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPendapatanTemp) & "', '', " & _
            '                    "0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, " & _
            '                    "0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU " & _
            '                "FROM tbkirimbarang AS tbt, tbkirimbarang_item AS tbitem " & _
            '                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '                "  AND tbt.NoForm=tbitem.NoForm " & _
            '                "GROUP BY tbt.NoForm;"

            '    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
            '                    "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
            '                    "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
            '                "FROM tbkirimbarang_item AS tbitem, tbbarang, tbakun, " & _
            '                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbkirimbarang_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
            '                "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
            '                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '                "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
            '                "GROUP BY tbbarang.KodeAkunHPP " & _
            '                "ORDER BY tbbarang.KodeAkunHPP;"
            '    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
            '                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
            '                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
            '                "FROM tbkirimbarang_item AS tbitem, tbbarang, tbakun, " & _
            '                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbkirimbarang_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
            '                "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
            '                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '                "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
            '                "GROUP BY tbbarang.KodeAkunInventori " & _
            '                "ORDER BY tbbarang.KodeAkunInventori;"

            '    'LR PEMBULATAN
            '    sGL = sGL & "SET @jumBulat:=0;"
            '    sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
            '                "FROM tbju_item " & _
            '                "WHERE NoForm='" & Valid(sNoGL) & "';"
            '    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
            '                        "0, @jumBulat, 0, @jumBulat);"


            '    sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            '    sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            '    sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            '    sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            '    sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
            '                                "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
            '                                "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
            '                                "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
            '                "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            '    sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            'End If

            If pParam1 = "FJ" Then
                If bFJLTidakKurangiQtyReady Then
                    sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
                    If bPakaiCabang Then
                        sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
                    End If

                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
                                    "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
                                    "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
                                "FROM tbkirimbarang_item AS tbitem, tbbarang, tbakun, " & _
                                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbkirimbarang_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                                "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
                                "GROUP BY tbbarang.KodeAkunHPP " & _
                                "ORDER BY tbbarang.KodeAkunHPP;"
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                                "FROM tbkirimbarang_item AS tbitem, tbbarang, tbakun, " & _
                                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbkirimbarang_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                                "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                                "GROUP BY tbbarang.KodeAkunInventori " & _
                                "ORDER BY tbbarang.KodeAkunInventori;"

                    'LR PEMBULATAN
                    sGL = sGL & "SET @jumBulat:=0;"
                    sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                                "FROM tbju_item " & _
                                "WHERE NoForm='" & Valid(sNoGL) & "';"
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                        "0, @jumBulat, 0, @jumBulat);"


                    sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
                    sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
                    sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
                    sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

                    sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                                "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                                "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                                "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                                "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
                    sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
                End If
            Else
                sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
                If bPakaiCabang Then
                    sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
                End If

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPiutangTemp) & "', '', " & _
                                "IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0, " & _
                                "IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0 " & _
                            "FROM tbkirimbarang AS tbt, tbkirimbarang_item AS tbitem, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "GROUP BY tbt.NoForm;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPendapatanTemp) & "', '', " & _
                                "0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, " & _
                                "0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU " & _
                            "FROM tbkirimbarang AS tbt, tbkirimbarang_item AS tbitem " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "GROUP BY tbt.NoForm;"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
                                "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
                                "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
                            "FROM tbkirimbarang_item AS tbitem, tbbarang, tbakun, " & _
                                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbkirimbarang_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
                            "GROUP BY tbbarang.KodeAkunHPP " & _
                            "ORDER BY tbbarang.KodeAkunHPP;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                                "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                            "FROM tbkirimbarang_item AS tbitem, tbbarang, tbakun, " & _
                                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbkirimbarang_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                            "GROUP BY tbbarang.KodeAkunInventori " & _
                            "ORDER BY tbbarang.KodeAkunInventori;"

                'LR PEMBULATAN
                sGL = sGL & "SET @jumBulat:=0;"
                sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                    "0, @jumBulat, 0, @jumBulat);"


                sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
                sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
                sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
                sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

                sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                            "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            End If
        ElseIf pTipeForm = "KN" Then
            Dim sNoGL As String = "KN/" & pNewNoForm
            _NoGL = sNoGL
            Dim sOldGL As String = "KN/" & pOldNoForm
            sGL = sGL & "SET @KodeAkunBarangKonsinyasi:=(SELECT IF(TipeKonsinyasi='C','" & Valid(KodeAkunBarangKonsinyasiKePelanggan) & "','" & Valid(KodeAkunBarangKonsinyasiDariPemasok) & "') FROM tbkonsinyasi WHERE NoForm='" & Valid(pNewNoForm) & "'), @no:=0, @KNDebet:=0, @KNKredit:=0;"
            sGL = sGL & "SET @TipeKonsinyasi:=(SELECT TipeKonsinyasi FROM tbkonsinyasi WHERE NoForm='" & Valid(pNewNoForm) & "');"
            sGL = sGL & "SET @KursMU:=(SELECT KursMU FROM tbkonsinyasi WHERE NoForm='" & Valid(pNewNoForm) & "');"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), @KodeAkunBarangKonsinyasi, '', 0, 0, 0, 0 " & _
                        "FROM tbkonsinyasi AS tbt, tbpelanggan " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.TipeKonsinyasi='C';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                                "0, 0 " & _
                        "FROM tbkonsinyasi AS tbt, tbkonsinyasi_item AS tbitem, tbpelanggan, tbbarang, tbakun, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbkonsinyasi_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "  AND tbt.TipeKonsinyasi='C' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                        "GROUP BY tbbarang.KodeAkunInventori " & _
                        "ORDER BY tbbarang.KodeAkunInventori;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
            '                    "0, IFNULL(SUM(tbitem.JumlahHargaNET),0), " & _
            '                    "0, 0 " & _
            '            "FROM tbkonsinyasi AS tbt, tbkonsinyasi_item AS tbitem, tbpelanggan, tbbarang, tbakun " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.NoForm=tbitem.NoForm " & _
            '            "  AND tbt.TipeKonsinyasi='C' " & _
            '            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunInventori " & _
            '            "ORDER BY tbbarang.KodeAkunInventori;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
            '                    "IFNULL(SUM(tbitem.QtyK*IFNULL((SELECT xhpp.HPPK FROM xhpp WHERE xhpp.KodeBarang=tbitem.KodeBarang AND xhpp.IDUrut='" & pIDUrut & "' AND xhpp.TipeForm='KN' AND xhpp.NoForm=tbitem.NoForm ORDER BY xhpp.IDUrut DESC, xhpp.NoItem DESC LIMIT 0,1),0)),0), 0, " & _
            '                    "0, 0 " & _
            '            "FROM tbkonsinyasi AS tbt, tbkonsinyasi_item AS tbitem, tbpemasok, tbbarang, tbakun " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.NoForm=tbitem.NoForm " & _
            '            "  AND tbt.TipeKonsinyasi='S' " & _
            '            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunInventori " & _
            '            "ORDER BY tbbarang.KodeAkunInventori;"

            '"IFNULL(SUM(tbitem.JumlahHargaNET),0), 0, " & _
            '"0, 0 " & _
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                "IFNULL(SUM(tbitem.HargaBeliNET),0), 0, " & _
                                "0, 0 " & _
                        "FROM tbkonsinyasi AS tbt, tbkonsinyasi_item AS tbitem, tbpemasok, tbbarang, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbt.TipeKonsinyasi='S' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                        "GROUP BY tbbarang.KodeAkunInventori " & _
                        "ORDER BY tbbarang.KodeAkunInventori;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), @KodeAkunBarangKonsinyasi, '', 0, 0, 0, 0 " & _
                        "FROM tbkonsinyasi AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.TipeKonsinyasi='S';"
            sGL = sGL & "SELECT @KNDebet:=IFNULL(SUM(tb1.Kredit),0) FROM tbju_item AS tb1 WHERE tb1.NoForm='" & Valid(sNoGL) & "' AND tb1.KodeAkun<>@KodeAkunBarangKonsinyasi;"
            sGL = sGL & "SELECT @KNKredit:=IFNULL(SUM(tb2.Debet),0) FROM tbju_item AS tb2 WHERE tb2.NoForm='" & Valid(sNoGL) & "' AND tb2.KodeAkun<>@KodeAkunBarangKonsinyasi;"
            sGL = sGL & "UPDATE tbju_item SET Debet=@KNDebet, " & _
                                             "Kredit=@KNKredit " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun=@KodeAkunBarangKonsinyasi;"
            sGL = sGL & "SET @KursMU:=IF(@TipeKonsinyasi='C',1,@KursMU);" & _
                        "UPDATE tbju_item " & _
                        "SET DebetIDR=Debet*@KursMU, " & _
                        "    KreditIDR=Kredit*@KursMU " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"


            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "K" Then
            Dim sNoGL As String = "K/" & pNewNoForm
            _NoGL = sNoGL
            Dim sOldGL As String = "K/" & pOldNoForm
            sGL = sGL & "SET @KodeBiaya:='" & Valid(KodeAkunHPP) & "', @DebetBiaya:='', @no:=(SELECT IF(TotalBiaya>0,0,1) FROM tbkoreksistok WHERE NoForm='" & Valid(pNewNoForm) & "');"
            sGL = sGL & "SELECT @KodeBiaya:=KodeAkunBiaya FROM tbkoreksistok WHERE NoForm='" & Valid(pNewNoForm) & "' AND bCentangHPP='0';"
            sGL = sGL & "SELECT @DebetBiaya:=-TotalBiaya FROM tbkoreksistok WHERE NoForm='" & Valid(pNewNoForm) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', IFNULL(SUM(tbitem.JumlahHargaNET),0), 0, IFNULL(SUM(tbitem.JumlahHargaNET),0), 0 " & _
            '            "FROM tbkoreksistok_item AS tbitem, tbbarang, tbakun " & _
            '            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunInventori " & _
            '            "ORDER BY IFNULL(SUM(tbitem.JumlahHargaNET),0) DESC, tbbarang.KodeAkunInventori ASC;"
            'sGL = sGL & "INSERT INTO tbju_item VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), @KodeBiaya, 'Selisih ', @DebetBiaya, 0, @DebetBiaya, 0);"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), @KodeBiaya, 'Selisih ', " & _
                            "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) AS bbb, " & _
                            "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                        "FROM tbkoreksistok_item AS tbitem, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbkoreksistok_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "GROUP BY tbitem.NoForm " & _
                        "HAVING bbb<0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                            "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
                            "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
                        "FROM tbkoreksistok_item AS tbitem, tbbarang, tbakun, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbkoreksistok_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                        "GROUP BY tbbarang.KodeAkunInventori " & _
                        "ORDER BY tbbarang.KodeAkunInventori;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), @KodeBiaya, 'Selisih ', " & _
                            "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) AS bbb, " & _
                            "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                        "FROM tbkoreksistok_item AS tbitem, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbkoreksistok_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "GROUP BY tbitem.NoForm " & _
                        "HAVING bbb>0;"

            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            'sGL = sGL & "UPDATE tbju_item .SET Kredit=-Debet, KreditIDR=-DebetIDR, Debet=0, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "' AND TotalDebet=0 AND TotalKredit=0;"
        ElseIf pTipeForm = "R" Then
            Dim sNoGL As String = "R/" & pNewNoForm
            _NoGL = sNoGL
            Dim sOldGL As String = "R/" & pOldNoForm
            sGL = sGL & "SET @KodeBiaya:='" & Valid(KodeAkunHPP) & "', @DebetBiaya:='', @no:=(SELECT IF(TotalBiaya>0,0,1) FROM tbrepacking WHERE NoForm='" & Valid(pNewNoForm) & "');"
            sGL = sGL & "SET @QtyTerbentuk:=(SELECT IFNULL(SUM(QtyR),0) FROM tbrepacking_item WHERE NoForm='" & Valid(pNewNoForm) & "' AND QtyK>0 GROUP BY NoForm);"
            sGL = sGL & "SELECT @KodeBiaya:=KodeAkunBiaya FROM tbrepacking WHERE NoForm='" & Valid(pNewNoForm) & "' AND bCentangHPP='0';"
            sGL = sGL & "SELECT @DebetBiaya:=ABS(TotalBiaya) FROM tbrepacking WHERE NoForm='" & Valid(pNewNoForm) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', @DebetBiaya/@QtyTerbentuk*tbitem.QtyK, 0, @DebetBiaya/@QtyTerbentuk*tbitem.QtyK, 0 " & _
            '            "FROM tbrepacking_item AS tbitem, tbbarang " & _
            '            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND tbitem.QtyIN>0 " & _
            '            "GROUP BY tbbarang.KodeAkunInventori;"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', IFNULL(SUM(((tbitem.JumlahHargaNET/tbitem.QtyR)-(IFNULL(t3.Ongkos,0)/t4.QtyTerbentuk))*tbitem.QtyR),0), 0, IFNULL(SUM(((tbitem.JumlahHargaNET/tbitem.QtyR)-(IFNULL(t3.Ongkos,0)/t4.QtyTerbentuk))*tbitem.QtyR),0), 0 " & _
                        "FROM tbrepacking_item AS tbitem LEFT JOIN (SELECT NoForm, -IFNULL(SUM(JumlahHargaNET),0) Ongkos FROM tbrepacking_item itemA, tbbarang WHERE itemA.KodeBarang=tbbarang.Kode AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') AND itemA.QtyK<0 AND itemA.QtyR=0 GROUP BY itemA.NoForm) t3 ON tbitem.NoForm=t3.NoForm, tbbarang, tbakun, " & _
                             "(SELECT NoForm, IFNULL(SUM(QtyK),0) QtyTerbentuk FROM tbrepacking_item WHERE QtyK>0 GROUP BY NoForm) t4 " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeTipeBarang='BRG' " & _
                        "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                        "  AND tbitem.NoForm=t4.NoForm " & _
                        "  AND tbitem.QtyK>0 " & _
                        "GROUP BY tbbarang.KodeAkunInventori " & _
                        "ORDER BY IFNULL(SUM(tbitem.JumlahHargaNET),0) DESC, tbbarang.KodeAkunInventori ASC;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', 0, IFNULL(SUM(-tbitem.JumlahHargaNET),0), 0, IFNULL(SUM(-tbitem.JumlahHargaNET),0) " & _
                        "FROM tbrepacking_item AS tbitem, tbbarang, tbakun " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeTipeBarang='BRG' " & _
                        "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                        "  AND tbitem.QtyK<0 " & _
                        "GROUP BY tbbarang.KodeAkunInventori " & _
                        "ORDER BY IFNULL(SUM(-tbitem.JumlahHargaNET),0) DESC, tbbarang.KodeAkunInventori ASC;"
            'NON TIDAK PERLU POSTING!!!
            'jika NON berasal dari pembelian, maka biaya sudah bertambah di FB, jika diposting R lagi maka jadi double
            'jika NON tidak berupa jasa, maka pakai JAS dan akan muncul akun Hutang Assembling
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunBiayaServis, '', 0, IFNULL(SUM(-tbitem.JumlahHargaNET),0), 0, IFNULL(SUM(-tbitem.JumlahHargaNET),0) " & _
            '            "FROM tbrepacking_item AS tbitem, tbbarang, tbakun " & _
            '            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND tbbarang.KodeTipeBarang='NON' " & _
            '            "  AND tbbarang.KodeAkunBiayaServis=tbakun.Kode " & _
            '            "  AND tbitem.QtyK<0 " & _
            '            "GROUP BY tbitem.NoForm;"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunBiayaServis, '', IFNULL(SUM(-tbitem.JumlahHargaNET),0), 0, IFNULL(SUM(-tbitem.JumlahHargaNET),0), 0 " & _
                        "FROM tbrepacking_item AS tbitem, tbbarang, tbakun " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeTipeBarang='JAS' " & _
                        "  AND tbbarang.KodeAkunBiayaServis=tbakun.Kode " & _
                        "  AND tbitem.QtyK<0 " & _
                        "GROUP BY tbbarang.KodeAkunBiayaServis " & _
                        "ORDER BY IFNULL(SUM(tbitem.JumlahHargaNET),0) DESC, tbbarang.KodeAkunBiayaServis ASC;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunHutangBiayaAssembling) & "', '', 0, IFNULL(SUM(-tbitem.JumlahHargaNET),0), 0, IFNULL(SUM(-tbitem.JumlahHargaNET),0) " & _
                        "FROM tbrepacking_item AS tbitem, tbbarang, tbakun " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeTipeBarang='JAS' " & _
                        "  AND tbbarang.KodeAkunBiayaServis=tbakun.Kode " & _
                        "  AND tbitem.QtyK<0 " & _
                        "GROUP BY tbitem.NoForm;"

            sGL = sGL & "INSERT INTO tbju_item VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), @KodeBiaya, 'Selisih ', @DebetBiaya, 0, @DebetBiaya, 0);"


            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            'sGL = sGL & "UPDATE tbju_item .SET Kredit=-Debet, KreditIDR=-DebetIDR, Debet=0, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "' AND TotalDebet=0 AND TotalKredit=0;"
        ElseIf pTipeForm = "RB" Then
            Dim sNoGL As String = "RB/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "RB/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @JumlahSaldo:=0, @noAdjustSelisih:=0, @jumSelisih:=0;"
            sGL = sGL & "SET @jumSaldo:=0, @noItemSaldo:=0, @noItemLRKurs:=0, @Selisih:=0, @SelisihIDR:=0, @TotLRKurs:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If
            sGL = sGL & "SET @bukanPPNDibebaskan:=IFNULL((SELECT '1' bAda " & _
                                                            "FROM tbreturbeli_item tbitem " & _
                                                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                                            "  AND tbitem.KodeBarang NOT IN (SELECT KodeBarang FROM tbbarang_detppn WHERE tbitem.KodeBarang=tbbarang_detppn.KodeBarang AND tbbarang_detppn.bPPNDibebaskan='1') " & _
                                                            "LIMIT 0,1 " & _
                                                         "),0);"

            If pParam1 = "RETURKIRIM" Then
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunHutangTemp) & "', '', " & _
                                "(tbt.TotalNET-tbt.TotalPajak)*tbt.KursMU, 0, " & _
                                "(tbt.TotalNET-tbt.TotalPajak)*tbt.KursMU, 0 " & _
                            "FROM tbreturbeli AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                "0, IFNULL((SUM(tbitem.JumlahHargaNET)-tbt.TotalPajak)*tbt.KursMU,0), " & _
                                "0, IFNULL((SUM(tbitem.JumlahHargaNET)-tbt.TotalPajak)*tbt.KursMU,0) " & _
                            "FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem, tbbarang, tbakun " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND tbbarang.KodeTipeBarang='BRG' " & _
                            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                            "GROUP BY tbbarang.KodeAkunInventori " & _
                            "ORDER BY tbbarang.KodeAkunInventori;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                             "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunBiayaServis, '', " & _
                                 "0, IFNULL((SUM(tbitem.JumlahHargaNET)-tbt.TotalPajak)*tbt.KursMU,0), " & _
                                 "0, IFNULL((SUM(tbitem.JumlahHargaNET)-tbt.TotalPajak)*tbt.KursMU,0) " & _
                             "FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem, tbbarang, tbakun " & _
                             "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                             "  AND tbt.NoForm=tbitem.NoForm " & _
                             "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                             "  AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') " & _
                             "  AND tbbarang.KodeAkunBiayaServis=tbakun.Kode " & _
                             "GROUP BY tbbarang.KodeAkunBiayaServis " & _
                             "ORDER BY tbbarang.KodeAkunBiayaServis;"

            Else
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpemasok.KodeAkunHutang, '', " & _
                                "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)), 0, " & _
                                "(tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))*tbt.KursMU, 0 " & _
                            "FROM tbreturbeli AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)>0;"

                sGL = sGL & "SET @noAdjustSelisih:=@no+1;"

                If pParam1 = "RETURLATER" Then
                    'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPurchaseOnShipping) & "', '', " & _
                    '                "0, IFNULL((SUM(tbitem.JumlahHargaNET)-tbt.TotalPajak)*tbt.KursMU,0), " & _
                    '                "0, IFNULL((SUM(tbitem.JumlahHargaNET)-tbt.TotalPajak)*tbt.KursMU,0) " & _
                    '            "FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem " & _
                    '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                    '            "  AND tbt.NoForm=tbitem.NoForm " & _
                    '            "GROUP BY tbt.NoForm;"

                    '"GROUP BY tbRB.NoForm;"
                    'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(itemRB.QtyK=IFNULL(itemFB.QtyK,0),tbbarang.KodeAkunInventori,'" & Valid(KodeAkunPurchaseOnShipping) & "') KodeAkun, '', " & _
                    '                "0, IFNULL((SUM(itemRB.JumlahHargaNET)-tbRB.TotalPajak)*tbRB.KursMU,0), " & _
                    '                "0, IFNULL((SUM(itemRB.JumlahHargaNET)-tbRB.TotalPajak)*tbRB.KursMU,0) " & _
                    '            "FROM tbreturbeli AS tbRB, " & _
                    '                 "tbreturbeli_item AS itemRB LEFT JOIN tbfakturbeli_item itemFB " & _
                    '                                                   "ON itemRB.FBTB_NoItem=itemFB.NoItem " & _
                    '                                                  "AND itemRB.KodeBarang=itemFB.KodeBarang " & _
                    '                                                  "AND itemRB.NoForm='" & Valid(pNewNoForm) & "' " & _
                    '                 ", tbbarang " & _
                    '            "WHERE tbRB.NoForm='" & Valid(pNewNoForm) & "' " & _
                    '            "  AND tbRB.NoForm=itemRB.NoForm " & _
                    '            "  AND itemRB.KodeBarang=tbbarang.Kode " & _
                    '            "  AND tbRB.FB_Teretur=itemFB.NoForm " & _
                    '            "GROUP BY tbbarang.KodeAkunInventori " & _
                    '            "ORDER BY tbbarang.KodeAkunInventori;"

                    ''2023-12-27!
                    'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                    '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                    '                "IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0)-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)*tbt.KursMU), 0, " & _
                    '                "IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0)-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)*tbt.KursMU), 0 " & _
                    '            "FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem, tbfakturbeli_item itemFB, tbbarang LEFT JOIN tbbarang_detppn ON tbbarang.Kode=tbbarang_detppn.KodeBarang, tbakun, " & _
                    '                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturbeli_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                    '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                    '            "  AND tbt.NoForm=tbitem.NoForm " & _
                    '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                    '            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                    '            "  AND tbbarang.KodeTipeBarang='BRG' " & _
                    '            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                    '                   "AND tbt.FB_Teretur=itemFB.NoForm " & _
                    '                   "AND tbitem.FBTB_NoItem=itemFB.NoItem " & _
                    '                   "AND tbitem.KodeBarang=itemFB.KodeBarang " & _
                    '                   "AND tbitem.QtyK=IFNULL(itemFB.QtyK,0) " & _
                    '            "GROUP BY tbbarang.KodeAkunInventori " & _
                    '            "ORDER BY tbbarang.KodeAkunInventori;"

                    'baris ke-4: IF(itemRB.QtyK=IFNULL(itemFB.QtyK,0),tbbarang.KodeAkunInventori,
                    'diubah 2024-05-22
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), KodeAkun, Keterangan, IFNULL(SUM(Debet),0) Debet, IFNULL(SUM(Kredit),0) Kredit, IFNULL(SUM(DebetIDR),0) DebetIDR, IFNULL(SUM(KreditIDR),0) KreditIDR " & _
                                "FROM (" & _
                                "SELECT IF(IFNULL(itemFB.QtyK,0)=IFNULL(itemFB.QtyTerimaK,0),tbbarang.KodeAkunInventori,'" & Valid(KodeAkunPurchaseOnShipping) & "') KodeAkun, '' Keterangan, " & _
                                    "0 Debet, IFNULL((SUM(itemRB.JumlahHargaNET)-tbRB.TotalPajak)*tbRB.KursMU,0) Kredit, " & _
                                    "0 DebetIDR, IFNULL((SUM(itemRB.JumlahHargaNET)-tbRB.TotalPajak)*tbRB.KursMU,0) KreditIDR " & _
                                "FROM tbreturbeli AS tbRB, " & _
                                     "tbreturbeli_item AS itemRB LEFT JOIN tbfakturbeli_item itemFB " & _
                                                                       "ON itemRB.FBTB_NoItem=itemFB.NoItem " & _
                                                                      "AND itemRB.KodeBarang=itemFB.KodeBarang " & _
                                                                      "AND itemRB.NoForm='" & Valid(pNewNoForm) & "' " & _
                                     ", tbbarang " & _
                                "WHERE tbRB.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbRB.NoForm=itemRB.NoForm " & _
                                "  AND itemRB.KodeBarang=tbbarang.Kode " & _
                                "  AND tbRB.FB_Teretur=itemFB.NoForm " & _
                                "GROUP BY tbbarang.KodeAkunInventori " & _
                                "UNION ALL " & _
                                "SELECT tbbarang.KodeAkunInventori KodeAkun, '' Keterangan, " & _
                                    "0 Debet, -(IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0)-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)*tbt.KursMU)) Kredit, " & _
                                    "0 DebetIDR, -(IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0)-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)*tbt.KursMU)) KreditIDR " & _
                                "FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem, tbfakturbeli_item itemFB, tbbarang LEFT JOIN tbbarang_detppn ON tbbarang.Kode=tbbarang_detppn.KodeBarang, tbakun, " & _
                                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturbeli_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbt.NoForm=tbitem.NoForm " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                                "  AND tbbarang.KodeTipeBarang='BRG' " & _
                                "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                                       "AND tbt.FB_Teretur=itemFB.NoForm " & _
                                       "AND tbitem.FBTB_NoItem=itemFB.NoItem " & _
                                       "AND tbitem.KodeBarang=itemFB.KodeBarang " & _
                                "GROUP BY tbbarang.KodeAkunInventori " & _
                                ") t000 " & _
                                "GROUP BY KodeAkun " & _
                                "ORDER BY KodeAkun;"
                    '"AND tbitem.QtyK=IFNULL(itemFB.QtyK,0) " & _ 

                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
                                    "0, IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0)-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)*tbt.KursMU), " & _
                                    "0, IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0)-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)*tbt.KursMU) " & _
                                "FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem, tbfakturbeli_item itemFB, tbbarang LEFT JOIN tbbarang_detppn ON tbbarang.Kode=tbbarang_detppn.KodeBarang, tbakun, " & _
                                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturbeli_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbt.NoForm=tbitem.NoForm " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                                "  AND tbbarang.KodeTipeBarang='BRG' " & _
                                "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
                                       "AND tbt.FB_Teretur=itemFB.NoForm " & _
                                       "AND tbitem.FBTB_NoItem=itemFB.NoItem " & _
                                       "AND tbitem.KodeBarang=itemFB.KodeBarang " & _
                                "GROUP BY tbbarang.KodeAkunHPP " & _
                                "ORDER BY tbbarang.KodeAkunHPP;"
                    '"AND tbitem.QtyK=IFNULL(itemFB.QtyK,0) " & _
                Else
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                                "FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem, tbbarang, tbakun, " & _
                                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturbeli_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbt.NoForm=tbitem.NoForm " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                                "  AND tbbarang.KodeTipeBarang='BRG' " & _
                                "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                                "GROUP BY tbbarang.KodeAkunInventori " & _
                                "ORDER BY tbbarang.KodeAkunInventori;"
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
                                    "0, IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0)-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)*tbt.KursMU), " & _
                                    "0, IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0)-(IF(IFNULL(tbbarang_detppn.bPPNDibebaskan,'')='1' AND @bukanPPNDibebaskan='0',0,tbt.TotalPajak)*tbt.KursMU) " & _
                                "FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem, tbbarang LEFT JOIN tbbarang_detppn ON tbbarang.Kode=tbbarang_detppn.KodeBarang, tbakun, " & _
                                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturbeli_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                                "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbt.NoForm=tbitem.NoForm " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                                "  AND tbbarang.KodeTipeBarang='BRG' " & _
                                "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
                                "GROUP BY tbbarang.KodeAkunHPP " & _
                                "ORDER BY tbbarang.KodeAkunHPP;"
                End If
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                             "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunBiayaServis, '', " & _
                                 "0, IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), " & _
                                 "0, IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0) " & _
                             "FROM tbreturbeli AS tbt, tbreturbeli_item AS tbitem, tbbarang, tbakun " & _
                             "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                             "  AND tbt.NoForm=tbitem.NoForm " & _
                             "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                             "  AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') " & _
                             "  AND tbbarang.KodeAkunBiayaServis=tbakun.Kode " & _
                             "GROUP BY tbbarang.KodeAkunBiayaServis " & _
                             "ORDER BY tbbarang.KodeAkunBiayaServis;"

                sGL = sGL & "SET @KodeAkunInventori:=(SELECT KodeAkunInventori FROM tbumum);"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbpajak.KodeAkunPajakMasukan IS NULL,@KodeAkunInventori,tbpajak.KodeAkunPajakMasukan), '', " & _
                                "0, tbt.TotalPajak*tbt.KursMU, " & _
                                "0, tbt.TotalPajak*tbt.KursMU " & _
                            "FROM tbreturbeli AS tbt, tbpemasok, tbpajak " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.KodePajak=tbpajak.Kode " & _
                            "  AND tbt.TotalPajak>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), " & _
                                    "IF(tbpajak.KodeAkunPajakMasukan IS NULL,@KodeAkunInventori,tbpajak.KodeAkunPajakMasukan), " & _
                                    "'', " & _
                                "tbt.TotalPajak*tbt.KursMU, 0, " & _
                                "tbt.TotalPajak*tbt.KursMU, 0 " & _
                            "FROM tbreturbeli AS tbt, tbreturbeli_item tbitem, tbbarang_detppn, tbpemasok, tbpajak " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.KodePajak=tbpajak.Kode " & _
                            "  AND tbt.TotalPajak>0 " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "  AND tbitem.KodeBarang=tbbarang_detppn.KodeBarang " & _
                            "  AND tbbarang_detppn.bPPNDibebaskan='1' " & _
                            "  AND @bukanPPNDibebaskan='0' " & _
                            "GROUP BY tbt.NoForm;"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia1, '', " & _
                                "tbt.JumlahVia1, 0, " & _
                                "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='RB' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                                "tbt.JumlahVia1*tbt.KursMU), 0 " & _
                            "FROM tbreturbeli AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.JumlahVia1<>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='RB' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                                "0), 0 " & _
                            "FROM tbreturbeli AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.JumlahVia1<>0 " & _
                            "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "');"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia2, '', " & _
                                "tbt.JumlahVia2, 0, " & _
                                "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='RB' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                                "tbt.JumlahVia2*tbt.KursMU), 0 " & _
                            "FROM tbreturbeli AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.JumlahVia2<>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='RB' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                                "0), 0 " & _
                            "FROM tbreturbeli AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.JumlahVia2<>0 " & _
                            "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "');"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                                "0, tbt.JumlahSaldo, " & _
                                "0, tbt.JumlahSaldo*tbt.KursMU " & _
                            "FROM tbreturbeli AS tbt, tbpemasok, tbakun " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.JumlahSaldo<>0 " & _
                            "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
                sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tbreturbeli WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"
            End If

            ''''''
            'Seimbangkan Selisih
            sGL = sGL & "SET @noItemLRKurs:=0;"
            sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                               "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "ORDER BY NoItem ASC LIMIT 0,1;"
            sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                             "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                             "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                             "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "  AND NoItem=@noItemLRKurs;"
            '''''TOTALKAN LR KURS DLM 1 BARIS
            sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "GROUP BY KodeAkun;"
            sGL = sGL & "DELETE FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0), " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"


            'LR KURS
            sGL = sGL & "SELECT @jumSelisih:=IFNULL(SUM(KreditIDR-DebetIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=KreditIDR-@jumSelisih, Kredit=Kredit-@jumSelisih WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noAdjustSelisih AND @noItemLRKurs<>0;"


            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET Debet=0, Kredit=@jumSaldo WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "RJ" Then
            '-----------------------------------------------------------------------------------------------------
            '-----------------------------------------------------------------------------------------------------
            '-----------------------------------------------------------------------------------------------------
            Dim sNoGL As String = "RJ/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "RJ/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @JumlahSaldo:=0, @noAdjustSelisih:=0, @jumSelisih:=0;"
            sGL = sGL & "SET @jumSaldo:=0, @noItemSaldo:=0, @noItemLRKurs:=0, @Selisih:=0, @SelisihIDR:=0, @TotLRKurs:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If
            sGL = sGL & "SET @bukanPPNDibebaskan:=IFNULL((SELECT '1' bAda " & _
                                                            "FROM tbreturjual_item tbitem " & _
                                                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                                            "  AND tbitem.KodeBarang NOT IN (SELECT KodeBarang FROM tbbarang_detppn WHERE tbitem.KodeBarang=tbbarang_detppn.KodeBarang AND tbbarang_detppn.bPPNDibebaskan='1') " & _
                                                            "LIMIT 0,1 " & _
                                                         "),0);"

            If pParam1 = "RETURKIRIM" Then
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPendapatanTemp) & "', '', " & _
                                "IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0, " & _
                                "IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0 " & _
                            "FROM tbreturjual AS tbt, tbreturjual_item AS tbitem " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "GROUP BY tbt.NoForm;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPiutangTemp) & "', '', " & _
                                "0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, " & _
                                "0, IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU " & _
                            "FROM tbreturjual AS tbt, tbreturjual_item AS tbitem, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "GROUP BY tbt.NoForm;"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
                                "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
                            "FROM tbreturjual_item AS tbitem, tbbarang, tbakun, " & _
                                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturjual_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                            "GROUP BY tbbarang.KodeAkunInventori " & _
                            "ORDER BY tbbarang.KodeAkunInventori;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
                                "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                                "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                            "FROM tbreturjual_item AS tbitem, tbbarang, tbakun, " & _
                                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturjual_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
                            "GROUP BY tbbarang.KodeAkunHPP " & _
                            "ORDER BY tbbarang.KodeAkunHPP;"
            Else
                '"IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0, " & _
                '"IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0 " & _
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunReturPenjualan, '', " & _
                                "IFNULL(SUM(tbitem.HargaJualDPP+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0, " & _
                                "IFNULL(SUM(tbitem.HargaJualDPP+tbitem.NETDiskonItem+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0 " & _
                            "FROM tbreturjual AS tbt, tbreturjual_item AS tbitem, tbbarang, tbakun " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND (tbbarang.KodeTipeBarang='BRG' OR tbbarang.KodeTipeBarang='PKT') " & _
                            "  AND tbbarang.KodeAkunReturPenjualan=tbakun.Kode " & _
                            "GROUP BY tbbarang.KodeAkunReturPenjualan " & _
                            "ORDER BY tbbarang.KodeAkunReturPenjualan;"
                '"IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0, " & _
                '"IFNULL(SUM(tbitem.JumlahHargaNET+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0 " & _
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunPenjualanServis, '', " & _
                                "IFNULL(SUM(tbitem.HargaJualDPP+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0, " & _
                                "IFNULL(SUM(tbitem.HargaJualDPP+tbitem.NETDiskonFaktur),0)*tbt.KursMU, 0 " & _
                            "FROM tbreturjual AS tbt, tbreturjual_item AS tbitem, tbbarang, tbakun " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') " & _
                            "  AND tbbarang.KodeAkunPenjualanServis=tbakun.Kode " & _
                            "GROUP BY tbbarang.KodeAkunPenjualanServis " & _
                            "ORDER BY tbbarang.KodeAkunPenjualanServis;"

                sGL = sGL & "SET @KodeAkunReturItem:=(SELECT KodeAkunReturItem FROM tbumum);"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbpajak.KodeAkunPajakKeluaran IS NULL,@KodeAkunReturItem,tbpajak.KodeAkunPajakKeluaran), '', " & _
                                "tbt.TotalPajak*tbt.KursMU, 0, " & _
                                "tbt.TotalPajak*tbt.KursMU, 0 " & _
                            "FROM tbreturjual AS tbt, tbpelanggan, tbpajak " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.KodePajak=tbpajak.Kode " & _
                            "  AND tbt.TotalPajak>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), " & _
                                    "'" & Valid(KodeAkunPPNDibebaskan) & "', " & _
                                    "'', " & _
                                "0, tbt.TotalPajak*tbt.KursMU, " & _
                                "0, tbt.TotalPajak*tbt.KursMU " & _
                            "FROM tbreturjual AS tbt, tbreturjual_item tbitem, tbbarang_detppn, tbpelanggan, tbpajak " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.KodePajak=tbpajak.Kode " & _
                            "  AND tbt.TotalPajak>0 " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "  AND tbitem.KodeBarang=tbbarang_detppn.KodeBarang " & _
                            "  AND tbbarang_detppn.bPPNDibebaskan='1' " & _
                            "  AND @bukanPPNDibebaskan='0' " & _
                            "GROUP BY tbt.NoForm;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                                "tbt.JumlahSaldo, 0, " & _
                                "tbt.JumlahSaldo*tbt.KursMU, 0 " & _
                            "FROM tbreturjual AS tbt, tbpelanggan, tbakun " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.JumlahSaldo<>0 " & _
                            "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
                sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tbreturjual WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"

                'sGL = sGL & "SELECT @JumlahSaldo:=tbt.JumlahSaldo/IF(tbt.KodeMU<>tbakun.Init_KodeMU AND tbakun.bRekeningKas='1',tbt.KursMU,1) " & _
                '             "FROM tbreturjual AS tbt, tbakun " & _
                '             "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                '             "  AND tbt.KodeAkunSaldo=tbakun.Kode " & _
                '             "  AND tbt.JumlahSaldo<>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, '', " & _
                                "0, (tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)), " & _
                                "0, (tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo))*tbt.KursMU " & _
                            "FROM tbreturjual AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.TotalNET-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)>0;"
                ''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia1, '', " & _
                                "0, tbt.JumlahVia1, " & _
                                "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='RJ' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                "tbt.JumlahVia1*tbt.KursMU) " & _
                            "FROM tbreturjual AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.JumlahVia1<>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='RJ' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                "0) " & _
                            "FROM tbreturjual AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.JumlahVia1<>0 " & _
                            "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "');"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia2, '', " & _
                                "0, tbt.JumlahVia2, " & _
                                "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='RJ' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                "tbt.JumlahVia2*tbt.KursMU) " & _
                            "FROM tbreturjual AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.JumlahVia2<>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='RJ' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                "0) " & _
                            "FROM tbreturjual AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.JumlahVia2<>0 " & _
                            "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "');"
                ''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunDiskonPenjualan) & "', '', " & _
                                "0, tbt.TotalDiskon2*tbt.KursMU, " & _
                                "0, tbt.TotalDiskon2*tbt.KursMU " & _
                            "FROM tbreturjual AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.TotalDiskon2<>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunDiskonPenjualan, '', " & _
                                "0, IFNULL(SUM(tbitem.NETDiskonItem),0)*tbt.KursMU, " & _
                                "0, IFNULL(SUM(tbitem.NETDiskonItem),0)*tbt.KursMU " & _
                            "FROM tbreturjual AS tbt, tbreturjual_item AS tbitem, tbbarang, tbakun " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                            "  AND (tbbarang.KodeTipeBarang='BRG' OR tbbarang.KodeTipeBarang='PKT') " & _
                            "  AND tbbarang.KodeAkunDiskonPenjualan=tbakun.Kode " & _
                            "GROUP BY tbbarang.KodeAkunDiskonPenjualan " & _
                            "ORDER BY tbbarang.KodeAkunDiskonPenjualan;"

                If Not pFJRJPostingPaymentOnly Then
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                    "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
                                    "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
                                "FROM tbreturjual_item AS tbitem, tbbarang, tbakun, " & _
                                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturjual_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                                "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbitem.QtyR<>0 " & _
                                "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                                "GROUP BY tbbarang.KodeAkunInventori " & _
                                "ORDER BY tbbarang.KodeAkunInventori;"
                    sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                                "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
                                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                                "FROM tbreturjual_item AS tbitem, tbbarang, tbakun, " & _
                                      tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturjual_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                                "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                                "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                                "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                                "  AND tbitem.QtyR<>0 " & _
                                "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
                                "GROUP BY tbbarang.KodeAkunHPP " & _
                                "ORDER BY tbbarang.KodeAkunHPP;"
                End If

                ''''''
                'Seimbangkan Selisih
                sGL = sGL & "SET @noItemLRKurs:=0;"
                sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                                   "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                            "ORDER BY NoItem ASC LIMIT 0,1;"
                sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                                 "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                                 "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                                 "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                            "  AND NoItem=@noItemLRKurs;"
                '''''TOTALKAN LR KURS DLM 1 BARIS
                sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                            "GROUP BY KodeAkun;"
                sGL = sGL & "DELETE FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                    "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0), " & _
                                    "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"


                'LR KURS
                sGL = sGL & "SELECT @jumSelisih:=IFNULL(SUM(KreditIDR-DebetIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "UPDATE tbju_item SET KreditIDR=KreditIDR-@jumSelisih, Kredit=Kredit-@jumSelisih WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noAdjustSelisih AND @noItemLRKurs<>0;"
            End If

            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET Debet=@jumSaldo, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            '-----------------------------------------------------------------------------------------------------
            '-----------------------------------------------------------------------------------------------------
            '-----------------------------------------------------------------------------------------------------
        ElseIf pTipeForm = "RN" Then
            Dim sNoGL As String = "RN/" & pNewNoForm
            _NoGL = sNoGL
            Dim sOldGL As String = "RN/" & pOldNoForm
            sGL = sGL & "SET @KodeAkunBarangKonsinyasi:=(SELECT IF(TipeKonsinyasi='C','" & Valid(KodeAkunBarangKonsinyasiKePelanggan) & "','" & Valid(KodeAkunBarangKonsinyasiDariPemasok) & "') FROM tbreturkonsinyasi WHERE NoForm='" & Valid(pNewNoForm) & "'), @no:=0, @KNDebet:=0, @KNKredit:=0;"
            sGL = sGL & "SET @TipeKonsinyasi:=(SELECT TipeKonsinyasi FROM tbreturkonsinyasi WHERE NoForm='" & Valid(pNewNoForm) & "');"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            Dim sHPP_KN As String = vbNullString
            Dim sHPP_RN As String = vbNullString
            sHPP_KN = "(SELECT * FROM (" & _
                            "SELECT tbt.NoForm, tbt.TglForm, hpp1.TglForm TglHPP, tbitem.KodeBarang, tbitem.NoItem, hpp1.HPPK, hpp1.FBKK, hpp1.AvgHargaBeliK " & _
                            "FROM tbkonsinyasi tbt " & _
                            "LEFT JOIN tbkonsinyasi_item tbitem ON tbt.NoForm=tbitem.NoForm " & _
                            "LEFT JOIN " & _
                                 "(SELECT * FROM (" & _
                                     "(SELECT CAST('2000-01-01' AS DATE) TglForm, KodeBarang, HPPK, FBKK, AvgHargaBeliK FROM tbqty WHERE KodeGudang='" & Valid(KodeGudang) & "') " & _
                                     "UNION ALL " & _
                                     "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='FB' AND t1.NoForm=t2.NoForm AND (t1.TipeKirim='I' OR t1.TipeKirim='A') AND (t2.TB_Terproses IS NULL AND t2.KN_Terproses IS NULL)) " & _
                                     "UNION ALL " & _
                                     "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbterimabarang t1, tbterimabarang_item t2 WHERE t1.NoForm=t2.NoForm) " & _
                                     "UNION ALL " & _
                                     "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbrepacking t1, tbrepacking_item t2 WHERE t1.NoForm=t2.NoForm AND t2.QtyR>0) " & _
                                     "UNION ALL " & _
                                     "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbkonsinyasi t1, tbkonsinyasi_item t2 WHERE t1.NoForm=t2.NoForm AND t1.TipeKonsinyasi='S') " & _
                                     "UNION ALL " & _
                                     "(SELECT t1.TglForm, t2.KodeBarang, t2.HPPK, t2.FBKK, t2.AvgHargaBeliK FROM tbfakturbeli t1, tbfakturbeli_item t2 WHERE t1.TipeForm='DN' AND t1.TipePilih='PD' AND t1.NoForm=t2.NoForm) " & _
                                     ") hpp0 " & _
                                 "ORDER BY TglForm DESC) hpp1 " & _
                                 "ON tbitem.KodeBarang=hpp1.KodeBarang AND tbt.TglForm>=hpp1.TglForm " & _
                              "WHERE tbt.NoForm IN (SELECT tItem1.KN_Terproses FROM tbreturkonsinyasi_item tItem1 WHERE tItem1.NoForm='" & Valid(pNewNoForm) & "' AND tItem1.KN_Terproses=tbt.NoForm GROUP BY tItem1.KN_Terproses)" & _
                            "ORDER BY TglHPP DESC) ttt " & _
                            "GROUP BY NoForm, KodeBarang, NoItem " & _
                        "ORDER BY NoForm) tHPP "

            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), @KodeAkunBarangKonsinyasi, '', 0, 0, 0, 0 " & _
            '            "FROM tbreturkonsinyasi AS tbt, tbpemasok " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
            '            "  AND tbt.TipeKonsinyasi='S';"
            'tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturkonsinyasi_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
            'tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturkonsinyasi_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
                                "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
                        "FROM tbreturkonsinyasi AS tbt, tbreturkonsinyasi_item AS tbitem, tbpelanggan, tbbarang, tbakun, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturkonsinyasi_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "  AND tbt.TipeKonsinyasi='C' " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                        "GROUP BY tbbarang.KodeAkunInventori " & _
                        "ORDER BY tbbarang.KodeAkunInventori;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
                                "0, IFNULL(SUM(tbitem.QtyK*(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "-" & IIf(bHPPFBK, "knHPP.AvgHargaBeliK", "knHPP.HPPK") & ")),0), " & _
                                "0, IFNULL(SUM(tbitem.QtyK*(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "-" & IIf(bHPPFBK, "knHPP.AvgHargaBeliK", "knHPP.HPPK") & ")),0) " & _
                        "FROM tbreturkonsinyasi AS tbt, tbreturkonsinyasi_item AS tbitem, tbpelanggan, tbbarang, tbakun, " & _
                             "(SELECT * FROM (" & sHPP_KN & ")) knHPP, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturkonsinyasi_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "  AND tbt.TipeKonsinyasi='C' " & _
                        "  AND tbitem.KN_Terproses=knHPP.NoForm " & _
                        "  AND tbitem.KN_NoItem=knHPP.NoItem " & _
                        "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
                        "GROUP BY tbbarang.KodeAkunHPP " & _
                        "ORDER BY tbbarang.KodeAkunHPP;"
            '===============================================================================
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), @KodeAkunBarangKonsinyasi, '', " & _
                            "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                            "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                        "FROM tbreturkonsinyasi tbt, tbreturkonsinyasi_item AS tbitem, " & _
                              sHPP_KN & " " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbt.TipeKonsinyasi='C' " & _
                        "  AND tbitem.KN_Terproses=tHPP.NoForm " & _
                        "  AND tbitem.KN_NoItem=tHPP.NoItem;"
            '===============================================================================


            '"  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
            '"  AND tbitem.KN_Terproses=tbKN.NoForm " & _
            '"  AND tbKN.NoForm=itemKN.NoForm " & _
            '"  AND tbt.KodePemasok=tbpemasok.Kode " & _

            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
            '                    "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
            '                    "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
            '            "FROM tbreturkonsinyasi AS tbt, tbreturkonsinyasi_item AS tbitem, tbpelanggan, tbbarang, " & _
            '                  sHPP_KN & " " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.NoForm=tbitem.NoForm " & _
            '            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
            '            "  AND tbitem.KN_Terproses=tHPP.NoForm " & _
            '            "  AND tbt.TipeKonsinyasi='C' " & _
            '            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunInventori " & _
            '            "ORDER BY tbbarang.KodeAkunInventori;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), @KodeAkunBarangKonsinyasi, '', " & _
                                "IFNULL(SUM(tbitem.QtyK*(itemKN.HargaBeliNET/itemKN.QtyK)),0), 0, " & _
                                "IFNULL(SUM(tbitem.QtyK*(itemKN.HargaBeliNET/itemKN.QtyK)*tbKN.KursMU),0), 0 " & _
                        "FROM tbreturkonsinyasi AS tbt, tbreturkonsinyasi_item AS tbitem, tbpemasok, tbbarang, " & _
                             "tbkonsinyasi tbKN, tbkonsinyasi_item itemKN " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbt.TipeKonsinyasi='S' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbitem.KN_Terproses=tbKN.NoForm " & _
                        "  AND tbitem.KN_Terproses=itemKN.NoForm " & _
                        "  AND tbitem.KN_NoItem=itemKN.NoItem " & _
                        "GROUP BY tbt.NoForm;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                                "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                        "FROM tbreturkonsinyasi AS tbt, tbreturkonsinyasi_item AS tbitem, tbpemasok, tbbarang, tbakun, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturkonsinyasi_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "  AND tbt.TipeKonsinyasi='S' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                        "GROUP BY tbbarang.KodeAkunInventori " & _
                        "ORDER BY tbbarang.KodeAkunInventori;"


            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
            '                    "0, IFNULL(SUM(tbitem.QtyK*(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "-" & IIf(bHPPFBK, "knHPP.AvgHargaBeliK", "knHPP.HPPK") & ")),0), " & _
            '                    "0, IFNULL(SUM(tbitem.QtyK*(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "-" & IIf(bHPPFBK, "knHPP.AvgHargaBeliK", "knHPP.HPPK") & ")),0) " & _
            '            "FROM tbreturkonsinyasi AS tbt, tbreturkonsinyasi_item AS tbitem, tbpelanggan, tbbarang, " & _
            '                 "(SELECT * FROM (" & sHPP_KN & ")) knHPP, " & _
            '                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturkonsinyasi_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbitem.KN_Terproses=knHPP.NoForm " & _
            '            "  AND tbitem.KN_NoItem=knHPP.NoItem " & _
            '            ";"
            '"0, IFNULL(SUM(itemKN.JumlahHargaNET*tbKN.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
            '"0, IFNULL(SUM(itemKN.JumlahHargaNET*tbKN.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
                                "IFNULL(SUM(tbitem.QtyK*(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "-" & IIf(bHPPFBK, "itemKN.AvgHargaBeliK", "itemKN.HPPK") & ")),0), 0, " & _
                                "IFNULL(SUM(tbitem.QtyK*(" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "-" & IIf(bHPPFBK, "itemKN.AvgHargaBeliK", "itemKN.HPPK") & ")),0), 0 " & _
                        "FROM tbreturkonsinyasi AS tbt, tbreturkonsinyasi_item AS tbitem, tbpemasok, tbbarang, tbakun, " & _
                             "tbkonsinyasi tbKN, tbkonsinyasi_item itemKN, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbreturkonsinyasi_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "  AND tbitem.KN_Terproses=tbKN.NoForm " & _
                        "  AND tbKN.NoForm=itemKN.NoForm " & _
                        "  AND tbitem.KN_NoItem=itemKN.NoItem " & _
                        "  AND tbt.TipeKonsinyasi='S' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeAkunHPP=tbakun.Kode " & _
                        "GROUP BY tbbarang.KodeAkunHPP " & _
                        "ORDER BY tbbarang.KodeAkunHPP;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
            '                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
            '                    "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
            '            "FROM tbreturkonsinyasi AS tbt, tbreturkonsinyasi_item AS tbitem, tbpemasok, tbbarang, " & _
            '                  sHPP_KN & " " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.NoForm=tbitem.NoForm " & _
            '            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
            '            "  AND tbitem.KN_Terproses=tHPP.NoForm " & _
            '            "  AND tbt.TipeKonsinyasi='S' " & _
            '            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunInventori " & _
            '            "ORDER BY tbbarang.KodeAkunInventori;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunHPP, '', " & _
            '                    "0, IFNULL(SUM(itemKN.JumlahHargaNET*tbKN.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
            '                    "0, IFNULL(SUM(itemKN.JumlahHargaNET*tbKN.KursMU),0)-IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
            '            "FROM tbreturkonsinyasi AS tbt, tbreturkonsinyasi_item AS tbitem, tbpemasok, tbbarang, " & _
            '                 "tbkonsinyasi tbKN, tbkonsinyasi_item itemKN, " & _
            '                  sHPP_KN & " " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.NoForm=tbitem.NoForm " & _
            '            "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
            '            "  AND tbitem.KN_Terproses=tHPP.NoForm " & _
            '            "  AND tbitem.KN_Terproses=tbKN.NoForm " & _
            '            "  AND tbKN.NoForm=itemKN.NoForm " & _
            '            "  AND tbitem.KN_NoItem=itemKN.NoItem " & _
            '            "  AND tbt.TipeKonsinyasi='S' " & _
            '            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunInventori " & _
            '            "ORDER BY tbbarang.KodeAkunInventori;"

            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), @KodeAkunBarangKonsinyasi, '', 0, 0, 0, 0 " & _
            '            "FROM tbreturkonsinyasi AS tbt, tbpelanggan " & _
            '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
            '            "  AND tbt.TipeKonsinyasi='C';"
            'sGL = sGL & "SELECT @KNDebet:=IFNULL(SUM(tb1.Kredit),0), @KNDebetIDR:=IFNULL(SUM(tb1.KreditIDR),0) FROM tbju_item AS tb1 WHERE tb1.NoForm='" & Valid(sNoGL) & "' AND tb1.KodeAkun<>@KodeAkunBarangKonsinyasi;"
            'sGL = sGL & "SELECT @KNKredit:=IFNULL(SUM(tb2.Debet),0), @KNKreditIDR:=IFNULL(SUM(tb2.DebetIDR),0) FROM tbju_item AS tb2 WHERE tb2.NoForm='" & Valid(sNoGL) & "' AND tb2.KodeAkun<>@KodeAkunBarangKonsinyasi;"
            'sGL = sGL & "UPDATE tbju_item SET Debet=@KNDebet, " & _
            '                                 "Kredit=@KNKredit, " & _
            '                                 "DebetIDR=@KNDebetIDR, " & _
            '                                 "KreditIDR=@KNKreditIDR " & _
            '            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
            '            "  AND KodeAkun=@KodeAkunBarangKonsinyasi " & _
            '            "  AND @TipeKonsinyasi='C';"

            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "SP" Then
            Dim sNoGL As String = "SP/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "SP/" & pOldNoForm
            sGL = sGL & "SET @KodeBiaya:='" & Valid(KodeAkunHPP) & "', @DebetBiaya:='', @no:=0;"
            sGL = sGL & "SELECT @KodeBiaya:=KodeAkunBiaya FROM tbsampelproduk WHERE NoForm='" & Valid(pNewNoForm) & "' AND bCentangHPP='0';"
            sGL = sGL & "SELECT @DebetBiaya:=TotalBiaya FROM tbsampelproduk WHERE NoForm='" & Valid(pNewNoForm) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            'sGL = sGL & "INSERT INTO tbju_item VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), @KodeBiaya, 'Total ', @DebetBiaya, 0, @DebetBiaya, 0);"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', 0, IFNULL(SUM(tbitem.JumlahHargaNET),0), 0, IFNULL(SUM(tbitem.JumlahHargaNET),0) " & _
            '            "FROM tbsampelproduk_item AS tbitem, tbbarang, tbakun " & _
            '            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunInventori " & _
            '            "ORDER BY tbbarang.KodeAkunInventori;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), @KodeBiaya, '', " & _
                            "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0, " & _
                            "IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), 0 " & _
                        "FROM tbsampelproduk_item AS tbitem, tbbarang, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbsampelproduk_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeTipeBarang='BRG' " & _
                        "GROUP BY tbitem.NoForm;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                            "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0), " & _
                            "0, IFNULL(SUM(tbitem.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & "),0) " & _
                        "FROM tbsampelproduk_item AS tbitem, tbbarang, tbakun, " & _
                              tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbsampelproduk_item WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tHPP.KodeBarang " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                        "GROUP BY tbbarang.KodeAkunInventori " & _
                        "ORDER BY tbbarang.KodeAkunInventori;"

            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "TB" Then
            Dim sNoGL As String = "TB/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "TB/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @noAdjustSelisih:=0, @jumSelisih:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            sGL = sGL & "SET @noAdjustSelisih:=@no+1;"
            '"IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), 0, " & _
            '"IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), 0 " & _
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                            "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0, " & _
                            "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0 " & _
                        "FROM tbterimabarang AS tbt, tbterimabarang_item AS tbitem, tbbarang, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeTipeBarang='BRG' " & _
                        "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                        "GROUP BY tbbarang.KodeAkunInventori " & _
                        "ORDER BY tbbarang.KodeAkunInventori;"
            '"IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), 0, " & _
            '"IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), 0 " & _
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                         "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunBiayaServis, '', " & _
                             "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0, " & _
                             "IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), 0 " & _
                         "FROM tbterimabarang AS tbt, tbterimabarang_item AS tbitem, tbbarang, tbakun " & _
                         "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                         "  AND tbt.NoForm=tbitem.NoForm " & _
                         "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                         "  AND (tbbarang.KodeTipeBarang='JAS' OR tbbarang.KodeTipeBarang='NON') " & _
                         "  AND tbbarang.KodeAkunBiayaServis=tbakun.Kode " & _
                         "GROUP BY tbbarang.KodeAkunBiayaServis " & _
                         "ORDER BY tbbarang.KodeAkunBiayaServis;"

            If pParam1 = "FB" Then
                '"0, IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0), " & _
                '"0, IFNULL(SUM(tbitem.JumlahHargaNET*tbt.KursMU),0) " & _
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPurchaseOnShipping) & "', '', " & _
                                "0, IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0), " & _
                                "0, IFNULL(SUM(tbitem.HargaBeliNET*tbt.KursMU),0) " & _
                            "FROM tbterimabarang AS tbt, tbterimabarang_item AS tbitem " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "GROUP BY tbt.NoForm;"

                'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPurchaseOnShipping) & "', '', " & _
                '                "0, tbt.TotalNET*tbt.KursMU, " & _
                '                "0, tbt.TotalNET*tbt.KursMU " & _
                '            "FROM tbterimabarang AS tbt, tbpemasok " & _
                '            "WHERE tbt.NoForm='" & Valid(pnewnoform) & "' " & _
                '            "  AND tbt.KodePemasok=tbpemasok.Kode;"
            Else
                '"0, (tbt.TotalNET)*tbt.KursMU, " & _
                '"0, (tbt.TotalNET)*tbt.KursMU " & _
                'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunHutangTemp) & "', '', " & _
                '                "0, (tbt.TotalNET-tbt.TotalPajak)*tbt.KursMU, " & _
                '                "0, (tbt.TotalNET-tbt.TotalPajak)*tbt.KursMU " & _
                '            "FROM tbterimabarang AS tbt, tbpemasok " & _
                '            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                '            "  AND tbt.KodePemasok=tbpemasok.Kode;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunHutangTemp) & "', '', " & _
                                "0, (TotalNET-TotalPajak)*KursMU, " & _
                                "0, (TotalNET-TotalPajak)*KursMU " & _
                            "FROM tbterimabarang " & _
                            "WHERE NoForm='" & Valid(pNewNoForm) & "';"
            End If

            'Hutang Ekspedisi dari FBK
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), (SELECT _value FROM tbextra WHERE _key='KodeAkunBiayaEkspedisi'), '', " & _
                            "tbt.TotalFBK, 0, " & _
                            "tbt.TotalFBK, 0 " & _
                        "FROM tbterimabarang AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.TotalFBK<>0 " & _
                        "  AND tbt.bPostingHutangEkspedisi='1';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), (SELECT _value FROM tbextra WHERE _key='KodeAkunHutangEkspedisi'), '', " & _
                            "0, tbt.TotalFBK, " & _
                            "0, tbt.TotalFBK " & _
                        "FROM tbterimabarang AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.TotalFBK<>0 " & _
                        "  AND tbt.bPostingHutangEkspedisi='1';"

            'LR KURS
            sGL = sGL & "SELECT @jumSelisih:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=DebetIDR-@jumSelisih, Debet=Debet-@jumSelisih WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noAdjustSelisih;"


            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            'HUTANGONGKIR--->Posting ju_item kosong
            'KodeAkunHutang=NULL
            If HUTANGONGKIR <> vbNullString Then
                sGL = sGL & "DELETE FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND 1=(SELECT IF(tbpemasok.KodeAkunHutang IS NULL,1,0) FROM tbterimabarang tbt, tbpemasok WHERE tbt.KodePemasok IS NOT NULL AND tbt.KodePemasok=tbpemasok.Kode AND tbt.NoForm='" & Valid(pNewNoForm) & "');"
            End If
        ElseIf pTipeForm = "NB" Then
            Dim sNoGL As String = "NB/" & pNewNoForm
            _NoGL = sNoGL
            Dim sOldGL As String = "NB/" & pOldNoForm
            sGL = sGL & "SET @KodeBiaya:='" & Valid(KodeAkunHPP) & "', @DebetBiaya:='', @no:=(SELECT IF(TotalBiaya>0,0,1) FROM tbtukarbarang WHERE NoForm='" & Valid(pNewNoForm) & "');"
            sGL = sGL & "SELECT @KodeBiaya:=KodeAkunBiaya, @DebetBiaya:=-TotalBiaya FROM tbtukarbarang WHERE NoForm='" & Valid(pNewNoForm) & "';"
            'sGL = sGL & "SELECT @DebetBiaya:=-TotalBiaya FROM tbtukarbarang WHERE NoForm='" & Valid(pnewnoform) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', IFNULL(SUM(tbitem.JumlahHargaNET),0), 0, IFNULL(SUM(tbitem.JumlahHargaNET),0), 0 " & _
                        "FROM tbtukarbarang_item AS tbitem, tbbarang, tbakun " & _
                        "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                        "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
                        "GROUP BY tbbarang.KodeAkunInventori " & _
                        "ORDER BY IFNULL(SUM(tbitem.JumlahHargaNET),0) DESC, tbbarang.KodeAkunInventori ASC;"
            sGL = sGL & "INSERT INTO tbju_item VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), @KodeBiaya, 'Selisih ', @DebetBiaya, 0, @DebetBiaya, 0);"

            'BATAL TIRU U/K/SP
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), @KodeBiaya, '', " & _
            '                "IFNULL(SUM(tbitem.QtyK*IFNULL((SELECT xhpp.HPPK FROM xhpp WHERE xhpp.KodeBarang=tbitem.KodeBarang AND xhpp.IDUrut='" & pIDUrut & "' AND xhpp.TipeForm='NB' AND xhpp.NoForm=tbitem.NoForm AND xhpp.NoItem=tbitem.NoItem),0)),0), 0, " & _
            '                "IFNULL(SUM(tbitem.QtyK*IFNULL((SELECT xhpp.HPPK FROM xhpp WHERE xhpp.KodeBarang=tbitem.KodeBarang AND xhpp.IDUrut='" & pIDUrut & "' AND xhpp.TipeForm='NB' AND xhpp.NoForm=tbitem.NoForm AND xhpp.NoItem=tbitem.NoItem),0)),0), 0 " & _
            '            "FROM tbtukarbarang_item AS tbitem " & _
            '            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "GROUP BY tbitem.NoForm;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
            '                "0, IFNULL(SUM(tbitem.QtyK*IFNULL((SELECT xhpp.HPPK FROM xhpp WHERE xhpp.KodeBarang=tbitem.KodeBarang AND xhpp.IDUrut='" & pIDUrut & "' AND xhpp.TipeForm='NB' AND xhpp.NoForm=tbitem.NoForm AND xhpp.NoItem=tbitem.NoItem),0)),0), " & _
            '                "0, IFNULL(SUM(tbitem.QtyK*IFNULL((SELECT xhpp.HPPK FROM xhpp WHERE xhpp.KodeBarang=tbitem.KodeBarang AND xhpp.IDUrut='" & pIDUrut & "' AND xhpp.TipeForm='NB' AND xhpp.NoForm=tbitem.NoForm AND xhpp.NoItem=tbitem.NoItem),0)),0) " & _
            '            "FROM tbtukarbarang_item AS tbitem, tbbarang, tbakun " & _
            '            "WHERE tbitem.NoForm='" & Valid(pNewNoForm) & "' " & _
            '            "  AND tbitem.KodeBarang=tbbarang.Kode " & _
            '            "  AND tbbarang.KodeAkunInventori=tbakun.Kode " & _
            '            "GROUP BY tbbarang.KodeAkunInventori " & _
            '            "ORDER BY tbbarang.KodeAkunInventori;"


            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"


            'sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, KreditIDR=-DebetIDR, Debet=0, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "' AND TotalDebet=0 AND TotalKredit=0;"
        ElseIf pTipeForm = "SVJ" Then
            If pParam1 = "P" Then
                Dim sOldGL As String = "SVJ/" & pOldNoForm
                sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            Else
                Dim sNoGL As String = "SVJ/" & pNewNoForm
                _NoGL = sNoGL
                Dim sOldGL As String = "SVJ/" & pOldNoForm
                sGL = sGL & "SET @no:=0, @jumSaldo:=0, @noItemSaldo:=0;"
                sGL = sGL & "SET @Selisih:=0, @SelisihIDR:=0, @noItemLRKurs:=0, @TotLRKurs:=0;"
                sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
                sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, '', " & _
                                "(tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)), 0, " & _
                                "(tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)), 0 " & _
                            "FROM tbservispelanggan AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "',tbpelanggan.KodeAkunUangMuka,tbt.KodeAkunVia1), '', " & _
                                "tbt.JumlahVia1, 0, " & _
                                "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='SVJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                                   "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='SVJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                      "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*tbfj.KursMU),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='SVJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tblj.JumlahOverpay*tblj.KursMU),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='SVJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tbsv.JumlahOverpay),0) FROM tbservispelanggan AS tbsv WHERE tbsv.TipeFormUseOverpay='SVJ' AND tbsv.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*tba.K_KursMU),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='SVJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                        "tbt.JumlahVia1" & _
                                      ") " & _
                                   ") " & _
                                "), 0 " & _
                            "FROM tbservispelanggan AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.JumlahVia1<>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='SVJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                                   "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='SVJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                      "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*IF(tbfj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfj.KodeMU,'='),-1),';',1)-tbfj.KursMU),0)),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='SVJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                        " (SELECT IFNULL(SUM(tblj.JumlahOverpay*IF(tblj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblj.KodeMU,'='),-1),';',1)-tblj.KursMU),0)),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='SVJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                        " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*IF(tba.K_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.K_KodeMU,'='),-1),';',1)-tba.K_KursMU),0)),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='SVJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                        " 0)," & _
                                        "0 " & _
                                      ") " & _
                                   ") " & _
                                "), 0 " & _
                            "FROM tbservispelanggan AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.JumlahVia1<>0 " & _
                            "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "' " & _
                            "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "' " & _
                            "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "');"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "',tbpelanggan.KodeAkunUangMuka,tbt.KodeAkunVia2), '', " & _
                                "tbt.JumlahVia2, 0, " & _
                                "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='SVJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                                   "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='SVJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                      "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*tbfj.KursMU),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='SVJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tblj.JumlahOverpay*tblj.KursMU),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='SVJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tbsv.JumlahOverpay),0) FROM tbservispelanggan AS tbsv WHERE tbsv.TipeFormUseOverpay='SVJ' AND tbsv.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*tba.K_KursMU),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='SVJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                        "tbt.JumlahVia2" & _
                                      ") " & _
                                   ") " & _
                                "), 0 " & _
                            "FROM tbservispelanggan AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.JumlahVia2<>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                   "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='SVJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                                   "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='SVJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                      "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*IF(tbfj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfj.KodeMU,'='),-1),';',1)-tbfj.KursMU),0)),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='SVJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                        " (SELECT IFNULL(SUM(tblj.JumlahOverpay*IF(tblj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblj.KodeMU,'='),-1),';',1)-tblj.KursMU),0)),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='SVJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                        " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*IF(tba.K_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.K_KodeMU,'='),-1),';',1)-tba.K_KursMU),0)),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='SVJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                        " 0)," & _
                                        "0 " & _
                                      ") " & _
                                   ") " & _
                                "), 0 " & _
                            "FROM tbservispelanggan AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.JumlahVia2<>0 " & _
                            "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "' " & _
                            "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "' " & _
                            "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "');"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                                "0, tbt.JumlahSaldo, " & _
                                "0, tbt.JumlahSaldo " & _
                            "FROM tbservispelanggan AS tbt, tbpelanggan, tbakun " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
                            "  AND tbt.JumlahSaldo<>0 " & _
                            "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
                sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tbservispelanggan WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpajak.KodeAkunPajakKeluaran, '', " & _
                                "0, tbt.TotalPajak, " & _
                                "0, tbt.TotalPajak " & _
                            "FROM tbservispelanggan AS tbt, tbpajak " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePajak=tbpajak.Kode;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPendapatanVisitServis) & "', '', " & _
                                "0, TRUNCATE(tbt.BiayaVisit/((100+tbt.PersenPajak)/100),0), " & _
                                "0, TRUNCATE(tbt.BiayaVisit/((100+tbt.PersenPajak)/100),0) " & _
                            "FROM tbservispelanggan AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPendapatanServis) & "', '', " & _
                                "0, TRUNCATE(tbt.BiayaServis/((100+tbt.PersenPajak)/100),0), " & _
                                "0, TRUNCATE(tbt.BiayaServis/((100+tbt.PersenPajak)/100),0) " & _
                            "FROM tbservispelanggan AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPendapatanParts) & "', '', " & _
                                "0, TRUNCATE(tbt.BiayaParts/((100+tbt.PersenPajak)/100),0), " & _
                                "0, TRUNCATE(tbt.BiayaParts/((100+tbt.PersenPajak)/100),0) " & _
                            "FROM tbservispelanggan AS tbt, tbpelanggan " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePelanggan=tbpelanggan.Kode;"

                'KARTU_EDC
                '''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia1, 'EDC Charge Customer', " & _
                                "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0), 0, " & _
                                "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0), 0 " & _
                            "FROM tbservispelanggan AS tbt, tbbayaredc, tbkartuedc " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbbayaredc.TipeForm='SVJ' " & _
                            "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                            "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                            "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia " & _
                            "GROUP BY tbbayaredc.KodeAkunVia;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunPendapatan, 'EDC Charge Customer', " & _
                                "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0), " & _
                                "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0) " & _
                            "FROM tbservispelanggan AS tbt, tbbayaredc, tbkartuedc " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbbayaredc.TipeForm='SVJ' " & _
                            "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                            "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                            "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia " & _
                            "GROUP BY tbbayaredc.KodeAkunVia;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia2, 'EDC Charge Customer', " & _
                                "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0), 0, " & _
                                "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0), 0 " & _
                            "FROM tbservispelanggan AS tbt, tbbayaredc, tbkartuedc " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbbayaredc.TipeForm='SVJ' " & _
                            "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                            "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                            "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia " & _
                            "GROUP BY tbbayaredc.KodeAkunVia;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunPendapatan, 'EDC Charge Customer', " & _
                                "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0), " & _
                                "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0) " & _
                            "FROM tbservispelanggan AS tbt, tbbayaredc, tbkartuedc " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbbayaredc.TipeForm='SVJ' " & _
                            "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                            "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                            "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia " & _
                            "GROUP BY tbbayaredc.KodeAkunVia;"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunBiaya, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                                "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0), 0, " & _
                                "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0), 0 " & _
                            "FROM tbservispelanggan AS tbt, tbbayaredc, tbkartuedc " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbbayaredc.TipeForm='SVJ' " & _
                            "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                            "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                            "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbayaredc.KodeAkunVia, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                                "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0), " & _
                                "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0) " & _
                            "FROM tbservispelanggan AS tbt, tbbayaredc, tbkartuedc " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbbayaredc.TipeForm='SVJ' " & _
                            "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                            "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                            "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunBiaya, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                                "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0), 0, " & _
                                "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0), 0 " & _
                            "FROM tbservispelanggan AS tbt, tbbayaredc, tbkartuedc " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbbayaredc.TipeForm='SVJ' " & _
                            "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                            "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                            "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbayaredc.KodeAkunVia, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                                "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0), " & _
                                "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0) " & _
                            "FROM tbservispelanggan AS tbt, tbbayaredc, tbkartuedc " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbbayaredc.TipeForm='SVJ' " & _
                            "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                            "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                            "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia;"
                '''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''

                sGL = sGL & "SET @noAdjustSelisih:=@no;"
                ''''''
                'Seimbangkan Selisih
                sGL = sGL & "SET @noItemLRKurs:=0;"
                sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                                   "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                            "ORDER BY NoItem ASC LIMIT 0,1;"
                sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                                 "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                                 "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                                 "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                            "  AND NoItem=@noItemLRKurs;"
                '''''TOTALKAN LR KURS DLM 1 BARIS
                sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                            "GROUP BY KodeAkun;"
                sGL = sGL & "DELETE FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                    "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0), " & _
                                    "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"


                'LR KURS
                sGL = sGL & "SELECT @jumSelisih:=IFNULL(SUM(KreditIDR-DebetIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "UPDATE tbju_item SET KreditIDR=KreditIDR-@jumSelisih, Kredit=Kredit-@jumSelisih WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noAdjustSelisih AND @noItemLRKurs<>0;"


                'LR PEMBULATAN
                sGL = sGL & "SET @jumBulat:=0;"
                sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                    "0, @jumBulat, 0, @jumBulat);"


                sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
                sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
                sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
                sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

                sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                            "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "UPDATE tbju_item SET Debet=0, Kredit=@jumSaldo WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
                sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            End If
        ElseIf pTipeForm = "SVB" Then
            If pParam1 = "P" Then
                Dim sOldGL As String = "SVB/" & pOldNoForm
                sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            Else
                Dim sNoGL As String = "SVB/" & pNewNoForm
                _NoGL = sNoGL
                Dim sOldGL As String = "SVB/" & pOldNoForm
                sGL = sGL & "SET @no:=0, @jumSaldo:=0, @noItemSaldo:=0;"
                sGL = sGL & "SET @Selisih:=0, @SelisihIDR:=0, @noItemLRKurs:=0, @TotLRKurs:=0;"
                sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
                sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunBiayaServis) & "', '', " & _
                                "TRUNCATE(tbt.BiayaServis/((100+tbt.PersenPajak)/100),0), 0, " & _
                                "TRUNCATE(tbt.BiayaServis/((100+tbt.PersenPajak)/100),0), 0 " & _
                            "FROM tbservispemasok AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpajak.KodeAkunPajakMasukan, '', " & _
                                "tbt.TotalPajak, 0, " & _
                                "tbt.TotalPajak, 0 " & _
                            "FROM tbservispemasok AS tbt, tbpajak " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePajak=tbpajak.Kode;"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpemasok.KodeAkunHutang, '', " & _
                                "0, (tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)), " & _
                                "0, (tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)) " & _
                            "FROM tbservispemasok AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.TotalBiaya-(tbt.JumlahVia1+tbt.JumlahVia2-tbt.JumlahSaldo)>0;"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                                "tbt.JumlahSaldo, 0, " & _
                                "tbt.JumlahSaldo, 0 " & _
                            "FROM tbservispemasok AS tbt, tbpemasok, tbakun " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.JumlahSaldo<>0 " & _
                            "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
                sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tbservispemasok WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "',tbpemasok.KodeAkunUangMuka,tbt.KodeAkunVia1), '', " & _
                                "0, tbt.JumlahVia1, " & _
                                "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                      "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='SVB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                      "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "'," & _
                                         "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='SVB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                         "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                            "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*tbfb.KursMU),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='SVB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                            " (SELECT IFNULL(SUM(tblb.JumlahOverpay*tblb.KursMU),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='SVB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                            " (SELECT IFNULL(SUM(tbsvb.JumlahOverpay),0) FROM tbservispemasok AS tbsvb WHERE tbsvb.TipeFormUseOverpay='SVB' AND tbsvb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                            " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*tba.T_KursMU),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='SVB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                            "tbt.JumlahVia1" & _
                                         ") " & _
                                      ") " & _
                                   ") " & _
                            "FROM tbservispemasok AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.JumlahVia1<>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                      "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='SVB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                       "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "'," & _
                                          "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='SVB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                          "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                             "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*IF(tbfb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfb.KodeMU,'='),-1),';',1)-tbfb.KursMU),0)),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='SVB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                             " (SELECT IFNULL(SUM(tblb.JumlahOverpay*IF(tblb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblb.KodeMU,'='),-1),';',1)-tblb.KursMU),0)),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='SVB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                             " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*IF(tba.T_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.T_KodeMU,'='),-1),';',1)-tba.T_KursMU),0)),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='SVB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                          "0 " & _
                                       ") " & _
                                   ") " & _
                                ") " & _
                            "FROM tbservispemasok AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.JumlahVia1<>0 " & _
                            "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "' " & _
                            "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "' " & _
                            "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "');"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "',tbpemasok.KodeAkunUangMuka,tbt.KodeAkunVia2), '', " & _
                                "0, tbt.JumlahVia2, " & _
                                "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                      "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='SVB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                      "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "'," & _
                                         "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='SVB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                         "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                            "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*tbfb.KursMU),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='SVB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                            " (SELECT IFNULL(SUM(tblb.JumlahOverpay*tblb.KursMU),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='SVB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                            " (SELECT IFNULL(SUM(tbsvb.JumlahOverpay),0) FROM tbservispemasok AS tbsvb WHERE tbsvb.TipeFormUseOverpay='SVB' AND tbsvb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                            " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*tba.T_KursMU),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='SVB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                            "tbt.JumlahVia2" & _
                                         ") " & _
                                      ") " & _
                                   ") " & _
                            "FROM tbservispemasok AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.JumlahVia2<>0;"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                      "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='SVB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                       "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "'," & _
                                          "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='SVB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                          "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                             "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*IF(tbfb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfb.KodeMU,'='),-1),';',1)-tbfb.KursMU),0)),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='SVB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                             " (SELECT IFNULL(SUM(tblb.JumlahOverpay*IF(tblb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblb.KodeMU,'='),-1),';',1)-tblb.KursMU),0)),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='SVB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                             " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*IF(tba.T_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.T_KodeMU,'='),-1),';',1)-tba.T_KursMU),0)),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='SVB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                          "0 " & _
                                       ") " & _
                                   ") " & _
                                ") " & _
                            "FROM tbservispemasok AS tbt, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbt.JumlahVia2<>0 " & _
                            "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "' " & _
                            "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "' " & _
                            "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "');"

                ''''''
                'Seimbangkan Selisih
                sGL = sGL & "SET @noItemLRKurs:=0;"
                sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                                   "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                            "ORDER BY NoItem ASC LIMIT 0,1;"
                sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                                 "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                                 "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                                 "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                            "  AND NoItem=@noItemLRKurs;"

                '''''TOTALKAN LR KURS DLM 1 BARIS
                sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                            "GROUP BY KodeAkun;"
                sGL = sGL & "DELETE FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                            "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                    "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0), " & _
                                    "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"


                'LR KURS
                sGL = sGL & "SELECT @jumSelisih:=IFNULL(SUM(KreditIDR-DebetIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "UPDATE tbju_item SET KreditIDR=KreditIDR-@jumSelisih, Kredit=Kredit-@jumSelisih WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noAdjustSelisih AND @noItemLRKurs<>0;"


                'LR PEMBULATAN
                sGL = sGL & "SET @jumBulat:=0;"
                sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                            "FROM tbju_item " & _
                            "WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                    "0, @jumBulat, 0, @jumBulat);"


                sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
                sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
                sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
                sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

                sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                            "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "UPDATE tbju_item SET Debet=@jumSaldo, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
                sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            End If
        ElseIf pTipeForm = "LJ" Then
            Dim sNoGL As String = "LJ/" & pNewNoForm
            _NoGL = sNoGL
            Dim sOldGL As String = "LJ/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @jumSaldo:=0, @noItemSaldo:=0;"
            sGL = sGL & "SET @Selisih:=0, @SelisihIDR:=0, @noItemLRKurs:=0, @TotLRKurs:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "',IFNULL(tbpelanggan.KodeAkunUangMuka,'" & Valid(KodeAkunDPPelanggan) & "'),tbt.KodeAkunVia1), '', " & _
                            "tbt.JumlahVia1, 0, " & _
                            "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='LJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                               "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                  "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='LJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                    "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*tbfj.KursMU),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='LJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tblj.JumlahOverpay*tblj.KursMU),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='LJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tbsvj.JumlahOverpay),0) FROM tbservispelanggan AS tbsvj WHERE tbsvj.TipeFormUseOverpay='LJ' AND tbsvj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*tba.K_KursMU),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='LJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                    "tbt.JumlahVia1*tbt.KursMU" & _
                                  ") " & _
                               ") " & _
                            "), 0 " & _
                        "FROM tblunasjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia1<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='LJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                               "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                  "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='LJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                  "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                    "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*IF(tbfj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfj.KodeMU,'='),-1),';',1)-tbfj.KursMU),0)),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='LJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                    " (SELECT IFNULL(SUM(tblj.JumlahOverpay*IF(tblj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblj.KodeMU,'='),-1),';',1)-tblj.KursMU),0)),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='LJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                    " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*IF(tba.K_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.K_KodeMU,'='),-1),';',1)-tba.K_KursMU),0)),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='LJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                    "0 " & _
                                  ") " & _
                               ") " & _
                            "), 0 " & _
                        "FROM tblunasjual tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia1<>0 " & _
                        "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "' " & _
                        "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "',IFNULL(tbpelanggan.KodeAkunUangMuka,'" & Valid(KodeAkunDPPelanggan) & "'),tbt.KodeAkunVia2), '', " & _
                            "tbt.JumlahVia2, 0, " & _
                            "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='LJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                               "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                  "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='LJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                    "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*tbfj.KursMU),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='LJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tblj.JumlahOverpay*tblj.KursMU),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='LJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tbsvj.JumlahOverpay),0) FROM tbservispelanggan AS tbsvj WHERE tbsvj.TipeFormUseOverpay='LJ' AND tbsvj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                    " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*tba.K_KursMU),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='LJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                    "tbt.JumlahVia2*tbt.KursMU" & _
                                  ") " & _
                               ") " & _
                            "), 0 " & _
                        "FROM tblunasjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia2<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='LJ' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                               "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                  "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='LJ' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                  "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                    "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*IF(tbfj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfj.KodeMU,'='),-1),';',1)-tbfj.KursMU),0)),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='LJ' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                    " (SELECT IFNULL(SUM(tblj.JumlahOverpay*IF(tblj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblj.KodeMU,'='),-1),';',1)-tblj.KursMU),0)),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='LJ' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                    " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*IF(tba.K_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.K_KodeMU,'='),-1),';',1)-tba.K_KursMU),0)),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='LJ' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                    "0 " & _
                                  ") " & _
                               ") " & _
                            "), 0 " & _
                        "FROM tblunasjual AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia2<>0 " & _
                        "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "' " & _
                        "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunDiskonLunasPiutang) & "', 'Diskon Pelunasan Piutang ', " & _
                                "IFNULL(SUM(tbitem.JumlahDiskon),0), 0, " & _
                                "IFNULL(SUM(tbitem.JumlahDiskon*tbt.KursMU),0), 0 " & _
                        "FROM tblunasjual AS tbt, tblunasjual_item AS tbitem " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.JumlahDiskon<>0 " & _
                        "GROUP BY tbitem.NoForm;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, 'Pelunasan Piutang " & Valid(pnewnoform) & "', 0, IFNULL(SUM(tbitem.JumlahBayar+tbitem.JumlahDiskon),0), 0, IFNULL(SUM((tbitem.JumlahBayar+tbitem.JumlahDiskon)*tbt.KursMU),0) " & _
            '            "FROM tblunasjual AS tbt, tblunasjual_item AS tbitem, tbpelanggan " & _
            '            "WHERE tbt.NoForm='" & Valid(pnewnoform) & "' " & _
            '            "  AND tbt.NoForm=tbitem.NoForm " & _
            '            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
            '            "GROUP BY tbitem.NoForm;"
            'comment:SUBSTRING_INDEX(SUBSTRING_INDEX(KursInfo,'USD=',-1),';',1)
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, IFNULL(SUM((tbitem.JumlahBayar0+tbitem.JumlahDiskon0)*IF(tbitem.TipeForm='RJ',(SELECT IF(tb1.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb1.KodeMU,'='),-1),';',1)-tb1.KursMU),0) FROM tbreturjual AS tb1 WHERE tb1.NoForm=tbitem.NoRetur),IF(tbitem.TipeForm='FJ' OR tbitem.TipeForm='CN',(SELECT IF(tb2.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb2.KodeMU,'='),-1),';',1)-tb2.KursMU),0) FROM tbfakturjual AS tb2 WHERE tb2.NoForm=tbitem.NoFaktur),(SELECT IF(tb3.K_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb3.K_KodeMU,'='),-1),';',1)-tb3.K_KursMU),0) FROM tbaset AS tb3 WHERE tb3.Kode=tbitem.KodeAset)))),0) AS jumLRKurs, " & _
                                "0, IFNULL(SUM((tbitem.JumlahBayar0+tbitem.JumlahDiskon0)*IF(tbitem.TipeForm='RJ',(SELECT IF(tb1.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb1.KodeMU,'='),-1),';',1)-tb1.KursMU),0) FROM tbreturjual AS tb1 WHERE tb1.NoForm=tbitem.NoRetur),IF(tbitem.TipeForm='FJ' OR tbitem.TipeForm='CN',(SELECT IF(tb2.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb2.KodeMU,'='),-1),';',1)-tb2.KursMU),0) FROM tbfakturjual AS tb2 WHERE tb2.NoForm=tbitem.NoFaktur),(SELECT IF(tb3.K_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb3.K_KodeMU,'='),-1),';',1)-tb3.K_KursMU),0) FROM tbaset AS tb3 WHERE tb3.Kode=tbitem.KodeAset)))),0) " & _
                        "FROM tblunasjual AS tbt, tblunasjual_item AS tbitem " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "GROUP BY tbitem.NoForm " & _
                        "HAVING jumLRKurs<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IFNULL(tbpelanggan.KodeAkunPiutang,(SELECT KodeAkunPiutang FROM tbumum)), '', " & _
                                "0, IFNULL(SUM((tbitem.JumlahBayar0+tbitem.JumlahDiskon0)*IF(tbitem.TipeForm='RJ',(SELECT IF(tb1.KodeMU<>'" & Valid(MataUang) & "',tb1.KursMU,1) FROM tbreturjual AS tb1 WHERE tb1.NoForm=tbitem.NoRetur),IF(tbitem.TipeForm='SVJ' OR tbitem.TipeForm='BG',1,IF(tbitem.TipeForm='FJ' OR tbitem.TipeForm='CN',(SELECT IF(tb2.KodeMU<>'" & Valid(MataUang) & "',tb2.KursMU,1) FROM tbfakturjual AS tb2 WHERE tb2.NoForm=tbitem.NoFaktur),(SELECT IF(tb3.K_KodeMU<>'" & Valid(MataUang) & "',tb3.K_KursMU,1) FROM tbaset AS tb3 WHERE tb3.Kode=tbitem.KodeAset))))),0), " & _
                                "0, IFNULL(SUM((tbitem.JumlahBayar0+tbitem.JumlahDiskon0)*IF(tbitem.TipeForm='RJ',(SELECT IF(tb1.KodeMU<>'" & Valid(MataUang) & "',tb1.KursMU,1) FROM tbreturjual AS tb1 WHERE tb1.NoForm=tbitem.NoRetur),IF(tbitem.TipeForm='SVJ' OR tbitem.TipeForm='BG',1,IF(tbitem.TipeForm='FJ' OR tbitem.TipeForm='CN',(SELECT IF(tb2.KodeMU<>'" & Valid(MataUang) & "',tb2.KursMU,1) FROM tbfakturjual AS tb2 WHERE tb2.NoForm=tbitem.NoFaktur),(SELECT IF(tb3.K_KodeMU<>'" & Valid(MataUang) & "',tb3.K_KursMU,1) FROM tbaset AS tb3 WHERE tb3.Kode=tbitem.KodeAset))))),0) " & _
                        "FROM tblunasjual AS tbt LEFT JOIN tbpelanggan ON tbt.KodePelanggan=tbpelanggan.Kode, tblunasjual_item AS tbitem " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "GROUP BY tbitem.NoForm;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                                "0, tbt.JumlahSaldo, " & _
                                "0, tbt.JumlahSaldo*tbt.KursMU " & _
                        "FROM tblunasjual AS tbt, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahSaldo<>0 " & _
                        "  AND tbt.KodeAkunSaldo=tbakun.Kode;"


            'KARTU_EDC
            '''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia1, 'EDC Charge Customer', " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, 0, " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, 0 " & _
                        "FROM tblunasjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='LJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunPendapatan, 'EDC Charge Customer', " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU " & _
                        "FROM tblunasjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='LJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia2, 'EDC Charge Customer', " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, 0, " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, 0 " & _
                        "FROM tblunasjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='LJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunPendapatan, 'EDC Charge Customer', " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU, " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.KursMU " & _
                        "FROM tblunasjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='LJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunBiaya, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, 0, " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, 0 " & _
                        "FROM tblunasjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='LJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbayaredc.KodeAkunVia, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU " & _
                        "FROM tblunasjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='LJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia1=tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunBiaya, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, 0, " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, 0 " & _
                        "FROM tblunasjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='LJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbayaredc.KodeAkunVia, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU, " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.KursMU " & _
                        "FROM tblunasjual AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='LJ' " & _
                        "  AND tbt.NoForm=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.KodeAkunVia2=tbbayaredc.KodeAkunVia;"
            '''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''

            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, CONCAT('Saldo Pelunasan Piutang ',tbpelanggan.Nama), " & _
            '                    "0, tbt.JumlahSaldo, " & _
            '                    "0, tbt.JumlahSaldo*tbt.KursMU " & _
            '            "FROM tblunasjual AS tbt, tbpelanggan, tbakun " & _
            '            "WHERE tbt.NoForm='" & Valid(pnewnoform) & "' " & _
            '            "  AND tbt.KodePelanggan=tbpelanggan.Kode " & _
            '            "  AND tbt.JumlahSaldo<>0 " & _
            '            "  AND tbt.JumlahOverpay>0 " & _
            '            "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
            sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tblunasjual WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"

            'Seimbangkan Selisih
            sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                               "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "SET @noItemLRKurs:=-1;"
            sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "ORDER BY NoItem ASC LIMIT 0,1;"
            sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                             "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                             "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                             "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "  AND NoItem=@noItemLRKurs;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', @noItemLRKurs:=(@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "-IF(@Selisih<0,@Selisih,0), IF(@Selisih>0,@Selisih,0), " & _
                                "-IF(@SelisihIDR<0,@SelisihIDR,0), IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND @noItemLRKurs=-1 " & _
                        "LIMIT 0,1;"
            '''''TOTALKAN LR KURS DLM 1 BARIS
            sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "GROUP BY KodeAkun;"
            sGL = sGL & "DELETE FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"

            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET Debet=0, Kredit=@jumSaldo WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "LB" Then
            Dim sNoGL As String = "LB/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "LB/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @jumSaldo:=0, @noItemSaldo:=0;"
            sGL = sGL & "SET @Selisih:=0, @SelisihIDR:=0, @noItemLRKurs:=0, @TotLRKurs:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            '-------------------------------------------------------------------------------------------------
            'Sistem hutang ongkir yg dipakai APM (TB > FB > LB) ---> tbUser.HakAkses=|ONGKIR=KodeAkun|
            'LB posting HUTANGONGKIR

            If HUTANGONGKIR <> vbNullString Then
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(HUTANGONGKIR) & "', '', " & _
                                    "IFNULL(SUM((tbitem.JumlahBayar0+tbitem.JumlahDiskon0)*IF(tbitem.TipeForm='RB',(SELECT IF(tb1.KodeMU<>'" & Valid(MataUang) & "',tb1.KursMU,1) FROM tbreturbeli AS tb1 WHERE tb1.NoForm=tbitem.NoRetur),IF(tbitem.TipeForm='SVB' OR tbitem.TipeForm='BG',1,IF(tbitem.TipeForm='FB' OR tbitem.TipeForm='DN',(SELECT IF(tb2.KodeMU<>'" & Valid(MataUang) & "',tb2.KursMU,1) FROM tbfakturbeli AS tb2 WHERE tb2.NoForm=tbitem.NoFaktur),(SELECT IF(tb3.T_KodeMU<>'" & Valid(MataUang) & "',tb3.T_KursMU,1) FROM tbaset AS tb3 WHERE tb3.Kode=tbitem.KodeAset))))),0), 0, " & _
                                    "IFNULL(SUM((tbitem.JumlahBayar0+tbitem.JumlahDiskon0)*IF(tbitem.TipeForm='RB',(SELECT IF(tb1.KodeMU<>'" & Valid(MataUang) & "',tb1.KursMU,1) FROM tbreturbeli AS tb1 WHERE tb1.NoForm=tbitem.NoRetur),IF(tbitem.TipeForm='SVB' OR tbitem.TipeForm='BG',1,IF(tbitem.TipeForm='FB' OR tbitem.TipeForm='DN',(SELECT IF(tb2.KodeMU<>'" & Valid(MataUang) & "',tb2.KursMU,1) FROM tbfakturbeli AS tb2 WHERE tb2.NoForm=tbitem.NoFaktur),(SELECT IF(tb3.T_KodeMU<>'" & Valid(MataUang) & "',tb3.T_KursMU,1) FROM tbaset AS tb3 WHERE tb3.Kode=tbitem.KodeAset))))),0), 0 " & _
                            "FROM tblunasbeli AS tbt, tblunasbeli_item AS tbitem, tbpemasok " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.NoForm=tbitem.NoForm " & _
                            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                            "  AND tbpemasok.KodeAkunHutang IS NULL " & _
                            "GROUP BY tbitem.NoForm;"
            End If
            '-------------------------------------------------------------------------------------------------

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpemasok.KodeAkunHutang, '', " & _
                                "IFNULL(SUM((tbitem.JumlahBayar0+tbitem.JumlahDiskon0)*IF(tbitem.TipeForm='RB',(SELECT IF(tb1.KodeMU<>'" & Valid(MataUang) & "',tb1.KursMU,1) FROM tbreturbeli AS tb1 WHERE tb1.NoForm=tbitem.NoRetur),IF(tbitem.TipeForm='SVB' OR tbitem.TipeForm='BG',1,IF(tbitem.TipeForm='FB' OR tbitem.TipeForm='DN',(SELECT IF(tb2.KodeMU<>'" & Valid(MataUang) & "',tb2.KursMU,1) FROM tbfakturbeli AS tb2 WHERE tb2.NoForm=tbitem.NoFaktur),(SELECT IF(tb3.T_KodeMU<>'" & Valid(MataUang) & "',tb3.T_KursMU,1) FROM tbaset AS tb3 WHERE tb3.Kode=tbitem.KodeAset))))),0), 0, " & _
                                "IFNULL(SUM((tbitem.JumlahBayar0+tbitem.JumlahDiskon0)*IF(tbitem.TipeForm='RB',(SELECT IF(tb1.KodeMU<>'" & Valid(MataUang) & "',tb1.KursMU,1) FROM tbreturbeli AS tb1 WHERE tb1.NoForm=tbitem.NoRetur),IF(tbitem.TipeForm='SVB' OR tbitem.TipeForm='BG',1,IF(tbitem.TipeForm='FB' OR tbitem.TipeForm='DN',(SELECT IF(tb2.KodeMU<>'" & Valid(MataUang) & "',tb2.KursMU,1) FROM tbfakturbeli AS tb2 WHERE tb2.NoForm=tbitem.NoFaktur),(SELECT IF(tb3.T_KodeMU<>'" & Valid(MataUang) & "',tb3.T_KursMU,1) FROM tbaset AS tb3 WHERE tb3.Kode=tbitem.KodeAset))))),0), 0 " & _
                        "FROM tblunasbeli AS tbt, tblunasbeli_item AS tbitem, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbpemasok.KodeAkunHutang IS NOT NULL " & _
                        "GROUP BY tbitem.NoForm;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "IFNULL(SUM((tbitem.JumlahBayar0+tbitem.JumlahDiskon0)*IF(tbitem.TipeForm='RB',(SELECT IF(tb1.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb1.KodeMU,'='),-1),';',1)-tb1.KursMU),0) FROM tbreturbeli AS tb1 WHERE tb1.NoForm=tbitem.NoRetur),IF(tbitem.TipeForm='FB' OR tbitem.TipeForm='DN',(SELECT IF(tb2.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb2.KodeMU,'='),-1),';',1)-tb2.KursMU),0) FROM tbfakturbeli AS tb2 WHERE tb2.NoForm=tbitem.NoFaktur),(SELECT IF(tb3.T_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb3.T_KodeMU,'='),-1),';',1)-tb3.T_KursMU),0) FROM tbaset AS tb3 WHERE tb3.Kode=tbitem.KodeAset)))),0) AS jumLRKurs, 0, " & _
                                "IFNULL(SUM((tbitem.JumlahBayar0+tbitem.JumlahDiskon0)*IF(tbitem.TipeForm='RB',(SELECT IF(tb1.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb1.KodeMU,'='),-1),';',1)-tb1.KursMU),0) FROM tbreturbeli AS tb1 WHERE tb1.NoForm=tbitem.NoRetur),IF(tbitem.TipeForm='FB' OR tbitem.TipeForm='DN',(SELECT IF(tb2.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb2.KodeMU,'='),-1),';',1)-tb2.KursMU),0) FROM tbfakturbeli AS tb2 WHERE tb2.NoForm=tbitem.NoFaktur),(SELECT IF(tb3.T_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tb3.T_KodeMU,'='),-1),';',1)-tb3.T_KursMU),0) FROM tbaset AS tb3 WHERE tb3.Kode=tbitem.KodeAset)))),0), 0 " & _
                        "FROM tblunasbeli AS tbt, tblunasbeli_item AS tbitem, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "GROUP BY tbitem.NoForm " & _
                        "HAVING jumLRKurs<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                            "tbt.JumlahSaldo, 0, " & _
                            "tbt.JumlahSaldo*tbt.KursMU, 0 " & _
                        "FROM tblunasbeli AS tbt, tbpemasok, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahSaldo<>0 " & _
                        "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
            '                "tbt.JumlahSaldo, 0, " & _
            '                "tbt.JumlahSaldo*tbt.KursMU, 0 " & _
            '            "FROM tblunasbeli AS tbt, tbpemasok, tbakun " & _
            '            "WHERE tbt.NoForm='" & Valid(pnewnoform) & "' " & _
            '            "  AND tbt.KodePemasok=tbpemasok.Kode " & _
            '            "  AND tbt.JumlahSaldo<>0 " & _
            '            "  AND tbt.JumlahOverpay>0 " & _
            '            "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
            sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tblunasbeli WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"

            ''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "',tbpemasok.KodeAkunUangMuka,tbt.KodeAkunVia1), '', " & _
                            "0, tbt.JumlahVia1, " & _
                            "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='LB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "'," & _
                                     "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='LB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                     "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*tbfb.KursMU),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='LB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tblb.JumlahOverpay*tblb.KursMU),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='LB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tbsvb.JumlahOverpay),0) FROM tbservispemasok AS tbsvb WHERE tbsvb.TipeFormUseOverpay='LB' AND tbsvb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*tba.T_KursMU),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='LB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                        "tbt.JumlahVia1*tbt.KursMU" & _
                                     ") " & _
                                  ") " & _
                               ") " & _
                        "FROM tblunasbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia1<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='LB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                   "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='LB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                      "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                         "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*IF(tbfb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfb.KodeMU,'='),-1),';',1)-tbfb.KursMU),0)),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='LB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tblb.JumlahOverpay*IF(tblb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblb.KodeMU,'='),-1),';',1)-tblb.KursMU),0)),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='LB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*IF(tba.T_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.T_KodeMU,'='),-1),';',1)-tba.T_KursMU),0)),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='LB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                      "0 " & _
                                   ") " & _
                               ") " & _
                            ") " & _
                        "FROM tblunasbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia1<>0 " & _
                        "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "' " & _
                        "    OR tbt.KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "',tbpemasok.KodeAkunUangMuka,tbt.KodeAkunVia2), '', " & _
                            "0, tbt.JumlahVia2, " & _
                            "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='LB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "'," & _
                                     "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='LB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                     "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*tbfb.KursMU),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='LB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tblb.JumlahOverpay*tblb.KursMU),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='LB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tbsvb.JumlahOverpay),0) FROM tbservispemasok AS tbsvb WHERE tbsvb.TipeFormUseOverpay='LB' AND tbsvb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*tba.T_KursMU),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='LB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                        "tbt.JumlahVia2*tbt.KursMU" & _
                                     ") " & _
                                  ") " & _
                               ") " & _
                        "FROM tblunasbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia2<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='LB' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                   "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='LB' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                      "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                         "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*IF(tbfb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbfb.KodeMU,'='),-1),';',1)-tbfb.KursMU),0)),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='LB' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tblb.JumlahOverpay*IF(tblb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tblb.KodeMU,'='),-1),';',1)-tblb.KursMU),0)),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='LB' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*IF(tba.T_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tba.T_KodeMU,'='),-1),';',1)-tba.T_KursMU),0)),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='LB' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                      "0 " & _
                                   ") " & _
                               ") " & _
                            ") " & _
                        "FROM tblunasbeli AS tbt, tbpemasok " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.JumlahVia2<>0 " & _
                        "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "' " & _
                        "    OR tbt.KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "');"
            ''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunDiskonLunasHutang) & "', 'Diskon Pelunasan Hutang ', " & _
                                "0, IFNULL(SUM(tbitem.JumlahDiskon),0), " & _
                                "0, IFNULL(SUM(tbitem.JumlahDiskon*tbt.KursMU),0) " & _
                        "FROM tblunasbeli AS tbt, tblunasbeli_item AS tbitem " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.JumlahDiskon<>0 " & _
                        "GROUP BY tbitem.NoForm;"
            ''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tblbbiaya.KodeAkunBiaya, '', " & _
                            "tblbbiaya.Jumlah*tbt.KursMU, 0, " & _
                            "tblbbiaya.Jumlah*tbt.KursMU, 0 " & _
                        "FROM tblunasbeli AS tbt, tblbbiaya " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tblbbiaya.NoForm;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tblbbiaya.KodeAkunVia, tbakun.Nama, " & _
                            "0, tblbbiaya.Jumlah*tbt.KursMU, " & _
                            "0, tblbbiaya.Jumlah*tbt.KursMU " & _
                        "FROM tblunasbeli AS tbt, tblbbiaya, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tblbbiaya.NoForm " & _
                        "  AND tblbbiaya.KodeAkunBiaya=tbakun.Kode;"
            ''''''
            'Seimbangkan Selisih
            sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                               "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "SET @noItemLRKurs:=-1;"
            sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "ORDER BY NoItem ASC LIMIT 0,1;"
            sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                             "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                             "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                             "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "  AND NoItem=@noItemLRKurs;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', @noItemLRKurs:=(@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "-IF(@Selisih<0,@Selisih,0), IF(@Selisih>0,@Selisih,0), " & _
                                "-IF(@SelisihIDR<0,@SelisihIDR,0), IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND @noItemLRKurs=-1 " & _
                        "LIMIT 0,1;"
            '''''TOTALKAN LR KURS DLM 1 BARIS
            sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "GROUP BY KodeAkun;"
            sGL = sGL & "DELETE FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"

            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET Debet=@jumSaldo, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "KK" Then
            Dim sNoGL As String = "KK/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "KK/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @jumSaldo:=0, @noItemSaldo:=0;"
            sGL = sGL & "SET @Selisih:=0, @SelisihIDR:=0, @noItemLRKurs:=0, @TotLRKurs:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbitem.KodeAkun, tbitem.Keterangan, tbitem.Jumlah, 0, tbitem.Jumlah*tbt.KursMU, 0 " & _
                        "FROM tbkaskeluar AS tbt, tbkaskeluar_item AS tbitem, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeAkun=tbakun.Kode " & _
                        "ORDER BY tbitem.NoItem ASC;"
            ''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia1, '', " & _
                            "0, tbt.JumlahVia1, " & _
                            "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='KK' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                            "tbt.JumlahVia1*tbt.KursMU) " & _
                        "FROM tbkaskeluar AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia1<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "0, IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='KK' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                            "0) " & _
                        "FROM tbkaskeluar AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia1<>0 " & _
                        "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia2, '', " & _
                            "0, tbt.JumlahVia2, " & _
                            "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='KK' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                            "tbt.JumlahVia2*tbt.KursMU) " & _
                        "FROM tbkaskeluar AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia2<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "0, IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='KK' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                            "0) " & _
                        "FROM tbkaskeluar AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia2<>0 " & _
                        "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "');"
            ''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                            "tbt.JumlahSaldo, 0, " & _
                            "tbt.JumlahSaldo*tbt.KursMU, 0 " & _
                        "FROM tbkaskeluar AS tbt, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahSaldo<>0 " & _
                        "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
            sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tbkaskeluar WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"


            'Seimbangkan Selisih
            sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                               "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "ORDER BY NoItem ASC LIMIT 0,1;"
            sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                             "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                             "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                             "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "  AND NoItem=@noItemLRKurs;"
            '''''TOTALKAN LR KURS DLM 1 BARIS
            sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "GROUP BY KodeAkun;"
            sGL = sGL & "DELETE FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"

            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET Debet=@jumSaldo, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
            '1
            'sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "KM" Then
            Dim sNoGL As String = "KM/" & (pNewNoForm)
            _NoGL = sNoGL
            Dim sOldGL As String = "KM/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @jumSaldo:=0, @noItemSaldo:=0;"
            sGL = sGL & "SET @Selisih:=0, @SelisihIDR:=0, @noItemLRKurs:=0, @TotLRKurs:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia1, '', " & _
                            "tbt.JumlahVia1, 0, " & _
                            "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='KM' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                            "tbt.JumlahVia1*tbt.KursMU), 0 " & _
                        "FROM tbkasmasuk AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia1<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "IF(tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='KM' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                            "0), 0 " & _
                        "FROM tbkasmasuk AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia1<>0 " & _
                        "  AND (tbt.KodeAkunVia1='" & Valid(KodeAkunBG) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunVia2, '', " & _
                            "tbt.JumlahVia2, 0, " & _
                            "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormIN='KM' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "')," & _
                            "tbt.JumlahVia2*tbt.KursMU), 0 " & _
                        "FROM tbkasmasuk AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia2<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "IF(tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                               "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormIN='KM' AND tbbg.NoFormIN='" & Valid(pNewNoForm) & "'), " & _
                            "0), 0 " & _
                        "FROM tbkasmasuk AS tbt " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahVia2<>0 " & _
                        "  AND (tbt.KodeAkunVia2='" & Valid(KodeAkunBG) & "');"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbitem.KodeAkun, tbitem.Keterangan, 0, tbitem.Jumlah, 0, tbitem.Jumlah*tbt.KursMU " & _
                        "FROM tbkasmasuk AS tbt, tbkasmasuk_item AS tbitem, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.NoForm=tbitem.NoForm " & _
                        "  AND tbitem.KodeAkun=tbakun.Kode " & _
                        "ORDER BY tbitem.NoItem ASC;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunSaldo, 'Saldo Bayar', " & _
                            "0, tbt.JumlahSaldo, " & _
                            "0, tbt.JumlahSaldo*tbt.KursMU " & _
                        "FROM tbkasmasuk AS tbt, tbakun " & _
                        "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.JumlahSaldo<>0 " & _
                        "  AND tbt.KodeAkunSaldo=tbakun.Kode;"
            sGL = sGL & "SET @jumSaldo:=(SELECT JumlahSaldo FROM tbkasmasuk WHERE NoForm='" & Valid(pNewNoForm) & "' AND JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"


            'Seimbangkan Selisih
            sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                               "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "ORDER BY NoItem ASC LIMIT 0,1;"
            sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                             "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                             "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                             "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "  AND NoItem=@noItemLRKurs;"
            '''''TOTALKAN LR KURS DLM 1 BARIS
            sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "GROUP BY KodeAkun;"
            sGL = sGL & "DELETE FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"

            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET Debet=0, Kredit=@jumSaldo WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
            '2
            'sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "DP" Then
            Dim sNoGL As String = "DP/" & pNewNoForm
            _NoGL = sNoGL
            Dim sOldGL As String = "DP/" & pOldNoForm
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', IF(TipeDP='C',1,2), tbdp.KodeAkunVia, '', IF(TipeDP='C',Jumlah,0), IF(TipeDP='S',Jumlah,0), IF(TipeDP='C',Jumlah*Kurs,0), IF(TipeDP='S',Jumlah*Kurs,0) " & _
                        "FROM (tbdp LEFT JOIN tbpelanggan ON tbdp.KodePelanggan=tbpelanggan.Kode) LEFT JOIN tbpemasok ON tbdp.KodePemasok=tbpemasok.Kode " & _
                        "WHERE tbdp.NoForm='" & Valid(pNewNoForm) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', IF(TipeDP='C',2,1), IF(tbdp.TipeDP='C',tbpelanggan.KodeAkunUangMuka,tbpemasok.KodeAkunUangMuka), '', IF(TipeDP='S',Jumlah*Kurs,0), IF(TipeDP='C',Jumlah*Kurs,0), IF(TipeDP='S',Jumlah*Kurs,0), IF(TipeDP='C',Jumlah*Kurs,0) " & _
                        "FROM (tbdp LEFT JOIN tbpelanggan ON tbdp.KodePelanggan=tbpelanggan.Kode) LEFT JOIN tbpemasok ON tbdp.KodePemasok=tbpemasok.Kode " & _
                        "WHERE tbdp.NoForm='" & Valid(pNewNoForm) & "';"

            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "TA" Then
            'POSTING GL
            Dim sNoGL As String = "TA/" & pNewNoForm
            _NoGL = sNoGL
            Dim sOldGL As String = "TA/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @JumlahSaldo:=0, @noAdjustSelisih:=0, @jumSelisih:=0;"
            sGL = sGL & "SET @jumSaldo:=0, @noItemSaldo:=0, @noItemLRKurs:=0, @Selisih:=0, @SelisihIDR:=0, @TotLRKurs:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            sGL = sGL & "SET @noAdjustSelisih:=@no+1;"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                              "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunAset, '', " & _
                                  "tbt.T_NilaiAset, 0," & _
                                  "tbt.T_NilaiAset, 0 " & _
                              "FROM tbaset AS tbt " & _
                              "WHERE tbt.Kode='" & Valid(pNewNoForm) & "';"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                              "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.T_KodeAkunSelisih, '', " & _
                                  "(tbt.T_HargaBeli*tbt.T_KursMU)-tbt.T_NilaiAset, 0," & _
                                  "(tbt.T_HargaBeli*tbt.T_KursMU)-tbt.T_NilaiAset, 0 " & _
                              "FROM tbaset AS tbt " & _
                              "WHERE tbt.Kode='" & Valid(pNewNoForm) & "';"

            'sGL = sGL & "SELECT @JumlahSaldo:=tbt.T_JumlahSaldo/IF(tbt.T_KodeMU<>tbakun.Init_KodeMU AND tbakun.bRekeningKas='1',tbt.T_KursMU,1) " & _
            '             "FROM tbaset AS tbt, tbakun " & _
            '             "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
            '             "  AND tbt.T_KodeAkunSaldo=tbakun.Kode " & _
            '             "  AND tbt.T_JumlahSaldo<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpemasok.KodeAkunHutang, '', " & _
                            "0, (tbt.T_HargaBeli-(tbt.T_JumlahVia1+tbt.T_JumlahVia2-tbt.T_JumlahSaldo)), " & _
                            "0, (tbt.T_HargaBeli-(tbt.T_JumlahVia1+tbt.T_JumlahVia2-tbt.T_JumlahSaldo))*tbt.T_KursMU " & _
                        "FROM tbaset AS tbt, tbpemasok " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.T_KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.T_HargaBeli-(tbt.T_JumlahVia1+tbt.T_JumlahVia2-tbt.T_JumlahSaldo)>0;"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.T_KodeAkunSaldo, 'Saldo Bayar', " & _
                            "tbt.T_JumlahSaldo, 0, " & _
                            "tbt.T_JumlahSaldo*tbt.T_KursMU, 0 " & _
                        "FROM tbaset AS tbt, tbpemasok, tbakun " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.T_KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.T_JumlahSaldo<>0 " & _
                        "  AND tbt.T_KodeAkunSaldo=tbakun.Kode;"
            sGL = sGL & "SET @jumSaldo:=(SELECT T_JumlahSaldo FROM tbaset WHERE Kode='" & Valid(pNewNoForm) & "' AND T_JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.T_KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "',tbpemasok.KodeAkunUangMuka,tbt.T_KodeAkunVia1), '', " & _
                            "0, tbt.T_JumlahVia1, " & _
                            "0, IF(tbt.T_KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='TA' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.T_KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "'," & _
                                     "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='TA' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                     "IF(tbt.T_KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*tbfb.KursMU),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='TA' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tblb.JumlahOverpay*tblb.KursMU),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='TA' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tbsvb.JumlahOverpay),0) FROM tbservispemasok AS tbsvb WHERE tbsvb.TipeFormUseOverpay='TA' AND tbsvb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*tba.T_KursMU),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='TA' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                        "tbt.T_JumlahVia1*tbt.T_KursMU" & _
                                     ") " & _
                                  ") " & _
                               ") " & _
                        "FROM tbaset AS tbt, tbpemasok " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.T_KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.T_JumlahVia1<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "0, IF(tbt.T_KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.T_KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='TA' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                   "IF(tbt.T_KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.T_KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='TA' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                      "IF(tbt.T_KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                         "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*IF(tbfb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.T_KursInfo,CONCAT(tbfb.KodeMU,'='),-1),';',1)-tbfb.KursMU),0)),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='TA' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tblb.JumlahOverpay*IF(tblb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.T_KursInfo,CONCAT(tblb.KodeMU,'='),-1),';',1)-tblb.KursMU),0)),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='TA' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*IF(tba.T_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.T_KursInfo,CONCAT(tba.T_KodeMU,'='),-1),';',1)-tba.T_KursMU),0)),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='TA' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                      "0 " & _
                                   ") " & _
                               ") " & _
                            ") " & _
                        "FROM tbaset AS tbt, tbpemasok " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.T_KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.T_JumlahVia1<>0 " & _
                        "  AND (tbt.T_KodeAkunVia1='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.T_KodeAkunVia1='" & Valid(KodeAkunDPPemasok) & "' " & _
                        "    OR tbt.T_KodeAkunVia1='" & Valid(KodeAkunOverpayPemasok) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.T_KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "',tbpemasok.KodeAkunUangMuka,tbt.T_KodeAkunVia2), '', " & _
                            "0, tbt.T_JumlahVia2, " & _
                            "0, IF(tbt.T_KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='TA' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.T_KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "'," & _
                                     "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='TA' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                     "IF(tbt.T_KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*tbfb.KursMU),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='TA' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tblb.JumlahOverpay*tblb.KursMU),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='TA' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tbsvb.JumlahOverpay),0) FROM tbservispemasok AS tbsvb WHERE tbsvb.TipeFormUseOverpay='TA' AND tbsvb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*tba.T_KursMU),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='TA' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                        "tbt.T_JumlahVia2*tbt.T_KursMU" & _
                                     ") " & _
                                  ") " & _
                               ") " & _
                        "FROM tbaset AS tbt, tbpemasok " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.T_KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.T_JumlahVia2<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "0, IF(tbt.T_KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.T_KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='TA' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                   "IF(tbt.T_KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.T_KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='TA' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                      "IF(tbt.T_KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "'," & _
                                         "((SELECT IFNULL(SUM(tbfb.JumlahOverpay*IF(tbfb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.T_KursInfo,CONCAT(tbfb.KodeMU,'='),-1),';',1)-tbfb.KursMU),0)),0) FROM tbfakturbeli AS tbfb WHERE tbfb.TipeFormUseOverpay='TA' AND tbfb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tblb.JumlahOverpay*IF(tblb.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.T_KursInfo,CONCAT(tblb.KodeMU,'='),-1),';',1)-tblb.KursMU),0)),0) FROM tblunasbeli AS tblb WHERE tblb.TipeFormUseOverpay='TA' AND tblb.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tba.T_JumlahOverpay*IF(tba.T_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.T_KursInfo,CONCAT(tba.T_KodeMU,'='),-1),';',1)-tba.T_KursMU),0)),0) FROM tbaset AS tba WHERE tba.T_TipeFormUseOverpay='TA' AND tba.T_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                      "0 " & _
                                   ") " & _
                               ") " & _
                            ") " & _
                        "FROM tbaset AS tbt, tbpemasok " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.T_KodePemasok=tbpemasok.Kode " & _
                        "  AND tbt.T_JumlahVia2<>0 " & _
                        "  AND (tbt.T_KodeAkunVia2='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.T_KodeAkunVia2='" & Valid(KodeAkunDPPemasok) & "' " & _
                        "    OR tbt.T_KodeAkunVia2='" & Valid(KodeAkunOverpayPemasok) & "');"

            ''''''
            'Seimbangkan Selisih
            sGL = sGL & "SET @noItemLRKurs:=0;"
            sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                               "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "ORDER BY NoItem ASC LIMIT 0,1;"
            sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                             "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                             "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                             "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "  AND NoItem=@noItemLRKurs;"

            '''''TOTALKAN LR KURS DLM 1 BARIS
            sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "GROUP BY KodeAkun;"
            sGL = sGL & "DELETE FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0), " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"


            'LR KURS
            sGL = sGL & "SELECT @jumSelisih:=IFNULL(SUM(KreditIDR-DebetIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=KreditIDR-@jumSelisih, Kredit=Kredit-@jumSelisih WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noAdjustSelisih AND @noItemLRKurs<>0;"


            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"

            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "KA" Then
            'POSTING GL
            Dim sNoGL As String = "KA/" & pNewNoForm
            _NoGL = sNoGL
            Dim sOldGL As String = "KA/" & pOldNoForm
            sGL = sGL & "SET @no:=0, @JumlahSaldo:=0, @noAdjustSelisih:=0, @jumSelisih:=0;"
            sGL = sGL & "SET @jumSaldo:=0, @noItemSaldo:=0, @noItemLRKurs:=0, @Selisih:=0, @SelisihIDR:=0, @TotLRKurs:=0;"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
            sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
            If bPakaiCabang Then
                sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
            End If

            sGL = sGL & "SET @noAdjustSelisih:=@no+1;"

            'sGL = sGL & "SELECT @JumlahSaldo:=tbt.K_JumlahSaldo/IF(tbt.K_KodeMU<>tbakun.Init_KodeMU AND tbakun.bRekeningKas='1',tbt.K_KursMU,1) " & _
            '             "FROM tbaset AS tbt, tbakun " & _
            '             "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
            '             "  AND tbt.K_KodeAkunSaldo=tbakun.Kode " & _
            '             "  AND tbt.K_JumlahSaldo<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbpelanggan.KodeAkunPiutang, '', " & _
                            "(tbt.K_HargaJual-(tbt.K_JumlahVia1+tbt.K_JumlahVia2-tbt.K_JumlahSaldo)), 0," & _
                            "(tbt.K_HargaJual-(tbt.K_JumlahVia1+tbt.K_JumlahVia2-tbt.K_JumlahSaldo))*tbt.K_KursMU, 0 " & _
                        "FROM tbaset AS tbt, tbpelanggan " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.K_KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.K_HargaJual-(tbt.K_JumlahVia1+tbt.K_JumlahVia2-tbt.K_JumlahSaldo)>0;"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.K_KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "',tbpelanggan.KodeAkunUangMuka,tbt.K_KodeAkunVia1), '', " & _
                            "tbt.K_JumlahVia1, 0, " & _
                            "IF(tbt.K_KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='KA' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.K_KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                     "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='KA' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                     "IF(tbt.K_KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*tbfj.KursMU),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='KA' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tblj.JumlahOverpay*tblj.KursMU),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='KA' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tbsvj.JumlahOverpay),0) FROM tbservispelanggan AS tbsvj WHERE tbsvj.TipeFormUseOverpay='KA' AND tbsvj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*tba.K_KursMU),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='KA' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                        "tbt.K_JumlahVia1*tbt.K_KursMU" & _
                                     ") " & _
                                  ") " & _
                               "), 0 " & _
                        "FROM tbaset AS tbt, tbpelanggan " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.K_KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.K_JumlahVia1<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "IF(tbt.K_KodeAkunVia1='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.K_KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='KA' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                   "IF(tbt.K_KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.K_KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='KA' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                      "IF(tbt.K_KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                         "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*IF(tbfj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.K_KursInfo,CONCAT(tbfj.KodeMU,'='),-1),';',1)-tbfj.KursMU),0)),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='KA' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tblj.JumlahOverpay*IF(tblj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.K_KursInfo,CONCAT(tblj.KodeMU,'='),-1),';',1)-tblj.KursMU),0)),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='KA' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*IF(tba.K_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.K_KursInfo,CONCAT(tba.K_KodeMU,'='),-1),';',1)-tba.K_KursMU),0)),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='KA' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                      "0 " & _
                                   ") " & _
                               ") " & _
                            "), 0 " & _
                        "FROM tbaset AS tbt, tbpelanggan " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.K_KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.K_JumlahVia1<>0 " & _
                        "  AND (tbt.K_KodeAkunVia1='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.K_KodeAkunVia1='" & Valid(KodeAkunDPPelanggan) & "' " & _
                        "    OR tbt.K_KodeAkunVia1='" & Valid(KodeAkunOverpayPelanggan) & "');"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), IF(tbt.K_KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "',tbpelanggan.KodeAkunUangMuka,tbt.K_KodeAkunVia2), '', " & _
                            "tbt.K_JumlahVia2, 0, " & _
                            "IF(tbt.K_KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*tbbg.KursIN),0) FROM tbbg WHERE tbbg.TipeFormOUT='KA' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "')," & _
                                  "IF(tbt.K_KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                     "(SELECT IFNULL(SUM(tbdp.Jumlah*tbdp.Kurs),0) FROM tbdp WHERE tbdp.TipeFormUseDP='KA' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "')," & _
                                     "IF(tbt.K_KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                        "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*tbfj.KursMU),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='KA' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tblj.JumlahOverpay*tblj.KursMU),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='KA' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tbsvj.JumlahOverpay),0) FROM tbservispelanggan AS tbsvj WHERE tbsvj.TipeFormUseOverpay='KA' AND tbsvj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+" & _
                                        " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*tba.K_KursMU),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='KA' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "'))," & _
                                        "tbt.K_JumlahVia2*tbt.K_KursMU" & _
                                     ") " & _
                                  ") " & _
                               "), 0 " & _
                        "FROM tbaset AS tbt, tbpelanggan " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.K_KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.K_JumlahVia2<>0;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                            "0, 0, " & _
                            "IF(tbt.K_KodeAkunVia2='" & Valid(KodeAkunBG) & "'," & _
                                  "(SELECT IFNULL(SUM(tbbg.Jumlah*IF(tbbg.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.K_KursInfo,CONCAT(tbbg.KodeMU,'='),-1),';',1)-tbbg.KursIN),0)),0) FROM tbbg WHERE tbbg.TipeFormOUT='KA' AND tbbg.NoFormOUT='" & Valid(pNewNoForm) & "'), " & _
                                   "IF(tbt.K_KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "'," & _
                                      "(SELECT IFNULL(SUM(tbdp.Jumlah*IF(tbdp.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.K_KursInfo,CONCAT(tbdp.KodeMU,'='),-1),';',1)-tbdp.Kurs),0)),0) FROM tbdp WHERE tbdp.TipeFormUseDP='KA' AND tbdp.NoFormUseDP='" & Valid(pNewNoForm) & "'), " & _
                                      "IF(tbt.K_KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "'," & _
                                         "((SELECT IFNULL(SUM(tbfj.JumlahOverpay*IF(tbfj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.K_KursInfo,CONCAT(tbfj.KodeMU,'='),-1),';',1)-tbfj.KursMU),0)),0) FROM tbfakturjual AS tbfj WHERE tbfj.TipeFormUseOverpay='KA' AND tbfj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tblj.JumlahOverpay*IF(tblj.KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.K_KursInfo,CONCAT(tblj.KodeMU,'='),-1),';',1)-tblj.KursMU),0)),0) FROM tblunasjual AS tblj WHERE tblj.TipeFormUseOverpay='KA' AND tblj.NoFormUseOverpay='" & Valid(pNewNoForm) & "')+ " & _
                                         " (SELECT IFNULL(SUM(tba.K_JumlahOverpay*IF(tba.K_KodeMU<>'" & Valid(MataUang) & "',(SUBSTRING_INDEX(SUBSTRING_INDEX(tbt.K_KursInfo,CONCAT(tba.K_KodeMU,'='),-1),';',1)-tba.K_KursMU),0)),0) FROM tbaset AS tba WHERE tba.K_TipeFormUseOverpay='KA' AND tba.K_NoFormUseOverpay='" & Valid(pNewNoForm) & "')), " & _
                                      "0 " & _
                                   ") " & _
                               ") " & _
                            "), 0 " & _
                        "FROM tbaset AS tbt, tbpelanggan " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.K_KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.K_JumlahVia2<>0 " & _
                        "  AND (tbt.K_KodeAkunVia2='" & Valid(KodeAkunBG) & "' " & _
                        "    OR tbt.K_KodeAkunVia2='" & Valid(KodeAkunDPPelanggan) & "' " & _
                        "    OR tbt.K_KodeAkunVia2='" & Valid(KodeAkunOverpayPelanggan) & "');"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.K_KodeAkunSaldo, 'Saldo Bayar', " & _
                            "0, tbt.K_JumlahSaldo, " & _
                            "0, tbt.K_JumlahSaldo*tbt.K_KursMU " & _
                        "FROM tbaset AS tbt, tbpelanggan, tbakun " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbt.K_KodePelanggan=tbpelanggan.Kode " & _
                        "  AND tbt.K_JumlahSaldo<>0 " & _
                        "  AND tbt.K_KodeAkunSaldo=tbakun.Kode;"
            sGL = sGL & "SET @jumSaldo:=(SELECT K_JumlahSaldo FROM tbaset WHERE Kode='" & Valid(pNewNoForm) & "' AND K_JumlahSaldo<>0), @noItemSaldo:=IF(@jumSaldo>0,@no,-1);"

            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                  "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.K_KodeAkunBiaya, '', " & _
            '                      "tbt.T_NilaiAset-(SELECT IFNULL(SUM(tbasetsusut.JumlahSusut),0) FROM tbasetsusut WHERE tbasetsusut.KodeAset=tbt.Kode AND tbasetsusut.bSusutAwal='0'), 0," & _
            '                      "tbt.T_NilaiAset-(SELECT IFNULL(SUM(tbasetsusut.JumlahSusut),0) FROM tbasetsusut WHERE tbasetsusut.KodeAset=tbt.Kode AND tbasetsusut.bSusutAwal='0'), 0 " & _
            '                  "FROM tbaset AS tbt " & _
            '                  "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
            '                  "  AND tbt.K_Status<>'J';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                              "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.K_KodeAkunBiaya, '', " & _
                                  "tbt.K_NilaiBuku, 0," & _
                                  "tbt.K_NilaiBuku, 0 " & _
                              "FROM tbaset AS tbt " & _
                              "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                              "  AND tbt.K_Status<>'J';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                              "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunHistoricalBalance) & "', '', " & _
                                  "tbt.T_NilaiAset-tbt.K_NilaiBuku-(SELECT IFNULL(SUM(tbasetsusut.JumlahSusut),0) FROM tbasetsusut WHERE tbasetsusut.KodeAset=tbt.Kode AND tbasetsusut.bSusutAwal='0'), 0," & _
                                  "tbt.T_NilaiAset-tbt.K_NilaiBuku-(SELECT IFNULL(SUM(tbasetsusut.JumlahSusut),0) FROM tbasetsusut WHERE tbasetsusut.KodeAset=tbt.Kode AND tbasetsusut.bSusutAwal='0'), 0 " & _
                              "FROM tbaset AS tbt " & _
                              "WHERE tbt.Kode='" & Valid(pNewNoForm) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                              "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunAkumulasi, '', " & _
                                  "(SELECT IFNULL(SUM(tbasetsusut.JumlahSusut),0) FROM tbasetsusut WHERE tbasetsusut.KodeAset=tbt.Kode AND tbasetsusut.bSusutAwal='0'), 0," & _
                                  "(SELECT IFNULL(SUM(tbasetsusut.JumlahSusut),0) FROM tbasetsusut WHERE tbasetsusut.KodeAset=tbt.Kode AND tbasetsusut.bSusutAwal='0'), 0 " & _
                              "FROM tbaset AS tbt " & _
                              "WHERE tbt.Kode='" & Valid(pNewNoForm) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                              "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.KodeAkunAset, '', " & _
                                  "0, tbt.T_NilaiAset," & _
                                  "0, tbt.T_NilaiAset " & _
                              "FROM tbaset AS tbt " & _
                              "WHERE tbt.Kode='" & Valid(pNewNoForm) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                              "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.K_KodeAkunSelisih, '', " & _
                                  "0, tbt.K_HargaJual-tbt.K_NilaiBuku," & _
                                  "0, tbt.K_HargaJual-tbt.K_NilaiBuku " & _
                              "FROM tbaset AS tbt " & _
                              "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                              "  AND tbt.K_Status='J';"

            'KARTU_EDC
            '''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.K_KodeAkunVia1, 'EDC Charge Customer', " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.K_KursMU, 0, " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.K_KursMU, 0 " & _
                        "FROM tbaset AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='KA' " & _
                        "  AND tbt.Kode=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.K_KodeAkunVia1=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunPendapatan, 'EDC Charge Customer', " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.K_KursMU, " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.K_KursMU " & _
                        "FROM tbaset AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='KA' " & _
                        "  AND tbt.Kode=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.K_KodeAkunVia1=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.K_KodeAkunVia2, 'EDC Charge Customer', " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.K_KursMU, 0, " & _
                            "IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.K_KursMU, 0 " & _
                        "FROM tbaset AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='KA' " & _
                        "  AND tbt.Kode=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.K_KodeAkunVia2=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunPendapatan, 'EDC Charge Customer', " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.K_KursMU, " & _
                            "0, IFNULL(SUM(tbbayaredc.JumlahBayar-tbbayaredc.JumlahAlokasi),0)*tbt.K_KursMU " & _
                        "FROM tbaset AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='KA' " & _
                        "  AND tbt.Kode=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.K_KodeAkunVia2=tbbayaredc.KodeAkunVia " & _
                        "GROUP BY tbbayaredc.KodeAkunVia;"

            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunBiaya, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.K_KursMU, 0, " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.K_KursMU, 0 " & _
                        "FROM tbaset AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='KA' " & _
                        "  AND tbt.Kode=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.K_KodeAkunVia1=tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbayaredc.KodeAkunVia, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.K_KursMU, " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.K_KursMU " & _
                        "FROM tbaset AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='KA' " & _
                        "  AND tbt.Kode=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.K_KodeAkunVia1=tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbkartuedc.KodeAkunBiaya, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.K_KursMU, 0, " & _
                            "IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.K_KursMU, 0 " & _
                        "FROM tbaset AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='KA' " & _
                        "  AND tbt.Kode=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.K_KodeAkunVia2=tbbayaredc.KodeAkunVia;"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbayaredc.KodeAkunVia, CONCAT(tbbayaredc.KartuEDC, ' ', tbbayaredc.NoKartu), " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.K_KursMU, " & _
                            "0, IFNULL(tbbayaredc.JumlahBayar*IF(tbbayaredc.KodeAkunVia=tbkartuedc.KodeAkunBankDef,tbkartuedc.FeeBankSama,tbkartuedc.FeeBankBeda)/100,0)*tbt.K_KursMU " & _
                        "FROM tbaset AS tbt, tbbayaredc, tbkartuedc " & _
                        "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
                        "  AND tbbayaredc.TipeForm='KA' " & _
                        "  AND tbt.Kode=tbbayaredc.NoForm " & _
                        "  AND tbbayaredc.KartuEDC=tbkartuedc.Kode " & _
                        "  AND tbt.K_KodeAkunVia2=tbbayaredc.KodeAkunVia;"
            '''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''''

            'LR PELEPASAN ASET
            'sGL = sGL & "SET @jumBulat:=0;"
            'sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
            '            "FROM tbju_item " & _
            '            "WHERE NoForm='" & Valid(sNoGL) & "';"
            'sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
            '                  "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbt.K_KodeAkunSelisih, '', " & _
            '                      "-@jumBulat, 0," & _
            '                      "-@jumBulat, 0 " & _
            '                  "FROM tbaset AS tbt " & _
            '                  "WHERE tbt.Kode='" & Valid(pNewNoForm) & "' " & _
            '                  "  AND tbt.K_Status='J';"
            'sGL = sGL & "UPDATE tbju_item SET NoItem=(@no+1) WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem='99';"
            'LR PEMBULATAN
            sGL = sGL & "SET @jumBulat:=0;"
            sGL = sGL & "SELECT @jumBulat:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunLRPembulatan) & "', '', " & _
                                "0, @jumBulat, 0, @jumBulat);"

            ''''''
            'Seimbangkan Selisih
            sGL = sGL & "SET @noItemLRKurs:=0;"
            sGL = sGL & "SELECT @Selisih:=IFNULL(SUM(Debet-Kredit),0), " & _
                               "@SelisihIDR:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "SELECT @noItemLRKurs:=NoItem " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "ORDER BY NoItem ASC LIMIT 0,1;"
            sGL = sGL & "UPDATE tbju_item SET Debet=Debet-IF(@Selisih<0,@Selisih,0), " & _
                                             "Kredit=Kredit+IF(@Selisih>0,@Selisih,0), " & _
                                             "DebetIDR=DebetIDR-IF(@SelisihIDR<0,@SelisihIDR,0), " & _
                                             "KreditIDR=KreditIDR+IF(@SelisihIDR>0,@SelisihIDR,0) " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "  AND NoItem=@noItemLRKurs;"

            '''''TOTALKAN LR KURS DLM 1 BARIS
            sGL = sGL & "SELECT @TotLRKurs:=IFNULL(SUM(DebetIDR-KreditIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "' " & _
                        "GROUP BY KodeAkun;"
            sGL = sGL & "DELETE FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "' " & _
                        "  AND KodeAkun='" & Valid(KodeAkunLRKurs) & "';"
            sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                        "VALUES ('" & Valid(sNoGL) & "', (@noItemLRKurs), '" & Valid(KodeAkunLRKurs) & "', '', " & _
                                "0, 0, " & _
                                "IF(@TotLRKurs>=0,@TotLRKurs,0), IF(@TotLRKurs<0,-@TotLRKurs,0));"


            'LR KURS
            sGL = sGL & "SELECT @jumSelisih:=IFNULL(SUM(KreditIDR-DebetIDR),0) " & _
                        "FROM tbju_item " & _
                        "WHERE NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=KreditIDR-@jumSelisih, Kredit=Kredit-@jumSelisih WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noAdjustSelisih AND @noItemLRKurs<>0;"


            sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
            sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
            sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
            sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

            sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                        "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                        "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
            sGL = sGL & "UPDATE tbju_item SET Debet=0, Kredit=@jumSaldo WHERE NoForm='" & Valid(sNoGL) & "' AND NoItem=@noItemSaldo;"
            sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
        ElseIf pTipeForm = "TP" Then
            If pParam1 = "BRG" Then
                Dim sNoGL As String = "TP/" & pNewNoForm
                _NoGL = sNoGL
                Dim sOldGL As String = "TP/" & pOldNoForm
                sGL = sGL & "SET @no:=0;"
                sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(sOldGL) & "';"
                sGL = sGL & "INSERT INTO tbju (NoForm, TglForm, bAuto) VALUES ('" & Valid(sNoGL) & "','" & cDateDB(pTglForm) & "','" & iAuto & "');"
                If bPakaiCabang Then
                    sGL = sGL & "UPDATE tbju SET KodeCabang=" & ValidFOREIGN(pKodeCabang) & " WHERE NoForm='" & Valid(sNoGL) & "';"
                End If

                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), '" & Valid(KodeAkunPoinTukarBarang) & "', '', " & _
                                "IFNULL(tbt.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & ",0), 0, " & _
                                "IFNULL(tbt.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & ",0), 0 " & _
                            "FROM tbtukarpoin tbt, tbbarang, " & _
                                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbtukarpoin WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodeBarang=tHPP.KodeBarang " & _
                            "  AND tbt.KodeBarang=tbbarang.Kode " & _
                            "  AND tbbarang.KodeTipeBarang='BRG';"
                sGL = sGL & "INSERT INTO tbju_item (NoForm, NoItem, KodeAkun, Keterangan, Debet, Kredit, DebetIDR, KreditIDR) " & _
                            "SELECT '" & Valid(sNoGL) & "', (@no:=@no+1), tbbarang.KodeAkunInventori, '', " & _
                                "0, IFNULL(tbt.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & ",0), " & _
                                "0, IFNULL(tbt.QtyK*" & IIf(bHPPFBK, "tHPP.AvgHargaBeliK", "tHPP.HPPK") & ",0) " & _
                            "FROM tbtukarpoin tbt, tbbarang, tbakun, " & _
                                  tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM tbtukarpoin WHERE NoForm='" & Valid(pNewNoForm) & "')") & " " & _
                            "WHERE tbt.NoForm='" & Valid(pNewNoForm) & "' " & _
                            "  AND tbt.KodeBarang=tHPP.KodeBarang " & _
                            "  AND tbt.KodeBarang=tbbarang.Kode " & _
                            "  AND tbbarang.KodeAkunInventori=tbakun.Kode;"

                sGL = sGL & "UPDATE tbju_item SET Kredit=-Debet, Debet=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Debet<0;"
                sGL = sGL & "UPDATE tbju_item SET Debet=-Kredit, Kredit=0 WHERE NoForm='" & Valid(sNoGL) & "' AND Kredit<0;"
                sGL = sGL & "UPDATE tbju_item SET KreditIDR=-DebetIDR, DebetIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND DebetIDR<0;"
                sGL = sGL & "UPDATE tbju_item SET DebetIDR=-KreditIDR, KreditIDR=0 WHERE NoForm='" & Valid(sNoGL) & "' AND KreditIDR<0;"

                sGL = sGL & "UPDATE tbju SET tbju.TotalDebet=(SELECT IFNULL(SUM(tbju_item.Debet),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKredit=(SELECT IFNULL(SUM(tbju_item.Kredit),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalDebetIDR=(SELECT IFNULL(SUM(tbju_item.DebetIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm), " & _
                                            "tbju.TotalKreditIDR=(SELECT IFNULL(SUM(tbju_item.KreditIDR),0) FROM tbju_item WHERE tbju_item.NoForm=tbju.NoForm) " & _
                            "WHERE tbju.NoForm='" & Valid(sNoGL) & "';"
                sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=0 AND KreditIDR=0 AND NoForm='" & Valid(sNoGL) & "';"
            End If
        End If
        sGL = sGL & "DELETE FROM tbju_item WHERE DebetIDR=KreditIDR AND NoForm='" & Valid(_NoGL) & "';"
        '--->sGL = sGL & "DELETE FROM tbju WHERE NoForm='" & Valid(_NoGL) & "' AND (SELECT COUNT(NoForm) FROM tbju_item WHERE NoForm='" & Valid(_NoGL) & "')=0;"
        'JU auto = nol tak hapus agar Transaksi Baru tak salah detek

        Return sGL
    End Function

End Class
