Imports System.IO
Imports System.Windows.Forms
Imports System.Drawing

Public Class MainForm
    Inherits Form

    Private ReadOnly txtVideo As New TextBox()
    Private ReadOnly cmbPreset As New ComboBox()
    Private ReadOnly numInterval As New NumericUpDown()
    Private ReadOnly lstItems As New ListBox()
    Private ReadOnly picPreview As New PictureBox()
    Private ReadOnly txtLog As New TextBox()
    Private ReadOnly lblFfmpeg As New Label()
    Private items As New List(Of CheckItem)

    Public Sub New()
        Text = Edition.AppName & " v" & Edition.VersionText
        Width = 1080 : Height = 760
        StartPosition = FormStartPosition.CenterScreen

        Dim lblVideo As New Label With {.Text = "縦動画ファイル:", .Left = 16, .Top = 18, .Width = 110}
        txtVideo.SetBounds(126, 14, 700, 26)
        Dim btnBrowse As New Button With {.Text = "参照...", .Left = 836, .Top = 13, .Width = 100, .Height = 28}
        AddHandler btnBrowse.Click, AddressOf OnBrowse

        Dim lblPreset As New Label With {.Text = "プリセット:", .Left = 16, .Top = 54, .Width = 110}
        cmbPreset.SetBounds(126, 50, 260, 26)
        cmbPreset.DropDownStyle = ComboBoxStyle.DropDownList
        For Each p In SafeAreaPresets.AllPresets()
            cmbPreset.Items.Add(p.DisplayName)
        Next
        cmbPreset.SelectedIndex = 0

        Dim lblInterval As New Label With {.Text = "抽出間隔 (秒):", .Left = 406, .Top = 54, .Width = 110}
        numInterval.SetBounds(516, 50, 80, 26)
        numInterval.Minimum = 1 : numInterval.Maximum = 60 : numInterval.Value = 5

        Dim btnRun As New Button With {.Text = "フレーム抽出 + セーフエリア重ねプレビュー作成", .Left = 616, .Top = 48, .Width = 320, .Height = 30}
        AddHandler btnRun.Click, AddressOf OnRun

        lblFfmpeg.SetBounds(16, 88, 1020, 22)

        Dim lblList As New Label With {.Text = "点検時刻リスト (クリックでプレビュー表示):", .Left = 16, .Top = 116, .Width = 400}
        lstItems.SetBounds(16, 140, 380, 420)
        AddHandler lstItems.SelectedIndexChanged, AddressOf OnSelectItem

        Dim lblPrev As New Label With {.Text = "プレビュー (赤い領域 = 各サービスのUIで隠れる目安):", .Left = 412, .Top = 116, .Width = 500}
        picPreview.SetBounds(412, 140, 340, 560)
        picPreview.SizeMode = PictureBoxSizeMode.Zoom
        picPreview.BorderStyle = BorderStyle.FixedSingle

        txtLog.SetBounds(16, 576, 380, 124)
        txtLog.Multiline = True : txtLog.ScrollBars = ScrollBars.Vertical : txtLog.ReadOnly = True

        Dim note As New Label With {.Text = "判定は候補の提示までです。字幕や顔が隠れるかの最終判断はプレビューを目視で確認してください。",
                             .Left = 412, .Top = 706, .Width = 640, .Height = 22}

        Controls.AddRange({lblVideo, txtVideo, btnBrowse, lblPreset, cmbPreset, lblInterval,
                           numInterval, btnRun, lblFfmpeg, lblList, lstItems, lblPrev, picPreview, txtLog, note})
        RefreshFfmpegLabel()
    End Sub

    Private Sub RefreshFfmpegLabel()
        If FfmpegLocator.IsAvailable Then
            lblFfmpeg.Text = "ffmpeg 検出済み: " & FfmpegLocator.FfmpegPath
            lblFfmpeg.ForeColor = Color.DarkGreen
        Else
            lblFfmpeg.Text = "ffmpeg 未検出 (同梱していません。winget install Gyan.FFmpeg で導入してください)"
            lblFfmpeg.ForeColor = Color.DarkRed
        End If
    End Sub

    Private Sub OnBrowse(sender As Object, e As EventArgs)
        Using dlg As New OpenFileDialog With {.Filter = "動画ファイル|*.mp4;*.mov;*.mkv;*.webm|すべてのファイル|*.*"}
            If dlg.ShowDialog() = DialogResult.OK Then txtVideo.Text = dlg.FileName
        End Using
    End Sub

    Private Function SelectedPreset() As SafeAreaPreset
        Return SafeAreaPresets.AllPresets()(Math.Max(0, cmbPreset.SelectedIndex))
    End Function

    Private Sub Log(msg As String)
        txtLog.AppendText(msg & vbCrLf)
    End Sub

    Private Sub OnRun(sender As Object, e As EventArgs)
        Try
            If Not FfmpegLocator.IsAvailable Then
                MessageBox.Show(FfmpegLocator.GuidanceText(), "ffmpeg未検出", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Log(FfmpegLocator.GuidanceText())
                Return
            End If
            Dim video = txtVideo.Text.Trim()
            If video = "" OrElse Not File.Exists(video) Then
                MessageBox.Show("動画ファイルを選んでください。", "入力不足", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Return
            End If
            Dim info = FrameExtractor.Probe(video)
            Log(String.Format("解像度 {0}x{1} / 長さ {2:0.0} 秒", info.Width, info.Height, info.DurationSec))
            Dim preset = SelectedPreset()
            Dim outDir = Path.Combine(Path.GetDirectoryName(video),
                                      Path.GetFileNameWithoutExtension(video) & "_safearea")
            Directory.CreateDirectory(outDir)
            items = New List(Of CheckItem)
            lstItems.Items.Clear()
            For Each t In TimestampSampler.SampleTimestamps(info.DurationSec, CDbl(numInterval.Value))
                Dim framePng = Path.Combine(outDir, String.Format("frame_{0:0000}s.png", CInt(t * 10)))
                Dim previewPng = Path.Combine(outDir, String.Format("preview_{0:0000}s.png", CInt(t * 10)))
                Dim ok = FrameExtractor.ExtractFrame(video, t, framePng)
                Dim status = "抽出失敗"
                If ok AndAlso OverlayRenderer.RenderOverlay(framePng, preset, previewPng) Then
                    status = "要目視確認 (字幕・顔が赤い領域にかかっていないか見てください)"
                End If
                Dim item As New CheckItem With {.VideoPath = video, .TimestampSec = t,
                    .FramePng = framePng, .PreviewPng = previewPng, .Status = status}
                items.Add(item)
                lstItems.Items.Add(item.DisplayText)
                Log(item.DisplayText)
            Next
            Log("出力先: " & outDir)
            If lstItems.Items.Count > 0 Then lstItems.SelectedIndex = 0
        Catch ex As Exception
            Log("エラー: " & ex.Message)
            MessageBox.Show(ex.Message, "エラー", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub OnSelectItem(sender As Object, e As EventArgs)
        Dim idx = lstItems.SelectedIndex
        If idx < 0 OrElse idx >= items.Count Then Return
        Dim p = items(idx).PreviewPng
        If File.Exists(p) Then
            Using img = Image.FromFile(p)
                picPreview.Image = New Bitmap(img)
            End Using
        End If
    End Sub

    ''' <summary>スクリーンショット用ダミーデータ。</summary>
    Public Sub LoadDemoData()
        txtVideo.Text = "C:\Videos\sample_short_1080x1920.mp4"
        lblFfmpeg.Text = "ffmpeg 検出済み: C:\ffmpeg\bin\ffmpeg.exe"
        lblFfmpeg.ForeColor = Color.DarkGreen
        items = New List(Of CheckItem)
        lstItems.Items.Clear()
        Dim demoTimes = {5.0, 10.0, 15.0, 20.0, 25.0}
        For Each t In demoTimes
            Dim item As New CheckItem With {.VideoPath = txtVideo.Text, .TimestampSec = t,
                .Status = "要目視確認 (字幕・顔が赤い領域にかかっていないか見てください)"}
            items.Add(item)
            lstItems.Items.Add(item.DisplayText)
        Next
        Dim demoPng = Path.Combine(Path.GetTempPath(), "tate_demo_preview.png")
        OverlayRenderer.CreateDemoPreview(1080, 1920, SelectedPreset(), demoPng)
        Using img = Image.FromFile(demoPng)
            picPreview.Image = New Bitmap(img)
        End Using
        Log("解像度 1080x1920 / 長さ 32.0 秒")
        Log("プレビューを作成しました (ダミー表示)")
        lstItems.SelectedIndex = 2
    End Sub
End Class
