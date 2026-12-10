''' <summary>
''' BORROW AND RETURN BOOKS - MDI child window of the Library workspace.
'''   Top: borrow a book (member, available book, borrow date, due date).
'''   Bottom: the loans that are not returned yet (Borrowed / Overdue); select one and press Return.
''' Both actions run as database transactions in LibraryDatabaseHelper, so the loan record and the available copies always agree.
''' </summary>
Public Class LibraryBorrowReturnForm
    Inherits LibraryChildForm

    Private cboMember As ComboBox
    Private cboBook As ComboBox
    Private dtBorrow As DateTimePicker
    Private dtDue As DateTimePicker
    Private borrowButton As Button
    Private resultLabel As Label
    Private txtSearch As TextBox
    Private loansGrid As DataGridView
    Private returnButton As Button
    Private countLabel As Label

    Public Sub New()
        Me.Text = "Borrow and Return Books"
        Me.Size = New Size(940, 600)
        Me.MinimumSize = New Size(780, 520)
        Me.BackColor = Color.White

        BuildLayout()
        AddHandler Me.Shown, Sub(s, ev) ReloadData()
    End Sub

    ' =====================================================================
    '  INTERFACE
    ' =====================================================================
    Private Sub BuildLayout()
        ' added bottom-to-top: grid (fill), return bar, loan search, section title, borrow card, header
        Dim gridHost As New Panel() With {.Dock = DockStyle.Fill, .Padding = New Padding(12, 0, 12, 4), .BackColor = Color.White}
        loansGrid = LibraryUi.MakeGrid()
        AddHandler loansGrid.CellFormatting, AddressOf LoansGrid_CellFormatting
        gridHost.Controls.Add(loansGrid)
        Me.Controls.Add(gridHost)

        Me.Controls.Add(BuildReturnBar())
        Me.Controls.Add(BuildLoanSearchBar())
        Me.Controls.Add(New Label() With {
            .Text = "Books currently on loan", .Dock = DockStyle.Top, .Height = 30, .Padding = New Padding(16, 0, 0, 0),
            .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = LibraryUi.AccentText, .TextAlign = ContentAlignment.BottomLeft
        })
        Me.Controls.Add(BuildBorrowCard())
        Me.Controls.Add(LibraryUi.HeaderBar("BORROW AND RETURN BOOKS"))
    End Sub

    Private Function BuildBorrowCard() As Panel
        Dim card As New Panel() With {.Dock = DockStyle.Top, .Height = 150, .BackColor = Color.White, .Padding = New Padding(12, 6, 12, 0)}

        Dim table As New TableLayoutPanel() With {.Dock = DockStyle.Top, .Height = 60, .ColumnCount = 4, .RowCount = 2, .BackColor = Color.White}
        table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 32.0F))
        table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 38.0F))
        table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 15.0F))
        table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 15.0F))
        table.RowStyles.Add(New RowStyle(SizeType.Absolute, 22))
        table.RowStyles.Add(New RowStyle(SizeType.Absolute, 34))

        cboMember = New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Font = New Font("Segoe UI", 10.0F)}
        cboBook = New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Font = New Font("Segoe UI", 10.0F)}
        dtBorrow = New DateTimePicker() With {.Format = DateTimePickerFormat.Short, .Value = Date.Today, .MaxDate = Date.Today, .Font = New Font("Segoe UI", 10.0F)}
        dtDue = New DateTimePicker() With {.Format = DateTimePickerFormat.Short, .Value = Date.Today.AddDays(7), .Font = New Font("Segoe UI", 10.0F)}
        AddHandler dtBorrow.ValueChanged, Sub(s, ev) dtDue.Value = dtBorrow.Value.Date.AddDays(7)      ' a new borrow date suggests +7 days

        LibraryUi.Place(table, "Member", cboMember, 0, 0)
        LibraryUi.Place(table, "Available book", cboBook, 1, 0)
        LibraryUi.Place(table, "Borrow date", dtBorrow, 2, 0)
        LibraryUi.Place(table, "Due date", dtDue, 3, 0)

        borrowButton = LibraryUi.MakeButton("Borrow Book", AddressOf BorrowButton_Click, LibraryUi.ButtonKind.Primary, 140)
        borrowButton.Location = New Point(16, 76)
        resultLabel = New Label() With {
            .Location = New Point(170, 80), .Size = New Size(700, 40), .Font = New Font("Segoe UI", 9.5F),
            .ForeColor = Color.Gray, .Anchor = AnchorStyles.Top Or AnchorStyles.Left Or AnchorStyles.Right,
            .Text = "Choose a member and an available book, set the dates, then press Borrow Book."
        }

        card.Controls.Add(table)
        card.Controls.Add(borrowButton)
        card.Controls.Add(resultLabel)
        Return card
    End Function

    Private Function BuildLoanSearchBar() As FlowLayoutPanel
        Dim bar As New FlowLayoutPanel() With {
            .Dock = DockStyle.Top, .Height = 46, .Padding = New Padding(12, 4, 12, 0),
            .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .BackColor = Color.FromArgb(248, 248, 250)
        }
        bar.Controls.Add(New Label() With {
            .Text = "Find a loan (member, book or ID):", .AutoSize = True, .Margin = New Padding(4, 9, 6, 0),
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(60, 60, 70)
        })
        txtSearch = New TextBox() With {.Width = 200, .Font = New Font("Segoe UI", 10.0F), .Margin = New Padding(0, 6, 8, 0)}
        AddHandler txtSearch.KeyDown, Sub(s, ev)
                                          If ev.KeyCode = Keys.Enter Then
                                              ev.SuppressKeyPress = True
                                              LoadLoans()
                                          End If
                                      End Sub
        bar.Controls.Add(txtSearch)
        bar.Controls.Add(LibraryUi.MakeButton("Search", Sub(s, ev) LoadLoans(), LibraryUi.ButtonKind.Primary, 90))
        bar.Controls.Add(LibraryUi.MakeButton("Show All", Sub(s, ev)
                                                              txtSearch.Clear()
                                                              LoadLoans()
                                                          End Sub, LibraryUi.ButtonKind.Normal, 90))
        countLabel = New Label() With {.Text = "Loans: 0", .AutoSize = True, .Margin = New Padding(12, 9, 0, 0), .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray}
        bar.Controls.Add(countLabel)
        Return bar
    End Function

    Private Function BuildReturnBar() As FlowLayoutPanel
        Dim bar As New FlowLayoutPanel() With {
            .Dock = DockStyle.Bottom, .Height = 52, .Padding = New Padding(12, 8, 12, 0),
            .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .BackColor = Color.White
        }
        returnButton = LibraryUi.MakeButton("Return Selected Book", AddressOf ReturnButton_Click, LibraryUi.ButtonKind.Primary, 180)
        bar.Controls.Add(returnButton)
        bar.Controls.Add(New Label() With {
            .Text = "Select a loan in the table, then press Return. The history keeps the record.",
            .AutoSize = True, .Margin = New Padding(10, 10, 0, 0), .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray
        })
        Return bar
    End Function

    ' =====================================================================
    '  LOADING DATA
    ' =====================================================================
    Public Overrides Sub ReloadData()
        LoadChoices()
        LoadLoans()
    End Sub

    ' The drop-downs: all members, and only the books that still have a free copy.
    Private Sub LoadChoices()
        Try
            Dim previousMember As Object = cboMember.SelectedValue
            cboMember.DataSource = Nothing
            cboMember.DisplayMember = "label"
            cboMember.ValueMember = "id"
            cboMember.DataSource = LibraryDatabaseHelper.GetMemberChoices()
            If previousMember IsNot Nothing AndAlso TypeOf previousMember Is Integer Then cboMember.SelectedValue = previousMember

            cboBook.DataSource = Nothing
            cboBook.DisplayMember = "label"
            cboBook.ValueMember = "id"
            cboBook.DataSource = LibraryDatabaseHelper.GetAvailableBookChoices()

            Dim canBorrow As Boolean = (cboMember.Items.Count > 0 AndAlso cboBook.Items.Count > 0)
            borrowButton.Enabled = canBorrow
            If cboMember.Items.Count = 0 Then
                resultLabel.ForeColor = Color.FromArgb(190, 50, 50)
                resultLabel.Text = "There are no registered members yet. Register a member first."
            ElseIf cboBook.Items.Count = 0 Then
                resultLabel.ForeColor = Color.FromArgb(190, 50, 50)
                resultLabel.Text = "No books are available right now: every copy is on loan."
            End If
        Catch ex As Exception
            LibraryUi.ShowError(ex)
        End Try
    End Sub

    Private Sub LoadLoans()
        Try
            Dim table As DataTable = LibraryDatabaseHelper.GetActiveLoans(txtSearch.Text.Trim())
            loansGrid.DataSource = table
            LibraryUi.SetCol(loansGrid, "id", "Transaction ID", 12)
            LibraryUi.SetCol(loansGrid, "member_name", "Member", 24)
            LibraryUi.SetCol(loansGrid, "book_title", "Book", 30)
            LibraryUi.SetCol(loansGrid, "borrow_date", "Borrowed", 14, "yyyy-MM-dd")
            LibraryUi.SetCol(loansGrid, "due_date", "Due Date", 14, "yyyy-MM-dd")
            LibraryUi.SetCol(loansGrid, "display_status", "Status", 12)
            countLabel.Text = "Loans: " & table.Rows.Count.ToString()
        Catch ex As Exception
            LibraryUi.ShowError(ex)
        End Try
    End Sub

    ' "Overdue" is shown in red, "Borrowed" in blue.
    Private Sub LoansGrid_CellFormatting(sender As Object, e As DataGridViewCellFormattingEventArgs)
        If e.RowIndex < 0 OrElse e.Value Is Nothing Then Return
        If loansGrid.Columns(e.ColumnIndex).Name = "display_status" Then
            e.CellStyle.ForeColor = If(Convert.ToString(e.Value) = "Overdue", Color.FromArgb(190, 50, 50), Color.FromArgb(50, 110, 180))
            e.CellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        End If
    End Sub

    ' =====================================================================
    '  BORROW
    ' =====================================================================
    Private Sub BorrowButton_Click(sender As Object, e As EventArgs)
        Dim memberRow As DataRowView = TryCast(cboMember.SelectedItem, DataRowView)
        Dim bookRow As DataRowView = TryCast(cboBook.SelectedItem, DataRowView)
        If memberRow Is Nothing Then
            LibraryUi.Warn("Please select a member.", cboMember)
            Return
        End If
        If bookRow Is Nothing Then
            LibraryUi.Warn("Please select an available book.", cboBook)
            Return
        End If
        If dtDue.Value.Date < dtBorrow.Value.Date Then
            LibraryUi.Warn("The due date cannot be before the borrow date.", dtDue)
            Return
        End If

        Try
            Dim transactionId As Long = LibraryDatabaseHelper.BorrowBook(Convert.ToInt32(memberRow("id")), Convert.ToInt32(bookRow("id")),
                                                                           dtBorrow.Value.Date, dtDue.Value.Date)
            resultLabel.ForeColor = Color.FromArgb(40, 140, 80)
            resultLabel.Text = ChrW(10004) & "  Transaction " & transactionId.ToString() & " recorded. Status: Borrowed. " &
                               "Due date: " & dtDue.Value.ToString("yyyy-MM-dd") & "."
            ReloadData()
            NotifyDataChanged()
        Catch ex As Exception
            LibraryUi.ShowError(ex)
            ReloadData()        ' the book list may have changed (for example the last copy was just taken)
        End Try
    End Sub

    ' =====================================================================
    '  RETURN
    ' =====================================================================
    Private Sub ReturnButton_Click(sender As Object, e As EventArgs)
        If loansGrid.SelectedRows.Count = 0 Then
            MessageBox.Show("Please select a loan in the table first.", "Return Book", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim row As DataGridViewRow = loansGrid.SelectedRows(0)
        Dim transactionId As Long = Convert.ToInt64(row.Cells("id").Value)
        Dim bookTitle As String = Convert.ToString(row.Cells("book_title").Value)
        Dim memberName As String = Convert.ToString(row.Cells("member_name").Value)

        If MessageBox.Show("Return """ & bookTitle & """ from " & memberName & "?", "Return Book",
                           MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return

        Try
            Dim daysLate As Integer = LibraryDatabaseHelper.ReturnBook(transactionId, Date.Today)
            resultLabel.ForeColor = Color.FromArgb(40, 140, 80)
            resultLabel.Text = ChrW(10004) & "  """ & bookTitle & """ was returned" &
                               If(daysLate > 0, " " & daysLate.ToString() & " day(s) after the due date.", " on time.") &
                               " The copy is available again."
            ReloadData()
            NotifyDataChanged()
        Catch ex As Exception
            LibraryUi.ShowError(ex)
            ReloadData()
        End Try
    End Sub

End Class