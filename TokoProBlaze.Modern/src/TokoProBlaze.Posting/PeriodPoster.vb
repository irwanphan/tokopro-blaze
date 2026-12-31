Imports System.Globalization
Imports System.Threading

Public Class PostingException
    Inherits Exception
    Public Sub New(message As String, Optional inner As Exception = Nothing)
        MyBase.New(message, inner)
    End Sub
End Class

''' <summary>Posting ulang satu bulan (frmTutupBuku.MulaiProses) dan Posting Transaksi Baru (frmPostingHarian).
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
        Run(connectionString, Sub() MulaiProses(year, month))
    End Sub

    ''' <summary>Jumlah transaksi yang menunggu Posting Transaksi Baru.</summary>
    Public Function CountNew(connectionString As String) As Integer
        Dim count = 0
        Run(connectionString, Sub() count = PendingDocuments().Select("rec=1").Length)
        Return count
    End Function

    ''' <summary>Posting Transaksi Baru. Seperti desktop, tidak melakukan apa-apa kalau tidak ada yang menunggu.</summary>
    Public Function PostNew(connectionString As String) As Integer
        Dim count = 0
        Run(connectionString, Sub()
                                  Dim pending = PendingDocuments()
                                  count = pending.Select("rec=1").Length
                                  If count > 0 Then PostPending(pending)
                              End Sub)
        Return count
    End Function

    '''<summary>btnRecalcHPP TokoPro: HPP semua transaksi dihitung ulang dari awal, tanpa posting jurnal.</summary>
    Public Function RecalculateCost(connectionString As String, Optional progress As Action(Of Integer, Integer, String) = Nothing) As Integer
        Dim count = 0
        Run(connectionString, Sub() count = RecalcAll(progress))
        Return count
    End Function

    Private Function RecalcAll(progress As Action(Of Integer, Integer, String)) As Integer
        Dim DB As New clsDB
        Dim approval = If(cKSP.bPAKAIAPPROVAL, " AND IDApproval IS NOT NULL ", "")
        Const Sah As String = " AND MID(Catatan,1,4)<>'~~~@' AND MID(Catatan,LENGTH(Catatan)-3)<>'@~~~'"
        ' Urutan sama dengan desktop. Jenis yang tidak mengubah HPP (FJ, KB, RJ, dst.) tidak diambil.
        Dim documents = DB.ExecuteQuery("SELECT * FROM (" &
            "(SELECT 0 num, 'TB' TipeForm, NoForm, TglForm FROM tbterimabarang WHERE NoForm IS NOT NULL AND TipePilih<>'FB'" & approval & Sah & ")" &
            "UNION ALL (SELECT 1 num, 'FB' TipeForm, NoForm, TglForm FROM tbfakturbeli WHERE NoForm IS NOT NULL AND TipeForm='FB' AND bHutangAwal='0'" & approval & " AND TipeKirim NOT LIKE 'X%')" &
            "UNION ALL (SELECT 2 num, 'TB' TipeForm, NoForm, TglForm FROM tbterimabarang WHERE NoForm IS NOT NULL AND TipePilih='FB'" & approval & Sah & ")" &
            "UNION ALL (SELECT 3 num, 'KN' TipeForm, NoForm, TglForm FROM tbkonsinyasi WHERE NoForm IS NOT NULL AND TipeKonsinyasi='S' AND Status NOT LIKE 'X%')" &
            "UNION ALL (SELECT 4 num, 'R' TipeForm, NoForm, TglForm FROM tbrepacking WHERE NoForm IS NOT NULL)" &
            "UNION ALL (SELECT 5 num, 'DN' TipeForm, NoForm, TglForm FROM tbfakturbeli WHERE NoForm IS NOT NULL AND TipeForm='DN' AND TipePilih='PD' AND bHutangAwal='0')" &
            "UNION ALL (SELECT 9 num, 'K' TipeForm, NoForm, TglForm FROM tbkoreksistok WHERE NoForm IS NOT NULL)" &
            "UNION ALL (SELECT 9 num, 'U' TipeForm, NoForm, TglForm FROM tbitemused WHERE NoForm IS NOT NULL)" &
            "UNION ALL (SELECT 9 num, 'NB' TipeForm, NoForm, TglForm FROM tbtukarbarang WHERE NoForm IS NOT NULL)) ttt " &
            "ORDER BY TglForm ASC, num ASC, NoForm ASC")
        Dim repacking = DB.ExecuteQuery("SELECT 'R' TipeForm, NoForm, TglForm FROM tbrepacking WHERE NoForm IS NOT NULL ORDER BY TglForm ASC, NoForm ASC")
        If documents Is Nothing OrElse repacking Is Nothing Then Throw New PostingException("Daftar transaksi tidak terbaca. " & String.Join("; ", EngineErrors.Drain()))

        Dim total = documents.Rows.Count + repacking.Rows.Count
        Dim done = 0
        For Each pass In {documents, repacking}
            For Each row As DataRow In pass.Rows
                Dim tipe = row("TipeForm").ToString(), noForm = row("NoForm").ToString()
                Dim tanggal = CDate(row("TglForm"))
                currentForm = noForm
                ' Dipanggil sebelum tiap langkah; boleh menahan (Jeda) atau melempar OperationCanceledException (Tutup).
                progress?.Invoke(done + 1, total, noForm)
                Dim sql = ""
                Dim hitungHpp = tipe = "TB" OrElse tipe = "FB" OrElse tipe = "DN" OrElse tipe = "KN" OrElse tipe = "R"
                ' Perakitan menghitung biaya bahannya dulu, baru HPP hasilnya.
                If tipe = "R" Then sql &= ReCalcKURNB(tipe, noForm, tanggal)
                If hitungHpp Then sql &= cKSP.UpdateHPP(tipe, noForm, tanggal)
                If tipe <> "R" Then sql &= ReCalcKURNB(tipe, noForm, tanggal)
                If sql <> "" Then DB.NOEXPNonQuery(sql)
                Dim errors = EngineErrors.Drain()
                If errors.Count > 0 Then Throw New PostingException($"Rekalkulasi berhenti di {noForm}: {errors(0)}")
                done += 1
            Next
        Next

        DB.NOEXPNonQuery("UPDATE tbbarang, " & cKSP.tHPP(DateSerial(9999, 12, 31)) & " " &
                         "SET tbbarang.HargaBeli_VI=IFNULL(tHPP.AvgHargaBeliK+tHPP.FBKK,0)*IF(tbbarang.QtyBagi1=0,1,tbbarang.QtyBagi1)/tHPP.KursMU " &
                         "WHERE tbbarang.Kode=tHPP.KodeBarang; " &
                         "UPDATE tbbarang SET HargaBeli_VI=0 WHERE KodeTipeBarang='JAS' OR KodeTipeBarang='NON';")
        Return total
    End Function

    Private Sub Run(connectionString As String, work As Action)
        SyncLock Gate
            Dim culture = Thread.CurrentThread.CurrentCulture
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture
            Try
                currentForm = ""
                Configure(connectionString)
                EngineErrors.Drain()
                work()
                Dim errors = EngineErrors.Drain()
                If errors.Count > 0 Then Throw New PostingException($"{errors.Count} query gagal. Pertama: {errors(0)}")
            Catch ex As PostingException
                Throw
            Catch ex As OperationCanceledException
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

    ' Sama dengan frmPostingHarian TokoPro: dokumen di bulan terbuka yang belum berjurnal.
    Private Function PendingDocuments() As DataTable
        Dim DB As New clsDB
        Dim sSQL As String = vbNullString
        Dim dt As DataTable = DB.ExecuteQuery("SELECT * FROM tbumum")
        Dim sSP As String = vbNullString
        If dt Is Nothing Then
        Else
            If Trim(dt.Rows(0).Item("PindahDB_Dari").ToString) <> "" Then
                sSP = " AND TglForm>='" & cDateDB(cKSP.dtStartingPeriode) & "' "
            End If
        End If
        Dim sWHERE As String = "WHERE (CONCAT(YEAR(TglForm),MID(CONCAT('0',MONTH(TglForm)),-2)) NOT IN (SELECT ThnBln FROM tbtutupbuku WHERE TingkatTutup='1') " & sSP & ") "
        sSQL = "SELECT * FROM (" & _
                      "SELECT * FROM (" & _
                          "(SELECT 1 rec, 0 num, 'TB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbterimabarang tbt, tbpemasok " & sWHERE & " AND TipePilih<>'FB' AND tbt.KodePemasok=tbpemasok.Kode AND tbpemasok.KodeAkunHutang IS NOT NULL AND MID(tbt.Catatan,1,4)<>'~~~@' AND MID(tbt.Catatan,LENGTH(tbt.Catatan)-3)<>'@~~~' AND tbt.Status='P') " & _
                          "UNION " & _
                          "(SELECT 1 rec, 0 num, 'TB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbterimabarang " & sWHERE & " AND TipePilih<>'FB' AND KodePemasok IS NULL AND MID(Catatan,1,4)<>'~~~@' AND MID(Catatan,LENGTH(Catatan)-3)<>'@~~~' AND Status='P') " & _
                          "UNION " & _
                          "(SELECT 1 rec, 0 num, 'TB' TipeForm, tbt.NoForm, TglForm " & sFIELDCABANG & " FROM tbterimabarang tbt, tbterimabarang_item tbitem, tbpemasok WHERE tbt.NoForm=tbitem.NoForm AND tbitem.FB_Pemroses IN (SELECT tbFB.NoForm FROM tbfakturbeli tbFB " & sWHERE & " AND tbFB.TipeForm='FB' AND tbFB.bHutangAwal='0' AND tbFB.MemprosesTB<>'' AND tbFB.NoForm=tbitem.FB_Pemroses) AND tbt.KodePemasok=tbpemasok.Kode AND tbpemasok.KodeAkunHutang IS NOT NULL AND MID(tbt.Catatan,1,4)<>'~~~@' AND MID(tbt.Catatan,LENGTH(tbt.Catatan)-3)<>'@~~~' AND tbt.Status='P' GROUP BY tbt.NoForm) " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 0 num, 'TB' TipeForm, tbt.NoForm, TglForm " & sFIELDCABANG & " FROM tbterimabarang tbt, tbterimabarang_item tbitem WHERE tbt.NoForm=tbitem.NoForm AND tbitem.FB_Pemroses IN (SELECT tbFB.NoForm FROM tbfakturbeli tbFB " & sWHERE & " AND tbFB.TipeForm='FB' AND tbFB.bHutangAwal='0' AND tbFB.MemprosesTB<>'' AND tbFB.NoForm=tbitem.FB_Pemroses) AND tbt.KodePemasok IS NULL AND MID(tbt.Catatan,1,4)<>'~~~@' AND MID(tbt.Catatan,LENGTH(tbt.Catatan)-3)<>'@~~~' AND tbt.Status='P' GROUP BY tbt.NoForm) " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 1 num, 'RB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbreturbeli " & sWHERE & " AND TB_Teretur IS NOT NULL)" & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 2 num, 'FB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbfakturbeli tbt, tbpemasok " & sWHERE & " AND TipeForm='FB' AND bHutangAwal='0' AND tbt.KodePemasok=tbpemasok.Kode AND tbpemasok.KodeAkunHutang IS NOT NULL     AND tbt.TipeKirim NOT LIKE 'X%') " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 3 num, 'TB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbterimabarang tbt, tbpemasok " & sWHERE & " AND TipePilih='FB' AND tbt.KodePemasok=tbpemasok.Kode AND tbpemasok.KodeAkunHutang IS NOT NULL AND MID(tbt.Catatan,1,4)<>'~~~@' AND MID(tbt.Catatan,LENGTH(tbt.Catatan)-3)<>'@~~~' AND tbt.Status='P') " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 3 num, 'TB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbterimabarang " & sWHERE & " AND TipePilih='FB' AND KodePemasok IS NULL AND MID(Catatan,1,4)<>'~~~@' AND MID(Catatan,LENGTH(Catatan)-3)<>'@~~~' AND Status='P') " & _
                          "UNION ALL " & _
                          "(SELECT 0 rec, 4 num, 'DN' TipeForm, tbt.NoForm, tbt.TglForm " & sFIELDCABANG & " FROM tbfakturbeli tbt, tbpemasok " & sWHERE & " AND tbt.TipeForm='DN' AND tbt.TipePilih='PD' AND tbt.KodePemasok=tbpemasok.Kode AND tbpemasok.KodeAkunHutang IS NOT NULL) " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 5 num, 'KN' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbkonsinyasi tbt " & sWHERE & " AND  TipeKonsinyasi='S'     AND tbt.Status NOT LIKE 'X%') " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 6 num, 'R' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbrepacking tbt " & sWHERE & " AND TotalBiaya<>0) " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 7 num, 'KB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbkirimbarang tbt " & sWHERE & " AND TipePilih<>'FJ'     AND MID(tbt.Catatan,1,4)<>'~~~@' AND MID(tbt.Catatan,LENGTH(tbt.Catatan)-3)<>'@~~~') " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 8 num, 'KN' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbkonsinyasi tbt " & sWHERE & " AND  TipeKonsinyasi='C'     AND tbt.Status NOT LIKE 'X%') " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 9 num, 'M' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbmutasigudang tbt " & sWHERE & ") " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 9 num, 'FJ' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbfakturjual tbt " & sWHERE & " AND TipeForm='FJ' AND bPiutangAwal='0' AND Catatan<>'PENDING'     AND tbt.TipeKirim NOT LIKE 'X%') " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 9 num, 'KB' TipeForm, tbt.NoForm, tbt.TglForm " & sFIELDCABANG & " FROM tbkirimbarang tbt, tbkirimbarang_item tbitem " & sWHERE & " AND tbt.TipePilih='FJ' AND tbt.NoForm=tbitem.NoForm AND tbitem.QtyR<>0     AND MID(tbt.Catatan,1,4)<>'~~~@' AND MID(tbt.Catatan,LENGTH(tbt.Catatan)-3)<>'@~~~'     GROUP BY tbt.NoForm) " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 9 num, 'RJ' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbreturjual tbt " & sWHERE & " AND  Catatan<>'PENDING') " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 9 num, 'RB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbreturbeli tbt " & sWHERE & " AND TB_Teretur IS NULL) " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 9 num, 'K' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbkoreksistok tbt " & sWHERE & " AND TotalBiaya<>0) " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 9 num, 'U' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbitemused tbt " & sWHERE & ") " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 9 num, 'RN' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbreturkonsinyasi tbt " & sWHERE & ") " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 9 num, 'SP' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbsampelproduk tbt " & sWHERE & ") " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 9 num, 'NB' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbtukarbarang tbt " & sWHERE & " AND TotalBiaya<>0) " & _
                          "UNION ALL " & _
                          "(SELECT 1 rec, 9 num, 'TP' TipeForm, NoForm, TglForm " & sFIELDCABANG & " FROM tbtukarpoin tbt, tbbarang " & sWHERE & " AND tbt.KodeBarang=tbbarang.Kode AND tbbarang.KodeTipeBarang='BRG') " & _
                      ") ttt " & _
                      "GROUP BY TipeForm, NoForm" & _
                  ") tt1 " & _
                  "WHERE CONCAT(TipeForm,'/',NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT(tt1.TipeForm,'/',tt1.NoForm) AND tbju.bAuto='1') " & _
                  "   OR CONCAT(TipeForm,'/',NoForm) IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT(tt1.TipeForm,'/',tt1.NoForm) AND tbju.Catatan='Perlu posting...' AND tbju.bAuto='1') " & _
                  "ORDER BY TglForm ASC, num ASC, NoForm ASC"
        ' Desktop tersambung dengan latin1; tanpa ini CONCAT bulan bentrok collation dengan kolom database.
        Dim pending = DB.ExecuteQuery("SET NAMES latin1;" & sSQL)
        If pending Is Nothing Then Throw New PostingException("Daftar transaksi tidak terbaca. " & String.Join("; ", EngineErrors.Drain()))
        Return pending
    End Function

    Private Sub PostPending(tbl As DataTable)
        DoCalcPOS()
        Dim dx As New DataTable, tsv As New DataTable
        Dim sERROR As String = vbNullString
        Dim DB As New clsDB
        Dim i As Integer = 0, res As Integer = 0
        Dim iTOT As Integer = 0
        Dim sTmp As String = vbNullString
        Dim dtRepostDari As Date
        Dim sParam1 As String = vbNullString, sParam2 As String = vbNullString
        Dim sWHERE As String = vbNullString
        Dim bUpdateHPP As Boolean = False
        sWHERE = "WHERE NoForm<>''"
        i = 0
        Dim dt As DataTable = DB.ExecuteQuery("SELECT * FROM tbumum")
        Dim sSP As String = vbNullString
        If dt Is Nothing Then
        Else
            If Trim(dt.Rows(0).Item("PindahDB_Dari").ToString) <> "" Then
                sSP = " AND TglForm>='" & cDateDB(cKSP.dtStartingPeriode) & "' "
            End If
        End If
        tsv = DB.ExecuteQuery("SELECT 'LJ' AS TipeForm, NoForm, TglForm, '' Param1 " & sFIELDCABANG & " FROM tblunasjual tbt WHERE CONCAT('LJ/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('LJ/',tbt.NoForm)) " & sSP & _
                              "UNION ALL " & _
                              "SELECT 'LB' AS TipeForm, NoForm, TglForm, '' Param1 " & sFIELDCABANG & " FROM tblunasbeli tbt WHERE CONCAT('LB/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('LB/',tbt.NoForm)) " & sSP & _
                              "UNION ALL " & _
                              "SELECT 'KM' AS TipeForm, NoForm, TglForm, '' Param1 " & sFIELDCABANG & " FROM tbkasmasuk tbt WHERE CONCAT('KM/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('KM/',tbt.NoForm)) " & sSP & _
                              "UNION ALL " & _
                              "SELECT 'KK' AS TipeForm, NoForm, TglForm, '' Param1 " & sFIELDCABANG & " FROM tbkaskeluar tbt WHERE CONCAT('KK/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('KK/',tbt.NoForm)) " & sSP & _
                              "UNION ALL " & _
                              "SELECT 'CN' AS TipeForm, tbt.NoForm, tbt.TglForm, '' Param1 " & sFIELDCABANG & " FROM tbfakturjual tbt WHERE tbt.TipeForm='CN' AND CONCAT('CN/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('CN/',tbt.NoForm)) " & sSP & _
                              "UNION ALL " & _
                              "SELECT 'DN' AS TipeForm, tbt.NoForm, tbt.TglForm, '' Param1 " & sFIELDCABANG & " FROM tbfakturbeli tbt WHERE tbt.TipeForm='DN' AND CONCAT('DN/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('DN/',tbt.NoForm)) " & sSP & _
                              "UNION ALL " & _
                              "SELECT 'DP' AS TipeForm, NoForm, TglForm, '' Param1 " & sFIELDCABANG & " FROM tbdp tbt WHERE CONCAT('DP/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('DP/',tbt.NoForm)) " & sSP & _
                              "UNION ALL " & _
                              "SELECT 'SVJ' AS TipeForm, NoForm, TglSelesai TglForm, StatusServis Param1 " & sFIELDCABANGSV & " FROM tbservispelanggan tbt WHERE CONCAT('SVJ/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('SVJ/',tbt.NoForm)) " & sSP & _
                              "UNION ALL " & _
                              "SELECT 'SVB' AS TipeForm, NoForm, TglSelesai TglForm, StatusServis Param1 " & sFIELDCABANGSV & " FROM tbservispemasok tbt WHERE CONCAT('SVB/',tbt.NoForm) NOT IN (SELECT tbju.NoForm FROM tbju WHERE tbju.NoForm=CONCAT('SVB/',tbt.NoForm)) " & sSP)
        If tsv Is Nothing Then
        Else
            iTOT = tsv.Rows.Count
        End If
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
                ElseIf tbl.Rows(i).Item("TipeForm").ToString = "FB" Then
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
                                         "  AND tbFB.StatusKirim<>'P'")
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
    End Sub

    ' DoCalcPOS di modMain: hanya kalau ada faktur sementara POS, stok dihitung ulang.
    Private Sub DoCalcPOS()
        Dim DB As New clsDB
        Dim temp = DB.ExecuteQuery("SELECT NoForm FROM tbfakturjual WHERE NoForm LIKE '~%' LIMIT 0,1")
        If temp Is Nothing OrElse temp.Rows.Count = 0 Then Return
        Dim fungsi = If(cKSP.bPAKAIAPPROVAL, "fQtyKApproval", "fQtyK")
        DB.NOEXPNonQuery("UPDATE tbqty SET Qty=" & fungsi & "(KodeBarang,KodeGudang,'T','9999-12-31'), " &
                         "QtyReady=" & fungsi & "(KodeBarang,KodeGudang,'R','9999-12-31');")
    End Sub

End Class
