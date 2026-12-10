Imports MySql.Data.MySqlClient

''' <summary>
''' STUDENT ACADEMIC RECORDS DASHBOARD - the Week 13 data-driven window (an MDI CHILD of Week13MdiWorkspaceForm).
'''
''' What it demonstrates (see the Week 13 slides):
'''   * ONE shared connection setup: it reuses Week12CrudForm.BuildConnectionString(), so the server, port,
'''     database, user and password are configured in exactly one place.
'''   * MySqlDataAdapter fills a DataTable, a BindingSource sits between the table and the DataGridView.
'''   * Parameterized SQL for everything that depends on user input (search text, course filter).
'''   * Using blocks for every connection / command / adapter / reader.
'''   * MySqlException handling with messages a beginner can act on.
'''
''' It only READS data (add / edit / delete records in the Week 12 Student Information Management System,
''' then press Refresh here). Only columns that really exist in the students table are used:
'''   id, first_name, last_name, age, email, course
''' </summary>
Public Class Week13DataDashboardForm
    Inherits Form

    ' Database column names (used for sorting) and the captions shown to the user. Fixed lists, never user text.
    Private Shared ReadOnly SortColumns() As String = {"id", "first_name", "last_name", "age", "email", "course"}
    Private Shared ReadOnly SortCaptions() As String = {"ID", "First Name", "Last Name", "Age", "Email", "Course"}
    Private Const AllCourses As String = "All courses"

    Private ReadOnly darkBar As Color = Color.FromArgb(24, 24, 30)
    Private ReadOnly accentPurple As Color = Color.FromArgb(138, 100, 255)

    ' ----- dashboard statistics -----
    Private totalValue As Label
    Private averageValue As Label
    Private rangeValue As Label
    Private coursesValue As Label

    ' ----- search / filter / sort -----
    Private txtSearch As TextBox
    Private courseCombo As ComboBox
    Private sortCombo As ComboBox
    Private directionCombo As ComboBox

    ' ----- data display -----
    Private studentsGrid As DataGridView
    Private courseList As ListView
    Private connectionLabel As Label
    Private statusLabel As Label

    ' DataTable (the rows) -> BindingSource (sorting) -> DataGridView (display)
    Private ReadOnly studentsBinding As New BindingSource()

    Private suppressEvents As Boolean = False      ' true while the code itself changes the combo boxes
    Private totalInDatabase As Integer = 0

    Public Sub New(Optional windowNumber As Integer = 1)
        Me.Text = "Student Academic Records Dashboard" & If(windowNumber > 1, " (" & windowNumber.ToString() & ")", "")
        Me.Size = New Size(1000, 640)
        Me.MinimumSize = New Size(800, 520)
        Me.BackColor = Color.White

        BuildLayout()
        studentsGrid.DataSource = studentsBinding

        AddHandler Me.Shown, Sub(s, ev) ReloadData(True)
    End Sub

    ' =====================================================================
    '  INTERFACE
    ' =====================================================================
    Private Sub BuildLayout()
        ' Docking: the control added LAST sits closest to the edge, so this order gives
        ' header -> statistics -> toolbar -> (grid | per-course list) -> status bar.
        Dim gridHost As New Panel() With {
            .Dock = DockStyle.Fill,
            .Padding = New Padding(12, 8, 6, 8),
            .BackColor = Color.White
        }
        studentsGrid = BuildGrid()
        gridHost.Controls.Add(studentsGrid)
        Me.Controls.Add(gridHost)

        Me.Controls.Add(BuildCoursePanel())
        Me.Controls.Add(BuildStatusBar())
        Me.Controls.Add(BuildToolbar())
        Me.Controls.Add(BuildStatCards())
        Me.Controls.Add(BuildHeaderBar())
    End Sub

    Private Function BuildHeaderBar() As Panel
        Dim bar As New Panel() With {.Dock = DockStyle.Top, .Height = 48, .BackColor = darkBar}

        bar.Controls.Add(New Label() With {
            .Text = "STUDENT ACADEMIC RECORDS DASHBOARD",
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

    ' ----- the four summary cards -----
    Private Function BuildStatCards() As TableLayoutPanel
        Dim table As New TableLayoutPanel() With {
            .Dock = DockStyle.Top,
            .Height = 100,
            .ColumnCount = 4,
            .RowCount = 1,
            .Padding = New Padding(8, 10, 8, 4),
            .BackColor = Color.White
        }
        For i As Integer = 1 To 4
            table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 25.0F))
        Next
        totalValue = AddStatCard(table, "TOTAL REGISTERED STUDENTS", 0)
        averageValue = AddStatCard(table, "AVERAGE AGE", 1)
        rangeValue = AddStatCard(table, "YOUNGEST / OLDEST AGE", 2)
        coursesValue = AddStatCard(table, "COURSES IN THE RECORDS", 3)
        Return table
    End Function

    Private Function AddStatCard(table As TableLayoutPanel, caption As String, column As Integer) As Label
        Dim card As New Panel() With {
            .Dock = DockStyle.Fill,
            .Margin = New Padding(4),
            .BackColor = Color.FromArgb(248, 248, 250)
        }
        Dim valueLbl As New Label() With {
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 20.0F, FontStyle.Bold),
            .ForeColor = Color.Black,
            .TextAlign = ContentAlignment.MiddleLeft,
            .Padding = New Padding(12, 0, 0, 0),
            .Text = "-"
        }
        Dim captionLbl As New Label() With {
            .Dock = DockStyle.Top,
            .Height = 26,
            .Font = New Font("Segoe UI", 8.0F, FontStyle.Bold),
            .ForeColor = Color.Gray,
            .TextAlign = ContentAlignment.BottomLeft,
            .Padding = New Padding(12, 0, 0, 2),
            .Text = caption
        }
        Dim accent As New Panel() With {.Dock = DockStyle.Top, .Height = 3, .BackColor = accentPurple}

        card.Controls.Add(valueLbl)        ' Fill first, then Top controls (the last one added is outermost)
        card.Controls.Add(captionLbl)
        card.Controls.Add(accent)
        table.Controls.Add(card, column, 0)
        Return valueLbl
    End Function

    ' ----- search, filter, sort and the three buttons -----
    Private Function BuildToolbar() As FlowLayoutPanel
        Dim bar As New FlowLayoutPanel() With {
            .Dock = DockStyle.Top,
            .Height = 92,
            .Padding = New Padding(12, 8, 12, 0),
            .FlowDirection = FlowDirection.LeftToRight,
            .WrapContents = True,                       ' wraps to a second line on narrow windows
            .BackColor = Color.FromArgb(248, 248, 250)
        }

        bar.Controls.Add(MakeCaption("Search (ID or name):"))
        txtSearch = New TextBox() With {
            .Width = 180,
            .Font = New Font("Segoe UI", 10.0F),
            .Margin = New Padding(0, 6, 12, 0)
        }
        AddHandler txtSearch.KeyDown, AddressOf SearchBox_KeyDown
        bar.Controls.Add(txtSearch)

        bar.Controls.Add(MakeCaption("Course:"))
        courseCombo = MakeCombo(160)
        courseCombo.Items.Add(AllCourses)
        courseCombo.SelectedIndex = 0
        AddHandler courseCombo.SelectedIndexChanged, AddressOf CourseCombo_SelectedIndexChanged
        bar.Controls.Add(courseCombo)

        bar.Controls.Add(MakeCaption("Sort by:"))
        sortCombo = MakeCombo(120)
        sortCombo.Items.AddRange(SortCaptions)
        sortCombo.SelectedIndex = 0
        AddHandler sortCombo.SelectedIndexChanged, AddressOf SortCombo_SelectedIndexChanged
        bar.Controls.Add(sortCombo)

        directionCombo = MakeCombo(110)
        directionCombo.Items.AddRange(New Object() {"Ascending", "Descending"})
        directionCombo.SelectedIndex = 0
        AddHandler directionCombo.SelectedIndexChanged, AddressOf SortCombo_SelectedIndexChanged
        bar.Controls.Add(directionCombo)

        bar.Controls.Add(MakeButton("Search", AddressOf SearchButton_Click, True))
        bar.Controls.Add(MakeButton("Clear", AddressOf ClearButton_Click, False))
        bar.Controls.Add(MakeButton("Refresh", AddressOf RefreshButton_Click, False))
        Return bar
    End Function

    Private Function MakeCaption(captionText As String) As Label
        Return New Label() With {
            .Text = captionText,
            .AutoSize = True,
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(60, 60, 70),
            .Margin = New Padding(4, 9, 6, 0)
        }
    End Function

    Private Function MakeCombo(comboWidth As Integer) As ComboBox
        Return New ComboBox() With {
            .DropDownStyle = ComboBoxStyle.DropDownList,
            .Width = comboWidth,
            .Font = New Font("Segoe UI", 9.5F),
            .Margin = New Padding(0, 6, 12, 0)
        }
    End Function

    Private Function MakeButton(buttonText As String, clickHandler As EventHandler, isPrimary As Boolean) As Button
        Dim btn As New Button() With {
            .Text = buttonText,
            .Size = New Size(88, 32),
            .Margin = New Padding(0, 4, 8, 0),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand,
            .UseVisualStyleBackColor = False,
            .BackColor = If(isPrimary, darkBar, Color.White),
            .ForeColor = If(isPrimary, Color.White, Color.FromArgb(40, 40, 45)),
            .Font = New Font("Segoe UI", 9.0F, If(isPrimary, FontStyle.Bold, FontStyle.Regular))
        }
        btn.FlatAppearance.BorderColor = If(isPrimary, darkBar, Color.FromArgb(210, 210, 215))
        btn.FlatAppearance.BorderSize = 1
        AddHandler btn.Click, clickHandler
        Return btn
    End Function

    ' ----- the records grid -----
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
        AddHandler grid.ColumnHeaderMouseClick, AddressOf Grid_ColumnHeaderMouseClick
        Return grid
    End Function

    ' ----- "students per course" panel on the right -----
    Private Function BuildCoursePanel() As Panel
        Dim host As New Panel() With {
            .Dock = DockStyle.Right,
            .Width = 290,
            .Padding = New Padding(6, 8, 12, 8),
            .BackColor = Color.White
        }

        courseList = New ListView() With {
            .Dock = DockStyle.Fill,
            .View = View.Details,
            .FullRowSelect = True,
            .HeaderStyle = ColumnHeaderStyle.Nonclickable,
            .MultiSelect = False,
            .BorderStyle = BorderStyle.FixedSingle,
            .Font = New Font("Segoe UI", 9.0F)
        }
        courseList.Columns.Add("Course", 110)
        courseList.Columns.Add("Students", 60, HorizontalAlignment.Center)
        courseList.Columns.Add("Share", 92)
        AddHandler courseList.Resize, Sub(s, ev)
                                          If courseList.Columns.Count = 3 Then
                                              courseList.Columns(0).Width = Math.Max(60, courseList.ClientSize.Width - 160)
                                          End If
                                      End Sub

        host.Controls.Add(courseList)
        host.Controls.Add(New Label() With {
            .Dock = DockStyle.Top,
            .Height = 28,
            .Text = "STUDENTS PER COURSE",
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(90, 70, 190),
            .TextAlign = ContentAlignment.MiddleLeft
        })
        Return host
    End Function

    Private Function BuildStatusBar() As Label
        statusLabel = New Label() With {
            .Dock = DockStyle.Bottom,
            .Height = 28,
            .BackColor = Color.FromArgb(238, 238, 242),
            .ForeColor = Color.FromArgb(70, 70, 80),
            .Font = New Font("Segoe UI", 8.5F),
            .TextAlign = ContentAlignment.MiddleLeft,
            .Padding = New Padding(14, 0, 0, 0),
            .Text = "Loading..."
        }
        Return statusLabel
    End Function

    ' =====================================================================
    '  LOADING DATA
    ' =====================================================================
    ''' <summary>
    ''' Reads the database. refreshSummary = True also reloads the statistics, the course list and the course
    ''' filter choices (Refresh button / first load). False only re-runs the student query (Search, course filter).
    ''' One connection is opened for the whole job (Using block closes it, even if an error happens).
    ''' </summary>
    Private Sub ReloadData(refreshSummary As Boolean)
        Try
            Using conn As New MySqlConnection(Week12CrudForm.BuildConnectionString())
                conn.Open()
                If refreshSummary Then
                    LoadCourseChoices(conn)
                    LoadSummary(conn)
                    LoadCourseBreakdown(conn)
                End If
                LoadStudentRows(conn)
            End Using

            SetConnected(True)
            UpdateStatusText()

        Catch ex As MySqlException
            ShowDatabaseError(ex)
        Catch ex As Exception
            SetConnected(False)
            MessageBox.Show("Something went wrong while loading the records." & vbCrLf & vbCrLf &
                            "If the message mentions MySql.Data, install the MySql.Data NuGet package in this project." & vbCrLf & vbCrLf &
                            "Details: " & ex.Message,
                            "Database", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    ' The course filter lists the courses that really exist in the students table.
    Private Sub LoadCourseChoices(conn As MySqlConnection)
        Dim previous As String = SelectedCourse()
        Dim table As New DataTable()
        Using cmd As New MySqlCommand("SELECT DISTINCT course FROM students WHERE course IS NOT NULL AND course <> '' ORDER BY course", conn)
            Using adapter As New MySqlDataAdapter(cmd)
                adapter.Fill(table)
            End Using
        End Using

        suppressEvents = True
        courseCombo.Items.Clear()
        courseCombo.Items.Add(AllCourses)
        For Each row As DataRow In table.Rows
            courseCombo.Items.Add(Convert.ToString(row("course")))
        Next
        Dim index As Integer = If(previous = "", 0, courseCombo.Items.IndexOf(previous))
        courseCombo.SelectedIndex = If(index < 0, 0, index)     ' keep the previous choice if it still exists
        suppressEvents = False
    End Sub

    ' Dashboard statistics, calculated by the database over the WHOLE table (not only the rows being shown).
    Private Sub LoadSummary(conn As MySqlConnection)
        Using cmd As New MySqlCommand(
            "SELECT COUNT(*) AS total, AVG(age) AS avg_age, MIN(age) AS min_age, MAX(age) AS max_age, " &
            "COUNT(DISTINCT course) AS course_count FROM students", conn)
            Using reader As MySqlDataReader = cmd.ExecuteReader()
                If reader.Read() Then
                    totalInDatabase = Convert.ToInt32(reader("total"))
                    totalValue.Text = totalInDatabase.ToString()
                    coursesValue.Text = Convert.ToInt32(reader("course_count")).ToString()

                    If IsDBNull(reader("avg_age")) Then
                        averageValue.Text = "-"
                        rangeValue.Text = "-"
                    Else
                        averageValue.Text = Convert.ToDouble(reader("avg_age")).ToString("0.0")
                        rangeValue.Text = Convert.ToInt32(reader("min_age")).ToString() & " / " & Convert.ToInt32(reader("max_age")).ToString()
                    End If
                End If
            End Using
        End Using
    End Sub

    Private Sub LoadCourseBreakdown(conn As MySqlConnection)
        Dim table As New DataTable()
        Using cmd As New MySqlCommand(
            "SELECT course, COUNT(*) AS student_count FROM students GROUP BY course ORDER BY student_count DESC, course", conn)
            Using adapter As New MySqlDataAdapter(cmd)
                adapter.Fill(table)
            End Using
        End Using

        courseList.BeginUpdate()
        courseList.Items.Clear()
        For Each row As DataRow In table.Rows
            Dim count As Integer = Convert.ToInt32(row("student_count"))
            Dim name As String = Convert.ToString(row("course"))
            If name = "" Then name = "(no course)"
            Dim share As Double = If(totalInDatabase > 0, count / CDbl(totalInDatabase), 0.0)

            Dim item As New ListViewItem(name)
            item.SubItems.Add(count.ToString())
            item.SubItems.Add(New String(ChrW(9608), Math.Max(1, CInt(Math.Round(share * 8.0)))) & " " & CInt(Math.Round(share * 100.0)).ToString() & "%")
            courseList.Items.Add(item)
        Next
        courseList.EndUpdate()
    End Sub

    ''' <summary>
    ''' The students shown in the grid. Everything the user typed or chose goes in as PARAMETERS (@term, @id, @like,
    ''' @course); nothing is pasted into the SQL text. An empty search / "All courses" matches every row.
    ''' </summary>
    Private Sub LoadStudentRows(conn As MySqlConnection)
        Dim term As String = txtSearch.Text.Trim()
        Dim idValue As Integer
        If Not Integer.TryParse(term, idValue) Then idValue = -1
        Dim likeTerm As String = "%" & term.Replace("\", "\\").Replace("%", "\%").Replace("_", "\_") & "%"

        Dim table As New DataTable()
        Using cmd As New MySqlCommand(
            "SELECT id, first_name, last_name, age, email, course FROM students " &
            "WHERE (@term = '' OR id = @id OR first_name LIKE @like OR last_name LIKE @like " &
            "OR CONCAT(first_name, ' ', last_name) LIKE @like) " &
            "AND (@course = '' OR course = @course) " &
            "ORDER BY id", conn)
            cmd.Parameters.AddWithValue("@term", term)
            cmd.Parameters.AddWithValue("@id", idValue)
            cmd.Parameters.AddWithValue("@like", likeTerm)
            cmd.Parameters.AddWithValue("@course", SelectedCourse())
            Using adapter As New MySqlDataAdapter(cmd)
                adapter.Fill(table)
            End Using
        End Using

        studentsBinding.DataSource = table          ' data binding: grid <- BindingSource <- DataTable
        StyleGridColumns()
        ApplySort()
    End Sub

    Private Function SelectedCourse() As String
        If courseCombo Is Nothing OrElse courseCombo.SelectedIndex <= 0 Then Return ""
        Return Convert.ToString(courseCombo.SelectedItem)
    End Function

    Private Sub StyleGridColumns()
        For i As Integer = 0 To SortColumns.Length - 1
            If Not studentsGrid.Columns.Contains(SortColumns(i)) Then Continue For
            Dim col As DataGridViewColumn = studentsGrid.Columns(SortColumns(i))
            col.HeaderText = SortCaptions(i)
            col.SortMode = DataGridViewColumnSortMode.Programmatic       ' sorting is done by ApplySort
        Next
        SetColumnWeight("id", 45)
        SetColumnWeight("first_name", 110)
        SetColumnWeight("last_name", 110)
        SetColumnWeight("age", 45)
        SetColumnWeight("email", 190)
        SetColumnWeight("course", 100)
    End Sub

    Private Sub SetColumnWeight(columnName As String, weight As Integer)
        If studentsGrid.Columns.Contains(columnName) Then studentsGrid.Columns(columnName).FillWeight = weight
    End Sub

    ' =====================================================================
    '  SORTING (done on the data already loaded, through the BindingSource)
    ' =====================================================================
    Private Sub ApplySort()
        If suppressEvents OrElse studentsBinding.DataSource Is Nothing Then Return

        Dim index As Integer = Math.Max(0, sortCombo.SelectedIndex)
        Dim descending As Boolean = (directionCombo.SelectedIndex = 1)
        studentsBinding.Sort = SortColumns(index) & If(descending, " DESC", " ASC")

        For Each col As DataGridViewColumn In studentsGrid.Columns
            col.HeaderCell.SortGlyphDirection = SortOrder.None
        Next
        If studentsGrid.Columns.Contains(SortColumns(index)) Then
            studentsGrid.Columns(SortColumns(index)).HeaderCell.SortGlyphDirection = If(descending, SortOrder.Descending, SortOrder.Ascending)
        End If
    End Sub

    Private Sub SortCombo_SelectedIndexChanged(sender As Object, e As EventArgs)
        ApplySort()
    End Sub

    ' Clicking a column header sorts by it; clicking the same header again flips the direction.
    Private Sub Grid_ColumnHeaderMouseClick(sender As Object, e As DataGridViewCellMouseEventArgs)
        Dim index As Integer = Array.IndexOf(SortColumns, studentsGrid.Columns(e.ColumnIndex).Name)
        If index < 0 Then Return

        suppressEvents = True
        If sortCombo.SelectedIndex = index Then
            directionCombo.SelectedIndex = 1 - directionCombo.SelectedIndex
        Else
            sortCombo.SelectedIndex = index
            directionCombo.SelectedIndex = 0
        End If
        suppressEvents = False
        ApplySort()
    End Sub

    ' =====================================================================
    '  BUTTONS
    ' =====================================================================
    Private Sub SearchButton_Click(sender As Object, e As EventArgs)
        ReloadData(False)
        If studentsBinding.Count = 0 AndAlso txtSearch.Text.Trim() <> "" Then
            MessageBox.Show("No student matches """ & txtSearch.Text.Trim() & """ with the current course filter.",
                            "Search", MessageBoxButtons.OK, MessageBoxIcon.Information)
        End If
    End Sub

    Private Sub SearchBox_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Enter Then
            e.SuppressKeyPress = True
            SearchButton_Click(sender, EventArgs.Empty)
        End If
    End Sub

    Private Sub CourseCombo_SelectedIndexChanged(sender As Object, e As EventArgs)
        If suppressEvents Then Return
        ReloadData(False)
    End Sub

    ' Clear: removes the search text, the course filter and the sort choice, and shows the complete records again.
    Private Sub ClearButton_Click(sender As Object, e As EventArgs)
        suppressEvents = True
        txtSearch.Clear()
        courseCombo.SelectedIndex = 0
        sortCombo.SelectedIndex = 0
        directionCombo.SelectedIndex = 0
        suppressEvents = False
        ReloadData(False)
    End Sub

    ' Refresh: asks the database again for everything (records, statistics, courses), keeping the current filters.
    Private Sub RefreshButton_Click(sender As Object, e As EventArgs)
        ReloadData(True)
    End Sub

    ' =====================================================================
    '  STATUS AND ERRORS
    ' =====================================================================
    Private Sub UpdateStatusText()
        statusLabel.Text = "Showing " & studentsBinding.Count.ToString() & " of " & totalInDatabase.ToString() &
                           " students   |   Last refreshed " & DateTime.Now.ToString("hh:mm:ss tt")
    End Sub

    Private Sub SetConnected(isConnected As Boolean)
        If isConnected Then
            connectionLabel.Text = ChrW(9679) & " Connected to " & Week12CrudForm.DbName
            connectionLabel.ForeColor = Color.FromArgb(130, 235, 160)
        Else
            connectionLabel.Text = ChrW(9679) & " Not connected"
            connectionLabel.ForeColor = Color.FromArgb(255, 140, 130)
        End If
    End Sub

    ' Turns the common MySQL error numbers into a message a beginner can act on (no credentials are shown).
    Private Sub ShowDatabaseError(ex As MySqlException)
        Dim message As String
        Dim connectionProblem As Boolean = True

        Select Case ex.Number
            Case 0, 1042
                message = "Cannot reach the MySQL server." & vbCrLf &
                          "Open the XAMPP Control Panel and make sure MySQL is started (green). " &
                          "The connection settings are at the top of Week12CrudForm."
            Case 1045
                message = "MySQL refused the user name or password." & vbCrLf &
                          "Check DbUser and DbPassword at the top of Week12CrudForm."
            Case 1049
                message = "The database '" & Week12CrudForm.DbName & "' does not exist yet." & vbCrLf &
                          "Run the Week 12 SQL script in phpMyAdmin first."
            Case 1146
                message = "The table 'students' does not exist yet." & vbCrLf &
                          "Run the Week 12 SQL script in phpMyAdmin first."
            Case Else
                connectionProblem = False
                message = "Database error " & ex.Number.ToString() & "."
        End Select

        If connectionProblem Then SetConnected(False)
        MessageBox.Show(message & vbCrLf & vbCrLf & "Details: " & ex.Message,
                        "Database", MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

End Class