''' <summary>
''' Week 15 - Final Examinations. Same design as Week9Form (header, centered rounded score card, bottom navigation),
''' but the card shows TWO scores: the raw examination score and the final score after the incentive.
''' </summary>
Public Class Week15Form
    Inherits Form

    Private bodyPanel As Panel
    Private scoreCard As Panel

    Private Const CardWidth As Integer = 720
    Private Const CardHeight As Integer = 360
    Private Const DividerY As Integer = 244

    Private ReadOnly accentPurple As Color = Color.FromArgb(138, 100, 255)
    Private ReadOnly accentText As Color = Color.FromArgb(90, 70, 190)
    Private ReadOnly rawFill As Color = Color.FromArgb(248, 248, 250)
    Private ReadOnly finalFill As Color = Color.FromArgb(243, 240, 255)

    Public Sub New()
        Me.Text = "Week 15 " & ChrW(8212) & " Final Examinations " & ChrW(8212) & " Object-Oriented Programming in Visual Basic .NET"
        Me.Size = New Size(1200, 800)
        Me.MinimumSize = New Size(900, 600)
        Me.StartPosition = FormStartPosition.CenterParent
        Me.BackColor = Color.White

        BuildHeader()
        BuildBody()
        BuildBottomNav()
    End Sub

    ' ==================================================
    ' FORM INITIALIZATION
    ' ==================================================
    Private Sub BuildHeader()
        Dim headerPanel As New Panel() With {
            .Dock = DockStyle.Top,
            .Height = 100,
            .BackColor = Color.White,
            .Padding = New Padding(24, 16, 24, 0)
        }
        Me.Controls.Add(headerPanel)

        Dim weekBadge As New Label() With {
            .Text = "Week 15 " & ChrW(8212) & " Final Examinations",
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(60, 60, 60),
            .BackColor = Color.FromArgb(238, 238, 242),
            .AutoSize = True,
            .Padding = New Padding(10, 4, 10, 4),
            .Location = New Point(24, 12)
        }
        headerPanel.Controls.Add(weekBadge)
        AddHandler weekBadge.Resize, Sub(s, ev) ApplyRoundedCorners(weekBadge, 10)

        Dim titleLbl As New Label() With {
            .Text = "Final Examination Results",
            .Font = New Font("Segoe UI", 18.0F, FontStyle.Bold),
            .ForeColor = Color.Black,
            .AutoSize = True,
            .Location = New Point(24, weekBadge.Bottom + 6)
        }
        headerPanel.Controls.Add(titleLbl)

        Dim bottomBorder As New Panel() With {
            .Dock = DockStyle.Bottom,
            .Height = 1,
            .BackColor = Color.FromArgb(230, 230, 230)
        }
        headerPanel.Controls.Add(bottomBorder)
    End Sub

    Private Sub BuildBody()
        bodyPanel = New Panel() With {
            .Dock = DockStyle.Fill,
            .BackColor = Color.White
        }
        Me.Controls.Add(bodyPanel)
        bodyPanel.BringToFront()

        ' One rounded card with a purple accent bar on top, holding both scores and the explanation.
        scoreCard = New Panel() With {
            .Size = New Size(CardWidth, CardHeight),
            .BackColor = Color.White
        }
        bodyPanel.Controls.Add(scoreCard)
        AddHandler scoreCard.Paint, AddressOf ScoreCard_Paint

        BuildScoreBlock("RAW SCORE", "48/50", "Original examination result", 36, False)
        BuildScoreBlock("FINAL SCORE", "50/50", "Perfect score " & ChrW(8212) & " final result", 372, True)

        scoreCard.Controls.Add(New Label() With {
            .Text = "ADDITIONAL INFORMATION",
            .AutoSize = False,
            .Size = New Size(648, 20),
            .Location = New Point(36, DividerY + 14),
            .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold),
            .ForeColor = accentText,
            .TextAlign = ContentAlignment.MiddleCenter,
            .BackColor = Color.White
        })
        scoreCard.Controls.Add(New Label() With {
            .Text = "An additional incentive was awarded through my participation in university organizations, resulting in a perfect final examination score.",
            .AutoSize = False,
            .Size = New Size(600, 60),
            .Location = New Point(60, DividerY + 38),
            .Font = New Font("Segoe UI", 10.5F),
            .ForeColor = Color.FromArgb(70, 70, 80),
            .TextAlign = ContentAlignment.MiddleCenter,
            .BackColor = Color.White
        })

        Dim positionCard As Action = Sub()
                                         scoreCard.Location = New Point(
                                             Math.Max(0, (bodyPanel.ClientSize.Width - scoreCard.Width) \ 2),
                                             Math.Max(0, (bodyPanel.ClientSize.Height - scoreCard.Height) \ 2))
                                     End Sub
        AddHandler bodyPanel.Resize, Sub(s, ev) positionCard()
        positionCard()
    End Sub

    ' One score block inside the card. The final block is larger, tinted and has a purple border so it stands out.
    Private Sub BuildScoreBlock(caption As String, scoreText As String, note As String, left As Integer, isFinal As Boolean)
        Dim fillColor As Color = If(isFinal, finalFill, rawFill)
        Dim borderColor As Color = If(isFinal, accentPurple, Color.FromArgb(225, 225, 232))
        Dim borderWidth As Single = If(isFinal, 2.0F, 1.0F)

        Dim block As New Panel() With {
            .Location = New Point(left, 40),
            .Size = New Size(312, 180),
            .BackColor = Color.White
        }
        AddHandler block.Paint, Sub(s, pe) PaintBlock(pe.Graphics, block, fillColor, borderColor, borderWidth)

        ' Labels use the block's fill color (not Transparent) so they repaint cleanly, and are inset from the rounded border.
        block.Controls.Add(New Label() With {
            .Text = caption,
            .AutoSize = False,
            .Size = New Size(280, 20),
            .Location = New Point(16, 18),
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
            .ForeColor = If(isFinal, accentText, Color.Gray),
            .TextAlign = ContentAlignment.MiddleCenter,
            .BackColor = fillColor
        })
        block.Controls.Add(New Label() With {
            .Text = scoreText,
            .AutoSize = False,
            .Size = New Size(280, If(isFinal, 100, 76)),
            .Location = New Point(16, If(isFinal, 36, 52)),
            .Font = New Font("Segoe UI", If(isFinal, 56.0F, 40.0F), FontStyle.Bold),
            .ForeColor = If(isFinal, accentText, Color.Black),
            .TextAlign = ContentAlignment.MiddleCenter,
            .BackColor = fillColor
        })
        block.Controls.Add(New Label() With {
            .Text = note,
            .AutoSize = False,
            .Size = New Size(280, 20),
            .Location = New Point(16, 146),
            .Font = New Font("Segoe UI", 8.5F),
            .ForeColor = If(isFinal, accentText, Color.Gray),
            .TextAlign = ContentAlignment.MiddleCenter,
            .BackColor = fillColor
        })

        scoreCard.Controls.Add(block)
    End Sub

    Private Sub PaintBlock(g As Graphics, ctrl As Control, fillColor As Color, borderColor As Color, borderWidth As Single)
        g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
        Dim r As New Rectangle(1, 1, ctrl.Width - 3, ctrl.Height - 3)
        Dim radius As Integer = 16

        Using path As New Drawing2D.GraphicsPath()
            path.StartFigure()
            path.AddArc(r.Left, r.Top, radius, radius, 180, 90)
            path.AddArc(r.Right - radius, r.Top, radius, radius, 270, 90)
            path.AddArc(r.Right - radius, r.Bottom - radius, radius, radius, 0, 90)
            path.AddArc(r.Left, r.Bottom - radius, radius, radius, 90, 90)
            path.CloseFigure()

            Using fill As New SolidBrush(fillColor)
                g.FillPath(fill, path)
            End Using
            Using pen As New Pen(borderColor, borderWidth)
                g.DrawPath(pen, path)
            End Using
        End Using
    End Sub

    ' Rounded border plus a purple accent strip along the top edge of the card (same as Week 9), and a thin divider line.
    Private Sub ScoreCard_Paint(sender As Object, e As PaintEventArgs)
        Dim card As Panel = CType(sender, Panel)
        Dim r As New Rectangle(0, 0, card.Width - 1, card.Height - 1)
        Dim radius As Integer = 16
        e.Graphics.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias

        Using path As New Drawing2D.GraphicsPath()
            path.StartFigure()
            path.AddArc(r.Left, r.Top, radius, radius, 180, 90)
            path.AddArc(r.Right - radius, r.Top, radius, radius, 270, 90)
            path.AddArc(r.Right - radius, r.Bottom - radius, radius, radius, 0, 90)
            path.AddArc(r.Left, r.Bottom - radius, radius, radius, 90, 90)
            path.CloseFigure()

            Using fill As New SolidBrush(Color.White)
                e.Graphics.FillPath(fill, path)
            End Using

            ' Accent strip (clipped to the rounded shape).
            Dim oldClip As Region = e.Graphics.Clip
            e.Graphics.SetClip(path, Drawing2D.CombineMode.Intersect)
            Using accent As New SolidBrush(accentPurple)
                e.Graphics.FillRectangle(accent, 0, 0, card.Width, 8)
            End Using
            e.Graphics.Clip = oldClip

            Using pen As New Pen(Color.FromArgb(225, 225, 232), 1)
                e.Graphics.DrawPath(pen, path)
            End Using
        End Using

        Using divider As New Pen(Color.FromArgb(232, 232, 238), 1)
            e.Graphics.DrawLine(divider, 36, DividerY, card.Width - 36, DividerY)
        End Using
    End Sub

    ' ==================================================
    ' NAVIGATION
    ' ==================================================
    Private Sub BuildBottomNav()
        Dim navPanel As New Panel() With {.Dock = DockStyle.Bottom, .Height = 60, .BackColor = Color.White}
        Me.Controls.Add(navPanel)

        Dim topBorder As New Panel() With {.Dock = DockStyle.Top, .Height = 1, .BackColor = Color.FromArgb(230, 230, 230)}
        navPanel.Controls.Add(topBorder)

        Dim backBtn As New Button() With {
            .Text = ChrW(8592) & "  Back",
            .AutoSize = True,
            .FlatStyle = FlatStyle.Flat,
            .Font = New Font("Segoe UI", 9.5F),
            .BackColor = Color.White,
            .ForeColor = Color.Black,
            .Padding = New Padding(12, 8, 12, 8)
        }
        backBtn.FlatAppearance.BorderColor = Color.FromArgb(210, 210, 210)
        backBtn.FlatAppearance.BorderSize = 1
        AddHandler backBtn.Click, AddressOf BackButton_Click
        navPanel.Controls.Add(backBtn)

        Dim continueBtn As New Button() With {
            .Text = "Continue  " & ChrW(8594),
            .AutoSize = True,
            .FlatStyle = FlatStyle.Flat,
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
            .BackColor = Color.FromArgb(24, 24, 30),
            .ForeColor = Color.White,
            .Padding = New Padding(12, 8, 12, 8)
        }
        continueBtn.FlatAppearance.BorderSize = 0
        AddHandler continueBtn.Click, AddressOf ContinueButton_Click
        navPanel.Controls.Add(continueBtn)

        Dim progressLbl As New Label() With {.Text = "Week 15 of 19", .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray, .AutoSize = True}
        navPanel.Controls.Add(progressLbl)

        Dim positionNavControls As Action = Sub()
                                                backBtn.Location = New Point(24, (navPanel.Height - backBtn.Height) \ 2)
                                                continueBtn.Location = New Point(navPanel.Width - continueBtn.Width - 24, (navPanel.Height - continueBtn.Height) \ 2)
                                                progressLbl.Location = New Point((navPanel.Width - progressLbl.Width) \ 2, (navPanel.Height - progressLbl.Height) \ 2)
                                            End Sub
        AddHandler navPanel.Resize, Sub(s, ev) positionNavControls()
        positionNavControls()
    End Sub

    ' Back: open Week 14 first, then close this window.
    Private Sub BackButton_Click(sender As Object, e As EventArgs)
        Dim week14Window As New Week14Form()
        week14Window.Show()
        Me.Close()
    End Sub

    ' Continue: Week 15 is the last examination, so no next lesson is opened; this window stays open.
    Private Sub ContinueButton_Click(sender As Object, e As EventArgs)
        MessageBox.Show("Congratulations! You have completed the Final Examination.", "Final Examination",
                        MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

    ' ==================================================
    ' SHARED HELPER
    ' ==================================================
    Private Sub ApplyRoundedCorners(ctrl As Control, radius As Integer)
        Try
            If ctrl Is Nothing OrElse ctrl.Width <= 0 OrElse ctrl.Height <= 0 Then Return
            Dim path As New Drawing2D.GraphicsPath()
            Dim r As Integer = radius
            Dim rect As New Rectangle(0, 0, ctrl.Width, ctrl.Height)
            path.StartFigure()
            path.AddArc(rect.Left, rect.Top, r, r, 180, 90)
            path.AddArc(rect.Right - r, rect.Top, r, r, 270, 90)
            path.AddArc(rect.Right - r, rect.Bottom - r, r, r, 0, 90)
            path.AddArc(rect.Left, rect.Bottom - r, r, r, 90, 90)
            path.CloseFigure()
            ctrl.Region = New Region(path)
        Catch
        End Try
    End Sub

End Class