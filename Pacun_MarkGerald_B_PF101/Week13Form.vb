Imports System.Linq

''' <summary>
''' Week 13 - Data Driven Applications.
''' Same structure as Week8Form ... Week12Form: header, two columns, bottom navigation.
'''   LEFT : every PNG in LessonContent\Week13_DataDrivenApplications\Slides, in numeric order.
'''   RIGHT: a project card with a "Launch Records Dashboard" button. It opens Week13MdiWorkspaceForm (MDI parent),
'''          which opens Week13DataDashboardForm (MDI child) - the Student Academic Records Dashboard.
''' </summary>
Public Class Week13Form
    Inherits Form

    ' ===== Layout =====
    Private leftScrollPanel As Panel
    Private leftSlideStack As FlowLayoutPanel
    Private rightPanel As Panel
    Private rightStack As FlowLayoutPanel

    ' Right-column controls that must follow the window width.
    Private ReadOnly fullWidthControls As New List(Of Control)
    Private ReadOnly innerWidthControls As New List(Of Control)
    Private ReadOnly wrapLabels As New List(Of Label)

    Private Const SlideDisplayWidth As Integer = 700
    Private ReadOnly darkBar As Color = Color.FromArgb(24, 24, 30)

    ' The MDI workspace window (kept so a second click brings the same window forward).
    Private workspaceForm As Week13MdiWorkspaceForm

    Public Sub New()
        Me.Text = "Week 13 " & ChrW(8212) & " Data Driven Applications " & ChrW(8212) & " Object-Oriented Programming in Visual Basic .NET"
        Me.Size = New Size(1200, 800)
        Me.MinimumSize = New Size(900, 600)
        Me.StartPosition = FormStartPosition.CenterParent
        Me.BackColor = Color.White

        BuildHeader()
        BuildBody()
        BuildBottomNav()

        AddHandler Me.Shown, Sub(s, ev) ApplyRightColumnWidth()
        AddHandler Me.FormClosed, AddressOf Week13Form_FormClosed
    End Sub

    ' ==================================================
    ' HEADER / BODY (same pattern as Week 8 and Week 10)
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
            .Text = "Week 13 " & ChrW(8212) & " Data Driven Applications",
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
            .Text = "Data Driven Applications",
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
        Dim bodyTable As New TableLayoutPanel() With {
            .Dock = DockStyle.Fill,
            .ColumnCount = 2,
            .RowCount = 1,
            .Padding = New Padding(24, 16, 24, 16),
            .BackColor = Color.White
        }
        bodyTable.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 65.0F))
        bodyTable.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 35.0F))
        Me.Controls.Add(bodyTable)
        bodyTable.BringToFront()

        leftScrollPanel = New Panel() With {
            .Dock = DockStyle.Fill,
            .AutoScroll = True,
            .BackColor = Color.White,
            .Margin = New Padding(0, 0, 12, 0),
            .BorderStyle = BorderStyle.FixedSingle
        }
        bodyTable.Controls.Add(leftScrollPanel, 0, 0)

        leftSlideStack = New FlowLayoutPanel() With {
            .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False,
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .Padding = New Padding(16),
            .Margin = New Padding(0)
        }
        leftScrollPanel.Controls.Add(leftSlideStack)

        LoadSlides()

        Dim centerLeftStack As Action = Sub()
                                            Dim x As Integer = Math.Max(0, (leftScrollPanel.ClientSize.Width - leftSlideStack.Width) \ 2)
                                            leftSlideStack.Left = x
                                        End Sub
        AddHandler leftScrollPanel.Resize, Sub(s, ev) centerLeftStack()
        AddHandler leftSlideStack.Resize, Sub(s, ev) centerLeftStack()
        centerLeftStack()

        rightPanel = New Panel() With {
            .Dock = DockStyle.Fill,
            .AutoScroll = True,
            .BackColor = Color.White,
            .Margin = New Padding(12, 0, 0, 0),
            .Padding = New Padding(8)
        }
        bodyTable.Controls.Add(rightPanel, 1, 0)

        rightStack = New FlowLayoutPanel() With {
            .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False,
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .Margin = New Padding(0),
            .Padding = New Padding(0),
            .Location = New Point(8, 8)
        }
        rightPanel.Controls.Add(rightStack)

        BuildProjectCard()

        AddHandler rightPanel.Resize, Sub(s, ev) ApplyRightColumnWidth()
        ApplyRightColumnWidth()
    End Sub

    ' ==================================================
    ' PRESENTATION SLIDES
    ' ==================================================
    ' Sorts "week13_slide_2" before "week13_slide_10" even if the numbers are not zero-padded.
    Private Shared Function NaturalKey(path As String) As String
        Dim name As String = IO.Path.GetFileNameWithoutExtension(path)
        Return System.Text.RegularExpressions.Regex.Replace(
            name, "\d+",
            Function(m As System.Text.RegularExpressions.Match) m.Value.PadLeft(8, "0"c))
    End Function

    Private Sub LoadSlides()
        Dim folderPath As String = IO.Path.Combine(Application.StartupPath, "LessonContent", "Week13_DataDrivenApplications", "Slides")

        If Not IO.Directory.Exists(folderPath) Then
            leftSlideStack.Controls.Add(New Label() With {
                .Text = "Slides not found at:" & vbCrLf & folderPath & vbCrLf & vbCrLf &
                        "Tip: select the slide images in Solution Explorer and set 'Copy to Output Directory' to 'Copy if newer'.",
                .ForeColor = Color.Red,
                .AutoSize = True
            })
            Return
        End If

        Dim files As String() = IO.Directory.GetFiles(folderPath, "*.png").
            OrderBy(Function(f) NaturalKey(f), StringComparer.OrdinalIgnoreCase).ToArray()

        If files.Length = 0 Then
            leftSlideStack.Controls.Add(New Label() With {
                .Text = "No PNG files found in:" & vbCrLf & folderPath,
                .ForeColor = Color.Red,
                .AutoSize = True
            })
            Return
        End If

        For Each filePath As String In files
            Try
                ' Copy into an independent bitmap so the file and stream are not kept open.
                Dim img As Image
                Using ms As New IO.MemoryStream(IO.File.ReadAllBytes(filePath))
                    Using temp As Image = Image.FromStream(ms)
                        img = New Bitmap(temp)
                    End Using
                End Using
                Dim scaledHeight As Integer = CInt(SlideDisplayWidth * (img.Height / CSng(img.Width)))

                Dim pic As New PictureBox() With {
                    .Image = img,
                    .SizeMode = PictureBoxSizeMode.Zoom,
                    .Size = New Size(SlideDisplayWidth, scaledHeight),
                    .Margin = New Padding(0, 0, 0, 20),
                    .BackColor = Color.White,
                    .BorderStyle = BorderStyle.FixedSingle
                }
                leftSlideStack.Controls.Add(pic)
            Catch ex As Exception
                leftSlideStack.Controls.Add(New Label() With {
                    .Text = "Could not load " & IO.Path.GetFileName(filePath) & ": " & ex.Message,
                    .ForeColor = Color.Red,
                    .AutoSize = True
                })
            End Try
        Next
    End Sub

    Private Sub Week13Form_FormClosed(sender As Object, e As FormClosedEventArgs)
        For Each ctl As Control In leftSlideStack.Controls
            Dim pic As PictureBox = TryCast(ctl, PictureBox)
            If pic IsNot Nothing AndAlso pic.Image IsNot Nothing Then
                Dim img As Image = pic.Image
                pic.Image = Nothing
                img.Dispose()
            End If
        Next
    End Sub

    ' ==================================================
    ' RIGHT COLUMN: BUILDING HELPERS (same approach as Week 10)
    ' ==================================================
    Private Sub ApplyRightColumnWidth()
        If rightPanel Is Nothing OrElse rightStack Is Nothing Then Return

        ' The scrollbar width is always reserved, so showing/hiding it never changes the layout.
        Dim contentWidth As Integer = Math.Max(240, rightPanel.Width - rightPanel.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 4)
        Dim fullWidth As Integer = contentWidth - 2          ' minus the card border
        Dim innerWidth As Integer = fullWidth - 24           ' minus 12 px margins each side

        rightStack.SuspendLayout()
        For Each c As Control In fullWidthControls
            c.Width = fullWidth
        Next
        For Each c As Control In innerWidthControls
            c.Width = innerWidth
        Next
        For Each lbl As Label In wrapLabels
            lbl.MaximumSize = New Size(innerWidth, 0)
            lbl.MinimumSize = New Size(innerWidth, 0)
        Next
        rightStack.ResumeLayout(True)
    End Sub

    Private Function NewCard() As FlowLayoutPanel
        Dim card As New FlowLayoutPanel() With {
            .FlowDirection = FlowDirection.TopDown,
            .WrapContents = False,
            .AutoSize = True,
            .AutoSizeMode = AutoSizeMode.GrowAndShrink,
            .BackColor = Color.White,
            .BorderStyle = BorderStyle.FixedSingle,
            .Margin = New Padding(0, 0, 0, 16),
            .Padding = New Padding(0, 0, 0, 8)
        }
        rightStack.Controls.Add(card)
        Return card
    End Function

    Private Sub AddTitleBar(card As FlowLayoutPanel, titleText As String, barHeight As Integer)
        Dim bar As New Panel() With {
            .Height = barHeight,
            .BackColor = darkBar,
            .Margin = New Padding(0, 0, 0, 8)
        }
        bar.Controls.Add(New Label() With {
            .Text = titleText,
            .AutoSize = False,
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold),
            .ForeColor = Color.White,
            .TextAlign = ContentAlignment.MiddleLeft,
            .UseMnemonic = False,
            .Padding = New Padding(16, 0, 8, 0)
        })
        card.Controls.Add(bar)
        fullWidthControls.Add(bar)
    End Sub

    Private Function AddWrapLabel(parent As FlowLayoutPanel, labelText As String, labelFont As Font, textColor As Color,
                                  topGap As Integer, bottomGap As Integer) As Label
        Dim lbl As New Label() With {
            .Text = labelText,
            .Font = labelFont,
            .ForeColor = textColor,
            .AutoSize = True,
            .UseMnemonic = False,
            .Margin = New Padding(12, topGap, 12, bottomGap)
        }
        parent.Controls.Add(lbl)
        wrapLabels.Add(lbl)
        Return lbl
    End Function

    Private Sub AddSectionHeading(parent As FlowLayoutPanel, headingText As String)
        AddWrapLabel(parent, headingText, New Font("Segoe UI", 8.5F, FontStyle.Bold), Color.FromArgb(90, 70, 190), 10, 2)
    End Sub

    Private Sub AddCodeBox(parent As FlowLayoutPanel, codeText As String)
        Dim lbl As New Label() With {
            .Text = codeText,
            .Font = New Font("Consolas", 8.5F),
            .ForeColor = Color.FromArgb(30, 30, 40),
            .BackColor = Color.FromArgb(248, 248, 250),
            .BorderStyle = BorderStyle.FixedSingle,
            .AutoSize = True,
            .UseMnemonic = False,
            .Padding = New Padding(8),
            .Margin = New Padding(12, 4, 12, 4)
        }
        parent.Controls.Add(lbl)
        wrapLabels.Add(lbl)
    End Sub

    ' ==================================================
    ' RIGHT COLUMN: STUDENT ACADEMIC RECORDS DASHBOARD PROJECT CARD
    ' ==================================================
    Private Sub BuildProjectCard()
        Dim card As FlowLayoutPanel = NewCard()
        AddTitleBar(card, "STUDENT ACADEMIC RECORDS DASHBOARD", 60)

        Dim bodyFont As New Font("Segoe UI", 9.0F)
        Dim bodyColor As Color = Color.FromArgb(60, 60, 70)
        Dim bullet As String = ChrW(8226) & "  "

        AddWrapLabel(card, "MINI-PROJECT", New Font("Segoe UI", 8.5F, FontStyle.Bold), Color.FromArgb(90, 70, 190), 4, 2)
        AddWrapLabel(card,
            "Build on Week 12 with a data-driven dashboard. It reads the students stored in your MySQL database and presents them dynamically: a data-bound table, summary statistics, a students-per-course breakdown, and searching, filtering, sorting and refreshing. Where Week 12 edits data, this dashboard focuses on retrieving and presenting it.",
            bodyFont, bodyColor, 0, 4)

        AddSectionHeading(card, "WHAT YOU WILL TRY")
        AddWrapLabel(card,
            bullet & "View every student in a table filled from the database." & vbCrLf &
            bullet & "Search by student ID or name." & vbCrLf &
            bullet & "Filter the records by course." & vbCrLf &
            bullet & "Sort by any column, ascending or descending." & vbCrLf &
            bullet & "Read the statistics: total students, average age and more." & vbCrLf &
            bullet & "Add a student in the Week 12 system, then press Refresh.",
            bodyFont, bodyColor, 0, 4)

        AddSectionHeading(card, "THE KEY DATA CODE")
        AddCodeBox(card,
            "Using con As New MySqlConnection(cs)" & vbCrLf &
            "  Dim da As New MySqlDataAdapter(sql, con)" & vbCrLf &
            "  Dim dt As New DataTable()" & vbCrLf &
            "  da.Fill(dt)" & vbCrLf &
            "  bindingSource.DataSource = dt" & vbCrLf &
            "  dgv.DataSource = bindingSource" & vbCrLf &
            "End Using")

        AddSectionHeading(card, "BEFORE YOU LAUNCH")
        AddWrapLabel(card,
            bullet & "Start MySQL in the XAMPP Control Panel." & vbCrLf &
            bullet & "The dashboard uses the same student_management_db database as Week 12, so add a few students there first.",
            bodyFont, bodyColor, 0, 4)

        Dim launchBtn As New Button() With {
            .Text = "Launch Records Dashboard",
            .Height = 44,
            .FlatStyle = FlatStyle.Flat,
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
            .BackColor = darkBar,
            .ForeColor = Color.White,
            .Cursor = Cursors.Hand,
            .UseVisualStyleBackColor = False,
            .Margin = New Padding(12, 10, 12, 4)
        }
        launchBtn.FlatAppearance.BorderSize = 0
        AddHandler launchBtn.Click, AddressOf LaunchButton_Click
        card.Controls.Add(launchBtn)
        innerWidthControls.Add(launchBtn)

        AddWrapLabel(card, "The dashboard opens inside an MDI workspace window. Closing it does not close this lesson.",
                     New Font("Segoe UI", 8.0F), Color.Gray, 2, 4)
    End Sub

    ' Opens the MDI workspace (which opens the dashboard as its MDI child). The workspace is OWNED by this lesson
    ' window, so it stays in front of it and closes with it, but closing the workspace never closes the lesson.
    ' A second click reuses the same workspace.
    Private Sub LaunchButton_Click(sender As Object, e As EventArgs)
        If workspaceForm IsNot Nothing AndAlso Not workspaceForm.IsDisposed Then
            If workspaceForm.WindowState = FormWindowState.Minimized Then workspaceForm.WindowState = FormWindowState.Normal
            workspaceForm.Activate()
            Return
        End If

        Try
            workspaceForm = New Week13MdiWorkspaceForm()
            workspaceForm.Show(Me)
        Catch ex As Exception
            MessageBox.Show("The dashboard could not be opened." & vbCrLf & ex.Message,
                            "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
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

        Dim progressLbl As New Label() With {.Text = "Week 13 of 19", .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray, .AutoSize = True}
        navPanel.Controls.Add(progressLbl)

        Dim positionNavControls As Action = Sub()
                                                backBtn.Location = New Point(24, (navPanel.Height - backBtn.Height) \ 2)
                                                continueBtn.Location = New Point(navPanel.Width - continueBtn.Width - 24, (navPanel.Height - continueBtn.Height) \ 2)
                                                progressLbl.Location = New Point((navPanel.Width - progressLbl.Width) \ 2, (navPanel.Height - progressLbl.Height) \ 2)
                                            End Sub
        AddHandler navPanel.Resize, Sub(s, ev) positionNavControls()
        positionNavControls()
    End Sub

    ' Back: open Week 12 first, then close this window.
    Private Sub BackButton_Click(sender As Object, e As EventArgs)
        Dim week12Window As New Week12Form()
        week12Window.Show()
        Me.Close()
    End Sub

    ' Continue: Week 14 does not exist yet, so nothing is opened and this window stays open.
    Private Sub ContinueButton_Click(sender As Object, e As EventArgs)
        Dim week14Window As New Week14Form()
        week14Window.Show()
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