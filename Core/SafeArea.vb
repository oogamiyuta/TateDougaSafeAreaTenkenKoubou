Imports System.Drawing

''' <summary>セーフエリア (UIで隠れる領域) の定義。割合 (0.0-1.0) で持ち、実解像度へ換算する。</summary>
Public Class SafeZoneDef
    Public Property Name As String
    Public Property XRatio As Double
    Public Property YRatio As Double
    Public Property WRatio As Double
    Public Property HRatio As Double
    Public Property Note As String

    Public Function ToRect(width As Integer, height As Integer) As Rectangle
        Dim x = CInt(Math.Round(XRatio * width))
        Dim y = CInt(Math.Round(YRatio * height))
        Dim w = CInt(Math.Round(WRatio * width))
        Dim h = CInt(Math.Round(HRatio * height))
        If x < 0 Then x = 0
        If y < 0 Then y = 0
        If x + w > width Then w = width - x
        If y + h > height Then h = height - y
        Return New Rectangle(x, y, Math.Max(0, w), Math.Max(0, h))
    End Function
End Class

Public Class SafeAreaPreset
    Public Property Id As String
    Public Property DisplayName As String
    Public Property Zones As New List(Of SafeZoneDef)
End Class

Public Module SafeAreaPresets
    ''' <summary>プリセット一覧。無料版は YouTube Shorts のみ、Pro版は全プリセット使用可。</summary>
    Public Function AllPresets() As List(Of SafeAreaPreset)
        Dim list As New List(Of SafeAreaPreset)

        Dim shorts As New SafeAreaPreset With {.Id = "shorts", .DisplayName = "YouTube Shorts"}
        shorts.Zones.Add(New SafeZoneDef With {.Name = "上部タイトル領域", .XRatio = 0, .YRatio = 0, .WRatio = 1.0, .HRatio = 0.14, .Note = "チャンネル名・タイトル等が重なる"})
        shorts.Zones.Add(New SafeZoneDef With {.Name = "下部説明・字幕領域", .XRatio = 0, .YRatio = 0.78, .WRatio = 0.86, .HRatio = 0.22, .Note = "説明文・キャプションが重なる"})
        shorts.Zones.Add(New SafeZoneDef With {.Name = "右側アクションボタン列", .XRatio = 0.86, .YRatio = 0.45, .WRatio = 0.14, .HRatio = 0.4, .Note = "いいね・コメント・共有ボタンが重なる"})
        list.Add(shorts)

        Dim tiktok As New SafeAreaPreset With {.Id = "tiktok", .DisplayName = "TikTok"}
        tiktok.Zones.Add(New SafeZoneDef With {.Name = "上部タイトル領域", .XRatio = 0, .YRatio = 0, .WRatio = 1.0, .HRatio = 0.12, .Note = "検索・ライブ等が重なる"})
        tiktok.Zones.Add(New SafeZoneDef With {.Name = "下部説明・字幕領域", .XRatio = 0, .YRatio = 0.76, .WRatio = 0.84, .HRatio = 0.24, .Note = "説明文・音楽情報が重なる"})
        tiktok.Zones.Add(New SafeZoneDef With {.Name = "右側アクションボタン列", .XRatio = 0.84, .YRatio = 0.42, .WRatio = 0.16, .HRatio = 0.43, .Note = "いいね・コメント・共有ボタンが重なる"})
        list.Add(tiktok)

        Dim reels As New SafeAreaPreset With {.Id = "reels", .DisplayName = "Instagram Reels"}
        reels.Zones.Add(New SafeZoneDef With {.Name = "上部タイトル領域", .XRatio = 0, .YRatio = 0, .WRatio = 1.0, .HRatio = 0.13, .Note = "Reels表示・アカウント名が重なる"})
        reels.Zones.Add(New SafeZoneDef With {.Name = "下部説明・字幕領域", .XRatio = 0, .YRatio = 0.77, .WRatio = 0.85, .HRatio = 0.23, .Note = "キャプション・音楽情報が重なる"})
        reels.Zones.Add(New SafeZoneDef With {.Name = "右側アクションボタン列", .XRatio = 0.85, .YRatio = 0.44, .WRatio = 0.15, .HRatio = 0.41, .Note = "いいね・コメント・共有ボタンが重なる"})
        list.Add(reels)

        Return list
    End Function

    Public Function FindPreset(id As String) As SafeAreaPreset
        For Each p In AllPresets()
            If p.Id = id Then Return p
        Next
        Return AllPresets()(0)
    End Function
End Module

Public Module TimestampSampler
    ''' <summary>動画の長さから点検時刻 (秒) の一覧を作る。開始直後と終了直前を除き、間隔ごとに等間隔で拾う。</summary>
    Public Function SampleTimestamps(durationSec As Double, intervalSec As Double) As List(Of Double)
        Dim result As New List(Of Double)
        If durationSec <= 0 OrElse intervalSec <= 0 Then Return result
        Dim t = intervalSec
        While t < durationSec - 0.5
            result.Add(Math.Round(t, 2))
            t += intervalSec
        End While
        If result.Count = 0 Then
            result.Add(Math.Round(durationSec / 2, 2))
        End If
        Return result
    End Function

    Public Function FormatTimestamp(sec As Double) As String
        Dim ts = TimeSpan.FromSeconds(sec)
        Return String.Format("{0:00}:{1:00}:{2:00.0}", CInt(ts.TotalHours), ts.Minutes, ts.Seconds + ts.Milliseconds / 1000.0)
    End Function
End Module
