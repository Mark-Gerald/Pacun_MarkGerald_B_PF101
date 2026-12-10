Imports System.Linq
Imports MySql.Data.MySqlClient

''' <summary>
''' CampusCart - the whole Week 14 store in ONE control (hosted by Week14Form, so there is only one window).
''' Pages (only one is visible at a time): Catalog, Cart, Checkout, Order Confirmation, My Orders, Store Management.
''' All data comes from MySQL through StoreDatabaseHelper; product images come from Assets\StoreProducts
''' (a missing image is replaced by a drawn placeholder, it never crashes the store).
''' </summary>
Public Class CampusCartStoreControl
    Inherits UserControl

    Private Shared ReadOnly Peso As String = ChrW(8369)
    Private ReadOnly darkBar As Color = Color.FromArgb(24, 24, 30)
    Private ReadOnly accent As Color = Color.FromArgb(138, 100, 255)
    Private ReadOnly accentText As Color = Color.FromArgb(90, 70, 190)
    Private ReadOnly pageColor As Color = Color.FromArgb(246, 246, 249)

    ' ----- header / navigation -----
    Private searchBox As TextBox
    Private cartButton As Button
    Private categoryFlow As FlowLayoutPanel
    Private activeCategory As String = ""

    ' ----- pages -----
    Private pageHost As Panel
    Private ReadOnly pages As New List(Of Panel)
    Private catalogPage As Panel
    Private cartPage As Panel
    Private checkoutPage As Panel
    Private confirmPage As Panel
    Private historyPage As Panel
    Private adminPage As Panel

    ' ----- catalog -----
    Private productFlow As FlowLayoutPanel
    Private catalogInfo As Label
    Private products As New List(Of StoreProduct)
    Private ReadOnly imageCache As New Dictionary(Of String, Image)

    ' ----- cart -----
    Private ReadOnly cart As New List(Of StoreCartItem)
    Private cartGrid As DataGridView
    Private cartSummary As Label
    Private proceedButton As Button

    ' ----- checkout -----
    Private nameBox As TextBox
    Private contactBox As TextBox
    Private addressBox As TextBox
    Private paymentCombo As ComboBox
    Private checkoutList As ListView
    Private coSubtotal As Label
    Private coFee As Label
    Private coTotal As Label
    Private placeOrderButton As Button

    ' ----- confirmation -----
    Private confirmNumber As Label
    Private confirmReceipt As TextBox

    ' ----- order history / admin orders -----
    Private historyReload As Action
    Private adminOrdersReload As Action

    ' ----- store management (products) -----
    Private adminGrid As DataGridView
    Private adminLoading As Boolean = False
    Private adminId As Integer = 0
    Private adName As TextBox
    Private adCategory As ComboBox
    Private adPrice As NumericUpDown
    Private adStock As NumericUpDown
    Private adImage As TextBox
    Private adActive As CheckBox
    Private adDescription As TextBox

    ''' <summary>Number of units in the cart (Week14Form asks this before leaving the store).</summary>
    Public ReadOnly Property CartItemCount As Integer
        Get
            Return cart.Sum(Function(c) c.Quantity)
        End Get
    End Property

    Public Sub New()
        Me.Dock = DockStyle.Fill
        Me.BackColor = pageColor
        Me.DoubleBuffered = True

        ' Docking: the control added LAST sits closest to the edge -> pages (fill), nav strip, header (top).
        BuildPages()
        BuildNavStrip()
        BuildHeader()

        ShowPage(catalogPage)
        AddHandler Me.Load, Sub(s, ev) LoadCatalog()
    End Sub

    Protected Overrides Sub Dispose(disposing As Boolean)
        MyBase.Dispose(disposing)
        If disposing Then
            For Each img As Image In imageCache.Values
                img.Dispose()
            Next
            imageCache.Clear()
        End If
    End Sub

    ' =====================================================================
    '  SHARED UI HELPERS
    ' =====================================================================
    Private Shared Function Money(amount As Decimal) As String
        Return Peso & amount.ToString("N2")
    End Function

    Private Function MakeButton(caption As String, clickHandler As EventHandler, isPrimary As Boolean,
                                Optional buttonWidth As Integer = 130, Optional buttonHeight As Integer = 36) As Button
        Dim btn As New Button() With {
            .Text = caption,
            .Size = New Size(buttonWidth, buttonHeight),
            .FlatStyle = FlatStyle.Flat,
            .Cursor = Cursors.Hand,
            .UseVisualStyleBackColor = False,
            .Font = New Font("Segoe UI", 9.0F, If(isPrimary, FontStyle.Bold, FontStyle.Regular)),
            .BackColor = If(isPrimary, darkBar, Color.White),
            .ForeColor = If(isPrimary, Color.White, Color.FromArgb(40, 40, 45)),
            .Margin = New Padding(4)
        }
        btn.FlatAppearance.BorderColor = If(isPrimary, darkBar, Color.FromArgb(210, 210, 215))
        btn.FlatAppearance.BorderSize = 1
        AddHandler btn.Click, clickHandler
        Return btn
    End Function

    Private Function MakeGrid() As DataGridView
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
        grid.DefaultCellStyle.SelectionBackColor = accent
        grid.DefaultCellStyle.SelectionForeColor = Color.White
        Return grid
    End Function

    ' Restyles an auto-generated column of a bound grid (header text, width weight, optional number format).
    Private Shared Sub SetCol(grid As DataGridView, columnName As String, header As String, weight As Integer,
                              Optional numberFormat As String = "", Optional rightAlign As Boolean = False)
        If Not grid.Columns.Contains(columnName) Then Return
        Dim col As DataGridViewColumn = grid.Columns(columnName)
        col.HeaderText = header
        col.FillWeight = weight
        If numberFormat <> "" Then col.DefaultCellStyle.Format = numberFormat
        If rightAlign Then col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
    End Sub

    Private Sub AddTextColumn(grid As DataGridView, columnName As String, header As String, weight As Integer,
                              Optional align As DataGridViewContentAlignment = DataGridViewContentAlignment.MiddleLeft)
        Dim col As New DataGridViewTextBoxColumn() With {
            .Name = columnName, .HeaderText = header, .FillWeight = weight, .SortMode = DataGridViewColumnSortMode.NotSortable
        }
        col.DefaultCellStyle.Alignment = align
        grid.Columns.Add(col)
    End Sub

    Private Sub AddButtonColumn(grid As DataGridView, columnName As String, weight As Integer)
        grid.Columns.Add(New DataGridViewButtonColumn() With {
            .Name = columnName, .HeaderText = "", .FillWeight = weight,
            .FlatStyle = FlatStyle.Flat, .SortMode = DataGridViewColumnSortMode.NotSortable
        })
    End Sub

    Private Function NewPage() As Panel
        Dim page As New Panel() With {.Dock = DockStyle.Fill, .BackColor = pageColor, .Visible = False}
        pageHost.Controls.Add(page)
        pages.Add(page)
        Return page
    End Function

    Private Function PageTitle(titleText As String) As Label
        Return New Label() With {
            .Text = titleText,
            .Dock = DockStyle.Top,
            .Height = 46,
            .Font = New Font("Segoe UI", 16.0F, FontStyle.Bold),
            .ForeColor = Color.Black,
            .TextAlign = ContentAlignment.MiddleLeft
        }
    End Function

    Private Sub ShowStoreError(ex As Exception)
        Dim message As String
        Dim sqlEx As MySqlException = TryCast(ex, MySqlException)
        If sqlEx IsNot Nothing Then
            message = StoreDatabaseHelper.DescribeError(sqlEx)
        Else
            message = "Something went wrong." & vbCrLf & vbCrLf &
                      "If the message mentions MySql.Data, install the MySql.Data NuGet package in this project." & vbCrLf & vbCrLf &
                      "Details: " & ex.Message
        End If
        MessageBox.Show(message, "CampusCart", MessageBoxButtons.OK, MessageBoxIcon.Error)
    End Sub

    Private Sub ShowPage(page As Panel)
        For Each p As Panel In pages
            p.Visible = (p Is page)
        Next
        page.BringToFront()

        If page Is cartPage Then RefreshCartView()
        If page Is checkoutPage Then RefreshCheckoutView()
        If page Is historyPage AndAlso historyReload IsNot Nothing Then historyReload()
        If page Is adminPage Then LoadAdminData()
    End Sub

    Private Sub GoToCatalog()
        ApplyFilters()
        ShowPage(catalogPage)
    End Sub

    ' =====================================================================
    '  HEADER AND NAVIGATION
    ' =====================================================================
    Private Sub BuildHeader()
        Dim header As New Panel() With {.Dock = DockStyle.Top, .Height = 76, .BackColor = darkBar}

        Dim table As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 3, .RowCount = 1}
        table.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 380))
        table.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100))
        table.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 170))

        ' brand
        Dim brand As New Panel() With {.Dock = DockStyle.Fill}
        brand.Controls.Add(New Label() With {
            .Text = "CampusCart", .AutoSize = True, .Location = New Point(20, 8),
            .Font = New Font("Segoe UI", 20.0F, FontStyle.Bold), .ForeColor = Color.White
        })
        brand.Controls.Add(New Label() With {
            .Text = "Everything Students Need, All in One Place.", .AutoSize = True, .Location = New Point(23, 48),
            .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.FromArgb(200, 190, 255)
        })
        table.Controls.Add(brand, 0, 0)

        ' search
        Dim searchFlow As New FlowLayoutPanel() With {
            .Dock = DockStyle.Fill, .WrapContents = False, .Padding = New Padding(0, 22, 0, 0)
        }
        searchBox = New TextBox() With {.Width = 320, .Font = New Font("Segoe UI", 11.0F), .Margin = New Padding(0, 0, 8, 0)}
        AddHandler searchBox.KeyDown, Sub(s, ev)
                                          If ev.KeyCode = Keys.Enter Then
                                              ev.SuppressKeyPress = True
                                              GoToCatalog()
                                          End If
                                      End Sub
        searchFlow.Controls.Add(searchBox)
        Dim searchButton As Button = MakeButton("Search", Sub(s, ev) GoToCatalog(), False, 90, 30)
        searchButton.Margin = New Padding(0, 0, 0, 0)
        searchFlow.Controls.Add(searchButton)
        table.Controls.Add(searchFlow, 1, 0)

        ' cart
        cartButton = New Button() With {
            .Text = "Cart (0)", .Dock = DockStyle.Fill, .Margin = New Padding(10, 16, 20, 16),
            .FlatStyle = FlatStyle.Flat, .Cursor = Cursors.Hand, .UseVisualStyleBackColor = False,
            .BackColor = accent, .ForeColor = Color.White, .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold)
        }
        cartButton.FlatAppearance.BorderSize = 0
        AddHandler cartButton.Click, Sub(s, ev) ShowPage(cartPage)
        table.Controls.Add(cartButton, 2, 0)

        header.Controls.Add(table)
        Me.Controls.Add(header)
    End Sub

    Private Sub BuildNavStrip()
        Dim strip As New Panel() With {.Dock = DockStyle.Top, .Height = 46, .BackColor = Color.White}

        categoryFlow = New FlowLayoutPanel() With {.Dock = DockStyle.Fill, .WrapContents = False, .Padding = New Padding(16, 8, 0, 0)}

        Dim rightFlow As New FlowLayoutPanel() With {
            .Dock = DockStyle.Right, .AutoSize = True, .WrapContents = False, .Padding = New Padding(0, 8, 12, 0)
        }
        rightFlow.Controls.Add(MakeNavLink("My Orders", Sub(s, ev) ShowPage(historyPage)))
        rightFlow.Controls.Add(MakeNavLink("Store Management", Sub(s, ev) ShowPage(adminPage)))

        Dim border As New Panel() With {.Dock = DockStyle.Bottom, .Height = 1, .BackColor = Color.FromArgb(230, 230, 230)}

        strip.Controls.Add(categoryFlow)
        strip.Controls.Add(rightFlow)
        strip.Controls.Add(border)
        Me.Controls.Add(strip)
    End Sub

    Private Function MakeNavLink(caption As String, clickHandler As EventHandler) As Button
        Dim btn As New Button() With {
            .Text = caption, .AutoSize = True, .FlatStyle = FlatStyle.Flat, .Cursor = Cursors.Hand,
            .UseVisualStyleBackColor = False, .BackColor = Color.White, .ForeColor = accentText,
            .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .Margin = New Padding(0, 0, 4, 0),
            .Padding = New Padding(8, 2, 8, 2)
        }
        btn.FlatAppearance.BorderSize = 0
        AddHandler btn.Click, clickHandler
        Return btn
    End Function

    ' One button per category (read from the database), plus "All".
    Private Sub BuildCategoryChips(categories As List(Of String))
        categoryFlow.SuspendLayout()
        categoryFlow.Controls.Clear()
        Dim names As New List(Of String)
        names.Add("")
        names.AddRange(categories)

        For Each categoryName As String In names
            Dim captured As String = categoryName
            Dim chip As New Button() With {
                .Text = If(captured = "", "All", captured), .AutoSize = True, .FlatStyle = FlatStyle.Flat,
                .Cursor = Cursors.Hand, .UseVisualStyleBackColor = False, .Font = New Font("Segoe UI", 9.0F),
                .Margin = New Padding(0, 0, 8, 0), .Padding = New Padding(8, 1, 8, 1), .Tag = captured
            }
            chip.FlatAppearance.BorderColor = Color.FromArgb(220, 220, 225)
            AddHandler chip.Click, Sub(s, ev)
                                       activeCategory = captured
                                       StyleCategoryChips()
                                       GoToCatalog()
                                   End Sub
            categoryFlow.Controls.Add(chip)
        Next
        StyleCategoryChips()
        categoryFlow.ResumeLayout()
    End Sub

    Private Sub StyleCategoryChips()
        For Each ctl As Control In categoryFlow.Controls
            Dim chip As Button = TryCast(ctl, Button)
            If chip Is Nothing Then Continue For
            Dim isActive As Boolean = (Convert.ToString(chip.Tag) = activeCategory)
            chip.BackColor = If(isActive, accent, Color.FromArgb(244, 244, 247))
            chip.ForeColor = If(isActive, Color.White, Color.FromArgb(40, 40, 45))
        Next
    End Sub

    Private Sub UpdateCartButton()
        cartButton.Text = "Cart (" & CartItemCount.ToString() & ")"
    End Sub

    ' =====================================================================
    '  PAGES (construction)
    ' =====================================================================
    Private Sub BuildPages()
        pageHost = New Panel() With {.Dock = DockStyle.Fill, .BackColor = pageColor}
        Me.Controls.Add(pageHost)

        catalogPage = NewPage()
        cartPage = NewPage()
        checkoutPage = NewPage()
        confirmPage = NewPage()
        historyPage = NewPage()
        adminPage = NewPage()

        BuildCatalogPage()
        BuildCartPage()
        BuildCheckoutPage()
        BuildConfirmPage()
        BuildHistoryPage()
        BuildAdminPage()
    End Sub

    ' =====================================================================
    '  CATALOG
    ' =====================================================================
    Private Sub BuildCatalogPage()
        catalogInfo = New Label() With {
            .Dock = DockStyle.Top, .Height = 36, .Padding = New Padding(22, 0, 0, 0),
            .TextAlign = ContentAlignment.MiddleLeft, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray
        }
        productFlow = New FlowLayoutPanel() With {
            .Dock = DockStyle.Fill, .AutoScroll = True, .WrapContents = True,
            .FlowDirection = FlowDirection.LeftToRight, .Padding = New Padding(16, 4, 8, 16)
        }
        catalogPage.Controls.Add(productFlow)
        catalogPage.Controls.Add(catalogInfo)
    End Sub

    ' First load: categories and products from the database.
    Private Sub LoadCatalog()
        Try
            BuildCategoryChips(StoreDatabaseHelper.GetCategories())
        Catch ex As Exception
            ShowStoreError(ex)
            catalogInfo.Text = "The store could not reach the database. Press Search to try again."
            Return
        End Try
        ApplyFilters()
    End Sub

    Private Sub ApplyFilters()
        Try
            products = StoreDatabaseHelper.GetProducts(searchBox.Text.Trim(), activeCategory, False)
            RenderProducts()
        Catch ex As Exception
            ShowStoreError(ex)
            catalogInfo.Text = "Products could not be loaded. Check the database, then press Search to try again."
        End Try
    End Sub

    Private Sub RenderProducts()
        productFlow.SuspendLayout()
        For Each oldCard As Control In productFlow.Controls.Cast(Of Control).ToList()
            productFlow.Controls.Remove(oldCard)
            oldCard.Dispose()
        Next

        For Each p As StoreProduct In products
            productFlow.Controls.Add(MakeProductCard(p))
        Next
        productFlow.ResumeLayout()

        Dim categoryText As String = If(activeCategory = "", "all categories", activeCategory)
        Dim term As String = searchBox.Text.Trim()
        catalogInfo.ForeColor = Color.Gray
        catalogInfo.Text = products.Count.ToString() & " product(s) in " & categoryText &
                           If(term <> "", "   |   search: """ & term & """", "")
        If products.Count = 0 Then catalogInfo.Text &= "   |   Nothing found. Try another search or category."
    End Sub

    Private Function MakeProductCard(p As StoreProduct) As Panel
        Dim card As New Panel() With {
            .Size = New Size(236, 352), .BackColor = Color.White, .BorderStyle = BorderStyle.FixedSingle,
            .Margin = New Padding(8)
        }

        card.Controls.Add(New PictureBox() With {
            .Image = GetProductImage(p), .SizeMode = PictureBoxSizeMode.Zoom, .BackColor = Color.FromArgb(244, 244, 247),
            .Location = New Point(10, 10), .Size = New Size(214, 150)
        })
        card.Controls.Add(New Label() With {
            .Text = p.Category.ToUpperInvariant(), .Location = New Point(10, 166), .Size = New Size(214, 16),
            .Font = New Font("Segoe UI", 7.5F, FontStyle.Bold), .ForeColor = accentText, .UseMnemonic = False
        })
        card.Controls.Add(New Label() With {
            .Text = p.Name, .Location = New Point(10, 184), .Size = New Size(214, 38), .AutoEllipsis = True,
            .Font = New Font("Segoe UI", 10.0F, FontStyle.Bold), .ForeColor = Color.Black, .UseMnemonic = False
        })
        card.Controls.Add(New Label() With {
            .Text = Shorten(p.Description, 90), .Location = New Point(10, 224), .Size = New Size(214, 44),
            .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.FromArgb(100, 100, 110), .UseMnemonic = False
        })
        card.Controls.Add(New Label() With {
            .Text = Money(p.Price), .Location = New Point(10, 272), .Size = New Size(110, 26),
            .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold), .ForeColor = accentText, .UseMnemonic = False
        })

        Dim stockText As String
        Dim stockColor As Color
        If p.StockQuantity <= 0 Then
            stockText = "Out of stock"
            stockColor = Color.FromArgb(190, 50, 50)
        ElseIf p.StockQuantity <= 5 Then
            stockText = "Only " & p.StockQuantity.ToString() & " left"
            stockColor = Color.FromArgb(200, 120, 20)
        Else
            stockText = "In stock: " & p.StockQuantity.ToString()
            stockColor = Color.FromArgb(40, 140, 80)
        End If
        card.Controls.Add(New Label() With {
            .Text = stockText, .Location = New Point(120, 276), .Size = New Size(104, 20), .TextAlign = ContentAlignment.MiddleRight,
            .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = stockColor
        })

        Dim captured As StoreProduct = p
        Dim detailsBtn As Button = MakeButton("Details", Sub(s, ev) ShowProductDetails(captured), False, 100, 32)
        detailsBtn.Location = New Point(10, 308)
        detailsBtn.Margin = New Padding(0)
        card.Controls.Add(detailsBtn)

        Dim addBtn As Button = MakeButton(If(p.StockQuantity <= 0, "Sold out", "Add to Cart"), Sub(s, ev) AddToCart(captured, 1), True, 106, 32)
        addBtn.Location = New Point(118, 308)
        addBtn.Margin = New Padding(0)
        addBtn.Enabled = (p.StockQuantity > 0)
        card.Controls.Add(addBtn)

        Return card
    End Function

    Private Shared Function Shorten(text As String, maxLength As Integer) As String
        If text Is Nothing Then Return ""
        If text.Length <= maxLength Then Return text
        Return text.Substring(0, maxLength - 3).TrimEnd() & "..."
    End Function

    ' ----- product images -----
    Private Function GetProductImage(p As StoreProduct) As Image
        Dim fileKey As String = "f:" & p.ImageFile
        Dim placeholderKey As String = "p:" & p.Id.ToString()
        If imageCache.ContainsKey(fileKey) Then Return imageCache(fileKey)
        If imageCache.ContainsKey(placeholderKey) Then Return imageCache(placeholderKey)

        Try
            If Not String.IsNullOrWhiteSpace(p.ImageFile) Then
                ' GetFileName: only a file NAME is accepted, never a path.
                Dim path As String = IO.Path.Combine(Application.StartupPath, "Assets", "StoreProducts", IO.Path.GetFileName(p.ImageFile))
                If IO.File.Exists(path) Then
                    Using ms As New IO.MemoryStream(IO.File.ReadAllBytes(path))
                        Using temp As Image = Image.FromStream(ms)
                            Dim img As New Bitmap(temp)       ' independent copy: the file is not kept open
                            imageCache(fileKey) = img
                            Return img
                        End Using
                    End Using
                End If
            End If
        Catch
            ' unreadable image file -> fall through to the placeholder
        End Try

        Dim placeholder As Image = MakePlaceholder(p)
        imageCache(placeholderKey) = placeholder
        Return placeholder
    End Function

    Private Function MakePlaceholder(p As StoreProduct) As Image
        Dim bmp As New Bitmap(420, 300)
        Using g As Graphics = Graphics.FromImage(bmp)
            g.SmoothingMode = Drawing2D.SmoothingMode.AntiAlias
            g.TextRenderingHint = Drawing.Text.TextRenderingHint.AntiAliasGridFit
            Dim tints() As Color = {Color.FromArgb(230, 224, 255), Color.FromArgb(222, 240, 250),
                                    Color.FromArgb(253, 238, 224), Color.FromArgb(226, 245, 232)}
            g.Clear(tints(Math.Abs(p.Category.Length + p.Name.Length) Mod tints.Length))

            Dim initial As String = If(p.Name.Length > 0, p.Name.Substring(0, 1).ToUpperInvariant(), "?")
            Using bigFont As New Font("Segoe UI", 64.0F, FontStyle.Bold)
                Using brush As New SolidBrush(accent)
                    Dim size As SizeF = g.MeasureString(initial, bigFont)
                    g.DrawString(initial, bigFont, brush, (420 - size.Width) / 2, (300 - size.Height) / 2 - 12)
                End Using
            End Using
            Using smallFont As New Font("Segoe UI", 9.0F)
                Using brush As New SolidBrush(Color.FromArgb(120, 110, 150))
                    g.DrawString("Image not available", smallFont, brush, 150, 262)
                End Using
            End Using
        End Using
        Return bmp
    End Function

    ' ----- product details window -----
    Private Sub ShowProductDetails(p As StoreProduct)
        Using dlg As New Form()
            dlg.Text = p.Name
            dlg.StartPosition = FormStartPosition.CenterParent
            dlg.FormBorderStyle = FormBorderStyle.FixedDialog
            dlg.MaximizeBox = False
            dlg.MinimizeBox = False
            dlg.ShowInTaskbar = False
            dlg.ClientSize = New Size(650, 360)
            dlg.BackColor = Color.White

            dlg.Controls.Add(New PictureBox() With {
                .Image = GetProductImage(p), .SizeMode = PictureBoxSizeMode.Zoom, .BackColor = Color.FromArgb(244, 244, 247),
                .Location = New Point(20, 20), .Size = New Size(270, 270)
            })
            dlg.Controls.Add(New Label() With {
                .Text = p.Category.ToUpperInvariant(), .Location = New Point(312, 20), .AutoSize = True,
                .Font = New Font("Segoe UI", 8.5F, FontStyle.Bold), .ForeColor = accentText
            })
            dlg.Controls.Add(New Label() With {
                .Text = p.Name, .Location = New Point(312, 42), .Size = New Size(320, 54), .UseMnemonic = False,
                .Font = New Font("Segoe UI", 14.0F, FontStyle.Bold), .ForeColor = Color.Black
            })
            dlg.Controls.Add(New Label() With {
                .Text = Money(p.Price), .Location = New Point(312, 98), .AutoSize = True,
                .Font = New Font("Segoe UI", 16.0F, FontStyle.Bold), .ForeColor = accentText
            })
            dlg.Controls.Add(New Label() With {
                .Text = If(p.StockQuantity > 0, "Available stock: " & p.StockQuantity.ToString(), "Out of stock"),
                .Location = New Point(312, 136), .AutoSize = True, .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold),
                .ForeColor = If(p.StockQuantity > 0, Color.FromArgb(40, 140, 80), Color.FromArgb(190, 50, 50))
            })
            dlg.Controls.Add(New Label() With {
                .Text = p.Description, .Location = New Point(312, 166), .Size = New Size(320, 100), .UseMnemonic = False,
                .Font = New Font("Segoe UI", 9.5F), .ForeColor = Color.FromArgb(70, 70, 80)
            })

            dlg.Controls.Add(New Label() With {
                .Text = "Quantity:", .Location = New Point(312, 288), .AutoSize = True, .Font = New Font("Segoe UI", 9.5F)
            })
            Dim qty As New NumericUpDown() With {
                .Location = New Point(384, 284), .Width = 64, .Minimum = 1, .Maximum = Math.Max(1, p.StockQuantity),
                .Value = 1, .Font = New Font("Segoe UI", 10.0F), .Enabled = (p.StockQuantity > 0)
            }
            dlg.Controls.Add(qty)

            Dim addBtn As Button = MakeButton("Add to Cart", Sub(s, ev)
                                                                 AddToCart(p, CInt(qty.Value))
                                                                 dlg.Close()
                                                             End Sub, True, 120, 34)
            addBtn.Location = New Point(462, 282)
            addBtn.Enabled = (p.StockQuantity > 0)
            dlg.Controls.Add(addBtn)

            Dim closeBtn As Button = MakeButton("Close", Sub(s, ev) dlg.Close(), False, 100, 34)
            closeBtn.Location = New Point(532, 322)
            dlg.Controls.Add(closeBtn)

            dlg.ShowDialog(Me)
        End Using
    End Sub

    ' =====================================================================
    '  CART
    ' =====================================================================
    Private Sub AddToCart(p As StoreProduct, quantity As Integer)
        If p.StockQuantity <= 0 Then
            MessageBox.Show(p.Name & " is out of stock.", "CampusCart", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim existing As StoreCartItem = cart.FirstOrDefault(Function(c) c.ProductId = p.Id)
        Dim alreadyInCart As Integer = If(existing IsNot Nothing, existing.Quantity, 0)

        If alreadyInCart + quantity > p.StockQuantity Then
            MessageBox.Show("Only " & p.StockQuantity.ToString() & " of " & p.Name & " in stock." &
                            If(alreadyInCart > 0, vbCrLf & "You already have " & alreadyInCart.ToString() & " in your cart.", ""),
                            "Stock limit", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        If existing IsNot Nothing Then
            existing.Quantity += quantity
            existing.MaxStock = p.StockQuantity
        Else
            cart.Add(New StoreCartItem With {
                .ProductId = p.Id, .ProductName = p.Name, .UnitPrice = p.Price,
                .MaxStock = p.StockQuantity, .Quantity = quantity
            })
        End If

        UpdateCartButton()
        catalogInfo.ForeColor = Color.FromArgb(40, 140, 80)
        catalogInfo.Text = ChrW(10004) & "  Added " & quantity.ToString() & " x " & p.Name & " to your cart."
    End Sub

    Private Sub BuildCartPage()
        cartPage.Padding = New Padding(20)

        cartGrid = MakeGrid()
        AddTextColumn(cartGrid, "product", "Product", 38)
        AddTextColumn(cartGrid, "unit", "Unit Price", 14, DataGridViewContentAlignment.MiddleRight)
        AddTextColumn(cartGrid, "qty", "Quantity", 10, DataGridViewContentAlignment.MiddleCenter)
        AddTextColumn(cartGrid, "total", "Line Total", 14, DataGridViewContentAlignment.MiddleRight)
        AddButtonColumn(cartGrid, "minus", 6)
        AddButtonColumn(cartGrid, "plus", 6)
        AddButtonColumn(cartGrid, "remove", 12)
        cartGrid.RowTemplate.Height = 38
        AddHandler cartGrid.CellContentClick, AddressOf CartGrid_CellContentClick

        Dim bottom As New Panel() With {.Dock = DockStyle.Bottom, .Height = 76}
        Dim leftFlow As New FlowLayoutPanel() With {.Dock = DockStyle.Fill, .WrapContents = False, .Padding = New Padding(0, 16, 0, 0)}
        leftFlow.Controls.Add(MakeButton(ChrW(8592) & "  Continue Shopping", Sub(s, ev) GoToCatalog(), False, 170, 38))
        leftFlow.Controls.Add(MakeButton("Clear Cart", Sub(s, ev) ClearCart(), False, 110, 38))

        cartSummary = New Label() With {
            .Dock = DockStyle.Right, .Width = 380, .TextAlign = ContentAlignment.MiddleRight,
            .Font = New Font("Segoe UI", 11.0F, FontStyle.Bold), .ForeColor = Color.Black, .Padding = New Padding(0, 0, 14, 0)
        }
        proceedButton = MakeButton("Proceed to Checkout  " & ChrW(8594), Sub(s, ev) ShowPage(checkoutPage), True, 200, 42)
        proceedButton.Dock = DockStyle.Right
        proceedButton.Margin = New Padding(0, 14, 0, 14)

        bottom.Controls.Add(leftFlow)
        bottom.Controls.Add(cartSummary)
        bottom.Controls.Add(proceedButton)

        cartPage.Controls.Add(cartGrid)
        cartPage.Controls.Add(bottom)
        cartPage.Controls.Add(PageTitle("Shopping Cart"))
    End Sub

    Private Sub RefreshCartView()
        cartGrid.Rows.Clear()
        For Each item As StoreCartItem In cart
            Dim index As Integer = cartGrid.Rows.Add(item.ProductName, Money(item.UnitPrice), item.Quantity.ToString(),
                                                     Money(item.LineTotal), ChrW(8722), "+", "Remove")
            cartGrid.Rows(index).Tag = item
        Next

        If cart.Count = 0 Then
            cartSummary.Text = "Your cart is empty."
        Else
            Dim subtotal As Decimal = cart.Sum(Function(c) c.LineTotal)
            cartSummary.Text = "Subtotal (" & CartItemCount.ToString() & " item(s)):  " & Money(subtotal)
        End If
        proceedButton.Enabled = (cart.Count > 0)
        UpdateCartButton()
    End Sub

    Private Sub CartGrid_CellContentClick(sender As Object, e As DataGridViewCellEventArgs)
        If e.RowIndex < 0 Then Return
        Dim item As StoreCartItem = TryCast(cartGrid.Rows(e.RowIndex).Tag, StoreCartItem)
        If item Is Nothing Then Return

        Select Case cartGrid.Columns(e.ColumnIndex).Name
            Case "minus"
                item.Quantity -= 1
                If item.Quantity <= 0 Then cart.Remove(item)
            Case "plus"
                If item.Quantity + 1 > item.MaxStock Then
                    MessageBox.Show("Only " & item.MaxStock.ToString() & " of " & item.ProductName & " in stock.",
                                    "Stock limit", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    Return
                End If
                item.Quantity += 1
            Case "remove"
                cart.Remove(item)
            Case Else
                Return
        End Select

        ' refresh after the click has finished (changing the grid inside its own click event can misbehave)
        Me.BeginInvoke(New MethodInvoker(AddressOf RefreshCartView))
    End Sub

    Private Sub ClearCart()
        If cart.Count = 0 Then Return
        If MessageBox.Show("Remove everything from your cart?", "Clear Cart", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then Return
        cart.Clear()
        RefreshCartView()
    End Sub

    ' =====================================================================
    '  CHECKOUT
    ' =====================================================================
    Private Sub BuildCheckoutPage()
        checkoutPage.Padding = New Padding(20)

        Dim layout As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1}
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 52.0F))
        layout.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 48.0F))

        ' ---- left: customer information ----
        Dim formCard As New FlowLayoutPanel() With {
            .Dock = DockStyle.Fill, .FlowDirection = FlowDirection.TopDown, .WrapContents = False,
            .BackColor = Color.White, .BorderStyle = BorderStyle.FixedSingle, .Margin = New Padding(0, 0, 10, 0),
            .Padding = New Padding(20, 16, 20, 16), .AutoScroll = True
        }
        Dim stretch As New List(Of Control)

        formCard.Controls.Add(New Label() With {
            .Text = "Customer Information", .AutoSize = True, .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold), .Margin = New Padding(0, 0, 0, 8)
        })

        nameBox = New TextBox() With {.Font = New Font("Segoe UI", 10.0F), .MaxLength = 120}
        contactBox = New TextBox() With {.Font = New Font("Segoe UI", 10.0F), .MaxLength = 30}
        addressBox = New TextBox() With {.Font = New Font("Segoe UI", 10.0F), .MaxLength = 255, .Multiline = True, .Height = 76}
        paymentCombo = New ComboBox() With {.Font = New Font("Segoe UI", 10.0F), .DropDownStyle = ComboBoxStyle.DropDownList}
        paymentCombo.Items.Add(StoreDatabaseHelper.MethodCod)
        paymentCombo.Items.Add(StoreDatabaseHelper.MethodPickup)
        paymentCombo.SelectedIndex = 0
        AddHandler paymentCombo.SelectedIndexChanged, Sub(s, ev) RefreshCheckoutView()

        AddFormRow(formCard, stretch, "Full name", nameBox)
        AddFormRow(formCard, stretch, "Contact number", contactBox)
        AddFormRow(formCard, stretch, "Delivery address (required for Cash on Delivery)", addressBox)
        AddFormRow(formCard, stretch, "Payment method (simulation only)", paymentCombo)

        Dim note As New Label() With {
            .Text = "This is a demonstration store. No real payment is taken: you pay on delivery or at pickup.",
            .AutoSize = True, .Font = New Font("Segoe UI", 8.5F), .ForeColor = Color.Gray, .Margin = New Padding(0, 10, 0, 0)
        }
        formCard.Controls.Add(note)
        AddHandler formCard.Resize, Sub(s, ev)
                                        Dim w As Integer = Math.Max(120, formCard.ClientSize.Width - formCard.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth)
                                        For Each c As Control In stretch
                                            c.Width = w
                                        Next
                                        note.MaximumSize = New Size(w, 0)
                                    End Sub

        ' ---- right: order summary ----
        Dim summaryCard As New TableLayoutPanel() With {
            .Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 4, .BackColor = Color.White,
            .BorderStyle = BorderStyle.FixedSingle, .Margin = New Padding(10, 0, 0, 0), .Padding = New Padding(16)
        }
        summaryCard.RowStyles.Add(New RowStyle(SizeType.Absolute, 36))
        summaryCard.RowStyles.Add(New RowStyle(SizeType.Percent, 100))
        summaryCard.RowStyles.Add(New RowStyle(SizeType.Absolute, 96))
        summaryCard.RowStyles.Add(New RowStyle(SizeType.Absolute, 56))

        summaryCard.Controls.Add(New Label() With {
            .Text = "Order Summary", .Dock = DockStyle.Fill, .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold), .TextAlign = ContentAlignment.MiddleLeft
        }, 0, 0)

        checkoutList = New ListView() With {
            .Dock = DockStyle.Fill, .View = View.Details, .FullRowSelect = True, .HeaderStyle = ColumnHeaderStyle.Nonclickable,
            .BorderStyle = BorderStyle.FixedSingle, .Font = New Font("Segoe UI", 9.0F), .Margin = New Padding(0, 4, 0, 4)
        }
        checkoutList.Columns.Add("Product", 180)
        checkoutList.Columns.Add("Qty", 40, HorizontalAlignment.Center)
        checkoutList.Columns.Add("Line Total", 90, HorizontalAlignment.Right)
        AddHandler checkoutList.Resize, Sub(s, ev)
                                            If checkoutList.Columns.Count = 3 Then
                                                checkoutList.Columns(0).Width = Math.Max(80, checkoutList.ClientSize.Width - 140)
                                            End If
                                        End Sub
        summaryCard.Controls.Add(checkoutList, 0, 1)

        Dim totals As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 3}
        totals.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
        totals.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
        coSubtotal = New Label() With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleRight, .Font = New Font("Segoe UI", 10.0F)}
        coFee = New Label() With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleRight, .Font = New Font("Segoe UI", 10.0F)}
        coTotal = New Label() With {.Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleRight, .Font = New Font("Segoe UI", 13.0F, FontStyle.Bold), .ForeColor = accentText}
        totals.Controls.Add(New Label() With {.Text = "Subtotal", .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .Font = New Font("Segoe UI", 10.0F)}, 0, 0)
        totals.Controls.Add(coSubtotal, 1, 0)
        totals.Controls.Add(New Label() With {.Text = "Delivery fee", .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .Font = New Font("Segoe UI", 10.0F)}, 0, 1)
        totals.Controls.Add(coFee, 1, 1)
        totals.Controls.Add(New Label() With {.Text = "TOTAL", .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft, .Font = New Font("Segoe UI", 13.0F, FontStyle.Bold)}, 0, 2)
        totals.Controls.Add(coTotal, 1, 2)
        summaryCard.Controls.Add(totals, 0, 2)

        Dim buttonRow As New FlowLayoutPanel() With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.RightToLeft, .WrapContents = False, .Padding = New Padding(0, 8, 0, 0)}
        placeOrderButton = MakeButton("Place Order", AddressOf PlaceOrderButton_Click, True, 150, 40)
        buttonRow.Controls.Add(placeOrderButton)
        buttonRow.Controls.Add(MakeButton(ChrW(8592) & "  Back to Cart", Sub(s, ev) ShowPage(cartPage), False, 130, 40))
        summaryCard.Controls.Add(buttonRow, 0, 3)

        layout.Controls.Add(formCard, 0, 0)
        layout.Controls.Add(summaryCard, 1, 0)
        checkoutPage.Controls.Add(layout)
        checkoutPage.Controls.Add(PageTitle("Checkout"))
    End Sub

    Private Sub AddFormRow(host As FlowLayoutPanel, stretch As List(Of Control), caption As String, field As Control)
        host.Controls.Add(New Label() With {
            .Text = caption, .AutoSize = True, .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold),
            .ForeColor = Color.FromArgb(60, 60, 70), .Margin = New Padding(0, 8, 0, 3)
        })
        field.Margin = New Padding(0)
        field.Width = 320
        host.Controls.Add(field)
        stretch.Add(field)
    End Sub

    Private Sub RefreshCheckoutView()
        checkoutList.Items.Clear()
        For Each item As StoreCartItem In cart
            Dim row As New ListViewItem(item.ProductName)
            row.SubItems.Add(item.Quantity.ToString())
            row.SubItems.Add(Money(item.LineTotal))
            checkoutList.Items.Add(row)
        Next

        ' These numbers are only a preview; the real prices are read from the database when the order is placed.
        Dim subtotal As Decimal = cart.Sum(Function(c) c.LineTotal)
        Dim fee As Decimal = If(cart.Count > 0, StoreDatabaseHelper.DeliveryFeeFor(Convert.ToString(paymentCombo.SelectedItem)), 0D)
        coSubtotal.Text = Money(subtotal)
        coFee.Text = If(fee = 0D, "Free", Money(fee))
        coTotal.Text = Money(subtotal + fee)
        placeOrderButton.Enabled = (cart.Count > 0)
    End Sub

    Private Function ValidateCheckout() As Boolean
        Dim method As String = Convert.ToString(paymentCombo.SelectedItem)

        If nameBox.Text.Trim().Length < 2 Then Return Problem("Please enter your full name.", nameBox)

        Dim contact As String = contactBox.Text.Trim()
        Dim digitCount As Integer = contact.Count(Function(ch) Char.IsDigit(ch))
        Dim badCharacter As Boolean = contact.Any(Function(ch) Not (Char.IsDigit(ch) OrElse " +-()".IndexOf(ch) >= 0))
        If digitCount < 7 OrElse digitCount > 15 OrElse badCharacter Then
            Return Problem("Please enter a valid contact number (7 to 15 digits, for example 0917 123 4567).", contactBox)
        End If

        If method = StoreDatabaseHelper.MethodCod AndAlso addressBox.Text.Trim().Length < 10 Then
            Return Problem("Please enter your complete delivery address (at least 10 characters).", addressBox)
        End If
        Return True
    End Function

    Private Function Problem(message As String, field As Control) As Boolean
        MessageBox.Show(message, "Check your details", MessageBoxButtons.OK, MessageBoxIcon.Warning)
        field.Focus()
        Return False
    End Function

    Private Sub PlaceOrderButton_Click(sender As Object, e As EventArgs)
        If cart.Count = 0 Then
            MessageBox.Show("Your cart is empty.", "CampusCart", MessageBoxButtons.OK, MessageBoxIcon.Information)
            ShowPage(catalogPage)
            Return
        End If
        If Not ValidateCheckout() Then Return

        placeOrderButton.Enabled = False
        Me.Cursor = Cursors.WaitCursor
        Try
            Dim orderId As Long = StoreDatabaseHelper.PlaceOrder(cart.ToList(), nameBox.Text.Trim(), contactBox.Text.Trim(),
                                                                 addressBox.Text.Trim(), Convert.ToString(paymentCombo.SelectedItem))
            ' The order is saved. Empty the cart, then show the saved order.
            cart.Clear()
            UpdateCartButton()
            nameBox.Clear()
            contactBox.Clear()
            addressBox.Clear()

            Dim receipt As StoreReceipt = Nothing
            Try
                receipt = StoreDatabaseHelper.GetReceipt(orderId)
            Catch
                ' the order itself is safe; only the receipt could not be loaded
            End Try

            If receipt IsNot Nothing Then
                ShowConfirmation(receipt)
            Else
                MessageBox.Show("Your order was saved, but the receipt could not be loaded. You can find it under My Orders.",
                                "CampusCart", MessageBoxButtons.OK, MessageBoxIcon.Information)
                ShowPage(historyPage)
            End If
            ApplyFilters()          ' stock numbers changed

        Catch ex As StoreOrderException
            ' nothing was saved
            MessageBox.Show(ex.Message & vbCrLf & vbCrLf & "Your order was not placed. Your cart has been updated to match the current stock.",
                            "Order not placed", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            ReconcileCartWithStock()
            ApplyFilters()
            ShowPage(cartPage)
        Catch ex As MySqlException
            ' nothing was saved (the transaction was rolled back)
            ShowStoreError(ex)
        Catch ex As Exception
            ShowStoreError(ex)
        Finally
            Me.Cursor = Cursors.Default
            placeOrderButton.Enabled = (cart.Count > 0)
        End Try
    End Sub

    ' After a failed order: bring the cart in line with the real stock and prices.
    Private Sub ReconcileCartWithStock()
        Try
            For Each item As StoreCartItem In cart.ToList()
                Dim p As StoreProduct = StoreDatabaseHelper.GetProduct(item.ProductId)
                If p Is Nothing OrElse Not p.IsActive OrElse p.StockQuantity <= 0 Then
                    cart.Remove(item)
                Else
                    item.MaxStock = p.StockQuantity
                    item.UnitPrice = p.Price
                    If item.Quantity > p.StockQuantity Then item.Quantity = p.StockQuantity
                End If
            Next
        Catch
            ' if the database cannot be reached, the next checkout attempt will report it
        End Try
        UpdateCartButton()
    End Sub

    ' =====================================================================
    '  ORDER CONFIRMATION + RECEIPT
    ' =====================================================================
    Private Sub BuildConfirmPage()
        confirmPage.Padding = New Padding(20)

        Dim buttons As New FlowLayoutPanel() With {.Dock = DockStyle.Bottom, .Height = 56, .WrapContents = False, .Padding = New Padding(0, 10, 0, 0)}
        buttons.Controls.Add(MakeButton("Continue Shopping", Sub(s, ev) GoToCatalog(), True, 160, 40))
        buttons.Controls.Add(MakeButton("View My Orders", Sub(s, ev) ShowPage(historyPage), False, 140, 40))

        confirmReceipt = New TextBox() With {
            .Dock = DockStyle.Fill, .Multiline = True, .ReadOnly = True, .ScrollBars = ScrollBars.Vertical,
            .Font = New Font("Consolas", 10.0F), .BackColor = Color.White, .BorderStyle = BorderStyle.FixedSingle
        }
        confirmNumber = New Label() With {
            .Dock = DockStyle.Top, .Height = 34, .Font = New Font("Segoe UI", 12.0F, FontStyle.Bold),
            .ForeColor = accentText, .TextAlign = ContentAlignment.MiddleLeft
        }
        Dim headline As New Label() With {
            .Text = ChrW(10004) & "  Order placed successfully!", .Dock = DockStyle.Top, .Height = 46,
            .Font = New Font("Segoe UI", 16.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(40, 140, 80), .TextAlign = ContentAlignment.MiddleLeft
        }

        confirmPage.Controls.Add(confirmReceipt)
        confirmPage.Controls.Add(buttons)
        confirmPage.Controls.Add(confirmNumber)
        confirmPage.Controls.Add(headline)
    End Sub

    Private Sub ShowConfirmation(receipt As StoreReceipt)
        confirmNumber.Text = "Order number: " & receipt.OrderNumber
        confirmReceipt.Text = BuildReceiptText(receipt)
        confirmReceipt.SelectionStart = 0
        confirmReceipt.SelectionLength = 0
        ShowPage(confirmPage)
    End Sub

    Private Shared Function Fit(text As String, width As Integer) As String
        If text.Length <= width Then Return text.PadRight(width)
        Return text.Substring(0, width - 1) & "~"
    End Function

    Private Shared Function BuildReceiptText(r As StoreReceipt) As String
        Dim rule As String = New String("-"c, 58)
        Dim sb As New System.Text.StringBuilder()
        sb.AppendLine("CAMPUSCART - RECEIPT")
        sb.AppendLine("Everything Students Need, All in One Place.")
        sb.AppendLine(rule)
        sb.AppendLine("Order number : " & r.OrderNumber)
        sb.AppendLine("Date         : " & r.OrderDate.ToString("yyyy-MM-dd HH:mm"))
        sb.AppendLine("Customer     : " & r.CustomerName)
        sb.AppendLine("Contact      : " & r.ContactNumber)
        sb.AppendLine("Deliver to   : " & r.DeliveryAddress)
        sb.AppendLine("Payment      : " & r.PaymentMethod & " (" & r.PaymentStatus & ")")
        sb.AppendLine("Order status : " & r.OrderStatus)
        sb.AppendLine(rule)
        sb.AppendLine(Fit("Item", 28) & "Qty".PadLeft(4) & "Price".PadLeft(13) & "Total".PadLeft(13))
        For Each line As StoreReceiptLine In r.Lines
            sb.AppendLine(Fit(line.ProductName, 28) & line.Quantity.ToString().PadLeft(4) &
                          Money(line.UnitPrice).PadLeft(13) & Money(line.LineTotal).PadLeft(13))
        Next
        sb.AppendLine(rule)
        sb.AppendLine("Subtotal".PadRight(44) & Money(r.Subtotal).PadLeft(14))
        sb.AppendLine("Delivery fee".PadRight(44) & Money(r.DeliveryFee).PadLeft(14))
        sb.AppendLine("TOTAL".PadRight(44) & Money(r.TotalAmount).PadLeft(14))
        sb.AppendLine(rule)
        sb.AppendLine("Demonstration order: no real payment was processed.")
        Return sb.ToString()
    End Function

    Private Sub ShowReceiptWindow(orderId As Long)
        If orderId <= 0 Then
            MessageBox.Show("Select an order first.", "Receipt", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim receipt As StoreReceipt
        Try
            receipt = StoreDatabaseHelper.GetReceipt(orderId)
        Catch ex As Exception
            ShowStoreError(ex)
            Return
        End Try
        If receipt Is Nothing Then
            MessageBox.Show("That order could not be found.", "Receipt", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Using dlg As New Form()
            dlg.Text = "Receipt " & receipt.OrderNumber
            dlg.StartPosition = FormStartPosition.CenterParent
            dlg.ClientSize = New Size(560, 560)
            dlg.MinimizeBox = False
            dlg.ShowInTaskbar = False
            dlg.BackColor = Color.White

            Dim closeRow As New Panel() With {.Dock = DockStyle.Bottom, .Height = 52}
            Dim closeBtn As Button = MakeButton("Close", Sub(s, ev) dlg.Close(), True, 100, 34)
            closeBtn.Location = New Point(448, 9)
            closeBtn.Anchor = AnchorStyles.Top Or AnchorStyles.Right
            closeRow.Controls.Add(closeBtn)

            Dim box As New TextBox() With {
                .Dock = DockStyle.Fill, .Multiline = True, .ReadOnly = True, .ScrollBars = ScrollBars.Vertical,
                .Font = New Font("Consolas", 10.0F), .BackColor = Color.White, .BorderStyle = BorderStyle.None,
                .Text = BuildReceiptText(receipt)
            }
            dlg.Controls.Add(box)
            dlg.Controls.Add(closeRow)
            box.SelectionStart = 0
            box.SelectionLength = 0
            dlg.ShowDialog(Me)
        End Using
    End Sub

    ' =====================================================================
    '  ORDER HISTORY (customer) - the same panel is reused by Store Management
    ' =====================================================================
    Private Sub BuildHistoryPage()
        Dim built As Tuple(Of Panel, Action) = BuildOrdersPanel(False)
        historyPage.Controls.Add(built.Item1)
        historyReload = built.Item2
    End Sub

    Private Function BuildOrdersPanel(isAdmin As Boolean) As Tuple(Of Panel, Action)
        Dim host As New Panel() With {.Dock = DockStyle.Fill, .Padding = New Padding(20), .BackColor = pageColor}

        Dim layout As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 5}
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 50))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 55.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 32))
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 45.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 54))
        host.Controls.Add(layout)

        Dim ordersGrid As DataGridView = MakeGrid()
        Dim itemsGrid As DataGridView = MakeGrid()
        Dim ordersSearch As New TextBox() With {.Width = 240, .Font = New Font("Segoe UI", 10.0F), .Margin = New Padding(0, 6, 8, 0)}
        Dim reload As Action = Nothing

        ' ---- top bar ----
        Dim top As New FlowLayoutPanel() With {.Dock = DockStyle.Fill, .WrapContents = False}
        top.Controls.Add(New Label() With {
            .Text = If(isAdmin, "Customer Orders", "My Orders"), .AutoSize = True, .Margin = New Padding(0, 4, 20, 0),
            .Font = New Font("Segoe UI", 16.0F, FontStyle.Bold)
        })
        top.Controls.Add(New Label() With {
            .Text = "Find (order no., name or contact):", .AutoSize = True, .Margin = New Padding(0, 12, 6, 0),
            .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray
        })
        top.Controls.Add(ordersSearch)
        top.Controls.Add(MakeButton("Search", Sub(s, ev) reload(), True, 90, 32))
        top.Controls.Add(MakeButton("Refresh", Sub(s, ev)
                                                   ordersSearch.Clear()
                                                   reload()
                                               End Sub, False, 90, 32))
        AddHandler ordersSearch.KeyDown, Sub(s, ev)
                                             If ev.KeyCode = Keys.Enter Then
                                                 ev.SuppressKeyPress = True
                                                 reload()
                                             End If
                                         End Sub

        Dim itemsLabel As New Label() With {
            .Text = "Items in the selected order", .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.BottomLeft,
            .Font = New Font("Segoe UI", 9.5F, FontStyle.Bold), .ForeColor = accentText
        }

        ' ---- bottom bar ----
        Dim statusCombo As New ComboBox() With {.DropDownStyle = ComboBoxStyle.DropDownList, .Width = 140, .Font = New Font("Segoe UI", 10.0F), .Margin = New Padding(0, 8, 8, 0)}
        statusCombo.Items.AddRange(New Object() {"Pending", "Processing", "Completed"})
        statusCombo.SelectedIndex = 0

        Dim bottomBar As New FlowLayoutPanel() With {.Dock = DockStyle.Fill, .WrapContents = False, .Padding = New Padding(0, 6, 0, 0)}
        If isAdmin Then
            bottomBar.Controls.Add(New Label() With {.Text = "Set status:", .AutoSize = True, .Margin = New Padding(0, 14, 6, 0), .Font = New Font("Segoe UI", 9.5F)})
            bottomBar.Controls.Add(statusCombo)
            bottomBar.Controls.Add(MakeButton("Update Status", Sub(s, ev)
                                                                   Dim id As Long = SelectedOrderId(ordersGrid)
                                                                   If id <= 0 Then
                                                                       MessageBox.Show("Select an order first.", "Orders", MessageBoxButtons.OK, MessageBoxIcon.Information)
                                                                       Return
                                                                   End If
                                                                   Try
                                                                       StoreDatabaseHelper.UpdateOrderStatus(id, Convert.ToString(statusCombo.SelectedItem))
                                                                       reload()
                                                                   Catch ex As Exception
                                                                       ShowStoreError(ex)
                                                                   End Try
                                                               End Sub, True, 130, 36))
        End If
        bottomBar.Controls.Add(MakeButton("View Receipt", Sub(s, ev) ShowReceiptWindow(SelectedOrderId(ordersGrid)), isAdmin = False, 130, 36))

        layout.Controls.Add(top, 0, 0)
        layout.Controls.Add(ordersGrid, 0, 1)
        layout.Controls.Add(itemsLabel, 0, 2)
        layout.Controls.Add(itemsGrid, 0, 3)
        layout.Controls.Add(bottomBar, 0, 4)

        ' selecting an order shows its items
        AddHandler ordersGrid.SelectionChanged, Sub(s, ev)
                                                    Dim id As Long = SelectedOrderId(ordersGrid)
                                                    If id <= 0 Then
                                                        itemsGrid.DataSource = Nothing
                                                        Return
                                                    End If
                                                    Try
                                                        itemsGrid.DataSource = StoreDatabaseHelper.GetOrderItems(id)
                                                        SetCol(itemsGrid, "product_name", "Product", 50)
                                                        SetCol(itemsGrid, "quantity", "Qty", 10, "", True)
                                                        SetCol(itemsGrid, "unit_price", "Unit Price", 20, Peso & "#,##0.00", True)
                                                        SetCol(itemsGrid, "line_total", "Line Total", 20, Peso & "#,##0.00", True)
                                                    Catch ex As Exception
                                                        itemsGrid.DataSource = Nothing
                                                    End Try
                                                End Sub

        reload = Sub()
                     Try
                         Dim table As DataTable = StoreDatabaseHelper.GetOrders(ordersSearch.Text.Trim())
                         ordersGrid.DataSource = table
                         If ordersGrid.Columns.Contains("id") Then ordersGrid.Columns("id").Visible = False
                         SetCol(ordersGrid, "order_number", "Order Number", 20)
                         SetCol(ordersGrid, "order_date", "Date", 18, "yyyy-MM-dd HH:mm")
                         SetCol(ordersGrid, "customer_name", "Customer", 20)
                         SetCol(ordersGrid, "contact_number", "Contact", 14)
                         SetCol(ordersGrid, "total_amount", "Total", 12, Peso & "#,##0.00", True)
                         SetCol(ordersGrid, "payment_method", "Payment", 20)
                         SetCol(ordersGrid, "order_status", "Status", 12)
                         If table.Rows.Count = 0 Then itemsGrid.DataSource = Nothing
                     Catch ex As Exception
                         ShowStoreError(ex)
                     End Try
                 End Sub

        Return Tuple.Create(host, reload)
    End Function

    Private Shared Function SelectedOrderId(grid As DataGridView) As Long
        If grid.SelectedRows.Count = 0 OrElse Not grid.Columns.Contains("id") Then Return 0L
        Dim value As Object = grid.SelectedRows(0).Cells("id").Value
        If value Is Nothing OrElse IsDBNull(value) Then Return 0L
        Return Convert.ToInt64(value)
    End Function

    ' =====================================================================
    '  STORE MANAGEMENT (administrator) - products and orders
    ' =====================================================================
    Private Sub BuildAdminPage()
        adminPage.Padding = New Padding(20)

        Dim tabs As New TabControl() With {.Dock = DockStyle.Fill, .Font = New Font("Segoe UI", 9.5F)}
        Dim productsTab As New TabPage("Products") With {.BackColor = pageColor, .Padding = New Padding(8)}
        Dim ordersTab As New TabPage("Customer Orders") With {.BackColor = pageColor}

        BuildAdminProductsTab(productsTab)
        Dim built As Tuple(Of Panel, Action) = BuildOrdersPanel(True)
        ordersTab.Controls.Add(built.Item1)
        adminOrdersReload = built.Item2

        AddHandler tabs.SelectedIndexChanged, Sub(s, ev)
                                                  If tabs.SelectedTab Is ordersTab AndAlso adminOrdersReload IsNot Nothing Then adminOrdersReload()
                                              End Sub
        tabs.TabPages.Add(productsTab)
        tabs.TabPages.Add(ordersTab)

        Dim note As New Label() With {
            .Text = "For the store administrator: add products, change prices and stock, activate or deactivate products, and view customer orders.",
            .Dock = DockStyle.Top, .Height = 34, .Font = New Font("Segoe UI", 9.0F), .ForeColor = Color.Gray, .TextAlign = ContentAlignment.MiddleLeft
        }
        adminPage.Controls.Add(tabs)
        adminPage.Controls.Add(note)
        adminPage.Controls.Add(PageTitle("Store Management"))
    End Sub

    Private Sub BuildAdminProductsTab(tab As TabPage)
        Dim layout As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 1, .RowCount = 2}
        layout.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        layout.RowStyles.Add(New RowStyle(SizeType.Absolute, 290))
        tab.Controls.Add(layout)

        adminGrid = MakeGrid()
        AddTextColumn(adminGrid, "name", "Product", 34)
        AddTextColumn(adminGrid, "category", "Category", 18)
        AddTextColumn(adminGrid, "price", "Price", 12, DataGridViewContentAlignment.MiddleRight)
        AddTextColumn(adminGrid, "stock", "Stock", 8, DataGridViewContentAlignment.MiddleCenter)
        AddTextColumn(adminGrid, "active", "Active", 8, DataGridViewContentAlignment.MiddleCenter)
        AddTextColumn(adminGrid, "image", "Image file", 20)
        AddHandler adminGrid.SelectionChanged, AddressOf AdminGrid_SelectionChanged
        layout.Controls.Add(adminGrid, 0, 0)

        ' ---- editor ----
        Dim editor As New TableLayoutPanel() With {
            .Dock = DockStyle.Fill, .ColumnCount = 4, .RowCount = 5, .BackColor = Color.White,
            .BorderStyle = BorderStyle.FixedSingle, .Padding = New Padding(10), .Margin = New Padding(0, 8, 0, 0)
        }
        editor.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 100))
        editor.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
        editor.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 100))
        editor.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 50.0F))
        For i As Integer = 1 To 3
            editor.RowStyles.Add(New RowStyle(SizeType.Absolute, 36))
        Next
        editor.RowStyles.Add(New RowStyle(SizeType.Percent, 100.0F))
        editor.RowStyles.Add(New RowStyle(SizeType.Absolute, 46))

        adName = New TextBox() With {.Dock = DockStyle.Fill, .MaxLength = 100, .Font = New Font("Segoe UI", 10.0F)}
        adCategory = New ComboBox() With {.Dock = DockStyle.Fill, .MaxLength = 50, .Font = New Font("Segoe UI", 10.0F), .DropDownStyle = ComboBoxStyle.DropDown}
        adCategory.Items.AddRange(New Object() {"School Supplies", "Electronics", "Accessories", "Study Essentials"})
        adPrice = New NumericUpDown() With {.Dock = DockStyle.Fill, .DecimalPlaces = 2, .Minimum = 0, .Maximum = 1000000, .Font = New Font("Segoe UI", 10.0F)}
        adStock = New NumericUpDown() With {.Dock = DockStyle.Fill, .Minimum = 0, .Maximum = 1000000, .Font = New Font("Segoe UI", 10.0F)}
        adImage = New TextBox() With {.Dock = DockStyle.Fill, .MaxLength = 100, .Font = New Font("Segoe UI", 10.0F)}
        adActive = New CheckBox() With {.Text = "Active (visible in the store)", .Dock = DockStyle.Fill, .Checked = True, .Font = New Font("Segoe UI", 9.5F)}
        adDescription = New TextBox() With {.Dock = DockStyle.Fill, .Multiline = True, .MaxLength = 500, .Font = New Font("Segoe UI", 10.0F)}

        editor.Controls.Add(EditorLabel("Product name"), 0, 0)
        editor.Controls.Add(adName, 1, 0)
        editor.Controls.Add(EditorLabel("Category"), 2, 0)
        editor.Controls.Add(adCategory, 3, 0)
        editor.Controls.Add(EditorLabel("Price (" & Peso & ")"), 0, 1)
        editor.Controls.Add(adPrice, 1, 1)
        editor.Controls.Add(EditorLabel("Stock quantity"), 2, 1)
        editor.Controls.Add(adStock, 3, 1)
        editor.Controls.Add(EditorLabel("Image file name"), 0, 2)

        Dim imageRow As New TableLayoutPanel() With {.Dock = DockStyle.Fill, .ColumnCount = 2, .RowCount = 1, .Margin = New Padding(0)}
        imageRow.ColumnStyles.Add(New ColumnStyle(SizeType.Percent, 100.0F))
        imageRow.ColumnStyles.Add(New ColumnStyle(SizeType.Absolute, 84))
        imageRow.Controls.Add(adImage, 0, 0)
        Dim browse As Button = MakeButton("Browse...", AddressOf BrowseImage_Click, False, 80, 28)
        browse.Dock = DockStyle.Fill
        browse.Margin = New Padding(4, 0, 0, 0)
        imageRow.Controls.Add(browse, 1, 0)
        editor.Controls.Add(imageRow, 1, 2)
        editor.Controls.Add(adActive, 3, 2)

        editor.Controls.Add(EditorLabel("Description"), 0, 3)
        editor.Controls.Add(adDescription, 1, 3)
        editor.SetColumnSpan(adDescription, 3)

        Dim buttonRow As New FlowLayoutPanel() With {.Dock = DockStyle.Fill, .FlowDirection = FlowDirection.RightToLeft, .WrapContents = False}
        buttonRow.Controls.Add(MakeButton("Save Product", AddressOf SaveProduct_Click, True, 140, 34))
        buttonRow.Controls.Add(MakeButton("New Product", AddressOf NewProduct_Click, False, 130, 34))
        editor.Controls.Add(buttonRow, 0, 4)
        editor.SetColumnSpan(buttonRow, 4)

        layout.Controls.Add(editor, 0, 1)
    End Sub

    Private Function EditorLabel(caption As String) As Label
        Return New Label() With {.Text = caption, .Dock = DockStyle.Fill, .TextAlign = ContentAlignment.MiddleLeft,
                                 .Font = New Font("Segoe UI", 9.0F, FontStyle.Bold), .ForeColor = Color.FromArgb(60, 60, 70)}
    End Function

    Private Sub LoadAdminData(Optional selectProductId As Integer = 0)
        Try
            Dim all As List(Of StoreProduct) = StoreDatabaseHelper.GetProducts("", "", True)
            adminLoading = True
            adminGrid.Rows.Clear()
            For Each p As StoreProduct In all
                Dim index As Integer = adminGrid.Rows.Add(p.Name, p.Category, Money(p.Price), p.StockQuantity.ToString(),
                                                          If(p.IsActive, "Yes", "No"), p.ImageFile)
                adminGrid.Rows(index).Tag = p
                If selectProductId <> 0 AndAlso p.Id = selectProductId Then adminGrid.Rows(index).Selected = True
            Next
            If selectProductId = 0 Then adminGrid.ClearSelection()
            adminLoading = False
        Catch ex As Exception
            adminLoading = False
            ShowStoreError(ex)
        End Try
    End Sub

    Private Sub AdminGrid_SelectionChanged(sender As Object, e As EventArgs)
        If adminLoading OrElse adminGrid.SelectedRows.Count = 0 Then Return
        Dim p As StoreProduct = TryCast(adminGrid.SelectedRows(0).Tag, StoreProduct)
        If p Is Nothing Then Return

        adminId = p.Id
        adName.Text = p.Name
        adCategory.Text = p.Category
        adPrice.Value = Math.Min(adPrice.Maximum, p.Price)
        adStock.Value = Math.Min(adStock.Maximum, p.StockQuantity)
        adImage.Text = p.ImageFile
        adActive.Checked = p.IsActive
        adDescription.Text = p.Description
    End Sub

    Private Sub NewProduct_Click(sender As Object, e As EventArgs)
        adminId = 0
        adminGrid.ClearSelection()
        adName.Clear()
        adCategory.Text = ""
        adPrice.Value = 0
        adStock.Value = 0
        adImage.Clear()
        adActive.Checked = True
        adDescription.Clear()
        adName.Focus()
    End Sub

    Private Sub SaveProduct_Click(sender As Object, e As EventArgs)
        If adName.Text.Trim() = "" Then
            Problem("Please enter the product name.", adName)
            Return
        End If
        If adCategory.Text.Trim() = "" Then
            Problem("Please enter or choose a category.", adCategory)
            Return
        End If
        If adPrice.Value <= 0 Then
            Problem("The price must be greater than zero.", adPrice)
            Return
        End If

        Dim p As New StoreProduct() With {
            .Id = adminId,
            .Name = adName.Text.Trim(),
            .Category = adCategory.Text.Trim(),
            .Description = adDescription.Text.Trim(),
            .Price = adPrice.Value,
            .StockQuantity = CInt(adStock.Value),
            .ImageFile = IO.Path.GetFileName(adImage.Text.Trim()),
            .IsActive = adActive.Checked
        }

        Try
            Dim savedId As Integer = StoreDatabaseHelper.SaveProduct(p)
            adminId = savedId
            imageCache.Clear()                  ' pictures may have changed (old images are simply released)
            LoadAdminData(savedId)
            LoadCatalog()                       ' the customer view shows the change at once
            MessageBox.Show("Product saved.", "Store Management", MessageBoxButtons.OK, MessageBoxIcon.Information)
        Catch ex As Exception
            ShowStoreError(ex)
        End Try
    End Sub

    ' Copies a chosen picture into Assets\StoreProducts (next to the program) and stores only its file name.
    Private Sub BrowseImage_Click(sender As Object, e As EventArgs)
        Using dlg As New OpenFileDialog()
            dlg.Title = "Choose a product image"
            dlg.Filter = "Images (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg"
            If dlg.ShowDialog(Me) <> DialogResult.OK Then Return

            Try
                Dim folder As String = IO.Path.Combine(Application.StartupPath, "Assets", "StoreProducts")
                IO.Directory.CreateDirectory(folder)
                Dim fileName As String = IO.Path.GetFileName(dlg.FileName)
                Dim target As String = IO.Path.Combine(folder, fileName)
                If Not String.Equals(IO.Path.GetFullPath(dlg.FileName), IO.Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase) Then
                    IO.File.Copy(dlg.FileName, target, True)
                End If
                adImage.Text = fileName
                MessageBox.Show("The image was copied to:" & vbCrLf & folder & vbCrLf & vbCrLf &
                                "To keep it after rebuilding, also add it to your project's Assets\StoreProducts folder.",
                                "Image added", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show("The image could not be copied." & vbCrLf & ex.Message, "Image", MessageBoxButtons.OK, MessageBoxIcon.Error)
            End Try
        End Using
    End Sub

End Class