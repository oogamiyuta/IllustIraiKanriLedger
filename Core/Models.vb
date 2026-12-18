Imports System

''' <summary>イラスト依頼1件分の記録。金額・依頼者情報はローカル保存のみ。</summary>
Public Class CommissionRecord
    Public Property Id As String = Guid.NewGuid().ToString("N")
    ''' <summary>依頼者名(表示名)。</summary>
    Public Property ClientName As String = ""
    ''' <summary>媒体(Skeb / pixivリクエスト / ココナラ / 直接依頼 など)。</summary>
    Public Property Platform As String = ""
    ''' <summary>依頼金額(円)。</summary>
    Public Property Amount As Integer
    ''' <summary>受注日。</summary>
    Public Property OrderDate As Date = Date.Today
    ''' <summary>納期。</summary>
    Public Property DueDate As Date = Date.Today.AddDays(14)
    ''' <summary>進捗ステータス。</summary>
    Public Property Status As String = "受注"
    ''' <summary>修正回数。</summary>
    Public Property RevisionCount As Integer
    ''' <summary>使用範囲(商用可否・用途など)。</summary>
    Public Property UsageScope As String = ""
    ''' <summary>納品ファイルメモ(ファイル名・形式など)。</summary>
    Public Property DeliveryMemo As String = ""
    ''' <summary>入金済みかどうか。</summary>
    Public Property IsPaid As Boolean

    Public Function Clone() As CommissionRecord
        Return New CommissionRecord With {
            .Id = Id, .ClientName = ClientName, .Platform = Platform,
            .Amount = Amount, .OrderDate = OrderDate, .DueDate = DueDate,
            .Status = Status, .RevisionCount = RevisionCount,
            .UsageScope = UsageScope, .DeliveryMemo = DeliveryMemo,
            .IsPaid = IsPaid}
    End Function
End Class

Public Module CommissionCatalog
    Public ReadOnly Statuses As String() = {
        "見積もり中", "受注", "ラフ提出", "清書中", "修正対応", "納品済み", "完了", "キャンセル"}

    Public ReadOnly Platforms As String() = {
        "Skeb", "pixivリクエスト", "ココナラ", "直接依頼", "その他"}

    ''' <summary>納品が終わっているステータスかどうか。</summary>
    Public Function IsDelivered(status As String) As Boolean
        Return status = "納品済み" OrElse status = "完了"
    End Function

    Public Function IsCancelled(status As String) As Boolean
        Return status = "キャンセル"
    End Function
End Module
