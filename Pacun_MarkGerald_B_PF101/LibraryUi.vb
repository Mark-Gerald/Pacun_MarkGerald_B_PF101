Imports MySql.Data.MySqlClient

''' <summary>
''' Base class of every Library child window. A child raises DataChanged after it saves something, and the workspace
''' then refreshes the dashboard and calls ReloadData on the other open windows.
''' </summary>
Public MustInherit Class LibraryChildForm
    Inherits Form

    Public Event DataChanged As EventHandler

    Protected Sub NotifyDataChanged()
        RaiseEvent DataChanged(Me, EventArgs.Empty)
    End Sub

    ''' <summary>Reads the data from the database again.</summary>
    Public MustOverride Sub ReloadData()
End Class

''' <summary>Small shared helpers so the four child windows look the same (same colors as the earlier MDI projects).</summary>
Public Class LibraryUi

    Public Shared ReadOnly DarkBar As Color = Color.FromArgb(24, 24, 30)
    Public Shared ReadOnly Accent As Color = Color.FromArgb(138, 100, 255)
    Public Shared ReadOnly AccentText As Color = Color.FromArgb(90, 70, 190)

    Public Enum ButtonKind
        Primary
        Normal
        Danger
    End Enum

    Public Shared Function HeaderBar(titleText As String) As Panel
        Dim bar As New Panel() With {.Dock = DockStyle.Top, .Height = 48, .BackColor = DarkBar}
        bar.Controls.Add(New Label() With {
            .Text = titleText,
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 10.5F, FontStyle.Bold),
            .ForeColor = Color.White,
            .TextAlign = ContentAlignment.MiddleLeft,
            .Padding = New Padding(16, 0, 0, 0)
        })
        Return bar
    End Function

    Public Shared Function MakeButton(caption As String, clickHandler As EventHandler, kind As ButtonKind,
                                      Optional buttonWidth As Integer = 100) As Button
        Dim btn As New Button() With {
            .Text = caption,
            .Size = New Size(buttonWidth, 34),
            .Margin = New Padding(4, 3, 4, 3),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand,
            .UseVisualStyleBackColor = False
        }
        Select Case kind
            Case ButtonKind.Primary
                btn.BackColor = DarkBar
                btn.ForeColor = Color.White
                btn.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
                btn.FlatAppearance.BorderColor = DarkBar
            Case ButtonKind.Danger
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

    Public Shared Function MakeGrid() As DataGridView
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
        grid.ColumnHeadersDefaultCellStyle.BackColor = DarkBar
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        grid.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 9.0F, FontStyle.Bold)
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = DarkBar
        grid.ColumnHeadersHeight = 32
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        grid.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 248, 250)
        grid.DefaultCellStyle.SelectionBackColor = Accent
        grid.DefaultCellStyle.SelectionForeColor = Color.White
        Return grid
    End Function

    ''' <summary>Restyles one auto-generated column (header text, width weight, optional format such as yyyy-MM-dd).</summary>
    Public Shared Sub SetCol(grid As DataGridView, columnName As String, header As String, weight As Integer,
                             Optional numberFormat As String = "")
        If Not grid.Columns.Contains(columnName) Then Return
        Dim col As DataGridViewColumn = grid.Columns(columnName)
        col.HeaderText = header
        col.FillWeight = weight
        If numberFormat <> "" Then col.DefaultCellStyle.Format = numberFormat
    End Sub

    ''' <summary>A table for input fields: each field has a caption row above it (fieldRows lines of fields).</summary>
    Public Shared Function FieldsTable(columns As Integer, fieldRows As Integer) As TableLayoutPanel
        Dim table As New TableLayoutPanel() With {
            .Dock = DockStyle.Top,
            .Height = 8 + fieldRows * 54,
            .ColumnCount = columns,
            .RowCount = fieldRows * 2,
            .Padding = New Padding(12, 6, 12, 0),
            .BackColor = Color.White
        }
        For i As Integer = 1 To columns
            table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F / columns))
        Next
        For i As Integer = 1 To fieldRows
            table.RowStyles.Add(New RowStyle(SizeType.Absolute, 20))
            table.RowStyles.Add(New RowStyle(SizeType.Absolute, 34))
        Next
        Return table
    End Function

    Public Shared Sub Place(table As TableLayoutPanel, caption As String, field As Control, column As Integer, fieldRow As Integer)
        table.Controls.Add(New Label() With {
            .Text = caption,
            .Dock = DockStyle.Fill,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(60, 60, 70),
            .TextAlign = ContentAlignment.BottomLeft,
            .Margin = New Padding(4, 0, 4, 0)
        }, column, fieldRow * 2)
        field.Dock = DockStyle.Fill
        field.Margin = New Padding(4, 2, 4, 6)
        table.Controls.Add(field, column, fieldRow * 2 + 1)
    End Sub

    Public Shared Function ReadOnlyBox() As TextBox
        Return New TextBox() With {.ReadOnly = True, .BackColor = Color.FromArgb(240, 240, 244), .Font = New Font("Segoe UI", 10.0F)}
    End Function

    Public Shared Function InputBox(maxLength As Integer) As TextBox
        Return New TextBox() With {.MaxLength = maxLength, .Font = New Font("Segoe UI", 10.0F)}
    End Function

    Public Shared Function Warn(message As String, field As Control) As Boolean
        MessageBox.Show(message, "Check the information", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        field.Focus()
        Return False
    End Function

    ''' <summary>One place that turns any exception into a message a beginner can understand.</summary>
    Public Shared Sub ShowError(ex As Exception)
        Dim libraryEx As LibraryException = TryCast(ex, LibraryException)
        Dim sqlEx As MySqlException = TryCast(ex, MySqlException)
        If libraryEx IsNot Nothing Then
            MessageBox.Show(libraryEx.Message, "Library", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        ElseIf sqlEx IsNot Nothing Then
            MessageBox.Show(LibraryDatabaseHelper.DescribeError(sqlEx), "Library", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Else
            MessageBox.Show("Something went wrong." & vbCrLf & vbCrLf &
                            "If the message mentions MySql.Data, install the MySql.Data NuGet package in this project." & vbCrLf & vbCrLf &
                            "Details: " & ex.Message, "Library", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End If
    End Sub

    Public Shared Function IsValidEmail(email As String) As Boolean
        Return System.Text.RegularExpressions.Regex.IsMatch(email, "^[^@\s]+@[^@\s]+\.[^@\s]+$")
    End Function

    Public Shared Function IsValidPhone(phone As String) As Boolean
        Dim digits As Integer = 0
        For Each ch As Char In phone
            If Char.IsDigit(ch) Then
                digits += 1
            ElseIf " +-()".IndexOf(ch) < 0 Then
                Return False
            End If
        Next
        Return digits >= 7 AndAlso digits <= 15
    End Function

End Class