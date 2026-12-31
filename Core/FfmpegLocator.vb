Imports System.IO

''' <summary>
''' ffmpeg / ffprobe の検出。本ソフトは ffmpeg を同梱しない。
''' アプリと同じフォルダ→PATH→代表的な導入先の順で、利用者が導入済みのものを探す。
''' </summary>
Public Module FfmpegLocator

    Public ReadOnly Property FfmpegPath As String
        Get
            Return FindTool("ffmpeg.exe")
        End Get
    End Property

    Public ReadOnly Property FfprobePath As String
        Get
            Return FindTool("ffprobe.exe")
        End Get
    End Property

    Public ReadOnly Property IsAvailable As Boolean
        Get
            Return FfmpegPath <> "" AndAlso FfprobePath <> ""
        End Get
    End Property

    Public Function FindTool(exeName As String) As String
        Dim appDir = AppContext.BaseDirectory
        Dim local = Path.Combine(appDir, exeName)
        If File.Exists(local) Then Return local

        Dim pathVar = Environment.GetEnvironmentVariable("PATH")
        If Not String.IsNullOrEmpty(pathVar) Then
            For Each dirPath In pathVar.Split(";"c)
                Dim d = dirPath.Trim().Trim(""""c)
                If d = "" Then Continue For
                Try
                    Dim candidate = Path.Combine(d, exeName)
                    If File.Exists(candidate) Then Return candidate
                Catch
                End Try
            Next
        End If

        ' 代表的な導入先 (winget の Gyan.FFmpeg、chocolatey)
        Dim commonDirs As String() = {
            "C:\ProgramData\chocolatey\bin",
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ffmpeg\bin"),
            "C:\ffmpeg\bin"
        }
        For Each d In commonDirs
            Try
                Dim candidate = Path.Combine(d, exeName)
                If File.Exists(candidate) Then Return candidate
            Catch
            End Try
        Next
        Try
            Dim wingetBase = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                                          "Microsoft\WinGet\Packages")
            If Directory.Exists(wingetBase) Then
                For Each pkg In Directory.GetDirectories(wingetBase, "Gyan.FFmpeg*")
                    For Each found In Directory.GetFiles(pkg, exeName, SearchOption.AllDirectories)
                        Return found
                    Next
                Next
            End If
        Catch
        End Try
        Return ""
    End Function

    ''' <summary>未導入時に画面へ出す案内文。</summary>
    Public Function GuidanceText() As String
        Return "ffmpeg / ffprobe が見つかりませんでした。" & vbLf &
               "本ソフトは ffmpeg を同梱していません。導入済みの ffmpeg を検出して使います。" & vbLf &
               "導入方法の例: コマンドプロンプトで winget install Gyan.FFmpeg を実行し、本ソフトを再起動してください。"
    End Function
End Module
