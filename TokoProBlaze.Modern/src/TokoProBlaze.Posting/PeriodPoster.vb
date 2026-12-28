Imports System.Globalization
Imports System.Threading

Public Class PostingException
    Inherits Exception
    Public Sub New(message As String, Optional inner As Exception = Nothing)
        MyBase.New(message, inner)
    End Sub
End Class

''' <summary>Posting ulang satu bulan, urutannya sama dengan frmTutupBuku.MulaiProses TokoPro.
''' Tidak mengunci periode: itu tugas pemanggil.</summary>
Public Class PeriodPoster
    ' Mesin lama memakai variabel global (DB_*), jadi hanya boleh satu posting sekaligus.
    Private Shared ReadOnly Gate As New Object()

    Private cKSP As clsKSP
    Private SettingLain As String = ""
    Private sFIELDCABANG As String = ""
    Private sFIELDCABANGSV As String = ""
    Private currentForm As String = ""

    Public Sub Repost(connectionString As String, year As Integer, month As Integer)
        SyncLock Gate
            Dim culture = Thread.CurrentThread.CurrentCulture
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture
            Try
                Configure(connectionString)
                EngineErrors.Drain()
                MulaiProses(year, month)
                Dim errors = EngineErrors.Drain()
                If errors.Count > 0 Then Throw New PostingException($"{errors.Count} query gagal. Pertama: {errors(0)}")
            Catch ex As PostingException
                Throw
            Catch ex As Exception
                Throw New PostingException($"Posting berhenti di {currentForm}: {ex.Message}", ex)
            Finally
                Thread.CurrentThread.CurrentCulture = culture
            End Try
        End SyncLock
    End Sub

    Private Sub Configure(connectionString As String)
        Dim csb As New MySqlConnectionStringBuilder(connectionString)
        DB_IPSERVER = csb.Server
        DB_PORT = csb.Port.ToString()
        DB_USERNAME = csb.UserID
        DB_PASSWORD = csb.Password
        DB_DATABASE = csb.Database

        Dim DB As New clsDB
        Dim company = DB.ExecuteQuery("SELECT * FROM tbumum")
        If company Is Nothing OrElse company.Rows.Count = 0 Then
            Throw New PostingException("tbumum tidak terbaca. " & String.Join("; ", EngineErrors.Drain()))
        End If
        Dim row = company.Rows(0)
        SettingLain = row("SettingLain").ToString()
        Dim supervisor = DB.ExecuteQuery("SELECT HakAkses FROM tbuser WHERE Tingkat='supervisor'")
        Dim rights = If(supervisor Is Nothing OrElse supervisor.Rows.Count = 0, "", supervisor.Rows(0)("HakAkses").ToString())

        cKSP = New clsKSP()
        cKSP.sIpServer = DB_IPSERVER
        cKSP.sPort = DB_PORT
        cKSP.sUsername = DB_USERNAME
        cKSP.sPassword = DB_PASSWORD
        cKSP.sDatabase = DB_DATABASE

        ' Kolom tbumum bernama sama dengan field mesin.
        For Each field In GetType(clsKSP).GetFields()
            If field.Name.StartsWith("KodeAkun") AndAlso company.Columns.Contains(field.Name) Then
                field.SetValue(cKSP, row(field.Name).ToString())
            End If
        Next
        cKSP.KodeGudang = row("KodeGudang").ToString()
        cKSP.MataUang = row("KodeMU").ToString()
        cKSP.QTYPemisahDecimal = row("PemisahDecimal").ToString()
        cKSP.PindahDB_Dari = row("PindahDB_Dari").ToString()
        cKSP.dtStartingPeriode = CDate(row("dtStartingPeriod"))

        cKSP.KalkulasiHPP_bStokMinusJadiNol = SettingLain.Contains("|HPPMinus|")
        cKSP.bHPPFBK = SettingLain.Contains("|HPPFBK|")
        cKSP.bFJLTidakKurangiQtyReady = SettingLain.Contains("|FJLTidakKurangiQtyReady|")
        cKSP.bPakaiCabang = SettingLain.Contains("|bPakaiCabang|")
        cKSP.bHitungHPPAbaikanHargaBeliNol = SettingLain.Contains("|HargaFBNolTidakDihitung|")
        cKSP.bPAKAIAPPROVAL = rights.Contains("|PAKAIAPPROVAL|")
        Dim ongkir = rights.IndexOf("|ONGKIR=", StringComparison.Ordinal)
        If ongkir >= 0 Then cKSP.HUTANGONGKIR = rights.Substring(ongkir + 8).Split("|"c)(0)

        sFIELDCABANG = If(cKSP.bPakaiCabang, ", KodeCabang ", "")
        sFIELDCABANGSV = If(cKSP.bPakaiCabang, ", '' KodeCabang ", "")
    End Sub

    Private Sub MulaiProses(pYear As Integer, pMonth As Integer, Optional pDayFrom As Integer = 0, Optional pDayTo As Integer = 0)



        Dim sERROR As String = vbNullString

        Dim DB As New clsDB
        Dim tbl As New DataTable, dx As New DataTable, tsv As New DataTable
        Dim i As Integer = 0
        Dim iTOT As Integer = 0
        Dim sTmp As String = vbNullString
        Dim sParam1 As String = vbNullString, sParam2 As String = vbNullString
        Dim sWHERE As String = vbNullString
        Dim sWHERESV As String = vbNullString
        Dim bUpdateHPP As Boolean = False

        Dim dtDari As Date
        Dim dtSampai As Date
        If pDayFrom <> 0 And pDayTo <> 0 Then
            dtDari = DateSerial(pYear, pMonth, pDayFrom)
            dtSampai = DateSerial(pYear, pMonth, pDayTo)
        Else
            dtDari = DateSerial(pYear, pMonth, 1)
            dtSampai = DateAdd(DateInterval.Day, -1, DateAdd(DateInterval.Month, 1, dtDari))
        End If
        sWHERE = "WHERE TglForm>='" & cDateDB(dtDari) & "' " & _
                 "  AND TglForm<='" & cDateDB(dtSampai) & "'"
        sWHERESV = "WHERE TglSelesai>='" & cDateDB(dtDari) & "' " & _
                   "  AND TglSelesai<='" & cDateDB(dtSampai) & "'"

        i = 0

        DB.ExecuteNonQuery("DELETE FROM tbju " & _
                            sWHERE & _
                            "  AND bAuto='1' " & _
                            "  AND (NoForm LIKE 'LJ/%' OR NoForm LIKE 'LB/%' OR NoForm LIKE 'KM/%' OR NoForm LIKE 'KK/%' OR NoForm LIKE 'DP/%')")
        DB.ExecuteNonQuery("DELETE FROM tbju " & _
                            sWHERE & _
                            "  AND bAuto='1' " & _
                            "  AND (NoForm LIKE 'SVJ/%' OR NoForm LIKE 'SVB/%')")
        DB.ExecuteNonQuery("DELETE FROM tbju " & _
                           sWHERE & _
                           "  AND bAuto='1' " & _
                           "  AND (NoForm LIKE 'FB/%' OR NoForm LIKE 'TB/%' OR NoForm LIKE 'RB/%' OR NoForm LIKE 'DN/%' " & _
                           "    OR NoForm LIKE 'FJ/%' OR NoForm LIKE 'KB/%' OR NoForm LIKE 'RJ/%' OR NoForm LIKE 'CN/%' " & _
                           "    OR NoForm LIKE 'M/%' OR NoForm LIKE 'K/%' OR NoForm LIKE 'U/%' OR NoForm LIKE 'R/%' OR NoForm LIKE 'KN/%' OR NoForm LIKE 'RN/%' " & _
                           "    OR NoForm LIKE 'NB/%' OR NoForm LIKE 'SP/%' OR NoForm LIKE 'TP/%' " & _
                           ")")

        tsv = DB.ExecuteQuery("SELECT 'LJ' AS TipeForm, NoForm, TglForm, '' Param1 " & sFIELDCABANG & " FROM tblunasjual " & sWHERE & " " & _
                  "UNION ALL " & _
                  "SELECT 'LB' AS TipeForm, NoForm, TglForm, '' Param1 " & sFIELDCABANG & " FROM tblunasbeli " & sWHERE & " " & _
                  "UNION ALL " & _
                  "SELECT 'KM' AS TipeForm, NoForm, TglForm, '' Param1 " & sFIELDCABANG & " FROM tbkasmasuk " & sWHERE & " " & _
                  "UNION ALL " & _
                  "SELECT 'KK' AS TipeForm, NoForm, TglForm, '' Param1 " & sFIELDCABANG & " FROM tbkaskeluar " & sWHERE & " " & _
                  "UNION ALL " & _
                  "SELECT 'CN' AS TipeForm, tbt.NoForm, tbt.TglForm, '' Param1 " & sFIELDCABANG & " FROM tbfakturjual tbt " & sWHERE & " AND tbt.TipeForm='CN' " & _
                  "UNION ALL " & _
                  "SELECT 'DN' AS TipeForm, tbt.NoForm, tbt.TglForm, '' Param1 " & sFIELDCABANG & " FROM tbfakturbeli tbt " & sWHERE & " AND tbt.TipeForm='DN' " & _
                  "UNION ALL " & _
                  "SELECT 'DP' AS TipeForm, NoForm, TglForm, '' Param1 " & sFIELDCABANG & " FROM tbdp " & sWHERE & " " & _
                  "UNION ALL " & _
                  "SELECT 'SVJ' AS TipeForm, NoForm, TglSelesai TglForm, StatusServis Param1 " & sFIELDCABANGSV & " FROM tbservispelanggan " & sWHERESV & " " & _
                  "UNION ALL " & _
                  "SELECT 'SVB' AS TipeForm, NoForm, TglSelesai TglForm, StatusServis Param1 " & sFIELDCABANGSV & " FROM tbservispemasok " & sWHERESV)
        If tsv Is Nothing Then
        Else
            iTOT = tsv.Rows.Count
        End If

        tbl = DB.ExecuteQuery("SELECT * FROM (" & _
                              "(SELECT 0 num, 'TB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbterimabarang " & sWHERE & " AND TipePilih<>'FB'     AND MID(Catatan,1,4)<>'~~~@' AND MID(Catatan,LENGTH(Catatan)-3)<>'@~~~' AND Status='P') " & _
                              "UNION ALL " & _
                              "(SELECT 0 num, 'TB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbterimabarang WHERE (TglForm<'" & cDateDB(dtDari) & "' OR TglForm>'" & cDateDB(dtSampai) & "') AND FB_Pemroses IN (SELECT NoForm FROM tbfakturbeli " & sWHERE & " AND TipeForm='FB' AND bHutangAwal='0' AND MemprosesTB<>'' AND NoForm=tbterimabarang.FB_Pemroses)     AND MID(Catatan,1,4)<>'~~~@' AND MID(Catatan,LENGTH(Catatan)-3)<>'@~~~' AND Status='P') " & _
                              "UNION ALL " & _
                              "(SELECT 0 num, 'TB' TipeForm, tbt.NoForm, TglForm " & sFIELDCABANG & " FROM tbterimabarang tbt, tbterimabarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND (tbt.TglForm<'" & cDateDB(dtDari) & "' OR tbt.TglForm>'" & cDateDB(dtSampai) & "') AND tbitem.FB_Pemroses IN (SELECT tbFB.NoForm FROM tbfakturbeli tbFB " & sWHERE & " AND tbFB.TipeForm='FB' AND tbFB.bHutangAwal='0' AND tbFB.MemprosesTB<>'' AND tbFB.NoForm=tbitem.FB_Pemroses)     AND MID(tbt.Catatan,1,4)<>'~~~@' AND MID(tbt.Catatan,LENGTH(tbt.Catatan)-3)<>'@~~~' AND tbt.Status='P') " & _
                              "UNION ALL " & _
                              "(SELECT 1 num, 'RB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbreturbeli " & sWHERE & " AND TB_Teretur IS NOT NULL) " & _
                              "UNION ALL " & _
                              "(SELECT 2 num, 'FB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbfakturbeli " & sWHERE & " AND TipeForm='FB' AND bHutangAwal='0'     AND TipeKirim NOT LIKE 'X%') " & _
                              "UNION ALL " & _
                              "(SELECT 3 num, 'TB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbterimabarang " & sWHERE & " AND TipePilih='FB'     AND MID(Catatan,1,4)<>'~~~@' AND MID(Catatan,LENGTH(Catatan)-3)<>'@~~~' AND Status='P') " & _
                              "UNION ALL " & _
                              "(SELECT 4 num, 'DN' TipeForm, tbt.NoForm, tbt.TglForm " & sFIELDCABANG & " FROM tbfakturbeli tbt " & sWHERE & " AND tbt.TipeForm='DN' AND tbt.TipePilih='PD') " & _
                              "UNION ALL " & _
                              "(SELECT 5 num, 'KN' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbkonsinyasi " & sWHERE & " AND TipeKonsinyasi='S'     AND Status NOT LIKE 'X%') " & _
                              "UNION ALL " & _
                              "(SELECT 6 num, 'R' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbrepacking " & sWHERE & ") " & _
                              "UNION ALL " & _
                              "(SELECT 7 num, 'KB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbkirimbarang " & sWHERE & " AND TipePilih<>'FJ'     AND MID(Catatan,1,4)<>'~~~@' AND MID(Catatan,LENGTH(Catatan)-3)<>'@~~~') " & _
                              "UNION ALL " & _
                              "(SELECT 8 num, 'KN' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbkonsinyasi " & sWHERE & " AND TipeKonsinyasi='C'     AND Status NOT LIKE 'X%') " & _
                              "UNION ALL " & _
                              "(SELECT 9 num, 'M' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbmutasigudang " & sWHERE & ") " & _
                              "UNION ALL " & _
                              "(SELECT 9 num, 'FJ' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbfakturjual " & sWHERE & " AND TipeForm='FJ' AND bPiutangAwal='0' AND Catatan<>'PENDING'     AND TipeKirim NOT LIKE 'X%') " & _
                              "UNION ALL " & _
                              "(SELECT 9 num, 'KB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbkirimbarang " & sWHERE & " AND TipePilih='FJ'     AND MID(Catatan,1,4)<>'~~~@' AND MID(Catatan,LENGTH(Catatan)-3)<>'@~~~') " & _
                              "UNION ALL " & _
                              "(SELECT 9 num, 'RJ' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbreturjual " & sWHERE & " AND Catatan<>'PENDING') " & _
                              "UNION ALL " & _
                              "(SELECT 9 num, 'RB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbreturbeli " & sWHERE & " AND TB_Teretur IS NULL) " & _
                              "UNION ALL " & _
                              "(SELECT 9 num, 'K' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbkoreksistok " & sWHERE & ") " & _
                              "UNION ALL " & _
                              "(SELECT 9 num, 'U' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbitemused " & sWHERE & ") " & _
                              "UNION ALL " & _
                              "(SELECT 9 num, 'RN' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbreturkonsinyasi " & sWHERE & ") " & _
                              "UNION ALL " & _
                              "(SELECT 9 num, 'SP' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbsampelproduk " & sWHERE & ") " & _
                              "UNION ALL " & _
                              "(SELECT 9 num, 'NB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbtukarbarang " & sWHERE & ") " & _
                              "UNION ALL " & _
                              "(SELECT 9 num, 'TP' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbtukarpoin tbt, tbbarang " & sWHERE & " AND tbt.KodeBarang=tbbarang.Kode AND tbbarang.KodeTipeBarang='BRG') " & _
                              ") ttt " & _
                              "ORDER BY TglForm ASC, num ASC, NoForm ASC")
        If tbl Is Nothing Then
        Else
            iTOT = iTOT + tbl.Rows.Count
        End If
        If tbl Is Nothing Then
        Else
            For i = 0 To tbl.Rows.Count - 1
                bUpdateHPP = False
                sParam1 = vbNullString : sParam2 = vbNullString
                If tbl.Rows(i).Item("TipeForm").ToString = "U" _
                Or tbl.Rows(i).Item("TipeForm").ToString = "K" _
                Or tbl.Rows(i).Item("TipeForm").ToString = "R" _
                Or tbl.Rows(i).Item("TipeForm").ToString = "SP" _
                Or tbl.Rows(i).Item("TipeForm").ToString = "NB" _
                Then
                    sParam1 = "REPOSTING"
                    If tbl.Rows(i).Item("TipeForm").ToString = "R" Then
                        bUpdateHPP = True
                    End If
                ElseIf tbl.Rows(i).Item("TipeForm").ToString = "FB" Then
                    bUpdateHPP = True
                    dx = DB.ExecuteQuery("SELECT TipeKirim, TipePilih FROM tbfakturbeli WHERE NoForm='" & Valid(tbl.Rows(i).Item("NoForm").ToString) & "'")
                    If dx Is Nothing Then
                    Else
                        If dx.Rows.Count = 0 Then
                        Else
                            sParam1 = dx.Rows(0).Item("TipeKirim").ToString
                            sParam2 = dx.Rows(0).Item("TipePilih").ToString
                        End If
                    End If
                ElseIf tbl.Rows(i).Item("TipeForm").ToString = "DN" Then
                    bUpdateHPP = True
                    sParam1 = "PD"
                ElseIf tbl.Rows(i).Item("TipeForm").ToString = "FJ" Then
                    dx = DB.ExecuteQuery("SELECT TipeKirim, TipePilih FROM tbfakturjual WHERE NoForm='" & Valid(tbl.Rows(i).Item("NoForm").ToString) & "'")
                    If dx Is Nothing Then
                    Else
                        If dx.Rows.Count = 0 Then
                        Else
                            sParam1 = dx.Rows(0).Item("TipeKirim").ToString
                            sParam2 = dx.Rows(0).Item("TipePilih").ToString
                        End If
                    End If
                ElseIf tbl.Rows(i).Item("TipeForm").ToString = "KB" Then
                    dx = DB.ExecuteQuery("SELECT TipePilih FROM tbkirimbarang WHERE NoForm='" & Valid(tbl.Rows(i).Item("NoForm").ToString) & "'")
                    If dx Is Nothing Then
                    Else
                        If dx.Rows.Count = 0 Then
                        Else
                            sParam1 = dx.Rows(0).Item("TipePilih").ToString
                        End If
                    End If
                ElseIf tbl.Rows(i).Item("TipeForm").ToString = "KN" Then
                    dx = DB.ExecuteQuery("SELECT TipeKonsinyasi FROM tbkonsinyasi WHERE NoForm='" & Valid(tbl.Rows(i).Item("NoForm").ToString) & "'")
                    If dx Is Nothing Then
                    Else
                        If dx.Rows.Count = 0 Then
                        Else
                            If dx.Rows(0).Item("TipeKonsinyasi").ToString = "C" Then
                                sParam1 = "1"
                            Else
                                bUpdateHPP = True
                            End If
                        End If
                    End If
                ElseIf tbl.Rows(i).Item("TipeForm").ToString = "RN" Then
                    dx = DB.ExecuteQuery("SELECT TipeKonsinyasi FROM tbreturkonsinyasi WHERE NoForm='" & Valid(tbl.Rows(i).Item("NoForm").ToString) & "'")
                    If dx Is Nothing Then
                    Else
                        If dx.Rows.Count = 0 Then
                        Else
                            If dx.Rows(0).Item("TipeKonsinyasi").ToString = "C" Then
                                sParam1 = "1"
                            End If
                        End If
                    End If
                ElseIf tbl.Rows(i).Item("TipeForm").ToString = "TB" Then
                    bUpdateHPP = True
                    dx = DB.ExecuteQuery("SELECT TipePilih FROM tbterimabarang WHERE NoForm='" & Valid(tbl.Rows(i).Item("NoForm").ToString) & "'")
                    If dx Is Nothing Then
                    Else
                        If dx.Rows.Count = 0 Then
                        Else
                            sParam1 = dx.Rows(0).Item("TipePilih").ToString
                        End If
                    End If

                ElseIf tbl.Rows(i).Item("TipeForm").ToString = "RJ" Then
                    dx = DB.ExecuteQuery("SELECT 'RETURKIRIM' Param1 " & _
                                         "FROM tbreturjual tbRJ, tbkirimbarang tbKB " & _
                                         "WHERE tbRJ.NoForm='" & Valid(tbl.Rows(i).Item("NoForm").ToString) & "' " & _
                                         "  AND tbRJ.KB_Teretur=tbKB.NoForm " & _
                                         "  AND tbKB.TipePilih<>'FJ'")
                    If dx Is Nothing Then
                    Else
                        If dx.Rows.Count = 0 Then
                        Else
                            sParam1 = "RETURKIRIM"
                        End If
                    End If
                ElseIf tbl.Rows(i).Item("TipeForm").ToString = "RB" Then
                    dx = DB.ExecuteQuery("SELECT 'RETURKIRIM' Param1 " & _
                                         "FROM tbreturbeli tbRB, tbterimabarang tbTB " & _
                                         "WHERE tbRB.NoForm='" & Valid(tbl.Rows(i).Item("NoForm").ToString) & "' " & _
                                         "  AND tbRB.TB_Teretur=tbTB.NoForm " & _
                                         "  AND tbTB.TipePilih<>'FB' " & _
                                         " UNION ALL " & _
                                         "SELECT 'RETURLATER' Param1 " & _
                                         "FROM tbreturbeli tbRB, tbfakturbeli tbFB " & _
                                         "WHERE tbRB.NoForm='" & Valid(tbl.Rows(i).Item("NoForm").ToString) & "' " & _
                                         "  AND tbRB.FB_Teretur=tbFB.NoForm " & _
                                         "  AND (tbFB.TipeKirim='L' OR tbFB.TipeKirim='XL') " & _
                                         "  AND tbFB.StatusKirim<>'xxxPxxx'")
                    If dx Is Nothing Then
                    Else
                        If dx.Rows.Count = 0 Then
                        Else
                            sParam1 = dx.Rows(0).Item("Param1").ToString
                        End If
                    End If
                ElseIf tbl.Rows(i).Item("TipeForm").ToString = "TP" Then
                    dx = DB.ExecuteQuery("SELECT tbbarang.KodeTipeBarang " & _
                                         "FROM tbtukarpoin tbTP, tbbarang " & _
                                         "WHERE tbTP.NoForm='" & Valid(tbl.Rows(i).Item("NoForm").ToString) & "' " & _
                                         "  AND tbTP.KodeBarang=tbbarang.Kode")
                    If dx Is Nothing Then
                    Else
                        If dx.Rows.Count = 0 Then
                        Else
                            sParam1 = dx.Rows(0).Item("KodeTipeBarang").ToString
                        End If
                    End If
                End If
                sTmp = vbNullString
                If tbl.Rows(i).Item("TipeForm").ToString = "R" Then
                    sTmp = sTmp & ReCalcKURNB(tbl.Rows(i).Item("TipeForm").ToString, tbl.Rows(i).Item("NoForm").ToString, tbl.Rows(i).Item("TglForm"))
                End If
                currentForm = tbl.Rows(i).Item("NoForm").ToString
                If bUpdateHPP Then
                    sTmp = sTmp & cKSP.UpdateHPP(tbl.Rows(i).Item("TipeForm").ToString, _
                                                 tbl.Rows(i).Item("NoForm").ToString, _
                                                 tbl.Rows(i).Item("TglForm"))
                End If
                If tbl.Rows(i).Item("TipeForm").ToString <> "R" _
                Then
                    sTmp = sTmp & ReCalcKURNB(tbl.Rows(i).Item("TipeForm").ToString, tbl.Rows(i).Item("NoForm").ToString, tbl.Rows(i).Item("TglForm"))
                    If InStr(SettingLain, "|bPakaiCabang|") > 0 Then
                        sTmp = sTmp & cKSP.PostingGL(tbl.Rows(i).Item("KodeCabang").ToString, _
                                                     tbl.Rows(i).Item("TipeForm").ToString, _
                                                     tbl.Rows(i).Item("NoForm").ToString, _
                                                     tbl.Rows(i).Item("NoForm").ToString, _
                                                     tbl.Rows(i).Item("TglForm"), _
                                                     pParam1:=sParam1, pParam2:=sParam2)
                    Else
                        sTmp = sTmp & cKSP.PostingGL("", _
                                                     tbl.Rows(i).Item("TipeForm").ToString, _
                                                     tbl.Rows(i).Item("NoForm").ToString, _
                                                     tbl.Rows(i).Item("NoForm").ToString, _
                                                     tbl.Rows(i).Item("TglForm"), _
                                                     pParam1:=sParam1, pParam2:=sParam2)
                    End If

                End If

                DB.NOEXPNonQuery(sTmp)

            Next
        End If
        tbl = DB.ExecuteQuery("SELECT 'R' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbrepacking " & sWHERE & " " & _
                              "ORDER BY TglForm ASC, NoForm ASC")
        If tbl Is Nothing Then
        Else
            For i = 0 To tbl.Rows.Count - 1
                sParam1 = "REPOSTING"
                sParam2 = vbNullString
                sTmp = vbNullString
                sTmp = sTmp & ReCalcKURNB(tbl.Rows(i).Item("TipeForm").ToString, tbl.Rows(i).Item("NoForm").ToString, tbl.Rows(i).Item("TglForm"))
                sTmp = sTmp & cKSP.UpdateHPP(tbl.Rows(i).Item("TipeForm").ToString, _
                                             tbl.Rows(i).Item("NoForm").ToString, _
                                             tbl.Rows(i).Item("TglForm"))
                If InStr(SettingLain, "|bPakaiCabang|") > 0 Then
                    sTmp = sTmp & cKSP.PostingGL(tbl.Rows(i).Item("KodeCabang").ToString, _
                                                 tbl.Rows(i).Item("TipeForm").ToString, _
                                                 tbl.Rows(i).Item("NoForm").ToString, _
                                                 tbl.Rows(i).Item("NoForm").ToString, _
                                                 tbl.Rows(i).Item("TglForm"), _
                                                 pParam1:=sParam1, pParam2:=sParam2)
                Else
                    sTmp = sTmp & cKSP.PostingGL("", _
                                                 tbl.Rows(i).Item("TipeForm").ToString, _
                                                 tbl.Rows(i).Item("NoForm").ToString, _
                                                 tbl.Rows(i).Item("NoForm").ToString, _
                                                 tbl.Rows(i).Item("TglForm"), _
                                                 pParam1:=sParam1, pParam2:=sParam2)
                End If

                DB.NOEXPNonQuery(sTmp)
            Next
        End If


        If tsv Is Nothing Then
        Else
            For i = 0 To tsv.Rows.Count - 1
                sParam1 = vbNullString : sParam2 = vbNullString

                sTmp = vbNullString
                If InStr(SettingLain, "|bPakaiCabang|") > 0 Then
                    sTmp = sTmp & cKSP.PostingGL(tsv.Rows(i).Item("KodeCabang").ToString, _
                                                 tsv.Rows(i).Item("TipeForm").ToString, _
                                                 tsv.Rows(i).Item("NoForm").ToString, _
                                                 tsv.Rows(i).Item("NoForm").ToString, _
                                                 tsv.Rows(i).Item("TglForm"), _
                                                 pParam1:=tsv.Rows(i).Item("Param1").ToString, _
                                                 pParam2:=sParam2)
                Else
                    sTmp = sTmp & cKSP.PostingGL("", _
                                                 tsv.Rows(i).Item("TipeForm").ToString, _
                                                 tsv.Rows(i).Item("NoForm").ToString, _
                                                 tsv.Rows(i).Item("NoForm").ToString, _
                                                 tsv.Rows(i).Item("TglForm"), _
                                                 pParam1:=tsv.Rows(i).Item("Param1").ToString, _
                                                 pParam2:=sParam2)
                End If

                DB.NOEXPNonQuery(sTmp)

            Next
        End If

        Dim dtAkhir As Date = DateSerial(pYear, pMonth, 1)
        dtAkhir = DateAdd(DateInterval.Day, -1, DateAdd(DateInterval.Month, 1, dtAkhir))
        DB.NOEXPNonQuery("UPDATE tbumum SET TglReposting='" & cDateDB(dtAkhir) & "'")



    End Sub

    Private Function ReCalcKURNB(ByVal sTipeForm As String, ByVal sNoForm As String, ByVal pTglForm As Date) As String
        If sTipeForm = "K" Then
            If InStr(SettingLain, "|KDiupdateHPP|") = 0 Then
                Return vbNullString
            End If
        End If

        Dim sTmp As String = vbNullString
        Dim sTabel As String = vbNullString
        If sTipeForm = "K" _
        Or sTipeForm = "U" _
        Or sTipeForm = "R" _
        Or sTipeForm = "NB" _
        Then
            sTabel = "tbkoreksistok"
            If sTipeForm = "U" Then
                sTabel = "tbitemused"
            ElseIf sTipeForm = "R" Then
                sTabel = "tbrepacking"
            ElseIf sTipeForm = "NB" Then
                sTabel = "tbtukarbarang"
            End If
            If sTipeForm = "NB" Then
                sTmp = sTmp & "UPDATE " & sTabel & " tbt, " & sTabel & "_item tbitem, tbbarang, " & _
                                          cKSP.tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM " & sTabel & "_item WHERE NoForm='" & Valid(sNoForm) & "')") & " " & _
                              "SET tbitem.HargaSatuan=tHPP.HPPK*IF(tbitem.SatuanOUT=tbbarang.Satuan1,IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1), " & _
                                                                  "IF(tbitem.SatuanOUT=tbbarang.Satuan2,IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2), " & _
                                                                    "IF(tbitem.SatuanOUT=tbbarang.Satuan3,IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),1))), " & _
                                   "tbitem.HargaSatuanK=tHPP.HPPK " & _
                              "WHERE tbitem.KodeBarang=tHPP.KodeBarang " & _
                              "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                              "  AND tbbarang.KodeTipeBarang='BRG' " & _
                              "  AND tbt.NoForm='" & Valid(sNoForm) & "' " & _
                              "  AND tbt.NoForm=tbitem.NoForm " & _
                              "  AND tbt.TipeTukar='S' " & _
                              "  AND tbitem.QtyOUT<>0;"
                sTmp = sTmp & "UPDATE " & sTabel & " tbt, " & sTabel & "_item tbitem " & _
                              "SET tbitem.JumlahHarga=-(tbitem.QtyOUT*tbitem.HargaSatuan), " & _
                                   "tbitem.JumlahHargaNET=-(tbitem.QtyOUT*tbitem.HargaSatuan) " & _
                              "WHERE tbt.NoForm='" & Valid(sNoForm) & "' " & _
                              "  AND tbt.NoForm=tbitem.NoForm " & _
                              "  AND tbt.TipeTukar='S' " & _
                              "  AND tbitem.QtyOUT<>0;"
                sTmp = sTmp & "UPDATE " & sTabel & " tbt, " & sTabel & "_item tbitem, tbbarang, " & _
                                          cKSP.tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM " & sTabel & "_item WHERE NoForm='" & Valid(sNoForm) & "')") & " " & _
                              "SET tbitem.HargaSatuan=tHPP.HPPK*IF(tbitem.SatuanIN=tbbarang.Satuan1,IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1), " & _
                                                                  "IF(tbitem.SatuanIN=tbbarang.Satuan2,IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2), " & _
                                                                    "IF(tbitem.SatuanIN=tbbarang.Satuan3,IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),1))), " & _
                                   "tbitem.HargaSatuanK=tHPP.HPPK " & _
                              "WHERE tbitem.KodeBarang=tHPP.KodeBarang " & _
                              "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                              "  AND tbbarang.KodeTipeBarang='BRG' " & _
                              "  AND tbt.NoForm='" & Valid(sNoForm) & "' " & _
                              "  AND tbt.NoForm=tbitem.NoForm " & _
                              "  AND tbt.TipeTukar='S' " & _
                              "  AND tbitem.QtyIN<>0;"
                sTmp = sTmp & "UPDATE " & sTabel & " tbt, " & sTabel & "_item tbitem " & _
                              "SET tbitem.JumlahHarga=tbitem.QtyIN*tbitem.HargaSatuan, " & _
                                  "tbitem.JumlahHargaNET=tbitem.QtyIN*tbitem.HargaSatuan " & _
                              "WHERE tbt.NoForm='" & Valid(sNoForm) & "' " & _
                              "  AND tbt.NoForm=tbitem.NoForm " & _
                              "  AND tbt.TipeTukar='S' " & _
                              "  AND tbitem.QtyIN<>0;"
            ElseIf sTipeForm = "R" Then

                sTmp = sTmp & "UPDATE " & sTabel & "_item tbitem, tbbarang, " & _
                                          cKSP.tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM " & sTabel & "_item WHERE NoForm='" & Valid(sNoForm) & "')") & " " & _
                              "SET tbitem.HargaSatuan=TRUNCATE(tHPP.HPPK*IF(tbitem.SatuanOUT=tbbarang.Satuan1,IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1), " & _
                                                                  "IF(tbitem.SatuanOUT=tbbarang.Satuan2,IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2), " & _
                                                                    "IF(tbitem.SatuanOUT=tbbarang.Satuan3,IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),1))),8), " & _
                                      "tbitem.HargaSatuanK=TRUNCATE(tHPP.AvgHargaBeliK*IF(tbitem.SatuanOUT=tbbarang.Satuan1,IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1), " & _
                                                                  "IF(tbitem.SatuanOUT=tbbarang.Satuan2,IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2), " & _
                                                                    "IF(tbitem.SatuanOUT=tbbarang.Satuan3,IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),1))),8) " & _
                              "WHERE tbitem.KodeBarang=tHPP.KodeBarang " & _
                              "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                              "  AND tbbarang.KodeTipeBarang='BRG' " & _
                              "  AND tbitem.NoForm='" & Valid(sNoForm) & "' " & _
                              "  AND tbitem.QtyOUT<>0;"
                sTmp = sTmp & "UPDATE " & sTabel & "_item tbitem " & _
                              "SET tbitem.JumlahHarga=-(tbitem.QtyOUT*tbitem.HargaSatuan), " & _
                                  "tbitem.JumlahHargaNET=-(tbitem.QtyOUT*tbitem.HargaSatuan), " & _
                                  "tbitem.JumlahHargaVI=-(tbitem.QtyOUT*tbitem.HargaSatuanK) " & _
                              "WHERE tbitem.NoForm='" & Valid(sNoForm) & "' " & _
                              "  AND tbitem.QtyOUT<>0;"
                sTmp = sTmp & "SET @TotalTerpakai:=(SELECT SUM(tbitem.JumlahHargaNET) FROM " & sTabel & "_item tbitem WHERE tbitem.NoForm='" & Valid(sNoForm) & "' AND tbitem.QtyOUT<>0 GROUP BY tbitem.NoForm);"
                sTmp = sTmp & "SET @TotalTerpakaiVI:=(SELECT SUM(tbitem.JumlahHargaVI) FROM " & sTabel & "_item tbitem WHERE tbitem.NoForm='" & Valid(sNoForm) & "' AND tbitem.QtyOUT<>0 GROUP BY tbitem.NoForm);"
                sTmp = sTmp & "SET @QtyTerbentuk:=(SELECT SUM(tbitem.QtyIN) FROM " & sTabel & "_item tbitem WHERE tbitem.NoForm='" & Valid(sNoForm) & "' AND tbitem.QtyIN<>0 GROUP BY tbitem.NoForm);"
                sTmp = sTmp & "SET @HPPTerbentuk:=IF(@QtyTerbentuk>0,ABS(@TotalTerpakai/@QtyTerbentuk),0);"
                sTmp = sTmp & "SET @HPPTerbentukVI:=IF(@QtyTerbentuk>0,ABS(@TotalTerpakaiVI/@QtyTerbentuk),0);"
                sTmp = sTmp & "UPDATE " & sTabel & "_item tbitem, tbbarang " & _
                              "SET tbitem.HargaSatuan=@HPPTerbentuk, " & _
                                  "tbitem.JumlahHarga=tbitem.QtyIN*@HPPTerbentuk, " & _
                                  "tbitem.JumlahHargaNET=tbitem.QtyIN*@HPPTerbentuk, " & _
                                  "tbitem.JumlahHargaVI=tbitem.QtyIN*@HPPTerbentukVI, " & _
                                  "tbitem.HargaSatuanK=@HPPTerbentuk/(tbitem.QtyK/tbitem.QtyIN) " & _
                              "WHERE tbitem.KodeBarang=tbbarang.Kode " & _
                              "  AND tbbarang.KodeTipeBarang='BRG' " & _
                              "  AND tbitem.NoForm='" & Valid(sNoForm) & "' " & _
                              "  AND tbitem.QtyIN<>0;"
            Else
                sTmp = sTmp & "UPDATE " & sTabel & "_item tbitem, tbbarang, " & _
                                          cKSP.tHPP(pTglForm, pWHEREKodeBarang:="(SELECT KodeBarang FROM " & sTabel & "_item WHERE NoForm='" & Valid(sNoForm) & "')") & " " & _
                              "SET tbitem.HargaSatuan=tHPP.HPPK*IF(tbitem.Satuan=tbbarang.Satuan1,IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1), " & _
                                                                  "IF(tbitem.Satuan=tbbarang.Satuan2,IF(tbbarang.QtyBagi2=0,1,tbbarang.QtyBagi2), " & _
                                                                    "IF(tbitem.Satuan=tbbarang.Satuan3,IF(tbbarang.QtyBagi3=0,1,tbbarang.QtyBagi3),1))), " & _
                                  "tbitem.HargaSatuanK=tHPP.HPPK " & _
                              "WHERE tbitem.KodeBarang=tHPP.KodeBarang " & _
                              "  AND tbitem.KodeBarang=tbbarang.Kode " & _
                              "  AND tbbarang.KodeTipeBarang='BRG' " & _
                              "  AND tbitem.NoForm='" & Valid(sNoForm) & "';"
                sTmp = sTmp & "UPDATE " & sTabel & "_item " & _
                              "SET JumlahHarga=Qty*HargaSatuan, " & _
                                  "JumlahHargaNET=Qty*HargaSatuan " & _
                              "WHERE NoForm='" & Valid(sNoForm) & "';"
            End If
            sTmp = sTmp & "UPDATE " & sTabel & " tbt " & _
                          "SET tbt.TotalBiaya=IFNULL((SELECT SUM(tbitem.JumlahHargaNET) FROM " & sTabel & "_item tbitem WHERE tbitem.NoForm='" & Valid(sNoForm) & "'),0) " & _
                          "WHERE tbt.NoForm='" & Valid(sNoForm) & "';"
        End If
        Return sTmp
    End Function
End Class
