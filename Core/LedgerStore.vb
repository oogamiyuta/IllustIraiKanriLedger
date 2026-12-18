Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Text
Imports System.Text.Json

''' <summary>
''' 台帳データのローカル保存(JSON)。保存先は %AppData%\IllustIraiKanriLedger\ledger.json。
''' 外部送信は一切行わない。無料版・有料版で同じファイルを共有する。
''' </summary>
Public Module LedgerStore
    Private ReadOnly JsonOptions As New JsonSerializerOptions With {
        .WriteIndented = True,
        .Encoder = Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping}

    Public Function DataDirectory() As String
        Return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Edition.DataFolderName)
    End Function

    Public Function DefaultPath() As String
        Return Path.Combine(DataDirectory(), "ledger.json")
    End Function

    Public Function Load(path As String) As List(Of CommissionRecord)
        If Not File.Exists(path) Then Return New List(Of CommissionRecord)()
        Dim json = File.ReadAllText(path, Encoding.UTF8)
        If String.IsNullOrWhiteSpace(json) Then Return New List(Of CommissionRecord)()
        Dim records = JsonSerializer.Deserialize(Of List(Of CommissionRecord))(json, JsonOptions)
        Return If(records, New List(Of CommissionRecord)())
    End Function

    Public Sub Save(path As String, records As List(Of CommissionRecord))
        Dim dir = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path))
        Directory.CreateDirectory(dir)
        Dim json = JsonSerializer.Serialize(records, JsonOptions)
        ' 書き込み途中の破損を避けるため、一時ファイルへ書いてから置き換える。
        Dim tmp = path & ".tmp"
        File.WriteAllText(tmp, json, New UTF8Encoding(False))
        File.Copy(tmp, path, True)
        File.Delete(tmp)
    End Sub

    Public Function ToJson(records As List(Of CommissionRecord)) As String
        Return JsonSerializer.Serialize(records, JsonOptions)
    End Function

    Public Function FromJson(json As String) As List(Of CommissionRecord)
        Dim records = JsonSerializer.Deserialize(Of List(Of CommissionRecord))(json, JsonOptions)
        Return If(records, New List(Of CommissionRecord)())
    End Function
End Module
