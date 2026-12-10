Imports System.Linq
Imports System.Text

''' <summary>
''' Week 10 - Debugging and Tracing.
''' Same structure as Week8Form: header, two columns (slides on the left, activity on the right), bottom navigation.
'''   LEFT : every PNG in LessonContent\Week10_DebuggingAndTracing\Slides, in numeric order, in a scrolling panel.
'''   RIGHT: (1) DEBUGGING AND TRACING PLAYGROUND - a controlled simulator (no arbitrary code is executed)
'''          (2) STUDENT GRADE CALCULATOR - DEBUGGING CHALLENGE - a read-only project card.
''' </summary>
Public Class Week10Form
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

    ' ===== Playground constants =====
    Private Const SlideDisplayWidth As Integer = 700
    Private Const LastLine As Integer = 9            ' the sample program has 9 lines
    Private Const BugLine As Integer = 4             ' the intentionally wrong line
    Private Const ExpectedTotal As Integer = 15      ' 1 + 2 + 3 + 4 + 5
    Private Const CodeRowHeight As Integer = 24
    Private Const IntroStatus As String = "Ready! Press Run Program to see what the program prints, or Step Through to watch it run one line at a time."

    Private Shared ReadOnly BuggyCode() As String = {
        "Dim total As Integer = 0",
        "Dim counter As Integer = 1",
        "Dim number As Integer = 0",
        "Do While counter < 5",
        "    number = counter",
        "    total = total + number",
        "    counter = counter + 1",
        "Loop",
        "Console.WriteLine(total)"}

    Private ReadOnly darkBar As Color = Color.FromArgb(24, 24, 30)
    Private ReadOnly accentPurple As Color = Color.FromArgb(138, 100, 255)
    Private ReadOnly codeBackNormal As Color = Color.FromArgb(250, 250, 252)

    ' ===== Playground controls =====
    Private ReadOnly codeRows(LastLine - 1) As Panel
    Private ReadOnly codeArrows(LastLine - 1) As Label
    Private ReadOnly codeTexts(LastLine - 1) As Label
    Private statusLabel As Label
    Private traceList As ListView
    Private outputLabel As Label

    ' ===== Playground state =====
    Private sim As New TraceState()
    Private stepCount As Integer = 0
    Private showPc As Boolean = False         ' highlight the next line to run (only while stepping)
    Private fixedApplied As Boolean = False   ' line 4 corrected?
    Private guessMode As Boolean = False      ' waiting for the student to click a line
    Private bugRevealed As Boolean = False
    Private wrongGuesses As Integer = 0
    Private buggyResult As Integer? = Nothing
    Private fixedResult As Integer? = Nothing

    Public Sub New()
        Me.Text = "Week 10 " & ChrW(8212) & " Debugging and Tracing " & ChrW(8212) & " Object-Oriented Programming in Visual Basic .NET"
        Me.Size = New Size(1200, 800)
        Me.MinimumSize = New Size(900, 600)
        Me.StartPosition = FormStartPosition.CenterParent
        Me.BackColor = Color.White

        BuildHeader()
        BuildBody()
        BuildBottomNav()

        AddHandler Me.Shown, Sub(s, ev) ApplyRightColumnWidth()
        AddHandler Me.FormClosed, AddressOf Week10Form_FormClosed
    End Sub

    ' ==================================================
    ' HEADER / BODY (same pattern as Week 8)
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
            .Text = "Week 10 " & ChrW(8212) & " Debugging and Tracing",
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
            .Text = "Debugging and Tracing",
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

        BuildPlaygroundCard()
        BuildChallengeCard()

        AddHandler rightPanel.Resize, Sub(s, ev) ApplyRightColumnWidth()
        ApplyRightColumnWidth()
    End Sub

    ' ==================================================
    ' PRESENTATION SLIDES
    ' ==================================================
    ' Sorts "week10_slide_2" before "week10_slide_10" even if the numbers are not zero-padded.
    Private Shared Function NaturalKey(path As String) As String
        Dim name As String = IO.Path.GetFileNameWithoutExtension(path)
        Return System.Text.RegularExpressions.Regex.Replace(
            name, "\d+",
            Function(m As System.Text.RegularExpressions.Match) m.Value.PadLeft(8, "0"c))
    End Function

    Private Sub LoadSlides()
        Dim folderPath As String = IO.Path.Combine(Application.StartupPath, "LessonContent", "Week10_DebuggingAndTracing", "Slides")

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

    Private Sub Week10Form_FormClosed(sender As Object, e As FormClosedEventArgs)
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
    ' RIGHT COLUMN: SHARED BUILDING HELPERS
    ' ==================================================
    ' Widths follow the window: full-width controls (title bars), inner controls (24 px narrower) and wrapping labels.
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
        ResizeTraceColumns()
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

    Private Function AddCodeBox(parent As FlowLayoutPanel, codeText As String) As Label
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
        Return lbl
    End Function

    Private Function CreateToolButton(buttonText As String, clickHandler As EventHandler, isPrimary As Boolean) As Button
        Dim btn As New Button() With {
            .Text = buttonText,
            .Dock = DockStyle.Fill,
            .Margin = New Padding(4),
            .FlatStyle = FlatStyle.Flat,
            .Font = New Font("Segoe UI", 8.5F, If(isPrimary, FontStyle.Bold, FontStyle.Regular)),
            .BackColor = If(isPrimary, darkBar, Color.White),
            .ForeColor = If(isPrimary, Color.White, Color.FromArgb(40, 40, 45)),
            .Cursor = Cursors.Hand,
            .UseVisualStyleBackColor = False
        }
        btn.FlatAppearance.BorderColor = If(isPrimary, darkBar, Color.FromArgb(220, 220, 225))
        btn.FlatAppearance.BorderSize = 1
        AddHandler btn.Click, clickHandler
        Return btn
    End Function

    ' ==================================================
    ' CARD 1: DEBUGGING AND TRACING PLAYGROUND
    ' ==================================================
    Private Sub BuildPlaygroundCard()
        Dim card As FlowLayoutPanel = NewCard()
        AddTitleBar(card, "DEBUGGING AND TRACING PLAYGROUND", 48)

        AddWrapLabel(card,
            "This program should add the numbers 1 to 5, so the total should be 15. Run it, step through it line by line, and find the bug.",
            New Font("Segoe UI", 9.0F), Color.FromArgb(60, 60, 70), 4, 4)

        ' ---- the sample program (one clickable row per line) ----
        Dim codePanel As New Panel() With {
            .Height = LastLine * CodeRowHeight + 12,
            .BackColor = codeBackNormal,
            .BorderStyle = BorderStyle.FixedSingle,
            .Margin = New Padding(12, 4, 12, 4)
        }
        card.Controls.Add(codePanel)
        innerWidthControls.Add(codePanel)
        BuildCodeRows(codePanel)

        ' ---- buttons ----
        Dim btnTable As New TableLayoutPanel() With {
            .ColumnCount = 2,
            .RowCount = 3,
            .Height = 132,
            .Margin = New Padding(12, 4, 12, 4),
            .BackColor = Color.White
        }
        btnTable.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
        btnTable.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
        For i As Integer = 1 To 3
            btnTable.RowStyles.Add(New RowStyle(SizeType.Percent, 33.333F))
        Next
        btnTable.Controls.Add(CreateToolButton("Run Program", AddressOf RunButton_Click, True), 0, 0)
        btnTable.Controls.Add(CreateToolButton("Step Through", AddressOf StepButton_Click, False), 1, 0)
        btnTable.Controls.Add(CreateToolButton("Identify the Bug", AddressOf IdentifyButton_Click, False), 0, 1)
        btnTable.Controls.Add(CreateToolButton("Fix and Run Again", AddressOf FixButton_Click, False), 1, 1)
        Dim resetBtn As Button = CreateToolButton("Reset", AddressOf ResetButton_Click, False)
        btnTable.Controls.Add(resetBtn, 0, 2)
        btnTable.SetColumnSpan(resetBtn, 2)
        card.Controls.Add(btnTable)
        innerWidthControls.Add(btnTable)

        ' ---- feedback / explanation box (fixed height so the layout never jumps) ----
        statusLabel = New Label() With {
            .AutoSize = False,
            .Height = 132,
            .Font = New Font("Segoe UI", 8.5F),
            .ForeColor = Color.FromArgb(40, 40, 50),
            .BackColor = Color.FromArgb(244, 244, 247),
            .Padding = New Padding(8),
            .UseMnemonic = False,
            .Margin = New Padding(12, 4, 12, 4)
        }
        card.Controls.Add(statusLabel)
        innerWidthControls.Add(statusLabel)

        ' ---- variable trace table ----
        AddSectionHeading(card, "VARIABLE TRACE TABLE")
        AddWrapLabel(card, "Each row shows the values after one line of code has run.",
                     New Font("Segoe UI", 8.0F), Color.Gray, 0, 2)

        traceList = New ListView() With {
            .View = View.Details,
            .FullRowSelect = True,
            .GridLines = True,
            .HeaderStyle = ColumnHeaderStyle.Nonclickable,
            .MultiSelect = False,
            .HideSelection = True,
            .BorderStyle = BorderStyle.FixedSingle,
            .Font = New Font("Segoe UI", 8.5F),
            .Height = 170,
            .Margin = New Padding(12, 4, 12, 4)
        }
        traceList.Columns.Add("Step", 40, HorizontalAlignment.Center)
        traceList.Columns.Add("Line", 40, HorizontalAlignment.Center)
        traceList.Columns.Add("counter", 60, HorizontalAlignment.Center)
        traceList.Columns.Add("number", 60, HorizontalAlignment.Center)
        traceList.Columns.Add("total", 60, HorizontalAlignment.Center)
        card.Controls.Add(traceList)
        innerWidthControls.Add(traceList)

        ' ---- output "console" ----
        AddSectionHeading(card, "OUTPUT")
        Dim outputPanel As New Panel() With {
            .Height = 130,
            .BackColor = darkBar,
            .Margin = New Padding(12, 4, 12, 4)
        }
        outputLabel = New Label() With {
            .AutoSize = False,
            .Dock = DockStyle.Fill,
            .Font = New Font("Consolas", 9.0F),
            .ForeColor = Color.FromArgb(225, 235, 245),
            .UseMnemonic = False,
            .Padding = New Padding(10)
        }
        outputPanel.Controls.Add(outputLabel)
        card.Controls.Add(outputPanel)
        innerWidthControls.Add(outputPanel)

        ResetPlayground()
    End Sub

    Private Sub BuildCodeRows(host As Panel)
        For i As Integer = 0 To LastLine - 1
            Dim lineNumber As Integer = i + 1

            Dim row As New Panel() With {
                .Location = New Point(0, 6 + i * CodeRowHeight),
                .Size = New Size(Math.Max(100, host.ClientSize.Width), CodeRowHeight),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                .BackColor = codeBackNormal
            }
            Dim arrow As New Label() With {
                .AutoSize = False,
                .Location = New Point(2, 0),
                .Size = New Size(14, CodeRowHeight),
                .Font = New Font("Segoe UI", 8.0F),
                .ForeColor = Color.FromArgb(180, 110, 0),
                .TextAlign = ContentAlignment.MiddleCenter,
                .BackColor = Color.Transparent
            }
            Dim numberLbl As New Label() With {
                .AutoSize = False,
                .Location = New Point(16, 0),
                .Size = New Size(24, CodeRowHeight),
                .Font = New Font("Consolas", 9.0F),
                .ForeColor = Color.FromArgb(150, 150, 160),
                .TextAlign = ContentAlignment.MiddleRight,
                .Text = lineNumber.ToString(),
                .BackColor = Color.Transparent
            }
            Dim codeLbl As New Label() With {
                .AutoSize = False,
                .Location = New Point(46, 0),
                .Size = New Size(Math.Max(40, row.Width - 46), CodeRowHeight),
                .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
                .Font = New Font("Consolas", 9.5F),
                .ForeColor = Color.FromArgb(30, 30, 40),
                .TextAlign = ContentAlignment.MiddleLeft,
                .UseMnemonic = False,
                .BackColor = Color.Transparent
            }

            row.Controls.Add(arrow)
            row.Controls.Add(numberLbl)
            row.Controls.Add(codeLbl)
            host.Controls.Add(row)

            Dim lineClick As EventHandler = Sub(s, ev) CodeLine_Click(lineNumber)
            AddHandler row.Click, lineClick
            AddHandler arrow.Click, lineClick
            AddHandler numberLbl.Click, lineClick
            AddHandler codeLbl.Click, lineClick

            codeRows(i) = row
            codeArrows(i) = arrow
            codeTexts(i) = codeLbl
        Next
    End Sub

    Private Sub ResizeTraceColumns()
        If traceList Is Nothing OrElse traceList.Columns.Count < 5 Then Return
        Dim usable As Integer = Math.Max(150, traceList.ClientSize.Width - 4)
        traceList.Columns(0).Width = CInt(usable * 0.14)
        traceList.Columns(1).Width = CInt(usable * 0.14)
        traceList.Columns(2).Width = CInt(usable * 0.24)
        traceList.Columns(3).Width = CInt(usable * 0.24)
        traceList.Columns(4).Width = usable - traceList.Columns(0).Width - traceList.Columns(1).Width -
                                     traceList.Columns(2).Width - traceList.Columns(3).Width
    End Sub

    ' ==================================================
    ' PLAYGROUND: THE SIMULATED PROGRAM
    ' ==================================================
    ''' <summary>
    ''' The "computer" that runs the sample program. Each call to ExecuteLine runs exactly ONE line and moves Pc
    ''' (the next line to run) the way a real loop would. Nothing the user types is ever executed.
    ''' </summary>
    Private Class TraceState
        Public Pc As Integer = 1                 ' the NEXT line to run (LastLine + 1 = finished)
        Public Total As Integer?
        Public Counter As Integer?
        Public Number As Integer?

        Public ReadOnly Property Finished As Boolean
            Get
                Return Pc > LastLine
            End Get
        End Property

        ''' <summary>Runs the line at Pc. useFixedCondition = False is the buggy version of line 4 (counter &lt; 5).</summary>
        Public Function ExecuteLine(useFixedCondition As Boolean) As String
            Select Case Pc
                Case 1
                    Total = 0
                    Pc = 2
                    Return "Line 1: total is created and set to 0."
                Case 2
                    Counter = 1
                    Pc = 3
                    Return "Line 2: counter is created and set to 1."
                Case 3
                    Number = 0
                    Pc = 4
                    Return "Line 3: number is created and set to 0."
                Case 4
                    Dim c As Integer = Counter.GetValueOrDefault()
                    Dim keepGoing As Boolean = If(useFixedCondition, c <= 5, c < 5)
                    Dim opText As String = If(useFixedCondition, "<=", "<")
                    If keepGoing Then
                        Pc = 5
                        Return "Line 4: is counter (" & c & ") " & opText & " 5? True, so the loop body runs."
                    End If
                    Pc = 9
                    Dim msg As String = "Line 4: is counter (" & c & ") " & opText & " 5? False, so the loop ends."
                    If Not useFixedCondition AndAlso c = 5 Then
                        msg &= " Look: counter reached 5, but 5 was never added to total!"
                    End If
                    Return msg
                Case 5
                    Number = Counter
                    Pc = 6
                    Return "Line 5: number takes the value of counter (" & Number.GetValueOrDefault() & ")."
                Case 6
                    Total = Total.GetValueOrDefault() + Number.GetValueOrDefault()
                    Pc = 7
                    Return "Line 6: number is added to total. total is now " & Total.GetValueOrDefault() & "."
                Case 7
                    Counter = Counter.GetValueOrDefault() + 1
                    Pc = 8
                    Return "Line 7: counter goes up by 1. counter is now " & Counter.GetValueOrDefault() & "."
                Case 8
                    Pc = 4
                    Return "Line 8: Loop sends the program back to line 4 to check the condition again."
                Case 9
                    Pc = LastLine + 1
                    Return "Line 9: the program prints total (" & Total.GetValueOrDefault() & ")."
            End Select
            Pc = LastLine + 1
            Return ""
        End Function
    End Class

    ' Runs a whole program without touching the screen (used to get the "before fix" number for the comparison).
    Private Shared Function SilentRun(useFixedCondition As Boolean) As Integer
        Dim s As New TraceState()
        Dim guard As Integer = 0
        While Not s.Finished AndAlso guard < 200
            s.ExecuteLine(useFixedCondition)
            guard += 1
        End While
        Return s.Total.GetValueOrDefault()
    End Function

    Private Shared Function ValueText(v As Integer?) As String
        Return If(v.HasValue, v.Value.ToString(), "-")
    End Function

    Private Function GetCodeLine(lineNumber As Integer) As String
        If lineNumber = BugLine AndAlso fixedApplied Then Return "Do While counter <= 5"
        Return BuggyCode(lineNumber - 1)
    End Function

    ' ==================================================
    ' PLAYGROUND: SCREEN UPDATES
    ' ==================================================
    Private Sub SetStatus(message As String)
        statusLabel.Text = message
    End Sub

    ' Colours the rows, shows the "next line" arrow, and switches the hand cursor on while guessing.
    Private Sub RefreshCodeView()
        For i As Integer = 0 To LastLine - 1
            Dim lineNumber As Integer = i + 1
            Dim isNext As Boolean = showPc AndAlso Not sim.Finished AndAlso sim.Pc = lineNumber

            Dim back As Color = codeBackNormal
            If isNext Then
                back = Color.FromArgb(255, 241, 170)                       ' yellow: runs next
            ElseIf lineNumber = BugLine AndAlso fixedApplied Then
                back = Color.FromArgb(214, 242, 222)                       ' green: fixed
            ElseIf lineNumber = BugLine AndAlso bugRevealed Then
                back = Color.FromArgb(252, 214, 214)                       ' red: the bug
            ElseIf guessMode Then
                back = Color.FromArgb(243, 240, 255)                       ' pale purple: "click a line"
            End If

            codeRows(i).BackColor = back
            codeRows(i).Cursor = If(guessMode, Cursors.Hand, Cursors.Default)
            codeArrows(i).Text = If(isNext, ChrW(9654), "")
            codeTexts(i).Text = GetCodeLine(lineNumber)
        Next
    End Sub

    Private Sub UpdateOutputView()
        Dim sb As New StringBuilder()

        If Not sim.Finished Then
            If stepCount = 0 Then
                sb.AppendLine("Press Run Program or")
                sb.Append("Step Through to see the output.")
            Else
                sb.AppendLine("Program is running...")
                sb.Append("Next line to run: " & sim.Pc)
            End If
        Else
            Dim printed As Integer = sim.Total.GetValueOrDefault()
            sb.AppendLine("Program output: " & printed)
            sb.AppendLine("Expected output: " & ExpectedTotal)
            sb.Append(If(printed = ExpectedTotal, "Result: CORRECT", "Result: WRONG"))
        End If

        If buggyResult.HasValue AndAlso fixedResult.HasValue Then
            sb.AppendLine()
            sb.AppendLine()
            sb.AppendLine("Before fix: " & buggyResult.Value & "  (wrong)")
            sb.Append("After fix:  " & fixedResult.Value & "  (correct)")
        End If

        outputLabel.Text = sb.ToString()
    End Sub

    Private Sub AddTraceRow(stepNumber As Integer, executedLine As Integer)
        Dim item As New ListViewItem(stepNumber.ToString())
        item.SubItems.Add(executedLine.ToString())
        item.SubItems.Add(ValueText(sim.Counter))
        item.SubItems.Add(ValueText(sim.Number))
        item.SubItems.Add(ValueText(sim.Total))

        For Each existing As ListViewItem In traceList.Items
            existing.BackColor = Color.White
        Next
        item.BackColor = Color.FromArgb(255, 241, 170)         ' newest row stands out
        traceList.Items.Add(item)
        item.EnsureVisible()
    End Sub

    ' ==================================================
    ' PLAYGROUND: ACTIONS
    ' ==================================================
    Private Sub StartFreshSimulation()
        sim = New TraceState()
        stepCount = 0
        traceList.Items.Clear()
    End Sub

    ' Runs the line at sim.Pc, records it in the trace table, returns the explanation.
    Private Function ExecuteAndTrace() As String
        Dim executedLine As Integer = sim.Pc
        Dim note As String = sim.ExecuteLine(fixedApplied)
        stepCount += 1
        AddTraceRow(stepCount, executedLine)
        Return note
    End Function

    ' Called when a run reaches the end. Remembers the result for the before/after comparison.
    Private Sub FinishRun(prefix As String)
        Dim result As Integer = sim.Total.GetValueOrDefault()
        If fixedApplied Then
            fixedResult = result
        Else
            buggyResult = result
        End If

        Dim verdict As String
        If result = ExpectedTotal Then
            verdict = "The program printed " & result & ", which is the expected total. The corrected program works!"
        Else
            verdict = "The program printed " & result & ", but 1 + 2 + 3 + 4 + 5 should be 15. The result is WRONG, so the program has a logic error. Use Step Through or Identify the Bug to find it."
        End If

        SetStatus(If(prefix = "", "", prefix & vbCrLf) & verdict)
        showPc = False
        UpdateOutputView()
        RefreshCodeView()
    End Sub

    Private Sub RunProgram(prefix As String)
        guessMode = False
        StartFreshSimulation()
        Dim guard As Integer = 0
        While Not sim.Finished AndAlso guard < 200
            ExecuteAndTrace()
            guard += 1
        End While
        FinishRun(prefix)
    End Sub

    Private Sub RunButton_Click(sender As Object, e As EventArgs)
        RunProgram("")
    End Sub

    Private Sub StepButton_Click(sender As Object, e As EventArgs)
        guessMode = False
        If sim.Finished Then StartFreshSimulation()      ' stepping after a finished run starts over
        showPc = True

        Dim note As String = ExecuteAndTrace()
        If sim.Finished Then
            FinishRun(note)
        Else
            SetStatus("Step " & stepCount & " - " & note & vbCrLf & "Next up: line " & sim.Pc & ".")
            UpdateOutputView()
            RefreshCodeView()
        End If
    End Sub

    Private Sub IdentifyButton_Click(sender As Object, e As EventArgs)
        If fixedApplied Then
            SetStatus("The bug is already fixed (line 4 now uses <=). Press Reset to bring back the buggy program and try again.")
            RefreshCodeView()
            Return
        End If
        If bugRevealed Then
            SetStatus("You already found it: line 4. Press Fix and Run Again to correct it.")
            RefreshCodeView()
            Return
        End If

        guessMode = True
        wrongGuesses = 0
        SetStatus("Debugging time! This program has a LOGIC ERROR: it runs without crashing but prints the wrong total. Click the line of code you think is wrong.")
        RefreshCodeView()
    End Sub

    Private Sub CodeLine_Click(lineNumber As Integer)
        If Not guessMode Then Return

        If lineNumber = BugLine Then
            guessMode = False
            bugRevealed = True
            SetStatus("Correct - line 4 is the bug! 'counter < 5' stops the loop as soon as counter becomes 5, so 5 is never added (1+2+3+4 = 10). It should be 'counter <= 5'. Press Fix and Run Again.")
        Else
            wrongGuesses += 1
            If wrongGuesses >= 3 Then
                guessMode = False
                bugRevealed = True
                SetStatus("Not quite. The bug is on line 4: 'counter < 5' stops the loop when counter becomes 5, so 5 is never added (total 10, not 15). It should be 'counter <= 5'.")
            Else
                Dim hint As String = If(wrongGuesses >= 2, " Hint: look at the line that decides when the loop stops.", "")
                SetStatus("Line " & lineNumber & " is not the bug: " & LineExplanation(lineNumber) & " Try another line." & hint)
            End If
        End If
        RefreshCodeView()
    End Sub

    Private Shared Function LineExplanation(lineNumber As Integer) As String
        Select Case lineNumber
            Case 1 : Return "it creates total and starts it at 0, which is correct."
            Case 2 : Return "counter starts at 1 because we add the numbers from 1."
            Case 3 : Return "number is only a helper variable, so 0 is fine."
            Case 5 : Return "it copies counter into number, which is correct."
            Case 6 : Return "it adds number to total, which is correct."
            Case 7 : Return "it moves counter forward by 1 each time, which is correct."
            Case 8 : Return "it only marks the end of the loop."
            Case 9 : Return "it prints total, which is correct."
        End Select
        Return "this line is fine."
    End Function

    Private Sub FixButton_Click(sender As Object, e As EventArgs)
        guessMode = False
        Dim prefix As String
        If fixedApplied Then
            prefix = "Running the corrected program again."
        Else
            If Not buggyResult.HasValue Then buggyResult = SilentRun(False)   ' so the comparison always has a "before"
            fixedApplied = True
            bugRevealed = True
            prefix = "Fix applied: line 4 now says counter <= 5, so the loop also runs when counter is 5."
        End If
        RunProgram(prefix)
    End Sub

    Private Sub ResetButton_Click(sender As Object, e As EventArgs)
        ResetPlayground()
    End Sub

    ' Back to the original buggy program: code, position, output, trace table and all remembered results.
    Private Sub ResetPlayground()
        fixedApplied = False
        guessMode = False
        bugRevealed = False
        wrongGuesses = 0
        buggyResult = Nothing
        fixedResult = Nothing
        showPc = False
        StartFreshSimulation()
        SetStatus(IntroStatus)
        UpdateOutputView()
        RefreshCodeView()
    End Sub

    ' ==================================================
    ' CARD 2: STUDENT GRADE CALCULATOR - DEBUGGING CHALLENGE (read-only project card)
    ' ==================================================
    Private Sub BuildChallengeCard()
        Dim card As FlowLayoutPanel = NewCard()
        AddTitleBar(card, "STUDENT GRADE CALCULATOR " & ChrW(8211) & " DEBUGGING CHALLENGE", 60)

        Dim bodyFont As New Font("Segoe UI", 9.0F)
        Dim bodyColor As Color = Color.FromArgb(60, 60, 70)
        Dim bullet As String = ChrW(8226) & "  "

        AddWrapLabel(card, "FINAL MINI-PROJECT", New Font("Segoe UI", 8.5F, FontStyle.Bold), Color.FromArgb(90, 70, 190), 4, 2)
        AddWrapLabel(card,
            "You are given a simple Student Grade Calculator. It has mistakes hidden in its code. Your job is to find them and fix them, using what you learned about debugging and tracing.",
            bodyFont, bodyColor, 0, 4)

        AddSectionHeading(card, "WHEN IT WORKS, THE PROGRAM WILL")
        AddWrapLabel(card,
            bullet & "Accept the student's grades." & vbCrLf &
            bullet & "Calculate the average grade correctly." & vbCrLf &
            bullet & "Decide the result: Passed (75 or higher) or Failed." & vbCrLf &
            bullet & "Display the correct output.",
            bodyFont, bodyColor, 0, 4)

        AddSectionHeading(card, "THE STARTER PROGRAM")
        AddCodeBox(card,
            "Dim grades() As Integer = {80, 90, 70}" & vbCrLf &
            "Dim total As Integer = 0" & vbCrLf &
            "Dim count As Integer = 0" & vbCrLf &
            vbCrLf &
            "For Each g As Integer In grades" & vbCrLf &
            "    total = total + g" & vbCrLf &
            "Next" & vbCrLf &
            vbCrLf &
            "Dim average As Double = total \ count" & vbCrLf &
            vbCrLf &
            "If average < 75" & vbCrLf &
            "    Console.WriteLine(""Passed"")" & vbCrLf &
            "Else" & vbCrLf &
            "    Console.WriteLine(""Failed"")" & vbCrLf &
            "End If")

        AddSectionHeading(card, "THE THREE KINDS OF ERRORS")
        AddErrorBlock(card, "SYNTAX ERROR", Color.FromArgb(200, 70, 60), Color.FromArgb(253, 238, 236),
            "The code breaks the rules of Visual Basic, so the program will not compile. Visual Studio underlines the problem in red.",
            "MessageBox.Show(""Hello""     ' missing )")
        AddErrorBlock(card, "RUNTIME ERROR", Color.FromArgb(190, 120, 20), Color.FromArgb(253, 246, 232),
            "The program starts, but crashes while it is running, for example when it divides by zero.",
            "Dim zero As Integer = 0" & vbCrLf & "Dim half As Integer = 10 \ zero   ' crash!")
        AddErrorBlock(card, "LOGIC ERROR", Color.FromArgb(50, 110, 180), Color.FromArgb(234, 242, 250),
            "The program runs without crashing but shows a wrong answer, because the instructions are not what you meant.",
            "total = total - grade   ' should be +")

        AddSectionHeading(card, "YOUR TASK")
        AddWrapLabel(card,
            "1.  Read the starter program carefully." & vbCrLf &
            "2.  Type it into a new Visual Basic Console App." & vbCrLf &
            "3.  Fix the SYNTAX error first, so the program can build." & vbCrLf &
            "4.  Run it, find the RUNTIME error, and fix it." & vbCrLf &
            "5.  Check the printed result. If it is wrong, find the LOGIC error and fix it." & vbCrLf &
            "6.  Trace the variables with a breakpoint and F11 (Step Into), just like in the Playground.",
            bodyFont, bodyColor, 0, 4)

        AddSectionHeading(card, "EXPECTED OUTCOME")
        AddWrapLabel(card,
            "With the grades 80, 90 and 70, your fixed program shows an average of 80 and the result Passed. It builds with no red underlines and runs without crashing.",
            bodyFont, bodyColor, 0, 6)
    End Sub

    ' A coloured block: heading, explanation and a small code example.
    Private Sub AddErrorBlock(card As FlowLayoutPanel, heading As String, accent As Color, tint As Color,
                              description As String, example As String)
        Dim headingLbl As Label = AddWrapLabel(card, heading, New Font("Segoe UI", 8.5F, FontStyle.Bold), accent, 6, 0)
        headingLbl.BackColor = tint
        headingLbl.Padding = New Padding(8, 6, 8, 0)

        Dim descLbl As Label = AddWrapLabel(card, description, New Font("Segoe UI", 8.5F), Color.FromArgb(60, 60, 70), 0, 0)
        descLbl.BackColor = tint
        descLbl.Padding = New Padding(8, 2, 8, 4)

        Dim exampleLbl As Label = AddWrapLabel(card, example, New Font("Consolas", 8.5F), Color.FromArgb(30, 30, 40), 0, 4)
        exampleLbl.BackColor = tint
        exampleLbl.Padding = New Padding(8, 2, 8, 8)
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

        Dim progressLbl As New Label() With {.Text = "Week 10 of 19", .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray, .AutoSize = True}
        navPanel.Controls.Add(progressLbl)

        Dim positionNavControls As Action = Sub()
                                                backBtn.Location = New Point(24, (navPanel.Height - backBtn.Height) \ 2)
                                                continueBtn.Location = New Point(navPanel.Width - continueBtn.Width - 24, (navPanel.Height - continueBtn.Height) \ 2)
                                                progressLbl.Location = New Point((navPanel.Width - progressLbl.Width) \ 2, (navPanel.Height - progressLbl.Height) \ 2)
                                            End Sub
        AddHandler navPanel.Resize, Sub(s, ev) positionNavControls()
        positionNavControls()
    End Sub

    ' Back: open Week 9, then close this window.
    Private Sub BackButton_Click(sender As Object, e As EventArgs)
        Dim week9Window As New Week9Form()
        week9Window.Show()
        Me.Close()
    End Sub

    ' Continue: Week 11 does not exist yet, so nothing is opened and this window stays open.
    Private Sub ContinueButton_Click(sender As Object, e As EventArgs)
        Dim week11Window As New Week11Form()
        week11Window.Show()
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