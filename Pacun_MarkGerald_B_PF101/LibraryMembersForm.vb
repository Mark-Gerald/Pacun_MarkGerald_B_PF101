''' <summary>
''' MEMBER MANAGEMENT - MDI child window of the Library workspace.
''' Register / Update / Delete / Clear, and search by member name or member ID.
''' </summary>
Public Class LibraryMembersForm
    Inherits LibraryChildForm

    Private txtId As TextBox
    Private txtName As TextBox
    Private txtContact As TextBox
    Private txtEmail As TextBox
    Private txtRegistered As TextBox
    Private txtSearch As TextBox
    Private grid As DataGridView
    Private countLabel As Label
    Private suppressSelection As Boolean = False

    Public Sub New()
        Me.Text = "Member Management"
        Me.Size = New Size(900, 540)
        Me.MinimumSize = New Size(760, 440)
        Me.BackColor = Color.White

        BuildLayout()
        AddHandler Me.Shown, Sub(s, ev) ReloadData()
    End Sub

    ' =====================================================================
    '  INTERFACE
    ' =====================================================================
    Private Sub BuildLayout()
        Dim gridHost As New Panel() With {.Dock = DockStyle.Fill, .Padding = New Padding(12, 0, 12, 12), .BackColor = Color.White}
        grid = LibraryUi.MakeGrid()
        AddHandler grid.SelectionChanged, AddressOf Grid_SelectionChanged
        gridHost.Controls.Add(grid)
        Me.Controls.Add(gridHost)

        Me.Controls.Add(BuildSearchPanel())
        Me.Controls.Add(BuildButtonPanel())
        Me.Controls.Add(BuildFieldsTable())
        Me.Controls.Add(LibraryUi.HeaderBar("MEMBER MANAGEMENT"))
    End Sub

    Private Function BuildFieldsTable() As TableLayoutPanel
        Dim table As TableLayoutPanel = LibraryUi.FieldsTable(3, 2)

        txtId = LibraryUi.ReadOnlyBox()
        txtName = LibraryUi.InputBox(120)
        txtContact = LibraryUi.InputBox(30)
        txtEmail = LibraryUi.InputBox(120)
        txtRegistered = LibraryUi.ReadOnlyBox()

        LibraryUi.Place(table, "Member ID (automatic)", txtId, 0, 0)
        LibraryUi.Place(table, "Full Name", txtName, 1, 0)
        LibraryUi.Place(table, "Contact Number", txtContact, 2, 0)
        LibraryUi.Place(table, "Email Address", txtEmail, 0, 1)
        LibraryUi.Place(table, "Registration Date (automatic)", txtRegistered, 1, 1)
        Return table
    End Function

    Private Function BuildButtonPanel() As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel() With {
            .Dock = DockStyle.Top, .Height = 50, .Padding = New Padding(12, 6, 12, 0),
            .FlowDirection = FlowDirection.LeftToRight, .WrapContents = False, .BackColor = Color.White
        }
        panel.Controls.Add(LibraryUi.MakeButton("Register Member", AddressOf RegisterButton_Click, LibraryUi.ButtonKind.Primary, 140))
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
            .Text = "Search (name or member ID):", .AutoSize = True, .Margin = New Padding(4, 9, 6, 0),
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
        countLabel = New Label() With {.Text = "Members: 0", .AutoSize = True, .Margin = New Padding(12, 9, 0, 0), .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray}
        panel.Controls.Add(countLabel)
        Return panel
    End Function

    ' =====================================================================
    '  READ
    ' =====================================================================
    Public Overrides Sub ReloadData()
        Try
            Dim table As DataTable = LibraryDatabaseHelper.GetMembers(txtSearch.Text.Trim())
            suppressSelection = True
            grid.DataSource = table
            LibraryUi.SetCol(grid, "id", "ID", 8)
            LibraryUi.SetCol(grid, "full_name", "Full Name", 28)
            LibraryUi.SetCol(grid, "contact_number", "Contact Number", 18)
            LibraryUi.SetCol(grid, "email", "Email Address", 30)
            LibraryUi.SetCol(grid, "registration_date", "Registered", 16, "yyyy-MM-dd")
            grid.ClearSelection()
            suppressSelection = False
            countLabel.Text = "Members: " & table.Rows.Count.ToString()
        Catch ex As Exception
            suppressSelection = False
            LibraryUi.ShowError(ex)
        End Try
    End Sub

    Private Sub Grid_SelectionChanged(sender As Object, e As EventArgs)
        If suppressSelection OrElse grid.SelectedRows.Count = 0 Then Return
        Dim row As DataGridViewRow = grid.SelectedRows(0)
        txtId.Text = CellText(row, "id")
        txtName.Text = CellText(row, "full_name")
        txtContact.Text = CellText(row, "contact_number")
        txtEmail.Text = CellText(row, "email")
        Dim registered As Object = row.Cells("registration_date").Value
        txtRegistered.Text = If(registered Is Nothing OrElse IsDBNull(registered), "", Convert.ToDateTime(registered).ToString("yyyy-MM-dd"))
    End Sub

    Private Shared Function CellText(row As DataGridViewRow, columnName As String) As String
        If Not row.DataGridView.Columns.Contains(columnName) Then Return ""
        Return Convert.ToString(row.Cells(columnName).Value)
    End Function

    ' =====================================================================
    '  REGISTER / UPDATE / DELETE / CLEAR
    ' =====================================================================
    Private Function ValidateInput() As Boolean
        If txtName.Text.Trim().Length < 2 Then Return LibraryUi.Warn("Please enter the member's full name.", txtName)
        If Not LibraryUi.IsValidPhone(txtContact.Text.Trim()) Then
            Return LibraryUi.Warn("Please enter a valid contact number (7 to 15 digits, for example 0917 123 4567).", txtContact)
        End If
        If Not LibraryUi.IsValidEmail(txtEmail.Text.Trim()) Then
            Return LibraryUi.Warn("Please enter a valid email address, for example name@example.com.", txtEmail)
        End If
        Return True
    End Function

    Private Sub RegisterButton_Click(sender As Object, e As EventArgs)
        If Not ValidateInput() Then Return
        Try
            Dim newId As Integer = LibraryDatabaseHelper.SaveMember(0, txtName.Text.Trim(), txtContact.Text.Trim(), txtEmail.Text.Trim())
            ClearFields()
            txtSearch.Clear()
            ReloadData()
            NotifyDataChanged()
            MessageBox.Show("Member registered successfully (ID " & newId.ToString() & ").", "Register Member", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            LibraryUi.ShowError(ex)
        End Try
    End Sub

    Private Sub UpdateButton_Click(sender As Object, e As EventArgs)
        Dim id As Integer
        If Not Integer.TryParse(txtId.Text, id) OrElse id <= 0 Then
            MessageBox.Show("Please select a member in the table first.", "Update Member", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        If Not ValidateInput() Then Return

        Try
            LibraryDatabaseHelper.SaveMember(id, txtName.Text.Trim(), txtContact.Text.Trim(), txtEmail.Text.Trim())
            ClearFields()
            txtSearch.Clear()
            ReloadData()
            NotifyDataChanged()
            MessageBox.Show("Member updated successfully.", "Update Member", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            LibraryUi.ShowError(ex)
        End Try
    End Sub

    Private Sub DeleteButton_Click(sender As Object, e As EventArgs)
        Dim id As Integer
        If Not Integer.TryParse(txtId.Text, id) OrElse id <= 0 Then
            MessageBox.Show("Please select a member in the table first.", "Delete Member", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If
        If MessageBox.Show("Delete " & txtName.Text.Trim() & " (ID " & id.ToString() & ")?" & vbCrLf & "This cannot be undone.",
                           "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return

        Try
            LibraryDatabaseHelper.DeleteMember(id)        ' blocked by the database if the member has borrowing history
            ClearFields()
            txtSearch.Clear()
            ReloadData()
            NotifyDataChanged()
            MessageBox.Show("Member deleted.", "Delete Member", MessageBoxButtons.OK, MessageBoxIcon.Information)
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
        txtName.Clear()
        txtContact.Clear()
        txtEmail.Clear()
        txtRegistered.Clear()
        grid.ClearSelection()
        txtName.Focus()
    End Sub

End Class