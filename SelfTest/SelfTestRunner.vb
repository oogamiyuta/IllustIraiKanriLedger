Imports System
Imports System.Collections.Generic
Imports System.IO
Imports System.Linq
Imports System.Text

''' <summary>自動検証(--selftest)。ダミーデータのみを使い、実データには触れない。</summary>
Public Module SelfTestRunner
    Private _passed As Integer
    Private _failed As Integer
    Private ReadOnly _lines As New List(Of String)()

    Public Function Run(outputDir As String) As Integer
        _passed = 0
        _failed = 0
        _lines.Clear()
        Directory.CreateDirectory(outputDir)
        Dim today = New Date(2026, 12, 18)
        Dim demo = LedgerEngine.DemoData(today)

        Check("ダミーデータ5件", demo.Count = 5)
        Check("ダミーは全件検証OK",
              demo.All(Function(r) LedgerEngine.Validate(r).Count = 0))

        ' 納期順: C(-1日) → D(-6日は完了でも納期順では先) の確認
        Dim sorted = LedgerEngine.SortByDue(demo)
        Check("納期順の先頭は最も古い納期", sorted(0).ClientName = "サンプル依頼者D")
        Check("納期順は単調増加",
              sorted.Zip(sorted.Skip(1), Function(a, b) a.DueDate <= b.DueDate).All(Function(x) x))

        ' 検索
        Check("検索: 媒体Skebで2件", LedgerEngine.Search(demo, "Skeb").Count = 2)
        Check("検索: 依頼者名で1件", LedgerEngine.Search(demo, "依頼者C").Count = 1)
        Check("検索: 使用範囲で1件", LedgerEngine.Search(demo, "グッズ").Count = 1)
        Check("検索: 空文字は全件", LedgerEngine.Search(demo, "").Count = 5)
        Check("検索: 該当なしは0件", LedgerEngine.Search(demo, "存在しない語").Count = 0)
        Check("検索: 大文字小文字を区別しない", LedgerEngine.Search(demo, "skeb").Count = 2)

        ' 検証エラー
        Dim bad As New CommissionRecord With {.ClientName = "", .Platform = "",
            .Amount = -100, .RevisionCount = -1, .Status = "不明",
            .OrderDate = today, .DueDate = today.AddDays(-1)}
        Dim errors = LedgerEngine.Validate(bad)
        Check("検証: 空欄・負数・不正ステータス・納期逆転を検出", errors.Count >= 5)

        ' 残り日数表示
        Dim overdue = demo.First(Function(r) r.ClientName = "サンプル依頼者C")
        Check("残り表示: 1日超過", LedgerEngine.DueLabel(overdue, today) = "1日超過")
        Dim dueToday = overdue.Clone()
        dueToday.DueDate = today
        Check("残り表示: 本日納期", LedgerEngine.DueLabel(dueToday, today) = "本日納期")
        Dim done = demo.First(Function(r) r.ClientName = "サンプル依頼者D")
        Check("残り表示: 完了は納品済み", LedgerEngine.DueLabel(done, today) = "納品済み")
        Check("未納品件数は4件", LedgerEngine.UndeliveredCount(demo) = 4)

        ' JSON保存・読み戻し(テンポラリのみ)
        Dim tmpPath = Path.Combine(outputDir, "selftest-ledger.json")
        LedgerStore.Save(tmpPath, demo)
        Dim loaded = LedgerStore.Load(tmpPath)
        Check("JSON往復: 件数一致", loaded.Count = demo.Count)
        Check("JSON往復: 日本語・金額一致",
              loaded.Any(Function(r) r.ClientName = "サンプル依頼者C" AndAlso r.Amount = 25000))
        Check("JSON往復: 日付一致",
              loaded.Any(Function(r) r.ClientName = "サンプル依頼者A" AndAlso
                                     r.DueDate.Date = today.AddDays(2)))
        Check("存在しないファイルは空一覧",
              LedgerStore.Load(Path.Combine(outputDir, "no-such.json")).Count = 0)

        ' 元に戻す(削除の取り消し)
        Dim history As New LedgerHistory()
        Dim work = demo.Select(Function(r) r.Clone()).ToList()
        history.Push(work)
        work.RemoveAt(0)
        Dim restored = history.Undo()
        Check("元に戻す: 削除前へ復元", restored IsNot Nothing AndAlso restored.Count = 5)
        Check("元に戻す: 履歴なしはNothing", history.Undo() Is Nothing)

        ' 自社広告バナーの検証(無料版のみ)
        Dim ads = HouseAds.CommonItems()
        ads.Insert(0, New HouseAdItem("有料版の案内(1,980円)", "https://yuta-vtuber.booth.pm/"))
        Check("広告項目の検証OK", HouseAds.Validate(ads).Count = 0)
        Check("広告URLがhttpsでないと検出",
              HouseAds.Validate(New List(Of HouseAdItem) From {
                  New HouseAdItem("x", "http://example.com/")}).Count = 1)

        Dim report = "selftest " & _passed.ToString() & "/" &
                     (_passed + _failed).ToString() & " passed" & vbLf &
                     String.Join(vbLf, _lines) & vbLf
        File.WriteAllText(Path.Combine(outputDir, "selftest-report.txt"),
                          report, New UTF8Encoding(False))
        Console.WriteLine(report)
        Return If(_failed = 0, 0, 1)
    End Function

    Private Sub Check(name As String, ok As Boolean)
        If ok Then
            _passed += 1
            _lines.Add("PASS: " & name)
        Else
            _failed += 1
            _lines.Add("FAIL: " & name)
        End If
    End Sub
End Module
