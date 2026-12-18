Imports System
Imports System.Collections.Generic
Imports System.Drawing
Imports System.Linq
Imports System.Windows.Forms

''' <summary>無料版メイン画面: 依頼登録・一覧(納期順)・検索。</summary>
Public Class MainForm
    Inherits Form

    Private _records As New List(Of CommissionRecord)()
    Private ReadOnly _history As New LedgerHistory()
    Private _editingId As String = Nothing
    Private _demoMode As Boolean = False

    Private ReadOnly _grid As New DataGridView()
    Private ReadOnly _searchBox As New TextBox()
    Private ReadOnly _statusLabel As New Label()
    Private ReadOnly _clientBox As New TextBox()
    Private ReadOnly _platformBox As New ComboBox()
    Private ReadOnly _amountBox As New NumericUpDown()
    Private ReadOnly _orderPicker As New DateTimePicker()
    Private ReadOnly _duePicker As New DateTimePicker()
    Private ReadOnly _statusBox As New ComboBox()
    Private ReadOnly _revisionBox As New NumericUpDown()
    Private ReadOnly _usageBox As New TextBox()
    Private ReadOnly _memoBox As New TextBox()
    Private ReadOnly _paidCheck As New CheckBox()
    Private ReadOnly _undoButton As New Button()

    Public Sub New()
        Text = Edition.AppName & " v" & Edition.VersionText
        Width = 1300
        Height = 720
        MinimumSize = New Size(960, 560)
        StartPosition = FormStartPosition.CenterScreen
        Font = New Font("Yu Gothic UI", 10.0F)
        BuildLayout()
        Try
            _records = LedgerStore.Load(LedgerStore.DefaultPath())
        Catch ex As Exception
            MessageBox.Show("台帳データの読み込みに失敗しました。" & vbLf & ex.Message,
                            "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
            _records = New List(Of CommissionRecord)()
        End Try
        RefreshGrid()
        AddHandler Shown, Sub(s2, e2) BeginInvoke(Sub() OnSelectionChanged(Nothing, EventArgs.Empty))
    End Sub

    ''' <summary>商品画像用: ダミーデータを表示する(実データは読み書きしない)。</summary>
    Public Sub LoadDemoData()
        _demoMode = True
        _records = LedgerEngine.DemoData(Date.Today)
        Text = Edition.AppName & " v" & Edition.VersionText & "(サンプル表示)"
        RefreshGrid()
    End Sub

    Private Sub BuildLayout()
        Dim topPanel As New Panel With {.Dock = DockStyle.Top, .Height = 44, .Padding = New Padding(8)}
        Dim searchLabel As New Label With {.Text = "検索:", .AutoSize = True,
            .Location = New Point(8, 12)}
        _searchBox.Location = New Point(56, 8)
        _searchBox.Width = 280
        AddHandler _searchBox.TextChanged, Sub(s, e) RefreshGrid()
        Dim hint As New Label With {
            .Text = "依頼者名・媒体・使用範囲・納品ファイルメモで検索できます。一覧は納期順です。",
            .AutoSize = True, .Location = New Point(348, 12),
            .ForeColor = Color.FromArgb(90, 90, 90)}
        topPanel.Controls.Add(searchLabel)
        topPanel.Controls.Add(_searchBox)
        topPanel.Controls.Add(hint)

        _grid.Dock = DockStyle.Fill
        _grid.ReadOnly = True
        _grid.AllowUserToAddRows = False
        _grid.AllowUserToDeleteRows = False
        _grid.MultiSelect = False
        _grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        _grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
        _grid.RowHeadersVisible = False
        _grid.Font = New Font("Yu Gothic UI", 9.0F)
        For Each col In {"依頼者名", "媒体", "金額", "受注日", "納期", "残り", "進捗", "修正", "入金", "使用範囲", "納品ファイルメモ"}
            _grid.Columns.Add(col, col)
        Next
        Dim weights = {155, 110, 80, 95, 95, 80, 90, 55, 55, 130, 140}
        For i = 0 To weights.Length - 1
            _grid.Columns(i).FillWeight = weights(i)
        Next
        AddHandler _grid.SelectionChanged, AddressOf OnSelectionChanged
        AddHandler _grid.CellFormatting, AddressOf OnCellFormatting

        Dim side As New Panel With {.Dock = DockStyle.Right, .Width = 312,
            .Padding = New Padding(10), .AutoScroll = True}
        Dim y As Integer = 10
        AddField(side, "依頼者名", _clientBox, y) : y += 48
        _platformBox.DropDownStyle = ComboBoxStyle.DropDown
        _platformBox.Items.AddRange(CommissionCatalog.Platforms)
        AddField(side, "媒体", _platformBox, y) : y += 48
        _amountBox.Maximum = 100000000
        _amountBox.Increment = 500
        AddField(side, "金額(円)", _amountBox, y) : y += 48
        _orderPicker.Format = DateTimePickerFormat.Short
        AddField(side, "受注日", _orderPicker, y) : y += 48
        _duePicker.Format = DateTimePickerFormat.Short
        _duePicker.Value = Date.Today.AddDays(14)
        AddField(side, "納期", _duePicker, y) : y += 48
        _statusBox.DropDownStyle = ComboBoxStyle.DropDown
        _statusBox.Items.AddRange(CommissionCatalog.Statuses)
        _statusBox.Text = "受注"
        AddField(side, "進捗ステータス", _statusBox, y) : y += 48
        _revisionBox.Maximum = 999
        AddField(side, "修正回数", _revisionBox, y) : y += 48
        AddField(side, "使用範囲", _usageBox, y) : y += 48
        AddField(side, "納品ファイルメモ", _memoBox, y) : y += 48
        _paidCheck.Text = "入金済み"
        _paidCheck.Location = New Point(10, y)
        _paidCheck.AutoSize = True
        side.Controls.Add(_paidCheck)
        y += 36

        Dim saveButton As New Button With {.Text = "登録 / 更新", .Location = New Point(10, y),
            .Width = 138, .Height = 36}
        AddHandler saveButton.Click, AddressOf OnSave
        Dim newButton As New Button With {.Text = "新規入力", .Location = New Point(156, y),
            .Width = 138, .Height = 36}
        AddHandler newButton.Click, Sub(s, e) ClearInput()
        side.Controls.Add(saveButton)
        side.Controls.Add(newButton)
        y += 46
        Dim deleteButton As New Button With {.Text = "選択行を削除", .Location = New Point(10, y),
            .Width = 138, .Height = 36}
        AddHandler deleteButton.Click, AddressOf OnDelete
        _undoButton.Text = "元に戻す"
        _undoButton.Location = New Point(156, y)
        _undoButton.Width = 138
        _undoButton.Height = 36
        _undoButton.Enabled = False
        AddHandler _undoButton.Click, AddressOf OnUndo
        side.Controls.Add(deleteButton)
        side.Controls.Add(_undoButton)
        y += 52
        Dim note As New Label With {
            .Text = "有料版では媒体別手数料計算・未入金/未納品集計・納期警告・月別集計・レポート出力・バックアップが使えます。" &
                    vbLf & "データはこのPC内にのみ保存され、外部送信は行いません。",
            .Location = New Point(10, y), .Width = 300, .Height = 90,
            .ForeColor = Color.FromArgb(90, 90, 90)}
        side.Controls.Add(note)

        _statusLabel.Dock = DockStyle.Bottom
        _statusLabel.Height = 26
        _statusLabel.Padding = New Padding(8, 4, 8, 4)
        _statusLabel.BackColor = Color.FromArgb(240, 243, 247)

        ' 自社広告バナー(無料版のみ)。有料版の案内を先頭に入れる。
        Dim ads = HouseAds.CommonItems()
        ads.Insert(0, New HouseAdItem(
            "イラスト依頼管理台帳 有料版 手数料計算・未入金集計・納期警告・レポート出力(1,980円) BOOTHで見る",
            "https://yuta-vtuber.booth.pm/"))
        Dim banner As New HouseAdBanner(ads)

        Controls.Add(_grid)
        Controls.Add(side)
        Controls.Add(topPanel)
        Controls.Add(_statusLabel)
        Controls.Add(banner)
    End Sub

    Private Sub AddField(parent As Panel, caption As String, control As Control, y As Integer)
        Dim label As New Label With {.Text = caption, .Location = New Point(10, y),
            .AutoSize = True}
        control.Location = New Point(10, y + 22)
        control.Width = 282
        parent.Controls.Add(label)
        parent.Controls.Add(control)
    End Sub

    Private Sub RefreshGrid()
        Dim selectedId = SelectedRecord()?.Id
        Dim rows = LedgerEngine.Search(_records, _searchBox.Text)
        _grid.Rows.Clear()
        For Each r In rows
            Dim idx = _grid.Rows.Add(r.ClientName, r.Platform,
                r.Amount.ToString("#,0") & "円",
                r.OrderDate.ToString("yyyy/MM/dd"), r.DueDate.ToString("yyyy/MM/dd"),
                LedgerEngine.DueLabel(r, Date.Today), r.Status,
                r.RevisionCount.ToString() & "回",
                If(r.IsPaid, "済", "未"), r.UsageScope, r.DeliveryMemo)
            _grid.Rows(idx).Tag = r.Id
            If r.Id = selectedId Then _grid.Rows(idx).Selected = True
        Next
        _statusLabel.Text = "全" & _records.Count.ToString() & "件 / 表示" & rows.Count.ToString() &
            "件 / 未納品" & LedgerEngine.UndeliveredCount(_records).ToString() & "件" &
            If(_demoMode, " / サンプル表示中(保存されません)", "")
        _undoButton.Enabled = _history.CanUndo
    End Sub

    Private Function SelectedRecord() As CommissionRecord
        If _grid.CurrentRow Is Nothing Then Return Nothing
        Dim id = TryCast(_grid.CurrentRow.Tag, String)
        If id Is Nothing Then Return Nothing
        Return _records.FirstOrDefault(Function(r) r.Id = id)
    End Function

    Private Sub OnSelectionChanged(sender As Object, e As EventArgs)
        Dim r = SelectedRecord()
        If r Is Nothing Then Return
        _editingId = r.Id
        _clientBox.Text = r.ClientName
        _platformBox.Text = r.Platform
        _amountBox.Value = Math.Min(_amountBox.Maximum, Math.Max(0, r.Amount))
        _orderPicker.Value = r.OrderDate
        _duePicker.Value = r.DueDate
        _statusBox.Text = r.Status
        _revisionBox.Value = Math.Min(_revisionBox.Maximum, Math.Max(0, r.RevisionCount))
        _usageBox.Text = r.UsageScope
        _memoBox.Text = r.DeliveryMemo
        _paidCheck.Checked = r.IsPaid
    End Sub

    Private Sub OnCellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs)
        If e.ColumnIndex <> 5 OrElse e.RowIndex < 0 Then Return
        Dim text = TryCast(e.Value, String)
        If text IsNot Nothing AndAlso text.Contains("超過") Then
            e.CellStyle.ForeColor = Color.FromArgb(192, 0, 0)
            e.CellStyle.Font = New Font(_grid.Font, FontStyle.Bold)
        ElseIf text = "本日納期" Then
            e.CellStyle.ForeColor = Color.FromArgb(200, 100, 0)
            e.CellStyle.Font = New Font(_grid.Font, FontStyle.Bold)
        End If
    End Sub

    Private Sub ClearInput()
        _editingId = Nothing
        _clientBox.Clear()
        _platformBox.Text = ""
        _amountBox.Value = 0
        _orderPicker.Value = Date.Today
        _duePicker.Value = Date.Today.AddDays(14)
        _statusBox.Text = "受注"
        _revisionBox.Value = 0
        _usageBox.Clear()
        _memoBox.Clear()
        _paidCheck.Checked = False
        _grid.ClearSelection()
    End Sub

    Private Sub OnSave(sender As Object, e As EventArgs)
        Dim record As New CommissionRecord With {
            .Id = If(_editingId, Guid.NewGuid().ToString("N")),
            .ClientName = _clientBox.Text.Trim(),
            .Platform = _platformBox.Text.Trim(),
            .Amount = CInt(_amountBox.Value),
            .OrderDate = _orderPicker.Value.Date,
            .DueDate = _duePicker.Value.Date,
            .Status = If(String.IsNullOrWhiteSpace(_statusBox.Text), "受注", _statusBox.Text.Trim()),
            .RevisionCount = CInt(_revisionBox.Value),
            .UsageScope = _usageBox.Text.Trim(),
            .DeliveryMemo = _memoBox.Text.Trim(),
            .IsPaid = _paidCheck.Checked}
        Dim errors = LedgerEngine.Validate(record)
        If errors.Count > 0 Then
            MessageBox.Show(String.Join(vbLf, errors), "入力確認",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        _history.Push(_records)
        Dim existing = _records.FirstOrDefault(Function(r) r.Id = record.Id)
        If existing Is Nothing Then
            _records.Add(record)
        Else
            _records(_records.IndexOf(existing)) = record
        End If
        _editingId = record.Id
        Persist()
        RefreshGrid()
    End Sub

    Private Sub OnDelete(sender As Object, e As EventArgs)
        Dim r = SelectedRecord()
        If r Is Nothing Then
            MessageBox.Show("削除する行を選択してください。", "確認",
                            MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        ' 削除前プレビュー(内容を見せてから確認する)。
        Dim preview = "次の依頼を削除します。よろしいですか?" & vbLf & vbLf &
            "依頼者名: " & r.ClientName & vbLf &
            "媒体: " & r.Platform & " / 金額: " & r.Amount.ToString("#,0") & "円" & vbLf &
            "納期: " & r.DueDate.ToString("yyyy/MM/dd") & " / 進捗: " & r.Status & vbLf &
            "削除後は「元に戻す」で取り消せます。"
        If MessageBox.Show(preview, "削除の確認", MessageBoxButtons.OKCancel,
                           MessageBoxIcon.Warning) <> DialogResult.OK Then Return
        _history.Push(_records)
        _records.Remove(r)
        _editingId = Nothing
        Persist()
        RefreshGrid()
    End Sub

    Private Sub OnUndo(sender As Object, e As EventArgs)
        Dim previous = _history.Undo()
        If previous Is Nothing Then Return
        _records = previous
        _editingId = Nothing
        Persist()
        RefreshGrid()
    End Sub

    Private Sub Persist()
        If _demoMode Then Return
        Try
            LedgerStore.Save(LedgerStore.DefaultPath(), _records)
        Catch ex As Exception
            MessageBox.Show("保存に失敗しました。" & vbLf & ex.Message, "エラー",
                            MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub
End Class
