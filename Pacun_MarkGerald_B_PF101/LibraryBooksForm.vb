''' <summary>
''' BOOK MANAGEMENT - MDI child window of the Library workspace.
''' Add / Update / Delete / Clear, search by title, author or book ID, and an availability status for every book.
''' </summary>
Public Class LibraryBooksForm
    Inherits LibraryChildForm

    Private txtId As TextBox
    Private txtTitle As TextBox
    Private txtAuthor As TextBox
    Private cboCategory As ComboBox
    Private txtIsbn As TextBox
    Private numQuantity As NumericUpDown
    Private txtAvailable As TextBox
    Private txtSearch As TextBox
    Private grid As DataGridView
    Private countLabel As Label
    Private suppressSelection As Boolean = False

    Public Sub New()
        Me.Text = "Book Management"
        Me.Size = New Size(940, 560)
        Me.MinimumSize = New Size(780, 460)
        Me.BackColor = Color.White

        BuildLayout()
        AddHandler Me.Shown, Sub(s, ev) ReloadData()
    End Sub

    ' =====================================================================
    '  INTERFACE
    ' =====================================================================
    Private Sub BuildLayout()
        ' the control added LAST sits closest to the edge: header, fields, buttons, search, grid (top to bottom)
        Dim gridHost As New Panel() With {.Dock = DockStyle.Fill, .Padding = New Padding(12, 0, 12, 12), .BackColor = Color.White}
        grid = LibraryUi.MakeGrid()
        AddHandler grid.SelectionChanged, AddressOf Grid_SelectionChanged
        AddHandler grid.CellFormatting, AddressOf Grid_CellFormatting
        gridHost.Controls.Add(grid)
        Me.Controls.Add(gridHost)

        Me.Controls.Add(BuildSearchPanel())
        Me.Controls.Add(BuildButtonPanel())
        Me.Controls.Add(BuildFieldsTable())
        Me.Controls.Add(LibraryUi.HeaderBar("BOOK MANAGEMENT"))
    End Sub

    Private Function BuildFieldsTable() As TableLayoutPanel
        Dim table As TableLayoutPanel = LibraryUi.FieldsTable(4, 2)

        txtId = LibraryUi.ReadOnlyBox()
        txtTitle = LibraryUi.InputBox(150)
        txtAuthor = LibraryUi.InputBox(100)
        cboCategory = New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDown, .MaxLength = 50, .Font = New Font("Segoe UI", 10.0F)}
        cboCategory.Items.AddRange(New Object() {"Programming", "Computer Science", "Fiction", "Non-Fiction", "Science", "Mathematics", "History", "Reference"})
        txtIsbn = LibraryUi.InputBox(20)
        numQuantity = New NumericUpDown() With {.Minimum = 1, .Maximum = 9999, .Value = 1, .Font = New Font("Segoe UI", 10.0F)}
        txtAvailable = LibraryUi.ReadOnlyBox()

        LibraryUi.Place(table, "Book ID (automatic)", txtId, 0, 0)
        LibraryUi.Place(table, "Book Title", txtTitle, 1, 0)
        LibraryUi.Place(table, "Author", txtAuthor, 2, 0)
        LibraryUi.Place(table, "Category", cboCategory, 3, 0)
        LibraryUi.Place(table, "ISBN (optional)", txtIsbn, 0, 1)
        LibraryUi.Place(table, "Quantity (total copies)", numQuantity, 1, 1)
        LibraryUi.Place(table, "Available copies", txtAvailable, 2, 1)
        Return table
    End Function

    Private Function BuildButtonPanel() As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel() With {
            .Dock = DockStyle.Top, .Height = 50, .Padding = New Padding(12, 6, 12, 0),
            .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .BackColor = Color.White
        }
        panel.Controls.Add(LibraryUi.MakeButton("Add Book", AddressOf AddButton_Click, LibraryUi.ButtonKind.Primary, 110))
        panel.Controls.Add(LibraryUi.MakeButton("Update", AddressOf UpdateButton_Click, LibraryUi.ButtonKind.Normal))
        panel.Controls.Add(LibraryUi.MakeButton("Delete", AddressOf DeleteButton_Click, LibraryUi.ButtonKind.Danger))
        panel.Controls.Add(LibraryUi.MakeButton("Clear", AddressOf ClearButton_Click, LibraryUi.ButtonKind.Normal))
        Return panel
    End Function

    Private Function BuildSearchPanel() As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel() With {
            .Dock = DockStyle.Top, .Height = 50, .Padding = New Padding(12, 6, 12, 0),
            .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .BackColor = Color.FromArgb(248, 248, 250)
        }
        panel.Controls.Add(New Label() With {
            .Text = "Search (title, author or book ID):", .AutoSize = True, .Margin = New Padding(4, 9, 6, 0),
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(60, 60, 70)
        })
        txtSearch = New TextBox() With {.Width = 200, .Font = New Font("Segoe UI", 10.0F), .Margin = New Padding(0, 6, 8, 0)}
        AddHandler txtSearch.KeyDown, Sub(s, ev)
                                          If ev.KeyCode = Keys.Enter Then
                                              ev.SuppressKeyPress = True
                                              ReloadData()
                                          End If
                                      End Sub
        panel.Controls.Add(txtSearch)
        panel.Controls.Add(LibraryUi.MakeButton("Search", Sub(s, ev) ReloadData(), LibraryUi.ButtonKind.Primary, 90))
        panel.Controls.Add(LibraryUi.MakeButton("Show All", Sub(s, ev)
                                                                txtSearch.Clear()
                                                                ReloadData()
                                                            End Sub, LibraryUi.ButtonKind.Normal, 90))
        countLabel = New Label() With {.Text = "Books: 0", .AutoSize = True, .Margin = New Padding(12, 9, 0, 0), .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray}
        panel.Controls.Add(countLabel)
        Return panel
    End Function

    ' =====================================================================
    '  READ
    ' =====================================================================
    Public Overrides Sub ReloadData()
        Try
            Dim table As DataTable = LibraryDatabaseHelper.GetBooks(txtSearch.Text.Trim())
            suppressSelection = True
            grid.DataSource = table
            LibraryUi.SetCol(grid, "id", "ID", 6)
            LibraryUi.SetCol(grid, "title", "Title", 28)
            LibraryUi.SetCol(grid, "author", "Author", 20)
            LibraryUi.SetCol(grid, "category", "Category", 15)
            LibraryUi.SetCol(grid, "isbn", "ISBN", 14)
            LibraryUi.SetCol(grid, "quantity", "Quantity", 9)
            LibraryUi.SetCol(grid, "available_copies", "Available", 9)
            LibraryUi.SetCol(grid, "availability", "Status", 12)
            grid.ClearSelection()
            suppressSelection = False
            countLabel.Text = "Books: " & table.Rows.Count.ToString()
        Catch ex As Exception
            suppressSelection = False
            LibraryUi.ShowError(ex)
        End Try
    End Sub

    Private Sub Grid_SelectionChanged(sender As Object, e As EventArgs)
        If suppressSelection OrElse grid.SelectedRows.Count = 0 Then Return
        Dim row As DataGridViewRow = grid.SelectedRows(0)
        txtId.Text = CellText(row, "id")
        txtTitle.Text = CellText(row, "title")
        txtAuthor.Text = CellText(row, "author")
        cboCategory.Text = CellText(row, "category")
        txtIsbn.Text = CellText(row, "isbn")
        Dim quantity As Integer
        If Integer.TryParse(CellText(row, "quantity"), quantity) Then numQuantity.Value = Math.Max(numQuantity.Minimum, Math.Min(numQuantity.Maximum, quantity))
        txtAvailable.Text = CellText(row, "available_copies")
    End Sub

    Private Shared Function CellText(row As DataGridViewRow, columnName As String) As String
        If Not row.DataGridView.Columns.Contains(columnName) Then Return ""
        Return Convert.ToString(row.Cells(columnName).Value)
    End Function

    ' green "Available" / red "Unavailable"
    Private Sub Grid_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs)
        If e.RowIndex < 0 OrElse e.Value Is Nothing Then Return
        If grid.Columns(e.ColumnIndex).Name = "availability" Then
            e.CellStyle.ForeColor = If(Convert.ToString(e.Value) = "Available", Color.FromArgb(40, 140, 80), Color.FromArgb(190, 50, 50))
            e.CellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        End If
    End Sub

    ' =====================================================================
    '  ADD / UPDATE / DELETE / CLEAR
    ' =====================================================================
    Private Function ValidateInput() As Boolean
        If txtTitle.Text.Trim() = "" Then Return LibraryUi.Warn("Please enter the book title.", txtTitle)
        If txtAuthor.Text.Trim() = "" Then Return LibraryUi.Warn("Please enter the author.", txtAuthor)
        If cboCategory.Text.Trim() = "" Then Return LibraryUi.Warn("Please enter or choose a category.", cboCategory)

        Dim isbn As String = txtIsbn.Text.Trim()
        If isbn <> "" Then
            Dim digits As Integer = 0
            Dim bad As Boolean = False
            For Each ch As Char In isbn
                If Char.IsDigit(ch) OrElse Char.ToUpperInvariant(ch) = "X"c Then
                    digits += 1
                ElseIf ch <> "-"c AndAlso ch <> " "c Then
                    bad = True
                End If
            Next
            If bad OrElse digits < 10 OrElse digits > 13 Then
                Return LibraryUi.Warn("The ISBN should have 10 to 13 digits (dashes are allowed), or leave it empty.", txtIsbn)
            End If
        End If
        Return True
    End Function

    Private Sub AddButton_Click(sender As Object, e As EventArgs)
        If Not ValidateInput() Then Return
        Try
            Dim newId As Integer = LibraryDatabaseHelper.SaveBook(0, txtTitle.Text.Trim(), txtAuthor.Text.Trim(),
                                                                   cboCategory.Text.Trim(), txtIsbn.Text, CInt(numQuantity.Value))
            ClearFields()
            txtSearch.Clear()
            ReloadData()
            NotifyDataChanged()
            MessageBox.Show("Book added successfully (ID " & newId.ToString() & ").", "Add Book", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            LibraryUi.ShowError(ex)
        End Try
    End Sub

    Private Sub UpdateButton_Click(sender As Object, e As EventArgs)
        Dim id As Integer
        If Not Integer.TryParse(txtId.Text, id) OrElse id <= 0 Then
            MessageBox.Show("Please select a book in the table first.", "Update Book", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        If Not ValidateInput() Then Return

        Try
            LibraryDatabaseHelper.SaveBook(id, txtTitle.Text.Trim(), txtAuthor.Text.Trim(), cboCategory.Text.Trim(), txtIsbn.Text, CInt(numQuantity.Value))
            ClearFields()
            txtSearch.Clear()
            ReloadData()
            NotifyDataChanged()
            MessageBox.Show("Book updated successfully.", "Update Book", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            LibraryUi.ShowError(ex)
        End Try
    End Sub

    Private Sub DeleteButton_Click(sender As Object, e As EventArgs)
        Dim id As Integer
        If Not Integer.TryParse(txtId.Text, id) OrElse id <= 0 Then
            MessageBox.Show("Please select a book in the table first.", "Delete Book", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        If MessageBox.Show("Delete """ & txtTitle.Text.Trim() & """ (ID " & id.ToString() & ")?" & vbCrLf & "This cannot be undone.",
                           "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return

        Try
            LibraryDatabaseHelper.DeleteBook(id)          ' blocked by the database if the book has borrowing history
            ClearFields()
            txtSearch.Clear()
            ReloadData()
            NotifyDataChanged()
            MessageBox.Show("Book deleted.", "Delete Book", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            LibraryUi.ShowError(ex)
        End Try
    End Sub

    Private Sub ClearButton_Click(sender As Object, e As EventArgs)
        ClearFields()
        txtSearch.Clear()
        ReloadData()
    End Sub

    Private Sub ClearFields()
        txtId.Clear()
        txtTitle.Clear()
        txtAuthor.Clear()
        cboCategory.Text = ""
        txtIsbn.Clear()
        numQuantity.Value = 1
        txtAvailable.Clear()
        grid.ClearSelection()
        txtTitle.Focus()
    End Sub

End Class