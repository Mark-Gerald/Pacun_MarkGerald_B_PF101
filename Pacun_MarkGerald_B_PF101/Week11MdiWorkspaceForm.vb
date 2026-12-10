''' <summary>
''' MDI DOCUMENT WORKSPACE - the MDI PARENT window.
'''   * Me.IsMdiContainer = True            makes this form an MDI parent.
'''   * doc.MdiParent = Me                  makes each document an MDI child that lives INSIDE this window.
'''   * Me.LayoutMdi(MdiLayout.xxx)         lets Windows arrange the child windows (Window menu).
'''   * menuBar.MdiWindowListItem           makes the Window menu list every open child automatically.
''' </summary>
Public Class Week11MdiWorkspaceForm
    Inherits Form

    Private mdiClientArea As MdiClient            ' the grey/dark area Windows creates for the children
    Private emptyHint As Label

    Private menuBar As MenuStrip
    Private toolBar As ToolStrip
    Private statusBar As StatusStrip
    Private docsStatus As ToolStripStatusLabel
    Private activeStatus As ToolStripStatusLabel
    Private layoutStatus As ToolStripStatusLabel

    ' Items that only make sense while at least one document is open / one is active.
    Private ReadOnly needsDocuments As New List(Of ToolStripItem)
    Private ReadOnly needsActiveDocument As New List(Of ToolStripItem)

    Private nextDocumentNumber As Integer = 1

    Public Sub New()
        Me.Text = "MDI Document Workspace " & ChrW(8212) & " MDI Parent Window"
        Me.Size = New Size(1000, 680)
        Me.MinimumSize = New Size(700, 480)
        Me.StartPosition = FormStartPosition.CenterParent
        Me.BackColor = Color.FromArgb(245, 245, 245)

        ' >>> This one line turns the form into an MDI PARENT. <<<
        Me.IsMdiContainer = True

        StyleMdiClient()

        ' Docking note: the control added LAST docks closest to the edge, so the strips are added
        ' bottom first, menu last. The MDI client area fills whatever space is left.
        BuildStatusBar()
        BuildToolBar()
        BuildMenuBar()
        BuildEmptyHint()

        AddHandler Me.MdiChildActivate, AddressOf Workspace_MdiChildActivate
        AddHandler Me.Shown, Sub(s, ev) OpenNewDocument()       ' start with one document so the idea is visible at once
        UpdateWorkspaceState()
    End Sub

    ' ==================================================
    ' SETUP
    ' ==================================================
    ' Windows creates an MdiClient control when IsMdiContainer is True. A dark colour makes the PARENT area
    ' clearly different from the white CHILD documents.
    Private Sub StyleMdiClient()
        For Each ctl As Control In Me.Controls
            If TypeOf ctl Is MdiClient Then
                mdiClientArea = DirectCast(ctl, MdiClient)
                mdiClientArea.BackColor = Color.FromArgb(40, 42, 56)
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
        AddMenuItem(fileMenu, "&New Document", AddressOf NewDocument_Click, Keys.Control Or Keys.N)
        Dim closeItem As ToolStripMenuItem = AddMenuItem(fileMenu, "&Close Active Document", AddressOf CloseDocument_Click, Keys.Control Or Keys.W)
        needsActiveDocument.Add(closeItem)
        fileMenu.DropDownItems.Add(New ToolStripSeparator())
        Dim exitItem As ToolStripMenuItem = AddMenuItem(fileMenu, "E&xit", AddressOf Exit_Click)
        exitItem.ShortcutKeyDisplayString = "Alt+F4"

        ' ----- Window -----
        Dim windowMenu As New ToolStripMenuItem("&Window")
        needsDocuments.Add(AddMenuItem(windowMenu, "&Cascade", AddressOf Cascade_Click))
        needsDocuments.Add(AddMenuItem(windowMenu, "Tile &Horizontally", AddressOf TileHorizontal_Click))
        needsDocuments.Add(AddMenuItem(windowMenu, "Tile &Vertically", AddressOf TileVertical_Click))
        needsDocuments.Add(AddMenuItem(windowMenu, "&Arrange Icons", AddressOf ArrangeIcons_Click))

        ' ----- Help -----
        Dim helpMenu As New ToolStripMenuItem("&Help")
        AddMenuItem(helpMenu, "&About MDI Document Workspace", AddressOf About_Click)

        menuBar.Items.Add(fileMenu)
        menuBar.Items.Add(windowMenu)
        menuBar.Items.Add(helpMenu)

        ' The Window menu automatically lists every open child window (click one to activate it).
        menuBar.MdiWindowListItem = windowMenu

        Me.MainMenuStrip = menuBar
        Me.Controls.Add(menuBar)
    End Sub

    Private Function AddToolButton(buttonText As String, tip As String, clickHandler As EventHandler) As ToolStripButton
        Dim btn As New ToolStripButton(buttonText) With {
            .DisplayStyle = ToolStripItemDisplayStyle.Text,
            .ToolTipText = tip,
            .Font = New Font("Segoe UI", 9.0F)
        }
        AddHandler btn.Click, clickHandler
        toolBar.Items.Add(btn)
        Return btn
    End Function

    Private Sub BuildToolBar()
        toolBar = New ToolStrip() With {
            .GripStyle = ToolStripGripStyle.Hidden,
            .BackColor = Color.FromArgb(248, 248, 250)
        }
        AddToolButton("New Document", "Create a new document window (Ctrl+N)", AddressOf NewDocument_Click)
        needsActiveDocument.Add(AddToolButton("Close Active", "Close the active document (Ctrl+W)", AddressOf CloseDocument_Click))
        toolBar.Items.Add(New ToolStripSeparator())
        needsDocuments.Add(AddToolButton("Cascade", "LayoutMdi(MdiLayout.Cascade)", AddressOf Cascade_Click))
        needsDocuments.Add(AddToolButton("Tile Horizontally", "LayoutMdi(MdiLayout.TileHorizontal)", AddressOf TileHorizontal_Click))
        needsDocuments.Add(AddToolButton("Tile Vertically", "LayoutMdi(MdiLayout.TileVertical)", AddressOf TileVertical_Click))
        needsDocuments.Add(AddToolButton("Arrange Icons", "LayoutMdi(MdiLayout.ArrangeIcons) - lines up minimized documents", AddressOf ArrangeIcons_Click))
        Me.Controls.Add(toolBar)
    End Sub

    Private Sub BuildStatusBar()
        statusBar = New StatusStrip() With {
            .BackColor = Color.FromArgb(24, 24, 30),
            .SizingGrip = False
        }
        statusBar.Items.Add(New ToolStripStatusLabel("MDI parent: IsMdiContainer = " & Me.IsMdiContainer.ToString()) With {
            .ForeColor = Color.FromArgb(200, 190, 255)
        })
        docsStatus = New ToolStripStatusLabel() With {.ForeColor = Color.White}
        activeStatus = New ToolStripStatusLabel() With {.ForeColor = Color.White}
        layoutStatus = New ToolStripStatusLabel("Last layout: none yet") With {
            .ForeColor = Color.FromArgb(200, 190, 255),
            .Spring = True,
            .TextAlign = ContentAlignment.MiddleRight
        }
        statusBar.Items.Add(New ToolStripSeparator())
        statusBar.Items.Add(docsStatus)
        statusBar.Items.Add(New ToolStripSeparator())
        statusBar.Items.Add(activeStatus)
        statusBar.Items.Add(layoutStatus)
        Me.Controls.Add(statusBar)
    End Sub

    ' A friendly message shown while no documents are open.
    ' IMPORTANT: the MdiClient only accepts MDI child FORMS, so this Label is added to the parent FORM
    ' (not to mdiClientArea) and is simply placed on top of the MDI area. It uses the same dark colour,
    ' so it looks like text drawn on the MDI area, and it is hidden as soon as a document is open.
    Private Sub BuildEmptyHint()
        If mdiClientArea Is Nothing Then Return
        emptyHint = New Label() With {
            .Text = "No documents are open." & vbCrLf & "Choose File > New Document (Ctrl+N) to create an MDI child window.",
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

    ' ==================================================
    ' DOCUMENTS (MDI CHILDREN)
    ' ==================================================
    Private Sub OpenNewDocument()
        Dim doc As New Week11MdiDocumentForm(nextDocumentNumber)
        nextDocumentNumber += 1

        ' >>> This line makes the document an MDI CHILD of this window. <<<
        doc.MdiParent = Me

        AddHandler doc.FormClosed, AddressOf Document_FormClosed
        doc.Show()
    End Sub

    Private Sub Document_FormClosed(sender As Object, e As FormClosedEventArgs)
        ' Wait until the child has really left the MdiChildren list, then refresh the status bar and menus.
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

    ' Keeps the status bar, the hint and the enabled/disabled menu items in step with the real MDI state.
    Private Sub UpdateWorkspaceState()
        If Me.IsDisposed Then Return

        Dim count As Integer = Me.MdiChildren.Length
        Dim active As Form = Me.ActiveMdiChild            ' the child that currently has focus (or Nothing)

        docsStatus.Text = "Open documents: " & count.ToString()
        activeStatus.Text = "Active: " & If(active IsNot Nothing, active.Text, "none")

        For Each item As ToolStripItem In needsDocuments
            item.Enabled = (count > 0)
        Next
        For Each item As ToolStripItem In needsActiveDocument
            item.Enabled = (active IsNot Nothing)
        Next
        If emptyHint IsNot Nothing Then emptyHint.Visible = (count = 0)
    End Sub

    ' ==================================================
    ' MENU / TOOLBAR ACTIONS
    ' ==================================================
    Private Sub NewDocument_Click(sender As Object, e As EventArgs)
        OpenNewDocument()
    End Sub

    Private Sub CloseDocument_Click(sender As Object, e As EventArgs)
        Dim active As Form = Me.ActiveMdiChild
        If active Is Nothing Then
            MessageBox.Show("There is no active document to close.", "Close Active Document",
                            MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        active.Close()          ' closes only that document; the other children and this parent stay open
    End Sub

    Private Sub Exit_Click(sender As Object, e As EventArgs)
        Me.Close()              ' closes only the workspace (and its documents), never the lesson window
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
            "MDI Document Workspace" & vbCrLf & vbCrLf &
            "This window is the MDI PARENT (IsMdiContainer = True)." & vbCrLf &
            "Every document is an MDI CHILD (childForm.MdiParent = Me) and stays inside this window." & vbCrLf & vbCrLf &
            "The Window menu uses LayoutMdi to arrange the children: Cascade, TileHorizontal, TileVertical and ArrangeIcons." & vbCrLf & vbCrLf &
            "Tip: minimize a few documents, then choose Arrange Icons to line up their minimized icons.",
            "About MDI Document Workspace",
            MessageBoxButtons.OK, MessageBoxIcon.Information)
    End Sub

End Class