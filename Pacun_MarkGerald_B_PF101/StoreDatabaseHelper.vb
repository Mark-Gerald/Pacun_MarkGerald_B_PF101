Imports MySql.Data.MySqlClient

''' <summary>
''' All database work for the Week 14 CampusCart store.
'''   * The connection comes from Week12CrudForm.BuildConnectionString(), so the server / user / password are
'''     configured in ONE place (the top of Week12CrudForm).
'''   * Every statement uses parameters (@name). Nothing typed by a user is pasted into SQL text.
'''   * PlaceOrder uses a real MySQL transaction: the order, its items and the stock updates are saved together
'''     or not at all.
''' Tables (created by the CampusCart SQL script): store_products, store_orders, store_order_items.
''' </summary>
Public Class StoreDatabaseHelper

    Public Const MethodCod As String = "Cash on Delivery (COD)"
    Public Const MethodPickup As String = "Pay at Pickup"
    Public Const CodDeliveryFee As Decimal = 50D           ' flat delivery fee for COD orders; pickup is free

    Private Const ProductColumns As String = "id, product_name, description, category, price, stock_quantity, image_file, is_active"
    Private Shared ReadOnly rng As New Random()

    ' =====================================================================
    '  CONNECTION / ERRORS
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

    Public Shared Function DeliveryFeeFor(paymentMethod As String) As Decimal
        If paymentMethod = MethodCod Then Return CodDeliveryFee
        Return 0D
    End Function

    ''' <summary>A beginner-friendly message for the most common MySQL problems (no credentials are shown).</summary>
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
                message = "The CampusCart tables do not exist yet. Run the CampusCart SQL script in phpMyAdmin first."
            Case 1062
                message = "That value already exists (for example a product with the same name)."
            Case 1451, 1452
                message = "The change was blocked because the records are linked to other records."
            Case Else
                message = "Database error " & ex.Number.ToString() & "."
        End Select
        Return message & vbCrLf & vbCrLf & "Details: " & ex.Message
    End Function

    ' =====================================================================
    '  PRODUCTS
    ' =====================================================================
    Private Shared Function ReadProduct(r As MySqlDataReader) As StoreProduct
        Return New StoreProduct With {
            .Id = Convert.ToInt32(r(0)),
            .Name = Convert.ToString(r(1)),
            .Description = If(r.IsDBNull(2), "", Convert.ToString(r(2))),
            .Category = Convert.ToString(r(3)),
            .Price = Convert.ToDecimal(r(4)),
            .StockQuantity = Convert.ToInt32(r(5)),
            .ImageFile = If(r.IsDBNull(6), "", Convert.ToString(r(6))),
            .IsActive = (Convert.ToInt32(r(7)) <> 0)
        }
    End Function

    ''' <summary>The categories of the active products (for the category buttons).</summary>
    Public Shared Function GetCategories() As List(Of String)
        Dim result As New List(Of String)
        Using conn As MySqlConnection = OpenConnection()
            Using cmd As New MySqlCommand("SELECT DISTINCT category FROM store_products WHERE is_active = 1 ORDER BY category", conn)
                Using r As MySqlDataReader = cmd.ExecuteReader()
                    While r.Read()
                        result.Add(Convert.ToString(r(0)))
                    End While
                End Using
            End Using
        End Using
        Return result
    End Function

    ''' <summary>Products filtered by search text and category. The store shows only active products; the admin sees all.</summary>
    Public Shared Function GetProducts(searchText As String, category As String, includeInactive As Boolean) As List(Of StoreProduct)
        Dim term As String = If(searchText, "").Trim()
        Dim likeTerm As String = "%" & term.Replace("\", "\\").Replace("%", "\%").Replace("_", "\_") & "%"
        Dim result As New List(Of StoreProduct)

        Using conn As MySqlConnection = OpenConnection()
            Using cmd As New MySqlCommand(
                "SELECT " & ProductColumns & " FROM store_products " &
                "WHERE (@all = 1 OR is_active = 1) " &
                "AND (@category = '' OR category = @category) " &
                "AND (@term = '' OR product_name LIKE @like OR description LIKE @like OR category LIKE @like) " &
                "ORDER BY category, product_name", conn)
                cmd.Parameters.AddWithValue("@all", If(includeInactive, 1, 0))
                cmd.Parameters.AddWithValue("@category", If(category, ""))
                cmd.Parameters.AddWithValue("@term", term)
                cmd.Parameters.AddWithValue("@like", likeTerm)
                Using r As MySqlDataReader = cmd.ExecuteReader()
                    While r.Read()
                        result.Add(ReadProduct(r))
                    End While
                End Using
            End Using
        End Using
        Return result
    End Function

    Public Shared Function GetProduct(productId As Integer) As StoreProduct
        Using conn As MySqlConnection = OpenConnection()
            Using cmd As New MySqlCommand("SELECT " & ProductColumns & " FROM store_products WHERE id = @id", conn)
                cmd.Parameters.AddWithValue("@id", productId)
                Using r As MySqlDataReader = cmd.ExecuteReader()
                    If r.Read() Then Return ReadProduct(r)
                End Using
            End Using
        End Using
        Return Nothing
    End Function

    ''' <summary>Admin: inserts a new product (Id = 0) or updates an existing one. Returns the product id.</summary>
    Public Shared Function SaveProduct(p As StoreProduct) As Integer
        Using conn As MySqlConnection = OpenConnection()
            If p.Id = 0 Then
                Using cmd As New MySqlCommand(
                    "INSERT INTO store_products (product_name, description, category, price, stock_quantity, image_file, is_active) " &
                    "VALUES (@name, @description, @category, @price, @stock, @image, @active)", conn)
                    AddProductParameters(cmd, p)
                    cmd.ExecuteNonQuery()
                    Return Convert.ToInt32(cmd.LastInsertedId)
                End Using
            Else
                Using cmd As New MySqlCommand(
                    "UPDATE store_products SET product_name = @name, description = @description, category = @category, " &
                    "price = @price, stock_quantity = @stock, image_file = @image, is_active = @active WHERE id = @id", conn)
                    AddProductParameters(cmd, p)
                    cmd.Parameters.AddWithValue("@id", p.Id)
                    cmd.ExecuteNonQuery()
                    Return p.Id
                End Using
            End If
        End Using
    End Function

    Private Shared Sub AddProductParameters(cmd As MySqlCommand, p As StoreProduct)
        cmd.Parameters.AddWithValue("@name", p.Name)
        cmd.Parameters.AddWithValue("@description", p.Description)
        cmd.Parameters.AddWithValue("@category", p.Category)
        cmd.Parameters.AddWithValue("@price", p.Price)
        cmd.Parameters.AddWithValue("@stock", p.StockQuantity)
        cmd.Parameters.AddWithValue("@image", p.ImageFile)
        cmd.Parameters.AddWithValue("@active", If(p.IsActive, 1, 0))
    End Sub

    ' =====================================================================
    '  CHECKOUT  (one database transaction)
    ' =====================================================================
    ''' <summary>
    ''' Saves an order. Prices and stock are read from the DATABASE (the cart only says which products and how many).
    ''' Returns the new order id, or throws StoreOrderException (sold out, not enough stock...) / MySqlException.
    ''' If anything fails, nothing is saved.
    ''' </summary>
    Public Shared Function PlaceOrder(items As IList(Of StoreCartItem), customerName As String, contactNumber As String,
                                      deliveryAddress As String, paymentMethod As String) As Long
        If items Is Nothing OrElse items.Count = 0 Then Throw New StoreOrderException("Your cart is empty.")
        If paymentMethod <> MethodCod AndAlso paymentMethod <> MethodPickup Then
            Throw New StoreOrderException("Please choose a payment method.")
        End If
        If String.IsNullOrWhiteSpace(deliveryAddress) Then deliveryAddress = "Pick-up at the campus counter (no delivery)"

        ' product id -> quantity (sorted, so two orders always lock rows in the same order)
        Dim wanted As New SortedDictionary(Of Integer, Integer)()
        For Each item As StoreCartItem In items
            If item.Quantity <= 0 Then Throw New StoreOrderException("Invalid quantity for " & item.ProductName & ".")
            If wanted.ContainsKey(item.ProductId) Then
                wanted(item.ProductId) += item.Quantity
            Else
                wanted.Add(item.ProductId, item.Quantity)
            End If
        Next

        ' Order numbers are UNIQUE in the database; in the very unlikely case of a clash, try again with a new number.
        For attempt As Integer = 1 To 3
            Try
                Return SaveOrderInTransaction(wanted, customerName, contactNumber, deliveryAddress, paymentMethod, NewOrderNumber())
            Catch ex As MySqlException When ex.Number = 1062 AndAlso attempt < 3
                ' duplicate order number -> loop and try again
            End Try
        Next
        Throw New StoreOrderException("The order could not be saved. Please try again.")
    End Function

    Private Shared Function NewOrderNumber() As String
        Return "CC-" & DateTime.Now.ToString("yyyyMMdd") & "-" & rng.Next(10000, 100000).ToString()
    End Function

    Private Shared Function SaveOrderInTransaction(wanted As SortedDictionary(Of Integer, Integer), customerName As String,
                                                   contactNumber As String, deliveryAddress As String,
                                                   paymentMethod As String, orderNumber As String) As Long
        Using conn As MySqlConnection = OpenConnection()
            Using tx As MySqlTransaction = conn.BeginTransaction()
                Try
                    ' ---- 1. read the REAL price and stock of every product (FOR UPDATE locks the rows until we finish) ----
                    Dim lines As New List(Of StoreReceiptLine)
                    Dim subtotal As Decimal = 0D

                    For Each pair As KeyValuePair(Of Integer, Integer) In wanted
                        Dim productName As String
                        Dim price As Decimal
                        Dim stock As Integer
                        Dim isActive As Boolean

                        Using cmd As New MySqlCommand(
                            "SELECT product_name, price, stock_quantity, is_active FROM store_products WHERE id = @id FOR UPDATE", conn, tx)
                            cmd.Parameters.AddWithValue("@id", pair.Key)
                            Using r As MySqlDataReader = cmd.ExecuteReader()
                                If Not r.Read() Then Throw New StoreOrderException("A product in your cart no longer exists.")
                                productName = Convert.ToString(r(0))
                                price = Convert.ToDecimal(r(1))
                                stock = Convert.ToInt32(r(2))
                                isActive = (Convert.ToInt32(r(3)) <> 0)
                            End Using
                        End Using

                        If Not isActive Then Throw New StoreOrderException(productName & " is no longer available.")
                        If stock < pair.Value Then
                            If stock <= 0 Then Throw New StoreOrderException(productName & " is sold out.")
                            Throw New StoreOrderException("Only " & stock.ToString() & " of " & productName & " left in stock (you asked for " & pair.Value.ToString() & ").")
                        End If

                        lines.Add(New StoreReceiptLine With {
                            .ProductId = pair.Key,
                            .productName = productName,
                            .Quantity = pair.Value,
                            .UnitPrice = price,
                            .LineTotal = price * pair.Value
                        })
                        subtotal += price * pair.Value
                    Next

                    Dim deliveryFee As Decimal = DeliveryFeeFor(paymentMethod)
                    Dim total As Decimal = subtotal + deliveryFee

                    ' ---- 2. the order ----
                    Dim orderId As Long
                    Using cmd As New MySqlCommand(
                        "INSERT INTO store_orders (order_number, customer_name, contact_number, delivery_address, order_date, " &
                        "subtotal, delivery_fee, total_amount, payment_method, payment_status, order_status) " &
                        "VALUES (@number, @name, @contact, @address, NOW(), @subtotal, @fee, @total, @method, 'Unpaid', 'Pending')", conn, tx)
                        cmd.Parameters.AddWithValue("@number", orderNumber)
                        cmd.Parameters.AddWithValue("@name", customerName)
                        cmd.Parameters.AddWithValue("@contact", contactNumber)
                        cmd.Parameters.AddWithValue("@address", deliveryAddress)
                        cmd.Parameters.AddWithValue("@subtotal", subtotal)
                        cmd.Parameters.AddWithValue("@fee", deliveryFee)
                        cmd.Parameters.AddWithValue("@total", total)
                        cmd.Parameters.AddWithValue("@method", paymentMethod)
                        cmd.ExecuteNonQuery()
                        orderId = cmd.LastInsertedId
                    End Using

                    ' ---- 3. the items + 4. the stock ----
                    For Each line As StoreReceiptLine In lines
                        Using cmd As New MySqlCommand(
                            "INSERT INTO store_order_items (order_id, product_id, product_name, quantity, unit_price, line_total) " &
                            "VALUES (@order, @product, @name, @qty, @price, @linetotal)", conn, tx)
                            cmd.Parameters.AddWithValue("@order", orderId)
                            cmd.Parameters.AddWithValue("@product", line.ProductId)
                            cmd.Parameters.AddWithValue("@name", line.ProductName)
                            cmd.Parameters.AddWithValue("@qty", line.Quantity)
                            cmd.Parameters.AddWithValue("@price", line.UnitPrice)
                            cmd.Parameters.AddWithValue("@linetotal", line.LineTotal)
                            cmd.ExecuteNonQuery()
                        End Using

                        ' "AND stock_quantity >= @qty" means the stock can never go negative.
                        Using cmd As New MySqlCommand(
                            "UPDATE store_products SET stock_quantity = stock_quantity - @qty " &
                            "WHERE id = @product AND stock_quantity >= @qty", conn, tx)
                            cmd.Parameters.AddWithValue("@qty", line.Quantity)
                            cmd.Parameters.AddWithValue("@product", line.ProductId)
                            If cmd.ExecuteNonQuery() <> 1 Then
                                Throw New StoreOrderException("The stock of " & line.ProductName & " changed while you were checking out. Please review your cart.")
                            End If
                        End Using
                    Next

                    tx.Commit()          ' everything succeeded: save it all at once
                    Return orderId

                Catch
                    Try
                        tx.Rollback()    ' anything failed: undo everything
                    Catch
                        ' the connection itself is gone; MySQL discards the unfinished transaction automatically
                    End Try
                    Throw
                End Try
            End Using
        End Using
    End Function

    ' =====================================================================
    '  ORDERS (history, receipts, admin)
    ' =====================================================================
    ''' <summary>Newest orders first; the text filters by order number, customer name or contact number.</summary>
    Public Shared Function GetOrders(searchText As String) As DataTable
        Dim term As String = If(searchText, "").Trim()
        Dim likeTerm As String = "%" & term.Replace("\", "\\").Replace("%", "\%").Replace("_", "\_") & "%"
        Dim table As New DataTable()

        Using conn As MySqlConnection = OpenConnection()
            Using cmd As New MySqlCommand(
                "SELECT id, order_number, order_date, customer_name, contact_number, total_amount, payment_method, order_status " &
                "FROM store_orders " &
                "WHERE (@term = '' OR order_number LIKE @like OR customer_name LIKE @like OR contact_number LIKE @like) " &
                "ORDER BY id DESC LIMIT 200", conn)
                cmd.Parameters.AddWithValue("@term", term)
                cmd.Parameters.AddWithValue("@like", likeTerm)
                Using adapter As New MySqlDataAdapter(cmd)
                    adapter.Fill(table)
                End Using
            End Using
        End Using
        Return table
    End Function

    Public Shared Function GetOrderItems(orderId As Long) As DataTable
        Dim table As New DataTable()
        Using conn As MySqlConnection = OpenConnection()
            Using cmd As New MySqlCommand(
                "SELECT product_name, quantity, unit_price, line_total FROM store_order_items WHERE order_id = @id ORDER BY id", conn)
                cmd.Parameters.AddWithValue("@id", orderId)
                Using adapter As New MySqlDataAdapter(cmd)
                    adapter.Fill(table)
                End Using
            End Using
        End Using
        Return table
    End Function

    ''' <summary>Loads one saved order with its items (used for the confirmation page and the receipt view).</summary>
    Public Shared Function GetReceipt(orderId As Long) As StoreReceipt
        Dim receipt As StoreReceipt = Nothing
        Using conn As MySqlConnection = OpenConnection()
            Using cmd As New MySqlCommand(
                "SELECT id, order_number, customer_name, contact_number, delivery_address, order_date, subtotal, delivery_fee, " &
                "total_amount, payment_method, payment_status, order_status FROM store_orders WHERE id = @id", conn)
                cmd.Parameters.AddWithValue("@id", orderId)
                Using r As MySqlDataReader = cmd.ExecuteReader()
                    If r.Read() Then
                        receipt = New StoreReceipt With {
                            .orderId = Convert.ToInt64(r(0)),
                            .OrderNumber = Convert.ToString(r(1)),
                            .CustomerName = Convert.ToString(r(2)),
                            .ContactNumber = Convert.ToString(r(3)),
                            .DeliveryAddress = Convert.ToString(r(4)),
                            .OrderDate = Convert.ToDateTime(r(5)),
                            .Subtotal = Convert.ToDecimal(r(6)),
                            .DeliveryFee = Convert.ToDecimal(r(7)),
                            .TotalAmount = Convert.ToDecimal(r(8)),
                            .PaymentMethod = Convert.ToString(r(9)),
                            .PaymentStatus = Convert.ToString(r(10)),
                            .OrderStatus = Convert.ToString(r(11))
                        }
                    End If
                End Using
            End Using

            If receipt Is Nothing Then Return Nothing

            Using cmd As New MySqlCommand(
                "SELECT product_id, product_name, quantity, unit_price, line_total FROM store_order_items WHERE order_id = @id ORDER BY id", conn)
                cmd.Parameters.AddWithValue("@id", orderId)
                Using r As MySqlDataReader = cmd.ExecuteReader()
                    While r.Read()
                        receipt.Lines.Add(New StoreReceiptLine With {
                            .ProductId = Convert.ToInt32(r(0)),
                            .ProductName = Convert.ToString(r(1)),
                            .Quantity = Convert.ToInt32(r(2)),
                            .UnitPrice = Convert.ToDecimal(r(3)),
                            .LineTotal = Convert.ToDecimal(r(4))
                        })
                    End While
                End Using
            End Using
        End Using
        Return receipt
    End Function

    ''' <summary>Admin: changes the order status. Completing an order also marks it as paid (COD / pickup payment received).</summary>
    Public Shared Sub UpdateOrderStatus(orderId As Long, newStatus As String)
        Using conn As MySqlConnection = OpenConnection()
            Using cmd As New MySqlCommand(
                "UPDATE store_orders SET order_status = @status, " &
                "payment_status = CASE WHEN @status = 'Completed' THEN 'Paid' ELSE payment_status END WHERE id = @id", conn)
                cmd.Parameters.AddWithValue("@status", newStatus)
                cmd.Parameters.AddWithValue("@id", orderId)
                cmd.ExecuteNonQuery()
            End Using
        End Using
    End Sub

End Class