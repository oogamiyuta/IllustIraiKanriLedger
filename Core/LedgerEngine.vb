Imports System
Imports System.Collections.Generic
Imports System.Linq

''' <summary>依頼台帳の検証・並び替え・検索(画面から分離したロジック)。</summary>
Public Module LedgerEngine

    ''' <summary>入力検証。問題があれば日本語のエラー文一覧を返す。</summary>
    Public Function Validate(record As CommissionRecord) As List(Of String)
        Dim errors As New List(Of String)()
        If record Is Nothing Then
            errors.Add("依頼データが空です")
            Return errors
        End If
        If String.IsNullOrWhiteSpace(record.ClientName) Then errors.Add("依頼者名を入力してください")
        If String.IsNullOrWhiteSpace(record.Platform) Then errors.Add("媒体を入力してください")
        If record.Amount < 0 Then errors.Add("金額は0円以上で入力してください")
        If record.RevisionCount < 0 Then errors.Add("修正回数は0回以上で入力してください")
        If Not CommissionCatalog.Statuses.Contains(record.Status) Then
            errors.Add("進捗ステータスが不正です: " & record.Status)
        End If
        If record.DueDate.Date < record.OrderDate.Date Then
            errors.Add("納期が受注日より前になっています")
        End If
        Return errors
    End Function

    ''' <summary>納期の近い順(同日は金額の大きい順)。</summary>
    Public Function SortByDue(records As IEnumerable(Of CommissionRecord)) As List(Of CommissionRecord)
        Return records.OrderBy(Function(r) r.DueDate.Date).
                       ThenByDescending(Function(r) r.Amount).
                       ThenBy(Function(r) r.ClientName).ToList()
    End Function

    ''' <summary>依頼者名・媒体・使用範囲・納品ファイルメモ・ステータスを対象に検索する。</summary>
    Public Function Search(records As IEnumerable(Of CommissionRecord), keyword As String) As List(Of CommissionRecord)
        If String.IsNullOrWhiteSpace(keyword) Then Return SortByDue(records)
        Dim key = keyword.Trim()
        Dim hit = records.Where(Function(r)
                                    Return ContainsIgnoreCase(r.ClientName, key) OrElse
                                           ContainsIgnoreCase(r.Platform, key) OrElse
                                           ContainsIgnoreCase(r.UsageScope, key) OrElse
                                           ContainsIgnoreCase(r.DeliveryMemo, key) OrElse
                                           ContainsIgnoreCase(r.Status, key)
                                End Function)
        Return SortByDue(hit)
    End Function

    Private Function ContainsIgnoreCase(text As String, key As String) As Boolean
        If String.IsNullOrEmpty(text) Then Return False
        Return text.IndexOf(key, StringComparison.OrdinalIgnoreCase) >= 0
    End Function

    ''' <summary>未納品(納品済み・完了・キャンセル以外)の件数。</summary>
    Public Function UndeliveredCount(records As IEnumerable(Of CommissionRecord)) As Integer
        Return records.Count(Function(r) Not CommissionCatalog.IsDelivered(r.Status) AndAlso
                                         Not CommissionCatalog.IsCancelled(r.Status))
    End Function

    ''' <summary>納期までの残り日数表示(例: あと3日 / 本日 / 2日超過)。</summary>
    Public Function DueLabel(record As CommissionRecord, today As Date) As String
        If CommissionCatalog.IsDelivered(record.Status) Then Return "納品済み"
        If CommissionCatalog.IsCancelled(record.Status) Then Return "キャンセル"
        Dim days = (record.DueDate.Date - today.Date).Days
        If days < 0 Then Return (-days).ToString() & "日超過"
        If days = 0 Then Return "本日納期"
        Return "あと" & days.ToString() & "日"
    End Function

    ''' <summary>商品画像・動作確認用のダミーデータ(実在の依頼者・金額ではない)。</summary>
    Public Function DemoData(today As Date) As List(Of CommissionRecord)
        Return New List(Of CommissionRecord) From {
            New CommissionRecord With {
                .ClientName = "サンプル依頼者A", .Platform = "Skeb", .Amount = 12000,
                .OrderDate = today.AddDays(-5), .DueDate = today.AddDays(2),
                .Status = "清書中", .RevisionCount = 1, .UsageScope = "個人利用(SNSアイコン)",
                .DeliveryMemo = "sample_a.png(3000x3000)", .IsPaid = True},
            New CommissionRecord With {
                .ClientName = "サンプル依頼者B", .Platform = "pixivリクエスト", .Amount = 8000,
                .OrderDate = today.AddDays(-2), .DueDate = today.AddDays(9),
                .Status = "ラフ提出", .RevisionCount = 0, .UsageScope = "個人利用(壁紙)",
                .DeliveryMemo = "sample_b.png", .IsPaid = True},
            New CommissionRecord With {
                .ClientName = "サンプル依頼者C", .Platform = "ココナラ", .Amount = 25000,
                .OrderDate = today.AddDays(-10), .DueDate = today.AddDays(-1),
                .Status = "修正対応", .RevisionCount = 2, .UsageScope = "商用利用(グッズ)",
                .DeliveryMemo = "sample_c.psd / sample_c.png", .IsPaid = False},
            New CommissionRecord With {
                .ClientName = "サンプル依頼者D", .Platform = "直接依頼", .Amount = 15000,
                .OrderDate = today.AddDays(-20), .DueDate = today.AddDays(-6),
                .Status = "完了", .RevisionCount = 1, .UsageScope = "商用利用(配信素材)",
                .DeliveryMemo = "sample_d.zip", .IsPaid = True},
            New CommissionRecord With {
                .ClientName = "サンプル依頼者E", .Platform = "Skeb", .Amount = 6000,
                .OrderDate = today.AddDays(-1), .DueDate = today.AddDays(20),
                .Status = "受注", .RevisionCount = 0, .UsageScope = "個人利用",
                .DeliveryMemo = "", .IsPaid = False}}
    End Function
End Module

''' <summary>削除・編集を取り消すための履歴(スナップショット方式)。</summary>
Public Class LedgerHistory
    Private ReadOnly _stack As New Stack(Of List(Of CommissionRecord))()

    Public ReadOnly Property CanUndo As Boolean
        Get
            Return _stack.Count > 0
        End Get
    End Property

    ''' <summary>変更前の状態を積む。</summary>
    Public Sub Push(records As List(Of CommissionRecord))
        _stack.Push(records.Select(Function(r) r.Clone()).ToList())
        If _stack.Count > 50 Then
            Dim keep = _stack.Take(50).Reverse().ToList()
            _stack.Clear()
            For Each item In keep
                _stack.Push(item)
            Next
        End If
    End Sub

    ''' <summary>直前の状態へ戻す。戻せない場合は Nothing。</summary>
    Public Function Undo() As List(Of CommissionRecord)
        If _stack.Count = 0 Then Return Nothing
        Return _stack.Pop()
    End Function
End Class
