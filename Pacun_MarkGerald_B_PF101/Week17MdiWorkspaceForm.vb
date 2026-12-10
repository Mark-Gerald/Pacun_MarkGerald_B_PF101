Imports System.Linq

''' <summary>
''' Week 17 - Library Management System: the MDI PARENT window.
'''   * Me.IsMdiContainer = True            makes this form an MDI parent.
'''   * child.MdiParent = Me                makes each module (Books, Members, Borrow/Return, History) an MDI child inside it.
'''   * Me.LayoutMdi(MdiLayout.xxx)         arranges the child windows (Window menu / sidebar).
'''   * The dashboard strip shows live numbers from the database and refreshes after every change.
''' Nothing is ever added to the MDI client area by hand (it accepts MDI child FORMS only).
''' </summary>
Public Class Week17MdiWorkspaceForm
    Inherits Form

    Private Shared current As Week17MdiWorkspaceForm

    ''' <summary>Opens the workspace, or brings the already open one to the front (only one workspace at a time).</summary>
    Public Shared Sub Launch()
        If current IsNot Nothing AndAlso Not current.IsDisposed Then
            If current.WindowState = FormWindowState.Minimized Then current.WindowState = FormWindowState.Normal
            current.Activate()
            Return
        End If
        Dim workspace As New Week17MdiWorkspaceForm()
        workspace.Show()
    End Sub

    Private mdiClientArea As MdiClient
    Private emptyHint As Label
    Private menuBar As MenuStrip
    Private statusBar As StatusStrip
    Private windowsStatus As ToolStripStatusLabel
    Private activeStatus As ToolStripStatusLabel
    Private layoutStatus As ToolStripStatusLabel
    Private refreshedStatus As ToolStripStatusLabel

    Private totalValue As Label
    Private totalSub As Label
    Private membersValue As Label
    Private borrowedValue As Label
    Private overdueValue As Label

    Private ReadOnly darkBar As Color = Color.FromArgb(24, 24, 30)
    Private ReadOnly accent As Color = Color.FromArgb(138, 100, 255)
    Private ReadOnly needsChildren As New List(Of ToolStripItem)

    Public Sub New()
        Me.Text = "Library Management System"
        Me.Size = New Size(1240, 780)
        Me.MinimumSize = New Size(1000, 640)
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.BackColor = Color.FromArgb(245, 245, 245)

        ' >>> This one line turns the form into an MDI PARENT. <<<
        Me.IsMdiContainer = True
        current = Me

        StyleMdiClient()

        ' Docking: the control added LAST sits closest to the edge. So: dashboard (top, inside), sidebar (left),
        ' status bar (bottom, full width), menu (top, full width, outermost). The MDI area fills what is left.
        BuildDashboard()
        BuildSidebar()
        BuildStatusBar()
        BuildMenuBar()
        BuildEmptyHint()

        AddHandler Me.MdiChildActivate, Sub(s, ev) UpdateState()
        AddHandler Me.Shown, Sub(s, ev) RefreshDashboard(True)
        AddHandler Me.FormClosed, Sub(s, ev)
                                      If current Is Me Then current = Nothing
                                  End Sub
        UpdateState()
    End Sub

    ' =====================================================================
    '  SETUP
    ' =====================================================================
    Private Sub StyleMdiClient()
        For Each ctl As Control In Me.Controls
            If TypeOf ctl Is MdiClient Then
                mdiClientArea = DirectCast(ctl, MdiClient)
                mdiClientArea.BackColor = Color.FromArgb(40, 42, 56)      ' dark parent area, white child windows
                Exit For
            End If
        Next
    End Sub

    ' ----- dashboard strip (four numbers from the database) -----
    Private Sub BuildDashboard()
        Dim strip As New Panel() With {.Dock = DockStyle.Top, .Height = 118, .BackColor = Color.FromArgb(246, 246, 249)}

        Dim table As New TableLayoutPanel() With {
            .Dock = DockStyle.Fill, .ColumnCount = 4, .RowCount = 1, .Padding = New Padding(8, 10, 8, 6)
        }
        For i As Integer = 1 To 4
            table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25.0F))
        Next
        Dim unusedSub As Label = Nothing
        totalValue = AddStatCard(table, "TOTAL BOOKS", "", 0, totalSub)
        membersValue = AddStatCard(table, "REGISTERED MEMBERS", "members in the library", 1, unusedSub)
        borrowedValue = AddStatCard(table, "CURRENTLY BORROWED BOOKS", "not returned yet", 2, unusedSub)
        overdueValue = AddStatCard(table, "OVERDUE BOOKS", "past the due date", 3, unusedSub)

        strip.Controls.Add(table)
        Me.Controls.Add(strip)
    End Sub

    Private Function AddStatCard(table As TableLayoutPanel, caption As String, subText As String, column As Integer,
                                 ByRef subLabel As Label) As Label
        Dim card As New Panel() With {.Dock = DockStyle.Fill, .Margin = New Padding(4), .BackColor = Color.White}

        Dim valueLbl As New Label() With {
            .Dock = DockStyle.Fill, .Text = "-", .Font = New Font("Segoe UI", 22.0F, FontStyle.Bold), .ForeColor = Color.Black,
            .TextAlign = ContentAlignment.MiddleLeft, .Padding = New Padding(12, 0, 0, 0)
        }
        subLabel = New Label() With {
            .Dock = DockStyle.Bottom, .Height = 20, .Text = subText, .Font = New Font("Segoe UI", 8.0F),
            .ForeColor = Color.Gray, .TextAlign = ContentAlignment.TopLeft, .Padding = New Padding(12, 0, 0, 0)
        }
        Dim captionLbl As New Label() With {
            .Dock = DockStyle.Top, .Height = 24, .Text = caption, .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(90, 70, 190), .TextAlign = ContentAlignment.BottomLeft, .Padding = New Padding(12, 0, 0, 2)
        }
        Dim accentBar As New Panel() With {.Dock = DockStyle.Top, .Height = 3, .BackColor = accent}

        card.Controls.Add(valueLbl)          ' Fill first; docked controls after it (the last one added is outermost)
        card.Controls.Add(subLabel)
        card.Controls.Add(captionLbl)
        card.Controls.Add(accentBar)
        table.Controls.Add(card, column, 0)
        Return valueLbl
    End Function

    ' ----- left sidebar -----
    Private Sub BuildSidebar()
        Dim sidebar As New Panel() With {.Dock = DockStyle.Left, .Width = 224, .BackColor = darkBar}

        Dim flow As New FlowLayoutPanel() With {
            .Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown, .WrapContents = False,
            .Padding = New Padding(12, 16, 0, 0), .AutoScroll = True
        }
        flow.Controls.Add(New Label() With {
            .Text = "Library Management System", .Width = 196, .Height = 56, .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 13.0F, FontStyle.Bold), .Margin = New Padding(0, 0, 0, 2)
        })
        flow.Controls.Add(New Label() With {
            .Text = "Week 17 " & ChrW(8212) & " Final Project", .Width = 196, .Height = 22,
            .ForeColor = Color.FromArgb(200, 190, 255), .Font = New Font("Segoe UI", 8.5F), .Margin = New Padding(0, 0, 0, 14)
        })

        flow.Controls.Add(SidebarHeading("MODULES"))
        flow.Controls.Add(SidebarButton("Dashboard (refresh)", Sub(s, ev) RefreshDashboard(True)))
        flow.Controls.Add(SidebarButton("Book Management", Sub(s, ev) OpenModule(Of LibraryBooksForm)()))
        flow.Controls.Add(SidebarButton("Member Management", Sub(s, ev) OpenModule(Of LibraryMembersForm)()))
        flow.Controls.Add(SidebarButton("Borrow / Return Books", Sub(s, ev) OpenModule(Of LibraryBorrowReturnForm)()))
        flow.Controls.Add(SidebarButton("Borrowing History", Sub(s, ev) OpenModule(Of LibraryHistoryForm)()))

        flow.Controls.Add(SidebarHeading("WINDOWS"))
        flow.Controls.Add(SidebarButton("Cascade", Sub(s, ev) ApplyLayout(MdiLayout.Cascade, "Cascade")))
        flow.Controls.Add(SidebarButton("Tile Horizontally", Sub(s, ev) ApplyLayout(MdiLayout.TileHorizontal, "TileHorizontal")))
        flow.Controls.Add(SidebarButton("Tile Vertically", Sub(s, ev) ApplyLayout(MdiLayout.TileVertical, "TileVertical")))

        sidebar.Controls.Add(flow)
        Me.Controls.Add(sidebar)
    End Sub

    Private Function SidebarHeading(caption As String) As Label
        Return New Label() With {
            .Text = caption, .Width = 196, .Height = 24, .ForeColor = Color.FromArgb(150, 150, 170),
            .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold), .TextAlign = ContentAlignment.BottomLeft, .Margin = New Padding(0, 10, 0, 2)
        }
    End Function

    Private Function SidebarButton(caption As String, clickHandler As EventHandler) As Button
        Dim btn As New Button() With {
            .Text = caption, .Width = 196, .Height = 40, .FlatStyle = FlatStyle.Flat, .Cursor = Cursors.Hand,
            .UseVisualStyleBackColor = False, .BackColor = darkBar, .ForeColor = Color.White,
            .Font = New Font("Segoe UI", 9.5F), .TextAlign = ContentAlignment.MiddleLeft,
            .Padding = New Padding(10, 0, 0, 0), .Margin = New Padding(0, 0, 0, 4)
        }
        btn.FlatAppearance.BorderSize = 0
        btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(52, 44, 96)
        AddHandler btn.Click, clickHandler
        Return btn
    End Function

    ' ----- menu bar -----
    Private Function AddMenuItem(parent As ToolStripMenuItem, itemText As String, clickHandler As EventHandler,
                                 Optional shortcut As Keys = Keys.None) As ToolStripMenuItem
        Dim item As New ToolStripMenuItem(itemText)
        If shortcut <> Keys.None Then item.ShortcutKeys = shortcut
        AddHandler item.Click, clickHandler
        parent.DropDownItems.Add(item)
        Return item
    End Function

    Private Sub BuildMenuBar()
        menuBar = New MenuStrip() With {.BackColor = Color.White}

        Dim fileMenu As New ToolStripMenuItem("&File")
        AddMenuItem(fileMenu, "&Refresh Dashboard", Sub(s, ev) RefreshDashboard(True), Keys.F5)
        fileMenu.DropDownItems.Add(New ToolStripSeparator())
        Dim exitItem As ToolStripMenuItem = AddMenuItem(fileMenu, "E&xit", Sub(s, ev) Me.Close())
        exitItem.ShortcutKeyDisplayString = "Alt+F4"

        Dim modulesMenu As New ToolStripMenuItem("&Modules")
        AddMenuItem(modulesMenu, "&Book Management", Sub(s, ev) OpenModule(Of LibraryBooksForm)())
        AddMenuItem(modulesMenu, "&Member Management", Sub(s, ev) OpenModule(Of LibraryMembersForm)())
        AddMenuItem(modulesMenu, "Bo&rrow / Return Books", Sub(s, ev) OpenModule(Of LibraryBorrowReturnForm)())
        AddMenuItem(modulesMenu, "Borrowing &History", Sub(s, ev) OpenModule(Of LibraryHistoryForm)())

        Dim windowMenu As New ToolStripMenuItem("&Window")
        needsChildren.Add(AddMenuItem(windowMenu, "&Cascade", Sub(s, ev) ApplyLayout(MdiLayout.Cascade, "Cascade")))
        needsChildren.Add(AddMenuItem(windowMenu, "Tile &Horizontally", Sub(s, ev) ApplyLayout(MdiLayout.TileHorizontal, "TileHorizontal")))
        needsChildren.Add(AddMenuItem(windowMenu, "Tile &Vertically", Sub(s, ev) ApplyLayout(MdiLayout.TileVertical, "TileVertical")))
        needsChildren.Add(AddMenuItem(windowMenu, "&Arrange Icons", Sub(s, ev) ApplyLayout(MdiLayout.ArrangeIcons, "ArrangeIcons")))

        Dim helpMenu As New ToolStripMenuItem("&Help")
        AddMenuItem(helpMenu, "&About Library Management System", AddressOf About_Click)

        menuBar.Items.Add(fileMenu)
        menuBar.Items.Add(modulesMenu)
        menuBar.Items.Add(windowMenu)
        menuBar.Items.Add(helpMenu)

        ' The Window menu automatically lists every open child window.
        menuBar.MdiWindowListItem = windowMenu

        Me.MainMenuStrip = menuBar
        Me.Controls.Add(menuBar)
    End Sub

    Private Sub BuildStatusBar()
        statusBar = New StatusStrip() With {.BackColor = darkBar, .SizingGrip = False}
        statusBar.Items.Add(New ToolStripStatusLabel("MDI parent: IsMdiContainer = " & Me.IsMdiContainer.ToString()) With {
            .ForeColor = Color.FromArgb(200, 190, 255)
        })
        windowsStatus = New ToolStripStatusLabel() With {.ForeColor = Color.White}
        activeStatus = New ToolStripStatusLabel() With {.ForeColor = Color.White}
        layoutStatus = New ToolStripStatusLabel("Last layout: none yet") With {.ForeColor = Color.FromArgb(200, 190, 255)}
        refreshedStatus = New ToolStripStatusLabel("Dashboard: loading...") With {
            .ForeColor = Color.FromArgb(200, 190, 255), .Spring = True, .TextAlign = ContentAlignment.MiddleRight
        }
        statusBar.Items.Add(New ToolStripSeparator())
        statusBar.Items.Add(windowsStatus)
        statusBar.Items.Add(New ToolStripSeparator())
        statusBar.Items.Add(activeStatus)
        statusBar.Items.Add(New ToolStripSeparator())
        statusBar.Items.Add(layoutStatus)
        statusBar.Items.Add(refreshedStatus)
        Me.Controls.Add(statusBar)
    End Sub

    ' A hint shown while no window is open. It is a Label on the FORM (placed over the MDI area), never inside the MdiClient.
    Private Sub BuildEmptyHint()
        If mdiClientArea Is Nothing Then Return
        emptyHint = New Label() With {
            .Text = "No window is open." & vbCrLf & "Choose a module from the sidebar or the Modules menu.",
            .AutoSize = True,
            .Font = New Font("Segoe UI", 11.0F),
            .ForeColor = Color.FromArgb(190, 190, 210),
            .BackColor = mdiClientArea.BackColor,
            .TextAlign = ContentAlignment.MiddleCenter
        }
        Me.Controls.Add(emptyHint)
        emptyHint.BringToFront()

        Dim centerHint As Action = Sub()
                                       Dim area As Rectangle = mdiClientArea.Bounds
                                       emptyHint.Location = New Point(
                                           area.X + Math.Max(0, (area.Width - emptyHint.Width) \ 2),
                                           area.Y + Math.Max(0, (area.Height - emptyHint.Height) \ 2))
                                   End Sub
        AddHandler mdiClientArea.Resize, Sub(s, ev) centerHint()
        AddHandler emptyHint.SizeChanged, Sub(s, ev) centerHint()
        AddHandler Me.Shown, Sub(s, ev) centerHint()
        centerHint()
    End Sub

    ' =====================================================================
    '  DASHBOARD
    ' =====================================================================
    ''' <summary>Reads the four numbers from the database. showErrors = False keeps quiet (a child window already reported its own error).</summary>
    Private Sub RefreshDashboard(showErrors As Boolean)
        Try
            Dim stats As LibraryStats = LibraryDatabaseHelper.GetStats()
            totalValue.Text = stats.TotalBooks.ToString()
            totalSub.Text = stats.TotalCopies.ToString() & " copies in total"
            membersValue.Text = stats.TotalMembers.ToString()
            borrowedValue.Text = stats.BorrowedBooks.ToString()
            overdueValue.Text = stats.OverdueBooks.ToString()
            overdueValue.ForeColor = If(stats.OverdueBooks > 0, Color.FromArgb(190, 50, 50), Color.Black)
            refreshedStatus.Text = "Dashboard refreshed " & DateTime.Now.ToString("hh:mm:ss tt")
        Catch ex As Exception
            totalValue.Text = "-"
            totalSub.Text = ""
            membersValue.Text = "-"
            borrowedValue.Text = "-"
            overdueValue.Text = "-"
            refreshedStatus.Text = "Dashboard unavailable (database error)"
            If showErrors Then LibraryUi.ShowError(ex)
        End Try
    End Sub

    ' =====================================================================
    '  CHILD WINDOWS (MDI)
    ' =====================================================================
    ''' <summary>Opens a module as an MDI child, or activates it if it is already open (one window per module).</summary>
    Private Sub OpenModule(Of T As {LibraryChildForm, New})()
        Dim existing As T = Me.MdiChildren.OfType(Of T)().FirstOrDefault()
        If existing IsNot Nothing Then
            If existing.WindowState = FormWindowState.Minimized Then existing.WindowState = FormWindowState.Normal
            existing.Activate()
            Return
        End If

        Dim child As New T()

        ' >>> This line makes the module an MDI CHILD of this window. <<<
        child.MdiParent = Me

        AddHandler child.DataChanged, AddressOf Child_DataChanged
        AddHandler child.FormClosed, AddressOf Child_FormClosed
        child.Show()
    End Sub

    ' A child saved something: refresh the dashboard and the other open windows.
    Private Sub Child_DataChanged(sender As Object, e As EventArgs)
        RefreshDashboard(False)
        For Each openWindow As Form In Me.MdiChildren
            Dim libraryWindow As LibraryChildForm = TryCast(openWindow, LibraryChildForm)
            If libraryWindow IsNot Nothing AndAlso Not ReferenceEquals(libraryWindow, sender) Then libraryWindow.ReloadData()
        Next
    End Sub

    Private Sub Child_FormClosed(sender As Object, e As FormClosedEventArgs)
        If Me.IsDisposed OrElse Me.Disposing OrElse Not Me.IsHandleCreated Then Return
        Try
            Me.BeginInvoke(New MethodInvoker(AddressOf UpdateState))
        Catch ex As InvalidOperationException
            ' the workspace is closing too
        End Try
    End Sub

    Private Sub UpdateState()
        If Me.IsDisposed Then Return
        Dim count As Integer = Me.MdiChildren.Length
        Dim active As Form = Me.ActiveMdiChild

        windowsStatus.Text = "Open windows: " & count.ToString()
        activeStatus.Text = "Active: " & If(active IsNot Nothing, active.Text, "none")
        For Each item As ToolStripItem In needsChildren
            item.Enabled = (count > 0)
        Next
        If emptyHint IsNot Nothing Then emptyHint.Visible = (count = 0)
    End Sub

    Private Sub ApplyLayout(layout As MdiLayout, layoutName As String)
        Me.LayoutMdi(layout)
        layoutStatus.Text = "Last layout: MdiLayout." & layoutName
    End Sub

    Private Sub About_Click(sender As Object, e As EventArgs)
        MessageBox.Show(
            "Library Management System " & ChrW(8212) & " Week 17 Final Project" & vbCrLf & vbCrLf &
            "This window is the MDI PARENT (IsMdiContainer = True)." & vbCrLf &
            "Books, Members, Borrow / Return and History are MDI CHILD windows (child.MdiParent = Me)." & vbCrLf & vbCrLf &
            "All data is stored in MySQL (database student_management_db, tables library_books, library_members and library_borrow_transactions)." & vbCrLf &
            "Borrowing and returning are database transactions, and the borrowing history is never deleted.",
            "About Library Management System",
            MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

End Class