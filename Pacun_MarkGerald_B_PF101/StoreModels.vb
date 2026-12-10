''' <summary>
''' Small data classes used by the Week 14 CampusCart store. They only hold data; all database work is in
''' StoreDatabaseHelper and all screens are in CampusCartStoreControl.
''' </summary>

''' <summary>One row of the store_products table.</summary>
Public Class StoreProduct
    Public Property Id As Integer
    Public Property Name As String = ""
    Public Property Description As String = ""
    Public Property Category As String = ""
    Public Property Price As Decimal
    Public Property StockQuantity As Integer
    Public Property ImageFile As String = ""        ' file name only, stored in Assets\StoreProducts
    Public Property IsActive As Boolean = True
End Class

''' <summary>One line of the shopping cart. The price and stock here are only for DISPLAY; checkout re-reads them from the database.</summary>
Public Class StoreCartItem
    Public Property ProductId As Integer
    Public Property ProductName As String = ""
    Public Property UnitPrice As Decimal
    Public Property MaxStock As Integer
    Public Property Quantity As Integer

    Public ReadOnly Property LineTotal As Decimal
        Get
            Return UnitPrice * Quantity
        End Get
    End Property
End Class

''' <summary>One purchased item on a receipt (a row of store_order_items).</summary>
Public Class StoreReceiptLine
    Public Property ProductId As Integer
    Public Property ProductName As String = ""
    Public Property Quantity As Integer
    Public Property UnitPrice As Decimal
    Public Property LineTotal As Decimal
End Class

''' <summary>A saved order with its items (store_orders + store_order_items).</summary>
Public Class StoreReceipt
    Public Property OrderId As Long
    Public Property OrderNumber As String = ""
    Public Property OrderDate As DateTime
    Public Property CustomerName As String = ""
    Public Property ContactNumber As String = ""
    Public Property DeliveryAddress As String = ""
    Public Property PaymentMethod As String = ""
    Public Property PaymentStatus As String = ""
    Public Property OrderStatus As String = ""
    Public Property Subtotal As Decimal
    Public Property DeliveryFee As Decimal
    Public Property TotalAmount As Decimal
    Public ReadOnly Property Lines As New List(Of StoreReceiptLine)
End Class

''' <summary>A normal "business rule" problem while placing an order (sold out, not enough stock...). The message is safe to show.</summary>
Public Class StoreOrderException
    Inherits Exception

    Public Sub New(message As String)
        MyBase.New(message)
    End Sub
End Class