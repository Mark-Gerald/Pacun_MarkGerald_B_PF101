Imports System.Data.SqlClient
Imports MySql.Data.MySqlClient

''' <summary>
''' STUDENT INFORMATION MANAGEMENT SYSTEM - the Week 12 CRUD window.
''' It is opened as an MDI CHILD by Week12MdiWorkspaceForm (crudWindow.MdiParent = workspace).
'''   Create : Add button      -> INSERT
'''   Read   : the grid        -> SELECT
'''   Update : Update button   -> UPDATE
'''   Delete : Delete button   -> DELETE
'''   Search : Search button   -> SELECT ... WHERE (id / first name / last name)
''' Every SQL statement uses parameters (@name), never text pasted together from user input.
''' </summary>
Public Class Week12CrudForm
    Inherits Form

    ' =====================================================================
    '  DATABASE SETTINGS  -  CHANGE THESE TO MATCH YOUR XAMPP MYSQL
    ' =====================================================================
    Private Const DbServer As String = "localhost"
    Private Const DbPort As UInteger = 3306UI
    Friend Const DbName As String = "student_management_db"
    Private Const DbUser As String = "root"
    Private Const DbPassword As String = ""          ' <-- put your MySQL root password between the quotes ("" = no password)
    ' =====================================================================

    Private Const SelectAllSql As String = "SELECT id, first_name, last_name, age, email, course FROM students"

    Private ReadOnly darkBar As Color = Color.FromArgb(24, 24, 30)
    Private ReadOnly accentPurple As Color = Color.FromArgb(138, 100, 255)

    Private txtId As TextBox
    Private txtFirstName As TextBox
    Private txtLastName As TextBox
    Private txtAge As TextBox
    Private txtEmail As TextBox
    Private txtCourse As TextBox
    Private txtSearch As TextBox
    Private studentsGrid As DataGridView
    Private connectionLabel As Label
    Private countLabel As Label

    Private suppressSelection As Boolean = False     ' stops the grid from filling the fields while it is being reloaded

    Public Sub New(Optional windowNumber As Integer = 1)
        Me.Text = "Student Information Management System" & If(windowNumber > 1, " (" & windowNumber.ToString() & ")", "")
        Me.Size = New Size(900, 560)
        Me.MinimumSize = New Size(760, 460)
        Me.BackColor = Color.White

        BuildLayout()

        AddHandler Me.Shown, Sub(s, ev) LoadStudents()
    End Sub

    ' =====================================================================
    '  CONNECTION
    ' =====================================================================
    Friend Shared Function BuildConnectionString() As String
        Dim builder As New MySqlConnectionStringBuilder() With {
            .Server = DbServer,
            .Port = DbPort,
            .Database = DbName,
            .UserID = DbUser,
            .Password = DbPassword,
            .ConnectionTimeout = 5UI
        }
        Return builder.ConnectionString
    End Function

    ' =====================================================================
    '  INTERFACE
    ' =====================================================================
    Private Sub BuildLayout()
        ' Docking: the control added LAST sits closest to the edge, so the order below gives
        ' header -> fields -> buttons -> search -> grid (top to bottom).
        Dim gridHost As New Panel() With {
            .Dock = DockStyle.Fill,
            .Padding = New Padding(12, 0, 12, 12),
            .BackColor = Color.White
        }
        studentsGrid = BuildGrid()
        gridHost.Controls.Add(studentsGrid)
        Me.Controls.Add(gridHost)

        Me.Controls.Add(BuildSearchPanel())
        Me.Controls.Add(BuildButtonPanel())
        Me.Controls.Add(BuildFieldsPanel())
        Me.Controls.Add(BuildHeaderBar())
    End Sub

    Private Function BuildHeaderBar() As Panel
        Dim bar As New Panel() With {.Dock = DockStyle.Top, .Height = 48, .BackColor = darkBar}

        bar.Controls.Add(New Label() With {
            .Text = "STUDENT INFORMATION MANAGEMENT SYSTEM",
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 10.5F, FontStyle.Bold),
            .ForeColor = Color.White,
            .TextAlign = ContentAlignment.MiddleLeft,
            .Padding = New Padding(16, 0, 0, 0)
        })

        connectionLabel = New Label() With {
            .Dock = DockStyle.Right,
            .AutoSize = False,
            .Width = 300,
            .Font = New Font("Segoe UI", 8.5F),
            .ForeColor = Color.FromArgb(200, 190, 255),
            .TextAlign = ContentAlignment.MiddleRight,
            .Padding = New Padding(0, 0, 16, 0),
            .Text = "Connecting..."
        }
        bar.Controls.Add(connectionLabel)
        Return bar
    End Function

    Private Function BuildFieldsPanel() As TableLayoutPanel
        Dim table As New TableLayoutPanel() With {
            .Dock = DockStyle.Top,
            .Height = 122,
            .ColumnCount = 3,
            .RowCount = 4,
            .Padding = New Padding(12, 6, 12, 0),
            .BackColor = Color.White
        }
        For i As Integer = 1 To 3
            table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 33.333F))
        Next
        table.RowStyles.Add(New RowStyle(SizeType.Absolute, 20))
        table.RowStyles.Add(New RowStyle(SizeType.Absolute, 32))
        table.RowStyles.Add(New RowStyle(SizeType.Absolute, 20))
        table.RowStyles.Add(New RowStyle(SizeType.Absolute, 32))

        txtId = AddField(table, "ID (automatic)", 0, 0)
        txtId.ReadOnly = True
        txtId.BackColor = Color.FromArgb(240, 240, 244)
        txtFirstName = AddField(table, "First Name", 1, 0)
        txtLastName = AddField(table, "Last Name", 2, 0)
        txtAge = AddField(table, "Age", 0, 1)
        txtEmail = AddField(table, "Email", 1, 1)
        txtCourse = AddField(table, "Course", 2, 1)

        txtFirstName.MaxLength = 100
        txtLastName.MaxLength = 100
        txtAge.MaxLength = 3
        txtEmail.MaxLength = 150
        txtCourse.MaxLength = 100
        Return table
    End Function

    ' A caption above a text box, placed in the table (row 0 = first line of fields, row 1 = second line).
    Private Function AddField(table As TableLayoutPanel, caption As String, col As Integer, row As Integer) As TextBox
        Dim lbl As New Label() With {
            .Text = caption,
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(60, 60, 70),
            .TextAlign = ContentAlignment.BottomLeft,
            .Margin = New Padding(4, 0, 4, 0)
        }
        Dim box As New TextBox() With {
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 10.0F),
            .Margin = New Padding(4, 2, 4, 6)
        }
        table.Controls.Add(lbl, col, row * 2)
        table.Controls.Add(box, col, row * 2 + 1)
        Return box
    End Function

    Private Function BuildButtonPanel() As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel() With {
            .Dock = DockStyle.Top,
            .Height = 50,
            .Padding = New Padding(12, 6, 12, 0),
            .FlowDirection = FlowDirection.LeftToRight,
            .WrapContents = False,
            .BackColor = Color.White
        }
        panel.Controls.Add(MakeButton("Add", AddressOf AddButton_Click, 100, ButtonStyle.Primary))
        panel.Controls.Add(MakeButton("Update", AddressOf UpdateButton_Click, 100, ButtonStyle.Normal))
        panel.Controls.Add(MakeButton("Delete", AddressOf DeleteButton_Click, 100, ButtonStyle.Danger))
        panel.Controls.Add(MakeButton("Clear", AddressOf ClearButton_Click, 100, ButtonStyle.Normal))
        Return panel
    End Function

    Private Function BuildSearchPanel() As FlowLayoutPanel
        Dim panel As New FlowLayoutPanel() With {
            .Dock = DockStyle.Top,
            .Height = 50,
            .Padding = New Padding(12, 6, 12, 0),
            .FlowDirection = FlowDirection.LeftToRight,
            .WrapContents = False,
            .BackColor = Color.FromArgb(248, 248, 250)
        }
        panel.Controls.Add(New Label() With {
            .Text = "Search (ID, first name or last name):",
            .AutoSize = True,
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(60, 60, 70),
            .Margin = New Padding(4, 9, 6, 0)
        })

        txtSearch = New TextBox() With {
            .Width = 200,
            .Font = New Font("Segoe UI", 10.0F),
            .Margin = New Padding(0, 6, 8, 0)
        }
        AddHandler txtSearch.KeyDown, AddressOf SearchBox_KeyDown
        panel.Controls.Add(txtSearch)

        panel.Controls.Add(MakeButton("Search", AddressOf SearchButton_Click, 90, ButtonStyle.Primary))
        panel.Controls.Add(MakeButton("Show All", AddressOf ShowAllButton_Click, 90, ButtonStyle.Normal))

        countLabel = New Label() With {
            .Text = "Records: 0",
            .AutoSize = True,
            .Font = New Font("Segoe UI", 9.0F),
            .ForeColor = Color.Gray,
            .Margin = New Padding(12, 9, 0, 0)
        }
        panel.Controls.Add(countLabel)
        Return panel
    End Function

    Private Enum ButtonStyle
        Primary
        Normal
        Danger
    End Enum

    Private Function MakeButton(buttonText As String, clickHandler As EventHandler, buttonWidth As Integer, style As ButtonStyle) As Button
        Dim btn As New Button() With {
            .Text = buttonText,
            .Size = New Size(buttonWidth, 34),
            .Margin = New Padding(4, 3, 4, 3),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand,
            .UseVisualStyleBackColor = False
        }
        Select Case style
            Case ButtonStyle.Primary
                btn.BackColor = darkBar
                btn.ForeColor = Color.White
                btn.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
                btn.FlatAppearance.BorderColor = darkBar
            Case ButtonStyle.Danger
                btn.BackColor = Color.White
                btn.ForeColor = Color.FromArgb(190, 50, 50)
                btn.Font = New Font("Segoe UI", 9.0F)
                btn.FlatAppearance.BorderColor = Color.FromArgb(225, 170, 170)
            Case Else
                btn.BackColor = Color.White
                btn.ForeColor = Color.FromArgb(40, 40, 45)
                btn.Font = New Font("Segoe UI", 9.0F)
                btn.FlatAppearance.BorderColor = Color.FromArgb(210, 210, 215)
        End Select
        btn.FlatAppearance.BorderSize = 1
        AddHandler btn.Click, clickHandler
        Return btn
    End Function

    Private Function BuildGrid() As DataGridView
        Dim grid As New DataGridView() With {
            .Dock = DockStyle.Fill,
            .ReadOnly = True,
            .AllowUserToAddRows = False,
            .AllowUserToDeleteRows = False,
            .AllowUserToResizeRows = False,
            .MultiSelect = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .RowHeadersVisible = False,
            .BackgroundColor = Color.White,
            .BorderStyle = BorderStyle.FixedSingle,
            .EnableHeadersVisualStyles = False,
            .Font = New Font("Segoe UI", 9.0F)
        }
        grid.ColumnHeadersDefaultCellStyle.BackColor = darkBar
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        grid.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = darkBar
        grid.ColumnHeadersHeight = 32
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 248, 250)
        grid.DefaultCellStyle.SelectionBackColor = accentPurple
        grid.DefaultCellStyle.SelectionForeColor = Color.White
        AddHandler grid.SelectionChanged, AddressOf StudentsGrid_SelectionChanged
        Return grid
    End Function

    ' =====================================================================
    '  READ  (SELECT) - fills the grid
    ' =====================================================================
    Private Sub LoadStudents()
        FillGrid(SelectAllSql & " ORDER BY id", Nothing)
    End Sub

    ''' <summary>Runs a SELECT and shows the result in the grid. Returns the number of rows, or -1 if it failed.</summary>
    Private Function FillGrid(sql As String, addParameters As Action(Of MySqlCommand)) As Integer
        Try
            Dim table As New DataTable()
            Using conn As New MySqlConnection(BuildConnectionString())
                Using cmd As New MySqlCommand(sql, conn)
                    If addParameters IsNot Nothing Then addParameters(cmd)
                    Using adapter As New MySqlDataAdapter(cmd)
                        adapter.Fill(table)          ' opens and closes the connection by itself
                    End Using
                End Using
            End Using

            suppressSelection = True
            studentsGrid.DataSource = table
            StyleGridColumns()
            studentsGrid.ClearSelection()
            suppressSelection = False

            SetConnected(True)
            countLabel.Text = "Records: " & table.Rows.Count.ToString()
            Return table.Rows.Count

        Catch ex As MySqlException
            suppressSelection = False
            ShowDatabaseError(ex)
        Catch ex As Exception
            suppressSelection = False
            SetConnected(False)
            MessageBox.Show("Something went wrong while loading the students." & vbCrLf & vbCrLf &
                            "If the message mentions MySql.Data, install the MySql.Data NuGet package in this project." & vbCrLf & vbCrLf &
                            "Details: " & ex.Message,
                            "Database", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
        Return -1
    End Function

    Private Sub StyleGridColumns()
        SetHeader("id", "ID", 50)
        SetHeader("first_name", "First Name", 120)
        SetHeader("last_name", "Last Name", 120)
        SetHeader("age", "Age", 50)
        SetHeader("email", "Email", 200)
        SetHeader("course", "Course", 110)
    End Sub

    Private Sub SetHeader(columnName As String, caption As String, weight As Integer)
        If Not studentsGrid.Columns.Contains(columnName) Then Return
        studentsGrid.Columns(columnName).HeaderText = caption
        studentsGrid.Columns(columnName).FillWeight = weight
    End Sub

    ' Selecting a row copies its values into the input fields.
    Private Sub StudentsGrid_SelectionChanged(sender As Object, e As EventArgs)
        If suppressSelection OrElse studentsGrid.SelectedRows.Count = 0 Then Return
        Dim row As DataGridViewRow = studentsGrid.SelectedRows(0)
        txtId.Text = CellText(row, "id")
        txtFirstName.Text = CellText(row, "first_name")
        txtLastName.Text = CellText(row, "last_name")
        txtAge.Text = CellText(row, "age")
        txtEmail.Text = CellText(row, "email")
        txtCourse.Text = CellText(row, "course")
    End Sub

    Private Shared Function CellText(row As DataGridViewRow, columnName As String) As String
        If Not row.DataGridView.Columns.Contains(columnName) Then Return ""
        Return Convert.ToString(row.Cells(columnName).Value)
    End Function

    ' =====================================================================
    '  CREATE  (INSERT)
    ' =====================================================================
    Private Sub AddButton_Click(sender As Object, e As EventArgs)
        Dim age As Integer
        If Not ValidateInput(age) Then Return

        Try
            Dim newId As Long
            Using conn As New MySqlConnection(BuildConnectionString())
                Using cmd As New MySqlCommand(
                    "INSERT INTO students (first_name, last_name, age, email, course) " &
                    "VALUES (@first, @last, @age, @email, @course)", conn)
                    AddStudentParameters(cmd, age)
                    conn.Open()
                    cmd.ExecuteNonQuery()
                    newId = cmd.LastInsertedId           ' the ID the database just generated
                End Using
            End Using

            txtSearch.Clear()
            LoadStudents()
            ClearInputFields()
            MessageBox.Show("Student added successfully (ID " & newId.ToString() & ").",
                            "Add Student", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As MySqlException
            ShowDatabaseError(ex)
        Catch ex As Exception
            MessageBox.Show("The student could not be added." & vbCrLf & ex.Message,
                            "Add Student", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' =====================================================================
    '  UPDATE
    ' =====================================================================
    Private Sub UpdateButton_Click(sender As Object, e As EventArgs)
        Dim id As Integer
        If Not TryGetSelectedId(id) Then
            MessageBox.Show("Please select a student in the table first.",
                            "Update Student", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim age As Integer
        If Not ValidateInput(age) Then Return

        Try
            Dim rows As Integer
            Using conn As New MySqlConnection(BuildConnectionString())
                Using cmd As New MySqlCommand(
                    "UPDATE students SET first_name = @first, last_name = @last, age = @age, " &
                    "email = @email, course = @course WHERE id = @id", conn)
                    AddStudentParameters(cmd, age)
                    cmd.Parameters.AddWithValue("@id", id)
                    conn.Open()
                    rows = cmd.ExecuteNonQuery()
                End Using
            End Using

            If rows = 0 Then
                MessageBox.Show("No record was updated. It may have been deleted already.",
                                "Update Student", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Else
                MessageBox.Show("Student updated successfully.",
                                "Update Student", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If

            txtSearch.Clear()
            LoadStudents()
            ClearInputFields()
        Catch ex As MySqlException
            ShowDatabaseError(ex)
        Catch ex As Exception
            MessageBox.Show("The student could not be updated." & vbCrLf & ex.Message,
                            "Update Student", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' =====================================================================
    '  DELETE
    ' =====================================================================
    Private Sub DeleteButton_Click(sender As Object, e As EventArgs)
        Dim id As Integer
        If Not TryGetSelectedId(id) Then
            MessageBox.Show("Please select a student in the table first.",
                            "Delete Student", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim fullName As String = (txtFirstName.Text & " " & txtLastName.Text).Trim()
        If MessageBox.Show("Delete " & fullName & " (ID " & id.ToString() & ")?" & vbCrLf & "This cannot be undone.",
                           "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
            Return
        End If

        Try
            Dim rows As Integer
            Using conn As New MySqlConnection(BuildConnectionString())
                Using cmd As New MySqlCommand("DELETE FROM students WHERE id = @id", conn)
                    cmd.Parameters.AddWithValue("@id", id)
                    conn.Open()
                    rows = cmd.ExecuteNonQuery()
                End Using
            End Using

            txtSearch.Clear()
            LoadStudents()
            ClearInputFields()
            If rows = 0 Then
                MessageBox.Show("That record was already deleted.", "Delete Student", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Else
                MessageBox.Show("Student deleted.", "Delete Student", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If
        Catch ex As MySqlException
            ShowDatabaseError(ex)
        Catch ex As Exception
            MessageBox.Show("The student could not be deleted." & vbCrLf & ex.Message,
                            "Delete Student", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' =====================================================================
    '  SEARCH / CLEAR / SHOW ALL
    ' =====================================================================
    Private Sub SearchButton_Click(sender As Object, e As EventArgs)
        Dim term As String = txtSearch.Text.Trim()
        If term = "" Then
            MessageBox.Show("Type an ID, a first name or a last name to search for.",
                            "Search", MessageBoxButtons.OK, MessageBoxIcon.Information)
            txtSearch.Focus()
            Return
        End If

        ' A number can match the ID; any text can match part of a first or last name.
        Dim idValue As Integer
        If Not Integer.TryParse(term, idValue) Then idValue = -1
        Dim likeTerm As String = "%" & term.Replace("\", "\\").Replace("%", "\%").Replace("_", "\_") & "%"

        Dim found As Integer = FillGrid(
            SelectAllSql & " WHERE id = @id OR first_name LIKE @term OR last_name LIKE @term ORDER BY id",
            Sub(cmd As MySqlCommand)
                cmd.Parameters.AddWithValue("@id", idValue)
                cmd.Parameters.AddWithValue("@term", likeTerm)
            End Sub)

        If found = 0 Then
            MessageBox.Show("No student matches """ & term & """.", "Search", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End If
    End Sub

    Private Sub SearchBox_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            SearchButton_Click(sender, EventArgs.Empty)
        End If
    End Sub

    Private Sub ShowAllButton_Click(sender As Object, e As EventArgs)
        txtSearch.Clear()
        LoadStudents()
    End Sub

    ' Clear: empties the fields, forgets the selected record, and shows the full list again.
    Private Sub ClearButton_Click(sender As Object, e As EventArgs)
        ClearInputFields()
        txtSearch.Clear()
        LoadStudents()
    End Sub

    Private Sub ClearInputFields()
        txtId.Clear()
        txtFirstName.Clear()
        txtLastName.Clear()
        txtAge.Clear()
        txtEmail.Clear()
        txtCourse.Clear()
        studentsGrid.ClearSelection()
        txtFirstName.Focus()
    End Sub

    ' =====================================================================
    '  HELPERS
    ' =====================================================================
    Private Function TryGetSelectedId(ByRef id As Integer) As Boolean
        Return Integer.TryParse(txtId.Text, id) AndAlso id > 0
    End Function

    ' The same five parameters are used by INSERT and UPDATE.
    Private Sub AddStudentParameters(cmd As MySqlCommand, age As Integer)
        cmd.Parameters.AddWithValue("@first", txtFirstName.Text.Trim())
        cmd.Parameters.AddWithValue("@last", txtLastName.Text.Trim())
        cmd.Parameters.AddWithValue("@age", age)
        cmd.Parameters.AddWithValue("@email", txtEmail.Text.Trim())
        cmd.Parameters.AddWithValue("@course", txtCourse.Text.Trim())
    End Sub

    Private Function ValidateInput(ByRef age As Integer) As Boolean
        If txtFirstName.Text.Trim() = "" Then Return InputProblem("Please enter the first name.", txtFirstName)
        If txtLastName.Text.Trim() = "" Then Return InputProblem("Please enter the last name.", txtLastName)
        If Not Integer.TryParse(txtAge.Text.Trim(), age) OrElse age < 1 OrElse age > 120 Then
            Return InputProblem("Age must be a whole number from 1 to 120.", txtAge)
        End If
        Dim email As String = txtEmail.Text.Trim()
        If email = "" OrElse Not email.Contains("@") OrElse Not email.Contains(".") Then
            Return InputProblem("Please enter a valid email address, for example name@example.com.", txtEmail)
        End If
        If txtCourse.Text.Trim() = "" Then Return InputProblem("Please enter the course.", txtCourse)
        Return True
    End Function

    Private Function InputProblem(message As String, field As Control) As Boolean
        MessageBox.Show(message, "Check the Student Information", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        field.Focus()
        Return False
    End Function

    Private Sub SetConnected(isConnected As Boolean)
        If isConnected Then
            connectionLabel.Text = ChrW(9679) & " Connected to " & DbName
            connectionLabel.ForeColor = Color.FromArgb(130, 235, 160)
        Else
            connectionLabel.Text = ChrW(9679) & " Not connected"
            connectionLabel.ForeColor = Color.FromArgb(255, 140, 130)
        End If
    End Sub

    ' Turns the common MySQL error numbers into a message a beginner can act on.
    Private Sub ShowDatabaseError(ex As MySqlException)
        Dim message As String
        Dim connectionProblem As Boolean = True

        Select Case ex.Number
            Case 0, 1042
                message = "Cannot reach the MySQL server." & vbCrLf &
                          "Open the XAMPP Control Panel and make sure MySQL is started (green). " &
                          "Also check DbServer and DbPort at the top of Week12CrudForm."
            Case 1045
                message = "MySQL refused the user name or password." & vbCrLf &
                          "Check DbUser and DbPassword at the top of Week12CrudForm."
            Case 1049
                message = "The database '" & DbName & "' does not exist yet." & vbCrLf &
                          "Run the SQL script in phpMyAdmin first."
            Case 1146
                message = "The table 'students' does not exist yet." & vbCrLf &
                          "Run the SQL script in phpMyAdmin first."
            Case Else
                connectionProblem = False
                message = "Database error " & ex.Number.ToString() & "."
        End Select

        If connectionProblem Then SetConnected(False)
        MessageBox.Show(message & vbCrLf & vbCrLf & "Details: " & ex.Message,
                        "Database", MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

End Class