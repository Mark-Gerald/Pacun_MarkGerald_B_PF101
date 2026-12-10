Imports MySql.Data.MySqlClient

''' <summary>A normal "rule" problem (no copies left, already borrowed...). The message is safe to show to the user.</summary>
Public Class LibraryException
    Inherits Exception

    Public Sub New(message As String)
        MyBase.New(message)
    End Sub
End Class

''' <summary>The numbers shown on the dashboard.</summary>
Public Class LibraryStats
    Public Property TotalBooks As Integer          ' book titles
    Public Property TotalCopies As Integer         ' all copies of all titles
    Public Property TotalMembers As Integer
    Public Property BorrowedBooks As Integer       ' loans not returned yet
    Public Property OverdueBooks As Integer        ' loans not returned and past the due date
End Class

''' <summary>
''' All database work for the Week 17 Library Management System.
'''   * The connection comes from Week12CrudForm.BuildConnectionString(): server, user and password are configured in ONE place.
'''   * Every statement uses parameters (@name); nothing typed by a user is pasted into SQL text.
'''   * Borrowing and returning use MySQL TRANSACTIONS, so the loan record and the available-copies number always change together.
'''   * Borrowing history is never deleted: a return only changes the loan's status and return date.
''' Tables (created by Library_System.sql): library_books, library_members, library_borrow_transactions.
''' </summary>
Public Class LibraryDatabaseHelper

    ' =====================================================================
    '  CONNECTION / ERRORS / SMALL HELPERS
    ' =====================================================================
    Private Shared Function OpenConnection() As MySqlConnection
        Dim conn As New MySqlConnection(Week12CrudForm.BuildConnectionString())
        Try
            conn.Open()
        Catch
            conn.Dispose()
            Throw
        End Try
        Return conn
    End Function

    Public Shared Function DescribeError(ex As MySqlException) As String
        Dim message As String
        Select Case ex.Number
            Case 0, 1042
                message = "Cannot reach the MySQL server. Open the XAMPP Control Panel and make sure MySQL is started (green)."
            Case 1045
                message = "MySQL refused the user name or password. Check DbUser and DbPassword at the top of Week12CrudForm."
            Case 1049
                message = "The database '" & Week12CrudForm.DbName & "' does not exist. Run the Week 12 SQL script first."
            Case 1146
                message = "The library tables do not exist yet. Run Library_System.sql in phpMyAdmin first."
            Case 1062
                message = "That value already exists (for example the same ISBN or e-mail address)."
            Case 1451
                message = "This record cannot be deleted because it is linked to borrowing history, and the history must be kept."
            Case 1452
                message = "The member or book for this record does not exist."
            Case Else
                message = "Database error " & ex.Number.ToString() & "."
        End Select
        Return message & vbCrLf & vbCrLf & "Details: " & ex.Message
    End Function

    Private Shared Function LikeTerm(text As String) As String
        Return "%" & text.Replace("\", "\\").Replace("%", "\%").Replace("_", "\_") & "%"
    End Function

    Private Shared Function ParseId(text As String) As Integer
        Dim id As Integer
        If Integer.TryParse(text, id) Then Return id
        Return -1
    End Function

    Private Shared Function QueryTable(sql As String, addParameters As Action(Of MySqlCommand)) As DataTable
        Dim table As New DataTable()
        Using conn As MySqlConnection = OpenConnection()
            Using cmd As New MySqlCommand(sql, conn)
                If addParameters IsNot Nothing Then addParameters(cmd)
                Using adapter As New MySqlDataAdapter(cmd)
                    adapter.Fill(table)
                End Using
            End Using
        End Using
        Return table
    End Function

    ' =====================================================================
    '  DASHBOARD
    ' =====================================================================
    Public Shared Function GetStats() As LibraryStats
        Dim stats As New LibraryStats()
        Using conn As MySqlConnection = OpenConnection()
            Using cmd As New MySqlCommand(
                "SELECT (SELECT COUNT(*) FROM library_books), " &
                "(SELECT COALESCE(SUM(quantity), 0) FROM library_books), " &
                "(SELECT COUNT(*) FROM library_members), " &
                "(SELECT COUNT(*) FROM library_borrow_transactions WHERE status = 'Borrowed'), " &
                "(SELECT COUNT(*) FROM library_borrow_transactions WHERE status = 'Borrowed' AND due_date < CURDATE())", conn)
                Using r As MySqlDataReader = cmd.ExecuteReader()
                    If r.Read() Then
                        stats.TotalBooks = Convert.ToInt32(r(0))
                        stats.TotalCopies = Convert.ToInt32(r(1))
                        stats.TotalMembers = Convert.ToInt32(r(2))
                        stats.BorrowedBooks = Convert.ToInt32(r(3))
                        stats.OverdueBooks = Convert.ToInt32(r(4))
                    End If
                End Using
            End Using
        End Using
        Return stats
    End Function

    ' =====================================================================
    '  BOOKS
    ' =====================================================================
    Public Shared Function GetBooks(searchText As String) As DataTable
        Dim term As String = If(searchText, "").Trim()
        Return QueryTable(
            "SELECT id, title, author, category, isbn, quantity, available_copies, " &
            "CASE WHEN available_copies > 0 THEN 'Available' ELSE 'Unavailable' END AS availability " &
            "FROM library_books " &
            "WHERE (@term = '' OR id = @id OR title LIKE @like OR author LIKE @like) ORDER BY title",
            Sub(cmd As MySqlCommand)
                cmd.Parameters.AddWithValue("@term", term)
                cmd.Parameters.AddWithValue("@id", ParseId(term))
                cmd.Parameters.AddWithValue("@like", LikeTerm(term))
            End Sub)
    End Function

    ''' <summary>Books that can be borrowed right now (for the Borrow drop-down).</summary>
    Public Shared Function GetAvailableBookChoices() As DataTable
        Return QueryTable(
            "SELECT id, CONCAT(title, ' - ', author, ' (', available_copies, ' available)') AS label " &
            "FROM library_books WHERE available_copies > 0 ORDER BY title", Nothing)
    End Function

    ''' <summary>Adds a book (id = 0) or updates one. Returns the book id.</summary>
    Public Shared Function SaveBook(id As Integer, title As String, author As String, category As String,
                                    isbn As String, quantity As Integer) As Integer
        Dim isbnValue As Object = If(String.IsNullOrWhiteSpace(isbn), DirectCast(DBNull.Value, Object), DirectCast(isbn.Trim(), Object))

        Using conn As MySqlConnection = OpenConnection()
            If id = 0 Then
                Using cmd As New MySqlCommand(
                    "INSERT INTO library_books (title, author, category, isbn, quantity, available_copies) " &
                    "VALUES (@title, @author, @category, @isbn, @qty, @qty)", conn)
                    cmd.Parameters.AddWithValue("@title", title)
                    cmd.Parameters.AddWithValue("@author", author)
                    cmd.Parameters.AddWithValue("@category", category)
                    cmd.Parameters.AddWithValue("@isbn", isbnValue)
                    cmd.Parameters.AddWithValue("@qty", quantity)
                    cmd.ExecuteNonQuery()
                    Return Convert.ToInt32(cmd.LastInsertedId)
                End Using
            End If

            ' Update: the number of copies that are out on loan must stay the same, so available copies move with the quantity.
            Using tx As MySqlTransaction = conn.BeginTransaction()
                Try
                    Dim oldQuantity As Integer
                    Dim oldAvailable As Integer
                    Using cmd As New MySqlCommand("SELECT quantity, available_copies FROM library_books WHERE id = @id FOR UPDATE", conn, tx)
                        cmd.Parameters.AddWithValue("@id", id)
                        Using r As MySqlDataReader = cmd.ExecuteReader()
                            If Not r.Read() Then Throw New LibraryException("That book no longer exists.")
                            oldQuantity = Convert.ToInt32(r(0))
                            oldAvailable = Convert.ToInt32(r(1))
                        End Using
                    End Using

                    Dim copiesOut As Integer = oldQuantity - oldAvailable
                    If quantity < copiesOut Then
                        Throw New LibraryException(copiesOut.ToString() & " copy/copies of this book are currently borrowed, so the quantity cannot be lower than " & copiesOut.ToString() & ".")
                    End If

                    Using cmd As New MySqlCommand(
                        "UPDATE library_books SET title = @title, author = @author, category = @category, isbn = @isbn, " &
                        "quantity = @qty, available_copies = @available WHERE id = @id", conn, tx)
                        cmd.Parameters.AddWithValue("@title", title)
                        cmd.Parameters.AddWithValue("@author", author)
                        cmd.Parameters.AddWithValue("@category", category)
                        cmd.Parameters.AddWithValue("@isbn", isbnValue)
                        cmd.Parameters.AddWithValue("@qty", quantity)
                        cmd.Parameters.AddWithValue("@available", quantity - copiesOut)
                        cmd.Parameters.AddWithValue("@id", id)
                        cmd.ExecuteNonQuery()
                    End Using
                    tx.Commit()
                    Return id
                Catch
                    Try
                        tx.Rollback()
                    Catch
                    End Try
                    Throw
                End Try
            End Using
        End Using
    End Function

    Public Shared Sub DeleteBook(id As Integer)
        Using conn As MySqlConnection = OpenConnection()
            Using cmd As New MySqlCommand("DELETE FROM library_books WHERE id = @id", conn)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    ' =====================================================================
    '  MEMBERS
    ' =====================================================================
    Public Shared Function GetMembers(searchText As String) As DataTable
        Dim term As String = If(searchText, "").Trim()
        Return QueryTable(
            "SELECT id, full_name, contact_number, email, registration_date FROM library_members " &
            "WHERE (@term = '' OR id = @id OR full_name LIKE @like) ORDER BY full_name",
            Sub(cmd As MySqlCommand)
                cmd.Parameters.AddWithValue("@term", term)
                cmd.Parameters.AddWithValue("@id", ParseId(term))
                cmd.Parameters.AddWithValue("@like", LikeTerm(term))
            End Sub)
    End Function

    Public Shared Function GetMemberChoices() As DataTable
        Return QueryTable("SELECT id, CONCAT(full_name, ' (ID ', id, ')') AS label FROM library_members ORDER BY full_name", Nothing)
    End Function

    ''' <summary>Registers a member (id = 0, registration date = today) or updates one. Returns the member id.</summary>
    Public Shared Function SaveMember(id As Integer, fullName As String, contactNumber As String, email As String) As Integer
        Using conn As MySqlConnection = OpenConnection()
            If id = 0 Then
                Using cmd As New MySqlCommand(
                    "INSERT INTO library_members (full_name, contact_number, email, registration_date) " &
                    "VALUES (@name, @contact, @email, CURDATE())", conn)
                    cmd.Parameters.AddWithValue("@name", fullName)
                    cmd.Parameters.AddWithValue("@contact", contactNumber)
                    cmd.Parameters.AddWithValue("@email", email)
                    cmd.ExecuteNonQuery()
                    Return Convert.ToInt32(cmd.LastInsertedId)
                End Using
            Else
                Using cmd As New MySqlCommand(
                    "UPDATE library_members SET full_name = @name, contact_number = @contact, email = @email WHERE id = @id", conn)
                    cmd.Parameters.AddWithValue("@name", fullName)
                    cmd.Parameters.AddWithValue("@contact", contactNumber)
                    cmd.Parameters.AddWithValue("@email", email)
                    cmd.Parameters.AddWithValue("@id", id)
                    If cmd.ExecuteNonQuery() = 0 Then Throw New LibraryException("That member no longer exists.")
                    Return id
                End Using
            End If
        End Using
    End Function

    Public Shared Sub DeleteMember(id As Integer)
        Using conn As MySqlConnection = OpenConnection()
            Using cmd As New MySqlCommand("DELETE FROM library_members WHERE id = @id", conn)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

    ' =====================================================================
    '  BORROW AND RETURN (transactions)
    ' =====================================================================
    ''' <summary>
    ''' Records a loan and takes one copy out of the available copies, together or not at all.
    ''' Throws LibraryException when no copy is available or the member already has this book.
    ''' </summary>
    Public Shared Function BorrowBook(memberId As Integer, bookId As Integer, borrowDate As Date, dueDate As Date) As Long
        If memberId <= 0 Then Throw New LibraryException("Please select a member.")
        If bookId <= 0 Then Throw New LibraryException("Please select a book.")
        If borrowDate.Date > Date.Today Then Throw New LibraryException("The borrow date cannot be in the future.")
        If dueDate.Date < borrowDate.Date Then Throw New LibraryException("The due date cannot be before the borrow date.")

        Using conn As MySqlConnection = OpenConnection()
            Using tx As MySqlTransaction = conn.BeginTransaction()
                Try
                    ' lock the book row, then check the copies
                    Dim title As String
                    Dim available As Integer
                    Using cmd As New MySqlCommand("SELECT title, available_copies FROM library_books WHERE id = @id FOR UPDATE", conn, tx)
                        cmd.Parameters.AddWithValue("@id", bookId)
                        Using r As MySqlDataReader = cmd.ExecuteReader()
                            If Not r.Read() Then Throw New LibraryException("That book no longer exists.")
                            title = Convert.ToString(r(0))
                            available = Convert.ToInt32(r(1))
                        End Using
                    End Using
                    If available <= 0 Then Throw New LibraryException("No copies of """ & title & """ are available right now.")

                    Using cmd As New MySqlCommand("SELECT COUNT(*) FROM library_members WHERE id = @id", conn, tx)
                        cmd.Parameters.AddWithValue("@id", memberId)
                        If Convert.ToInt32(cmd.ExecuteScalar()) = 0 Then Throw New LibraryException("That member no longer exists.")
                    End Using

                    Using cmd As New MySqlCommand(
                        "SELECT COUNT(*) FROM library_borrow_transactions WHERE member_id = @member AND book_id = @book AND status = 'Borrowed'", conn, tx)
                        cmd.Parameters.AddWithValue("@member", memberId)
                        cmd.Parameters.AddWithValue("@book", bookId)
                        If Convert.ToInt32(cmd.ExecuteScalar()) > 0 Then
                            Throw New LibraryException("This member has already borrowed """ & title & """ and has not returned it yet.")
                        End If
                    End Using

                    ' one copy leaves the shelf (the condition keeps the number from ever going below zero)
                    Using cmd As New MySqlCommand(
                        "UPDATE library_books SET available_copies = available_copies - 1 WHERE id = @id AND available_copies > 0", conn, tx)
                        cmd.Parameters.AddWithValue("@id", bookId)
                        If cmd.ExecuteNonQuery() <> 1 Then Throw New LibraryException("No copies of """ & title & """ are available right now.")
                    End Using

                    Dim transactionId As Long
                    Using cmd As New MySqlCommand(
                        "INSERT INTO library_borrow_transactions (member_id, book_id, borrow_date, due_date, return_date, status) " &
                        "VALUES (@member, @book, @borrow, @due, NULL, 'Borrowed')", conn, tx)
                        cmd.Parameters.AddWithValue("@member", memberId)
                        cmd.Parameters.AddWithValue("@book", bookId)
                        cmd.Parameters.AddWithValue("@borrow", borrowDate.Date)
                        cmd.Parameters.AddWithValue("@due", dueDate.Date)
                        cmd.ExecuteNonQuery()
                        transactionId = cmd.LastInsertedId
                    End Using

                    tx.Commit()
                    Return transactionId
                Catch
                    Try
                        tx.Rollback()
                    Catch
                    End Try
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>
    ''' Marks a loan as returned (the row stays in the history) and puts the copy back. Returns how many days late it was (0 = on time).
    ''' </summary>
    Public Shared Function ReturnBook(transactionId As Long, returnDate As Date) As Integer
        Using conn As MySqlConnection = OpenConnection()
            Using tx As MySqlTransaction = conn.BeginTransaction()
                Try
                    Dim bookId As Integer
                    Dim dueDate As Date
                    Dim status As String
                    Using cmd As New MySqlCommand(
                        "SELECT book_id, due_date, status FROM library_borrow_transactions WHERE id = @id FOR UPDATE", conn, tx)
                        cmd.Parameters.AddWithValue("@id", transactionId)
                        Using r As MySqlDataReader = cmd.ExecuteReader()
                            If Not r.Read() Then Throw New LibraryException("That borrowing record no longer exists.")
                            bookId = Convert.ToInt32(r(0))
                            dueDate = Convert.ToDateTime(r(1))
                            status = Convert.ToString(r(2))
                        End Using
                    End Using
                    If status = "Returned" Then Throw New LibraryException("This book has already been returned.")

                    Using cmd As New MySqlCommand(
                        "UPDATE library_borrow_transactions SET status = 'Returned', return_date = @return WHERE id = @id", conn, tx)
                        cmd.Parameters.AddWithValue("@return", returnDate.Date)
                        cmd.Parameters.AddWithValue("@id", transactionId)
                        cmd.ExecuteNonQuery()
                    End Using

                    Using cmd As New MySqlCommand(
                        "UPDATE library_books SET available_copies = available_copies + 1 WHERE id = @id AND available_copies < quantity", conn, tx)
                        cmd.Parameters.AddWithValue("@id", bookId)
                        If cmd.ExecuteNonQuery() <> 1 Then Throw New LibraryException("The book records are inconsistent, so the return was cancelled.")
                    End Using

                    tx.Commit()
                    Return Math.Max(0, (returnDate.Date - dueDate.Date).Days)
                Catch
                    Try
                        tx.Rollback()
                    Catch
                    End Try
                    Throw
                End Try
            End Using
        End Using
    End Function

    ''' <summary>Loans that have not been returned yet, with Borrowed / Overdue status.</summary>
    Public Shared Function GetActiveLoans(searchText As String) As DataTable
        Dim term As String = If(searchText, "").Trim()
        Return QueryTable(
            "SELECT t.id, m.full_name AS member_name, b.title AS book_title, t.borrow_date, t.due_date, " &
            "CASE WHEN t.due_date < CURDATE() THEN 'Overdue' ELSE 'Borrowed' END AS display_status " &
            "FROM library_borrow_transactions t " &
            "JOIN library_members m ON m.id = t.member_id " &
            "JOIN library_books b ON b.id = t.book_id " &
            "WHERE t.status = 'Borrowed' AND (@term = '' OR t.id = @id OR m.full_name LIKE @like OR b.title LIKE @like) " &
            "ORDER BY t.due_date, t.id",
            Sub(cmd As MySqlCommand)
                cmd.Parameters.AddWithValue("@term", term)
                cmd.Parameters.AddWithValue("@id", ParseId(term))
                cmd.Parameters.AddWithValue("@like", LikeTerm(term))
            End Sub)
    End Function

    ' =====================================================================
    '  BORROWING HISTORY
    ' =====================================================================
    ''' <summary>All loans (newest first). statusFilter: "", "Borrowed", "Returned" or "Overdue".</summary>
    Public Shared Function GetTransactions(searchText As String, statusFilter As String) As DataTable
        Dim term As String = If(searchText, "").Trim()
        Return QueryTable(
            "SELECT * FROM (" &
            "SELECT t.id, m.full_name AS member_name, b.title AS book_title, t.borrow_date, t.due_date, t.return_date, " &
            "CASE WHEN t.status = 'Returned' THEN 'Returned' WHEN t.due_date < CURDATE() THEN 'Overdue' ELSE 'Borrowed' END AS display_status " &
            "FROM library_borrow_transactions t " &
            "JOIN library_members m ON m.id = t.member_id " &
            "JOIN library_books b ON b.id = t.book_id " &
            "WHERE (@term = '' OR t.id = @id OR m.full_name LIKE @like OR b.title LIKE @like)) x " &
            "WHERE (@status = '' OR display_status = @status) ORDER BY id DESC",
            Sub(cmd As MySqlCommand)
                cmd.Parameters.AddWithValue("@term", term)
                cmd.Parameters.AddWithValue("@id", ParseId(term))
                cmd.Parameters.AddWithValue("@like", LikeTerm(term))
                cmd.Parameters.AddWithValue("@status", If(statusFilter, ""))
            End Sub)
    End Function

End Class