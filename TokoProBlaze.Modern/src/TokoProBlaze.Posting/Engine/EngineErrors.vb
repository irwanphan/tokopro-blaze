' Mesin lama menelan error database; dicatat di sini supaya tutup buku bisa dibatalkan.
Public Module EngineErrors
    Private ReadOnly Items As New List(Of String)

    Public Sub Add(message As String, sql As String)
        Items.Add(message & " | " & If(sql.Length > 300, sql.Substring(0, 300), sql))
    End Sub

    Public Function Drain() As List(Of String)
        Dim copy As New List(Of String)(Items)
        Items.Clear()
        Return copy
    End Function
End Module
