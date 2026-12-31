Imports System.Drawing
Imports System.IO
Imports System.Text

Public Module SelfTestRunner
    Private passed As Integer = 0
    Private failed As Integer = 0
    Private ReadOnly lines As New List(Of String)

    Private Sub Check(name As String, cond As Boolean, detail As String)
        If cond Then passed += 1 Else failed += 1
        lines.Add(String.Format("[{0}] {1} {2}", If(cond, "PASS", "FAIL"), name, detail))
    End Sub

    Public Function Run(outDir As String) As Integer
        Directory.CreateDirectory(outDir)
        Try
            TestSafeArea()
            TestSampler()
            TestArgBuilding()
            TestMissingFfmpeg()
            TestRealFfmpeg(outDir)
        Catch ex As Exception
            failed += 1
            lines.Add("[FAIL] selftest exception " & ex.ToString())
        End Try
        lines.Add(String.Format("TOTAL passed={0} failed={1}", passed, failed))
        File.WriteAllLines(Path.Combine(outDir, "selftest-report.txt"), lines, New UTF8Encoding(True))
        Console.WriteLine(String.Join(vbLf, lines))
        Return If(failed = 0, 0, 1)
    End Function

    Private Sub TestSafeArea()
        Dim shorts = SafeAreaPresets.FindPreset("shorts")
        Check("preset-shorts-zones", shorts.Zones.Count = 3, "zones=" & shorts.Zones.Count)
        Dim top = shorts.Zones(0).ToRect(1080, 1920)
        Check("rect-1080x1920-top", top.X = 0 AndAlso top.Y = 0 AndAlso top.Width = 1080 AndAlso top.Height = CInt(Math.Round(0.14 * 1920)),
              top.ToString())
        Dim bottom = shorts.Zones(1).ToRect(1080, 1920)
        Check("rect-1080x1920-bottom", bottom.Y = CInt(Math.Round(0.78 * 1920)) AndAlso bottom.Bottom <= 1920, bottom.ToString())
        Dim right = shorts.Zones(2).ToRect(1080, 1920)
        Check("rect-1080x1920-right", right.Right = 1080 AndAlso right.X = CInt(Math.Round(0.86 * 1080)), right.ToString())
        Dim small = shorts.Zones(1).ToRect(720, 1280)
        Check("rect-720x1280-in-bounds", small.Bottom <= 1280 AndAlso small.Right <= 720 AndAlso small.Width > 0 AndAlso small.Height > 0, small.ToString())
        Dim sq = shorts.Zones(2).ToRect(1080, 1080)
        Check("rect-1080x1080-in-bounds", sq.Right <= 1080 AndAlso sq.Bottom <= 1080, sq.ToString())
        Check("presets-count", SafeAreaPresets.AllPresets().Count = 3, "count=" & SafeAreaPresets.AllPresets().Count)
    End Sub

    Private Sub TestSampler()
        Dim list = TimestampSampler.SampleTimestamps(60, 5)
        Check("sampler-60-5", list.Count = 11 AndAlso list(0) = 5.0 AndAlso list(list.Count - 1) = 55.0, "count=" & list.Count)
        Dim short1 = TimestampSampler.SampleTimestamps(3, 5)
        Check("sampler-short-midpoint", short1.Count = 1 AndAlso short1(0) = 1.5, "count=" & short1.Count)
        Dim zero = TimestampSampler.SampleTimestamps(0, 5)
        Check("sampler-zero", zero.Count = 0, "")
        Check("format-ts", TimestampSampler.FormatTimestamp(65) = "00:01:05.0", TimestampSampler.FormatTimestamp(65))
    End Sub

    Private Sub TestArgBuilding()
        Dim args = FrameExtractor.BuildExtractArguments("C:\v\a b.mp4", 12.5, "C:\o\f.png")
        Check("args-ss", args.Contains("-ss 12.5"), args)
        Check("args-frames", args.Contains("-frames:v 1"), args)
        Check("args-quoted", args.Contains("""C:\v\a b.mp4""") AndAlso args.Contains("""C:\o\f.png"""), args)
        Dim probe = FrameExtractor.BuildProbeArguments("C:\v\a.mp4")
        Check("args-probe", probe.Contains("-show_entries") AndAlso probe.Contains("width,height"), probe)
    End Sub

    Private Sub TestMissingFfmpeg()
        Check("missing-tool-empty", FfmpegLocator.FindTool("nonexistent-tool-xyz.exe") = "", "")
        Dim g = FfmpegLocator.GuidanceText()
        Check("guidance-mentions-not-bundled", g.Contains("同梱していません") AndAlso g.Contains("winget"), g)
    End Sub

    Private Sub TestRealFfmpeg(outDir As String)
        If Not FfmpegLocator.IsAvailable Then
            lines.Add("[SKIP] real-ffmpeg (ffmpeg not installed on this machine)")
            Return
        End If
        Dim ffmpeg = FfmpegLocator.FfmpegPath
        Dim dummy = Path.Combine(outDir, "dummy_vertical.mp4")
        FrameExtractor.RunTool(ffmpeg, "-y -f lavfi -i testsrc2=size=1080x1920:rate=30:duration=3 -c:v libx264 -pix_fmt yuv420p " & FrameExtractor.Quote(dummy))
        Check("dummy-video-created", File.Exists(dummy) AndAlso New FileInfo(dummy).Length > 0, dummy)
        Dim info = FrameExtractor.Probe(dummy)
        Check("probe-size", info.Width = 1080 AndAlso info.Height = 1920, info.Width & "x" & info.Height)
        Check("probe-duration", info.DurationSec > 2.5 AndAlso info.DurationSec < 3.6, info.DurationSec.ToString("0.0"))
        Dim framePng = Path.Combine(outDir, "frame_1s.png")
        Dim okExtract = FrameExtractor.ExtractFrame(dummy, 1.0, framePng)
        Check("extract-frame", okExtract, framePng)
        Dim previewPng = Path.Combine(outDir, "preview_1s.png")
        Dim okOverlay = OverlayRenderer.RenderOverlay(framePng, SafeAreaPresets.FindPreset("shorts"), previewPng)
        Check("overlay-png", okOverlay AndAlso New FileInfo(previewPng).Length > 0, previewPng)
        Using bmp As New Bitmap(previewPng)
            Check("overlay-size", bmp.Width = 1080 AndAlso bmp.Height = 1920, bmp.Width & "x" & bmp.Height)
            ' 上部タイトル領域の内側ピクセルは赤みが強い (半透明の赤が重なっている) はず
            Using orig As New Bitmap(framePng)
                Dim px = bmp.GetPixel(540, 100)
                Dim opx = orig.GetPixel(540, 100)
                Check("overlay-tint", px.R > opx.R AndAlso px.B < opx.B,
                      "overlay R=" & px.R & " B=" & px.B & " / original R=" & opx.R & " B=" & opx.B)
            End Using
        End Using
        Dim demoPng = Path.Combine(outDir, "demo_preview.png")
        Check("demo-preview", OverlayRenderer.CreateDemoPreview(1080, 1920, SafeAreaPresets.FindPreset("shorts"), demoPng), demoPng)
    End Sub
End Module
