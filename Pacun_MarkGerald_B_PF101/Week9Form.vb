Public Class Week9Form
    Inherits Form

    Private scoreCard As Panel
    Private scoreLabel As Label
    Private bodyPanel As Panel

    Public Sub New()
        Me.Text = "Week 9 " & ChrW(8212) & " Midterm Examination " & ChrW(8212) & " Object-Oriented Programming in Visual Basic .NET"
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
            .Text = "Week 9 " & ChrW(8212) & " Midterm Examination",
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
            .Text = "Midterm Examination Score",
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

        ' The score card: a white rounded card with a thin border and a purple accent bar on top.
        scoreCard = New Panel() With {
            .Size = New Size(460, 260),
            .BackColor = Color.White
        }
        bodyPanel.Controls.Add(scoreCard)

        AddHandler scoreCard.Paint, AddressOf ScoreCard_Paint

        scoreLabel = New Label() With {
            .Text = "56/60",
            .Font = New Font("Segoe UI", 72.0F, FontStyle.Bold),
            .ForeColor = Color.Black,
            .BackColor = Color.White,
            .AutoSize = True
        }
        scoreCard.Controls.Add(scoreLabel)

        Dim positionCard As Action = Sub()
                                         scoreCard.Location = New Point(
                                             Math.Max(0, (bodyPanel.ClientSize.Width - scoreCard.Width) \ 2),
                                             Math.Max(0, (bodyPanel.ClientSize.Height - scoreCard.Height) \ 2))
                                         scoreLabel.Location = New Point(
                                             (scoreCard.Width - scoreLabel.Width) \ 2,
                                             (scoreCard.Height - scoreLabel.Height) \ 2 + 6)
                                     End Sub
        AddHandler bodyPanel.Resize, Sub(s, ev) positionCard()
        AddHandler scoreLabel.SizeChanged, Sub(s, ev) positionCard()
        positionCard()
    End Sub

    ' Rounded border plus a purple accent strip along the top edge of the card.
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
            Using accent As New SolidBrush(Color.FromArgb(138, 100, 255))
                e.Graphics.FillRectangle(accent, 0, 0, card.Width, 8)
            End Using
            e.Graphics.Clip = oldClip

            Using pen As New Pen(Color.FromArgb(225, 225, 232), 1)
                e.Graphics.DrawPath(pen, path)
            End Using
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

        Dim progressLbl As New Label() With {.Text = "Week 9 of 19", .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray, .AutoSize = True}
        navPanel.Controls.Add(progressLbl)

        Dim positionNavControls As Action = Sub()
                                                backBtn.Location = New Point(24, (navPanel.Height - backBtn.Height) \ 2)
                                                continueBtn.Location = New Point(navPanel.Width - continueBtn.Width - 24, (navPanel.Height - continueBtn.Height) \ 2)
                                                progressLbl.Location = New Point((navPanel.Width - progressLbl.Width) \ 2, (navPanel.Height - progressLbl.Height) \ 2)
                                            End Sub
        AddHandler navPanel.Resize, Sub(s, ev) positionNavControls()
        positionNavControls()
    End Sub

    Private Sub BackButton_Click(sender As Object, e As EventArgs)
        Dim week8Window As New Week8Form()
        week8Window.Show()
        Me.Close()
    End Sub

    Private Sub ContinueButton_Click(sender As Object, e As EventArgs)
        Dim week10Window As New Week10Form()
        week10Window.Show()
        Me.Close()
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