Imports System.Drawing
Imports System.Drawing.Imaging
Imports System.IO

''' <summary>抽出フレームへセーフエリア (UIで隠れる領域) を半透明で重ねたプレビュー画像を作る。</summary>
Public Module OverlayRenderer

    Public Function RenderOverlay(sourcePng As String, preset As SafeAreaPreset, outputPng As String) As Boolean
        Using src = Image.FromFile(sourcePng)
            Using bmp As New Bitmap(src.Width, src.Height)
                Using g = Graphics.FromImage(bmp)
                    g.DrawImage(src, 0, 0, src.Width, src.Height)
                    DrawZones(g, src.Width, src.Height, preset)
                End Using
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPng)))
                bmp.Save(outputPng, ImageFormat.Png)
            End Using
        End Using
        Return File.Exists(outputPng)
    End Function

    Public Sub DrawZones(g As Graphics, width As Integer, height As Integer, preset As SafeAreaPreset)
        Using fill As New SolidBrush(Color.FromArgb(110, 255, 40, 40))
            Using pen As New Pen(Color.FromArgb(230, 255, 60, 60), Math.Max(3, width \ 240))
                Using textBrush As New SolidBrush(Color.White)
                    Using backBrush As New SolidBrush(Color.FromArgb(200, 160, 0, 0))
                        Using font As New Font("Yu Gothic UI", Math.Max(14, width \ 36), FontStyle.Bold)
                            For Each z In preset.Zones
                                Dim r = z.ToRect(width, height)
                                g.FillRectangle(fill, r)
                                g.DrawRectangle(pen, r)
                                Dim label = z.Name
                                Dim size = g.MeasureString(label, font)
                                Dim lx = Math.Max(r.X + 6, Math.Min(r.X + 6, width - CInt(size.Width) - 14))
                                Dim ly = r.Y + 6
                                If ly + size.Height > height Then ly = height - CInt(size.Height) - 8
                                g.FillRectangle(backBrush, lx - 4, ly - 2, size.Width + 8, size.Height + 4)
                                g.DrawString(label, font, textBrush, lx, ly)
                            Next
                        End Using
                    End Using
                End Using
            End Using
        End Using
    End Sub

    ''' <summary>スクリーンショット用のデモプレビュー (グラデーション + 人物シルエット風の楕円 + 字幕帯) を描く。</summary>
    Public Function CreateDemoPreview(width As Integer, height As Integer, preset As SafeAreaPreset, outputPng As String) As Boolean
        Using bmp As New Bitmap(width, height)
            Using g = Graphics.FromImage(bmp)
                Using bg As New Drawing2D.LinearGradientBrush(New Rectangle(0, 0, width, height),
                        Color.FromArgb(70, 130, 200), Color.FromArgb(240, 210, 160), 90.0F)
                    g.FillRectangle(bg, 0, 0, width, height)
                End Using
                Using face As New SolidBrush(Color.FromArgb(255, 225, 190))
                    g.FillEllipse(face, width \ 2 - 130, height \ 3 - 160, 260, 320)
                End Using
                Using body As New SolidBrush(Color.FromArgb(60, 90, 160))
                    g.FillEllipse(body, width \ 2 - 220, height \ 3 + 120, 440, 520)
                End Using
                Using subBack As New SolidBrush(Color.FromArgb(200, 0, 0, 0))
                    Using subFont As New Font("Yu Gothic UI", 44, FontStyle.Bold)
                        Using subBrush As New SolidBrush(Color.White)
                            Dim text = "サンプルの字幕テキストです"
                            Dim size = g.MeasureString(text, subFont)
                            Dim sx = (width - size.Width) / 2
                            Dim sy = height * 0.84F
                            g.FillRectangle(subBack, sx - 16, sy - 8, size.Width + 32, size.Height + 16)
                            g.DrawString(text, subFont, subBrush, sx, sy)
                        End Using
                    End Using
                End Using
                DrawZones(g, width, height, preset)
            End Using
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPng)))
            bmp.Save(outputPng, ImageFormat.Png)
        End Using
        Return File.Exists(outputPng)
    End Function
End Module
