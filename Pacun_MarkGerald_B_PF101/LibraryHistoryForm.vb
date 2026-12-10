''' <summary>
''' BORROWING HISTORY - MDI child window of the Library workspace.
''' Every loan ever recorded (returned loans stay here), with search and a status filter (Borrowed / Returned / Overdue).
''' Read-only: loans are created and returned in the Borrow and Return window.
''' </summary>
Public Class LibraryHistoryForm
    Inherits LibraryChildForm

    Private txtSearch As TextBox
    Private cboStatus As ComboBox
    Private grid As DataGridView
    Private countLabel As Label
    Private suppressEvents As Boolean = False

    Public Sub New()
        Me.Text = "Borrowing History"
        Me.Size = New Size(940, 520)
        Me.MinimumSize = New Size(780, 400)
        Me.BackColor = Color.White

        BuildLayout()
        AddHandler Me.Shown, Sub(s, ev) ReloadData()
    End Sub

    Private Sub BuildLayout()
        Dim gridHost As New Panel() With {.Dock = DockStyle.Fill, .Padding = New Padding(12, 0, 12, 12), .BackColor = Color.White}
        grid = LibraryUi.MakeGrid()
        AddHandler grid.CellFormatting, AddressOf Grid_CellFormatting
        gridHost.Controls.Add(grid)
        Me.Controls.Add(gridHost)

        Dim bar As New FlowLayoutPanel() With {
            .Dock = DockStyle.Top, .Height = 54, .Padding = New Padding(12, 8, 12, 0),
            .FlowDirection = FlowDirection.LeftToRight, .WrapContents = True, .BackColor = Color.FromArgb(248, 248, 250)
        }
        bar.Controls.Add(New Label() With {
            .Text = "Search (member, book or ID):", .AutoSize = True, .Margin = New Padding(4, 9, 6, 0),
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(60, 60, 70)
        })
        txtSearch = New TextBox() With {.Width = 190, .Font = New Font("Segoe UI", 10.0F), .Margin = New Padding(0, 6, 12, 0)}
        AddHandler txtSearch.KeyDown, Sub(s, ev)
                                          If ev.KeyCode = Keys.Enter Then
                                              ev.SuppressKeyPress = True
                                              ReloadData()
                                          End If
                                      End Sub
        bar.Controls.Add(txtSearch)

        bar.Controls.Add(New Label() With {
            .Text = "Status:", .AutoSize = True, .Margin = New Padding(4, 9, 6, 0),
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(60, 60, 70)
        })
        cboStatus = New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 120, .Font = New Font("Segoe UI", 10.0F), .Margin = New Padding(0, 6, 12, 0)}
        cboStatus.Items.AddRange(New Object() {"All", "Borrowed", "Returned", "Overdue"})
        cboStatus.SelectedIndex = 0
        AddHandler cboStatus.SelectedIndexChanged, Sub(s, ev)
                                                       If Not suppressEvents Then ReloadData()
                                                   End Sub
        bar.Controls.Add(cboStatus)

        bar.Controls.Add(LibraryUi.MakeButton("Search", Sub(s, ev) ReloadData(), LibraryUi.ButtonKind.Primary, 90))
        bar.Controls.Add(LibraryUi.MakeButton("Clear", AddressOf ClearButton_Click, LibraryUi.ButtonKind.Normal, 90))
        bar.Controls.Add(LibraryUi.MakeButton("Refresh", Sub(s, ev) ReloadData(), LibraryUi.ButtonKind.Normal, 90))
        countLabel = New Label() With {.Text = "Records: 0", .AutoSize = True, .Margin = New Padding(12, 9, 0, 0), .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray}
        bar.Controls.Add(countLabel)
        Me.Controls.Add(bar)

        Me.Controls.Add(LibraryUi.HeaderBar("BORROWING HISTORY"))
    End Sub

    Public Overrides Sub ReloadData()
        Try
            Dim status As String = If(cboStatus.SelectedIndex <= 0, "", Convert.ToString(cboStatus.SelectedItem))
            Dim table As DataTable = LibraryDatabaseHelper.GetTransactions(txtSearch.Text.Trim(), status)
            grid.DataSource = table
            LibraryUi.SetCol(grid, "id", "Transaction ID", 11)
            LibraryUi.SetCol(grid, "member_name", "Member", 22)
            LibraryUi.SetCol(grid, "book_title", "Book", 28)
            LibraryUi.SetCol(grid, "borrow_date", "Borrow Date", 13, "yyyy-MM-dd")
            LibraryUi.SetCol(grid, "due_date", "Due Date", 13, "yyyy-MM-dd")
            LibraryUi.SetCol(grid, "return_date", "Return Date", 13, "yyyy-MM-dd")
            LibraryUi.SetCol(grid, "display_status", "Status", 12)
            countLabel.Text = "Records: " & table.Rows.Count.ToString()
        Catch ex As Exception
            LibraryUi.ShowError(ex)
        End Try
    End Sub

    Private Sub ClearButton_Click(sender As Object, e As EventArgs)
        suppressEvents = True
        txtSearch.Clear()
        cboStatus.SelectedIndex = 0
        suppressEvents = False
        ReloadData()
    End Sub

    ' Borrowed = blue, Returned = green, Overdue = red
    Private Sub Grid_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs)
        If e.RowIndex < 0 OrElse e.Value Is Nothing Then Return
        If grid.Columns(e.ColumnIndex).Name = "display_status" Then
            Select Case Convert.ToString(e.Value)
                Case "Overdue"
                    e.CellStyle.ForeColor = Color.FromArgb(190, 50, 50)
                Case "Returned"
                    e.CellStyle.ForeColor = Color.FromArgb(40, 140, 80)
                Case Else
                    e.CellStyle.ForeColor = Color.FromArgb(50, 110, 180)
            End Select
            e.CellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        End If
    End Sub

End Class