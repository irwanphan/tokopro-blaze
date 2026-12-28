' Disalin dari Program Kecil/_key/Module/clsKSP (2026-02-24). Rumus tidak diubah.
Imports MySqlConnector


Public Class clsDB
    Public Function ExecuteQuery(ByVal SQL As String) As DataTable
        Dim conn As New MySqlConnection
        Dim myCommandBuilder As New MySqlCommandBuilder
        Dim myDataAdapter As New MySqlDataAdapter
        Dim myDataSet As New DataSet
        Dim myDataTable As New DataTable

        conn.ConnectionString = "Server=" & DB_IPSERVER & ";" & _
                                "Port=" & DB_PORT & ";" & _
                                "User Id=" & DB_USERNAME & ";" & _
                                "Password=" & DB_PASSWORD & ";" & _
                                "Database=" & DB_DATABASE & ";" & _
                                "Allow User Variables=True;" & _
                                "Allow Zero DateTime=No;SslMode=None"

        Try
            conn.Open()

            Try
                myDataAdapter = New MySqlDataAdapter(SQL, conn)
                myCommandBuilder = New MySqlCommandBuilder(myDataAdapter)
                myDataSet = New Data.DataSet
                myDataAdapter.Fill(myDataSet)
                myDataTable = myDataSet.Tables(0)
                Return myDataTable
                myDataAdapter.Update(myDataSet)

            Catch myerror As MySqlException
                EngineErrors.Add(myerror.Message, SQL)
                Return Nothing
            End Try
        Catch myerror As MySqlException
                EngineErrors.Add(myerror.Message, SQL)
            Return Nothing
        Finally
            If conn.State <> ConnectionState.Closed Then conn.Close()
        End Try
    End Function

    '    Public Function ExecuteNonQuery(ByVal SQL As String) As Integer
    '        Dim conn As New MySqlConnection
    '        Dim myCommand As New MySqlCommand
    '        Dim rowsEffected As Integer = 0

    '        conn.ConnectionString = "Server=" & My.Settings.DB_IPServer & ";" & _
    '                                "User Id=" & My.Settings.DB_Username & ";" & _
    '                                "Password=" & My.Settings.DB_Password & ";" & _
    '                                "Database=" & My.Settings.DB_DBName

    '        Try
    '            conn.Open()

    '            Try
    '                myCommand.Connection = conn
    '                myCommand.CommandType = CommandType.Text
    '                myCommand.CommandText = SQL
    '                rowsEffected = myCommand.ExecuteNonQuery()

    '                Return rowsEffected
    '            Catch myerror As MySqlException
    '                If myerror.Number = 1451 Then
    '                    Return ERR_DELETE_FOREIGN
    '                Else
    '                    XtraMessageBox.Show("Query gagal:" & vbCrLf & SQL & vbCrLf & vbCrLf & Chr(34) & myerror.Message & Chr(34), "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
    '                    Return -1
    '                End If
    '            End Try
    '        Catch myerror As MySqlException
    '            XtraMessageBox.Show("Koneksi Database gagal." & vbCrLf & vbCrLf & Chr(34) & myerror.Message & Chr(34), "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
    '            Return -1
    '        Finally
    '            If conn.State <> ConnectionState.Closed Then conn.Close()
    '        End Try
    '    End Function
    'End Class

    Public Function ExecuteNonQuery(ByVal SQL As String) As Integer
        Dim conn As New MySqlConnection
        Dim myCommand As New MySqlCommand
        Dim myTrans As MySqlTransaction = Nothing
        Dim rowsEffected As Integer = 0

        'conn.ConnectionString = "Server=" & My.Settings.DB_IPServer & ";" & _
        '                        "User Id=" & My.Settings.DB_Username & ";" & _
        '                        "Password=" & My.Settings.DB_Password & ";" & _
        '                        "Database=" & My.Settings.DB_DBName
        conn.ConnectionString = "Server=" & DB_IPSERVER & ";" & _
                                "Port=" & DB_PORT & ";" & _
                                "User Id=" & DB_USERNAME & ";" & _
                                "Password=" & DB_PASSWORD & ";" & _
                                "Database=" & DB_DATABASE & ";" & _
                                "Allow User Variables=True;" & _
                                "Allow Zero DateTime=No;SslMode=None"

        Try
            conn.Open()

            Try
                myCommand.Connection = conn
                myTrans = conn.BeginTransaction()

                myCommand.Transaction = myTrans
                myCommand.CommandType = CommandType.Text
                myCommand.CommandText = SQL
                rowsEffected = myCommand.ExecuteNonQuery()
                myTrans.Commit()

                Return rowsEffected
            Catch myerror As MySqlException
                EngineErrors.Add(myerror.Message, SQL)
                'Try
                myTrans.Rollback()
                'Catch rollbackEx As Exception
                'End Try

                If myerror.Number = 1451 Then
                    Return -3
                Else
                    Return -1
                End If
            End Try
        Catch myerror As MySqlException
                EngineErrors.Add(myerror.Message, SQL)
            Return -1
        Finally
            If conn.State <> ConnectionState.Closed Then conn.Close()
        End Try
    End Function

    ' NOEXPNonQuery TokoPro: satu transaksi per dokumen. TokoPro memakai SET GLOBAL; di sini SESSION supaya
    ' server (yang dipakai database lain juga) tidak berubah.
    Public Function NOEXPNonQuery(ByVal SQL As String) As Integer
        Using conn As New MySqlConnection("Server=" & DB_IPSERVER & ";Port=" & DB_PORT & ";User Id=" & DB_USERNAME &
                                          ";Password=" & DB_PASSWORD & ";Database=" & DB_DATABASE &
                                          ";Allow User Variables=True;Default Command Timeout=300;SslMode=None")
            conn.Open()
            Using trans As MySqlTransaction = conn.BeginTransaction()
                Using cmd As New MySqlCommand("SET SESSION group_concat_max_len=1048576;" & SQL, conn, trans)
                    Dim rows As Integer = cmd.ExecuteNonQuery()
                    trans.Commit()
                    Return rows
                End Using
            End Using
        End Using
    End Function
End Class