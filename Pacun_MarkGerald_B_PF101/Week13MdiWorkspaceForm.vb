''' <summary>
''' Week 13 - Student Records Dashboard Workspace: the MDI PARENT window of the Week 13 mini-project.
'''   * Me.IsMdiContainer = True       makes this form an MDI parent.
'''   * dashboardWindow.MdiParent = Me      makes the dashboard an MDI child that lives INSIDE this window.
'''   * Me.LayoutMdi(MdiLayout.xxx)    arranges the child windows (Window menu).
''' Note: nothing is ever added to the MDI client area by hand. It accepts MDI child FORMS only.
''' </summary>
Public Class Week13MdiWorkspaceForm
    Inherits Form

    Private mdiClientArea As MdiClient
    Private menuBar As MenuStrip
    Private statusBar As StatusStrip
    Private windowsStatus As ToolStripStatusLabel
    Private activeStatus As ToolStripStatusLabel
    Private layoutStatus As ToolStripStatusLabel

    ' Window-menu items that only make sense while at least one child window is open.
    Private ReadOnly needsChildren As New List(Of ToolStripItem)

    Private dashboardWindowCount As Integer = 0

    Public Sub New()
        Me.Text = "Week 13 " & ChrW(8212) & " Student Records Dashboard Workspace"
        Me.Size = New Size(1100, 720)
        Me.MinimumSize = New Size(800, 520)
        Me.StartPosition = FormStartPosition.CenterParent
        Me.BackColor = Color.FromArgb(245, 245, 245)

        ' >>> This one line turns the form into an MDI PARENT. <<<
        Me.IsMdiContainer = True

        StyleMdiClient()

        ' Docking note: the control added LAST docks closest to the edge, so the status bar is added
        ' first and the menu last. The MDI client area fills whatever space is left.
        BuildStatusBar()
        BuildMenuBar()

        AddHandler Me.MdiChildActivate, AddressOf Workspace_MdiChildActivate
        AddHandler Me.Shown, Sub(s, ev) OpenDashboardWindow()        ' open the dashboard child automatically
        UpdateWorkspaceState()
    End Sub

    ' ==================================================
    ' SETUP
    ' ==================================================
    Private Sub StyleMdiClient()
        For Each ctl As Control In Me.Controls
            If TypeOf ctl Is MdiClient Then
                mdiClientArea = DirectCast(ctl, MdiClient)
                mdiClientArea.BackColor = Color.FromArgb(40, 42, 56)      ' dark parent area, white child windows
                Exit For
            End If
        Next
    End Sub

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

        ' ----- File -----
        Dim fileMenu As New ToolStripMenuItem("&File")
        AddMenuItem(fileMenu, "&Open Student Academic Records Dashboard", AddressOf OpenDashboard_Click, Keys.Control Or Keys.N)
        fileMenu.DropDownItems.Add(New ToolStripSeparator())
        Dim exitItem As ToolStripMenuItem = AddMenuItem(fileMenu, "E&xit", AddressOf Exit_Click)
        exitItem.ShortcutKeyDisplayString = "Alt+F4"

        ' ----- Window -----
        Dim windowMenu As New ToolStripMenuItem("&Window")
        needsChildren.Add(AddMenuItem(windowMenu, "&Cascade", AddressOf Cascade_Click))
        needsChildren.Add(AddMenuItem(windowMenu, "Tile &Horizontally", AddressOf TileHorizontal_Click))
        needsChildren.Add(AddMenuItem(windowMenu, "Tile &Vertically", AddressOf TileVertical_Click))
        needsChildren.Add(AddMenuItem(windowMenu, "&Arrange Icons", AddressOf ArrangeIcons_Click))

        ' ----- Help -----
        Dim helpMenu As New ToolStripMenuItem("&Help")
        AddMenuItem(helpMenu, "&About This Workspace", AddressOf About_Click)

        menuBar.Items.Add(fileMenu)
        menuBar.Items.Add(windowMenu)
        menuBar.Items.Add(helpMenu)

        ' The Window menu automatically lists every open child window.
        menuBar.MdiWindowListItem = windowMenu

        Me.MainMenuStrip = menuBar
        Me.Controls.Add(menuBar)
    End Sub

    Private Sub BuildStatusBar()
        statusBar = New StatusStrip() With {
            .BackColor = Color.FromArgb(24, 24, 30),
            .SizingGrip = False
        }
        statusBar.Items.Add(New ToolStripStatusLabel("MDI parent: IsMdiContainer = " & Me.IsMdiContainer.ToString()) With {
            .ForeColor = Color.FromArgb(200, 190, 255)
        })
        windowsStatus = New ToolStripStatusLabel() With {.ForeColor = Color.White}
        activeStatus = New ToolStripStatusLabel() With {.ForeColor = Color.White}
        layoutStatus = New ToolStripStatusLabel("Last layout: none yet") With {
            .ForeColor = Color.FromArgb(200, 190, 255),
            .Spring = True,
            .TextAlign = ContentAlignment.MiddleRight
        }
        statusBar.Items.Add(New ToolStripSeparator())
        statusBar.Items.Add(windowsStatus)
        statusBar.Items.Add(New ToolStripSeparator())
        statusBar.Items.Add(activeStatus)
        statusBar.Items.Add(layoutStatus)
        Me.Controls.Add(statusBar)
    End Sub

    ' ==================================================
    ' CHILD WINDOWS
    ' ==================================================
    Private Sub OpenDashboardWindow()
        dashboardWindowCount += 1
        Dim dashboardWindow As New Week13DataDashboardForm(dashboardWindowCount)

        ' >>> This line makes the CRUD form an MDI CHILD of this window. <<<
        dashboardWindow.MdiParent = Me

        AddHandler dashboardWindow.FormClosed, AddressOf DashboardWindow_FormClosed
        dashboardWindow.Show()
    End Sub

    Private Sub DashboardWindow_FormClosed(sender As Object, e As FormClosedEventArgs)
        ' Wait until the child has really left the MdiChildren list, then refresh the status bar.
        If Me.IsDisposed OrElse Me.Disposing OrElse Not Me.IsHandleCreated Then Return
        Try
            Me.BeginInvoke(New MethodInvoker(AddressOf UpdateWorkspaceState))
        Catch ex As InvalidOperationException
            ' the workspace is closing too; nothing to update
        End Try
    End Sub

    Private Sub Workspace_MdiChildActivate(sender As Object, e As EventArgs)
        UpdateWorkspaceState()
    End Sub

    Private Sub UpdateWorkspaceState()
        If Me.IsDisposed Then Return
        Dim count As Integer = Me.MdiChildren.Length
        Dim active As Form = Me.ActiveMdiChild

        windowsStatus.Text = "Open windows: " & count.ToString()
        activeStatus.Text = "Active: " & If(active IsNot Nothing, active.Text, "none")
        For Each item As ToolStripItem In needsChildren
            item.Enabled = (count > 0)
        Next
    End Sub

    ' ==================================================
    ' MENU ACTIONS
    ' ==================================================
    Private Sub OpenDashboard_Click(sender As Object, e As EventArgs)
        OpenDashboardWindow()
    End Sub

    Private Sub Exit_Click(sender As Object, e As EventArgs)
        Me.Close()        ' closes only this workspace (and the dashboard child inside it), never the lesson window
    End Sub

    Private Sub ApplyLayout(layout As MdiLayout, layoutName As String)
        Me.LayoutMdi(layout)
        layoutStatus.Text = "Last layout: MdiLayout." & layoutName
    End Sub

    Private Sub Cascade_Click(sender As Object, e As EventArgs)
        ApplyLayout(MdiLayout.Cascade, "Cascade")
    End Sub

    Private Sub TileHorizontal_Click(sender As Object, e As EventArgs)
        ApplyLayout(MdiLayout.TileHorizontal, "TileHorizontal")
    End Sub

    Private Sub TileVertical_Click(sender As Object, e As EventArgs)
        ApplyLayout(MdiLayout.TileVertical, "TileVertical")
    End Sub

    Private Sub ArrangeIcons_Click(sender As Object, e As EventArgs)
        ApplyLayout(MdiLayout.ArrangeIcons, "ArrangeIcons")
    End Sub

    Private Sub About_Click(sender As Object, e As EventArgs)
        MessageBox.Show(
            "Week 13 " & ChrW(8212) & " Student Records Dashboard Workspace" & vbCrLf & vbCrLf &
            "This window is the MDI PARENT (IsMdiContainer = True)." & vbCrLf &
            "The Student Academic Records Dashboard is an MDI CHILD (dashboardWindow.MdiParent = Me)." & vbCrLf & vbCrLf &
            "File > Open can open more than one copy, so you can try the Window menu: Cascade, Tile Horizontally, " &
            "Tile Vertically and Arrange Icons (minimize some windows first to see Arrange Icons)." & vbCrLf & vbCrLf &
            "The dashboard reads the students stored in the MySQL database student_management_db (the same database as Week 12).",
            "About This Workspace",
            MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

End Class