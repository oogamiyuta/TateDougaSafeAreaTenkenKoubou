Imports System.Diagnostics
Imports System.Globalization
Imports System.IO

Public Class VideoInfo
    Public Property DurationSec As Double
    Public Property Width As Integer
    Public Property Height As Integer
End Class

Public Module FrameExtractor

    Public Function BuildProbeArguments(videoPath As String) As String
        Return "-v error -select_streams v:0 -show_entries stream=width,height:format=duration -of csv=p=0 " & Quote(videoPath)
    End Function

    Public Function BuildExtractArguments(videoPath As String, timestampSec As Double, outputPng As String) As String
        Return "-y -ss " & timestampSec.ToString("0.###", CultureInfo.InvariantCulture) &
               " -i " & Quote(videoPath) & " -frames:v 1 -q:v 2 " & Quote(outputPng)
    End Function

    Public Function Quote(p As String) As String
        Return """" & p.Replace("""", "") & """"
    End Function

    Public Function Probe(videoPath As String) As VideoInfo
        Dim info As New VideoInfo
        Dim ffprobe = FfmpegLocator.FfprobePath
        If ffprobe = "" Then Throw New InvalidOperationException(FfmpegLocator.GuidanceText())
        Dim output = RunTool(ffprobe, BuildProbeArguments(videoPath))
        ' csv: 1行目 width,height / 2行目 duration (順序が入れ替わる場合があるため数で判定)
        For Each line In output.Split({vbCrLf, vbLf}, StringSplitOptions.RemoveEmptyEntries)
            Dim parts = line.Trim().Split(","c)
            If parts.Length = 2 Then
                Dim w, h As Integer
                If Integer.TryParse(parts(0).Trim(), w) AndAlso Integer.TryParse(parts(1).Trim(), h) Then
                    info.Width = w : info.Height = h
                End If
            ElseIf parts.Length = 1 Then
                Dim d As Double
                If Double.TryParse(parts(0).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, d) Then
                    info.DurationSec = d
                End If
            End If
        Next
        Return info
    End Function

    Public Function ExtractFrame(videoPath As String, timestampSec As Double, outputPng As String) As Boolean
        Dim ffmpeg = FfmpegLocator.FfmpegPath
        If ffmpeg = "" Then Throw New InvalidOperationException(FfmpegLocator.GuidanceText())
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPng)))
        RunTool(ffmpeg, BuildExtractArguments(videoPath, timestampSec, outputPng))
        Return File.Exists(outputPng) AndAlso New FileInfo(outputPng).Length > 0
    End Function

    Public Function RunTool(exePath As String, arguments As String) As String
        Dim psi As New ProcessStartInfo With {
            .FileName = exePath, .Arguments = arguments,
            .UseShellExecute = False, .RedirectStandardOutput = True,
            .RedirectStandardError = True, .CreateNoWindow = True}
        Using p = Process.Start(psi)
            Dim stdoutTask = p.StandardOutput.ReadToEndAsync()
            Dim stderrTask = p.StandardError.ReadToEndAsync()
            p.WaitForExit()
            Dim stdout = stdoutTask.Result
            Dim stderr = stderrTask.Result
            If p.ExitCode <> 0 Then
                Throw New InvalidOperationException(Path.GetFileName(exePath) & " が失敗しました (終了コード " & p.ExitCode & "): " & stderr)
            End If
            Return stdout
        End Using
    End Function
End Module
