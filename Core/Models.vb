Public Class CheckItem
    Public Property VideoPath As String
    Public Property TimestampSec As Double
    Public Property FramePng As String
    Public Property PreviewPng As String
    Public Property Status As String
    Public ReadOnly Property DisplayText As String
        Get
            Return TimestampSampler.FormatTimestamp(TimestampSec) & "  " & Status
        End Get
    End Property
End Class
