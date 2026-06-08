Imports System.ComponentModel
Imports System.Drawing
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient
Imports System.Drawing.Drawing2D

Public Class FormOrders
    Inherits Form

    Private pnlReceipt As Panel
    Private lblReceiptContent As Label ' Dito natin ilalagay ang text ng items

    ' ============================= DATABASE CONNECTION =============================
    Private ReadOnly connStr As String = "server=localhost;port=3306;username=root;password=;database=seanta"

    ' ============================= CONTROLS =============================
    Private lblTitle As Label
    Private lblCategory As Label
    Private cmbCategory As ComboBox
    Private lblProduct As Label
    Private cmbProduct As ComboBox
    Private lblQuantity As Label
    Private txtQuantity As TextBox
    Private btnAddToCart As Button
    Private dgvCart As DataGridView
    Private lblTotalText As Label
    Private lblTotal As Label
    Private btnConfirm As Button
    Private btnRemoveSelected As Button

    Private productPrices As New Dictionary(Of String, Decimal)(StringComparer.InvariantCultureIgnoreCase)

    Public Sub New()
        MyBase.New()
        InitializeOrderComponents()
        LoadCategories()
        LoadProducts()
        SetupCartGrid()
    End Sub

    Private Sub InitializeOrderComponents()
        ' --- Form Styling ---
        Me.Text = "Orders"
        Me.Size = New Size(1100, 800) ' Nilakihan ko konti ang form para mas maluwag
        Me.StartPosition = FormStartPosition.CenterScreen
        Me.BackColor = Color.FromArgb(240, 244, 247)
        Me.Font = New Font("Segoe UI", 10)
        Me.DoubleBuffered = True

        ' --- Top Header Panel ---
        Dim pnlHeader As New Panel With {
            .Dock = DockStyle.Top,
            .Height = 180,
            .BackColor = Color.FromArgb(28, 35, 64),
            .Padding = New Padding(20)
        }

        ' --- Inputs (Category, Product, Qty) ---
        lblCategory = New Label With {.Text = "CATEGORY", .Font = New Font("Segoe UI Bold", 9), .ForeColor = Color.FromArgb(180, 190, 210), .Location = New Point(30, 30), .AutoSize = True}
        cmbCategory = New ComboBox With {.Location = New Point(30, 55), .Size = New Size(300, 35), .Font = New Font("Segoe UI", 12), .DropDownStyle = ComboBoxStyle.DropDownList, .FlatStyle = FlatStyle.Flat}
        AddHandler cmbCategory.SelectedIndexChanged, AddressOf CmbCategory_SelectedIndexChanged

        lblProduct = New Label With {.Text = "PRODUCT NAME", .Font = New Font("Segoe UI Bold", 9), .ForeColor = Color.FromArgb(180, 190, 210), .Location = New Point(350, 30), .AutoSize = True}
        cmbProduct = New ComboBox With {.Location = New Point(350, 55), .Size = New Size(400, 35), .Font = New Font("Segoe UI", 12), .DropDownStyle = ComboBoxStyle.DropDownList, .FlatStyle = FlatStyle.Flat}

        lblQuantity = New Label With {.Text = "QTY", .Font = New Font("Segoe UI Bold", 9), .ForeColor = Color.FromArgb(180, 190, 210), .Location = New Point(30, 100), .AutoSize = True}
        txtQuantity = New TextBox With {.Location = New Point(30, 120), .Size = New Size(80, 35), .Font = New Font("Segoe UI Bold", 13), .TextAlign = HorizontalAlignment.Center}

        btnAddToCart = New Button With {.Text = "+ ADD TO ORDER", .Location = New Point(130, 115), .Size = New Size(180, 45), .Font = New Font("Segoe UI Bold", 10), .BackColor = Color.FromArgb(0, 120, 215), .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat, .Cursor = Cursors.Hand}
        btnAddToCart.FlatAppearance.BorderSize = 0
        AddHandler btnAddToCart.Click, AddressOf BtnAddToCart_Click

        ' --- DataGridView (Liliitan ang Width para magkasya ang resibo sa kanan) ---
        dgvCart = New DataGridView With {
            .Location = New Point(30, 200),
            .Size = New Size(650, 400), ' Adjusted width mula 920 -> 650
            .BackgroundColor = Color.White,
            .BorderStyle = BorderStyle.None,
            .RowHeadersVisible = False,
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            .AllowUserToAddRows = False
        }
        dgvCart.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 240, 240)
        dgvCart.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI Bold", 10)
        dgvCart.EnableHeadersVisualStyles = False

        ' --- RECEIPT PANEL (Nasa Kanan ng Grid) ---
        pnlReceipt = New Panel With {
            .Location = New Point(700, 200), ' Inilipat sa kanan ng Grid
            .Size = New Size(350, 400),
            .BackColor = Color.White
        }
        AddHandler pnlReceipt.Paint, AddressOf PnlReceipt_Paint

        lblReceiptContent = New Label With {
            .Location = New Point(20, 110),
            .Size = New Size(310, 260),
            .Font = New Font("Consolas", 9),
            .Text = "No items yet...",
            .ForeColor = Color.FromArgb(28, 35, 64)
        }
        pnlReceipt.Controls.Add(lblReceiptContent)

        ' --- Bottom Action Panel ---
        Dim pnlFooter As New Panel With {
            .Dock = DockStyle.Bottom,
            .Height = 140,
            .BackColor = Color.White,
            .Padding = New Padding(20)
        }

        btnRemoveSelected = New Button With {.Text = "REMOVE ITEM", .Location = New Point(30, 50), .Size = New Size(140, 40), .Font = New Font("Segoe UI Bold", 9), .BackColor = Color.FromArgb(255, 235, 235), .ForeColor = Color.FromArgb(231, 76, 60), .FlatStyle = FlatStyle.Flat}
        AddHandler btnRemoveSelected.Click, AddressOf BtnRemoveSelected_Click

        ' Total Section (Sa loob dapat ng pnlFooter)
        lblTotalText = New Label With {.Text = "Total Amount Due", .Font = New Font("Segoe UI", 10), .ForeColor = Color.DimGray, .Location = New Point(450, 30), .AutoSize = True}
        lblTotal = New Label With {.Text = "0.00", .Font = New Font("Segoe UI Bold", 32), .ForeColor = Color.FromArgb(44, 62, 80), .Location = New Point(450, 50), .AutoSize = True}

        btnConfirm = New Button With {.Text = "CONFIRM ORDER", .Location = New Point(750, 35), .Size = New Size(200, 70), .Font = New Font("Segoe UI Bold", 12), .BackColor = Color.FromArgb(39, 174, 96), .ForeColor = Color.White, .FlatStyle = FlatStyle.Flat}
        AddHandler btnConfirm.Click, AddressOf BtnConfirm_Click

        ' --- Add all to form ---
        pnlHeader.Controls.AddRange({lblCategory, cmbCategory, lblProduct, cmbProduct, lblQuantity, txtQuantity, btnAddToCart})
        pnlFooter.Controls.AddRange({btnRemoveSelected, lblTotalText, lblTotal, btnConfirm})

        Me.Controls.Add(dgvCart)
        Me.Controls.Add(pnlReceipt)
        Me.Controls.Add(pnlHeader)
        Me.Controls.Add(pnlFooter)
    End Sub
    Private Sub PnlReceipt_Paint(sender As Object, e As PaintEventArgs)
        Dim g As Graphics = e.Graphics
        Dim pen As New Pen(Color.FromArgb(28, 35, 64), 2)
        pen.DashStyle = DashStyle.Dash

        ' 1. Draw Title "SeanTA"
        Dim titleFont As New Font("Showcard Gothic", 18, FontStyle.Regular)
        g.DrawString("SeanTA", titleFont, Brushes.Black, New Point(100, 20))
        g.DrawString("@seanTA", New Font("Segoe UI", 8), Brushes.Gray, New Point(130, 50))

        ' 2. Dashed Line (Top)
        g.DrawLine(pen, 10, 70, 310, 70)

        ' 3. Date & Time na lang ang ititira natin (Tinanggal na ang No. line dito)
        g.DrawString(DateTime.Now.ToString("yyyy-MM-dd (ddd) HH:mm"), New Font("Consolas", 9), Brushes.Black, New Point(20, 85))

        ' 4. Dashed Line (Bottom - Before Total)
        g.DrawLine(pen, 10, 380, 310, 380)

        ' 5. Bottom Message
        g.DrawString("Thank you for shopping!", New Font("Segoe UI", 8, FontStyle.Italic), Brushes.Gray, New Point(90, 420))
    End Sub

    ' ============================= LOAD CATEGORIES =============================
    Private Sub LoadCategories()
        Dim categories As New List(Of String) From {
            "All", "Beverages", "Snacks", "Dairy Products", "Canned Foods",
            "Instant Noodles", "Condiments", "School Supplies",
            "Grains and Rice", "Meat and Poultry", "Home Supplies"
        }
        cmbCategory.Items.Clear()
        cmbCategory.Items.AddRange(categories.ToArray())
        cmbCategory.SelectedIndex = 0
    End Sub

    ' ============================= LOAD PRODUCTS =============================
    Private Sub LoadProducts(Optional category As String = "")
        cmbProduct.Items.Clear()
        productPrices.Clear()

        Using conn As New MySqlConnection(connStr)
            Try
                conn.Open()

                ' Siguraduhin na may space sa dulo ng bawat string line
                Dim query As String = "SELECT PRODUCTNAME, PRICE FROM tbl_product WHERE EXPDATE> CURDATE()"

                ' Kung may category, gagamit tayo ng "AND" dahil may "WHERE" na sa taas
                If Not String.IsNullOrEmpty(category) AndAlso category <> "All" Then
                    query &= " AND CATEGORY = @category"
                End If

                query &= " ORDER BY PRODUCTNAME"

                Using cmd As New MySqlCommand(query, conn)
                    If Not String.IsNullOrEmpty(category) AndAlso category <> "All" Then
                        cmd.Parameters.AddWithValue("@category", category)
                    End If

                    Using rdr As MySqlDataReader = cmd.ExecuteReader()
                        While rdr.Read()
                            Dim name As String = rdr("PRODUCTNAME").ToString()
                            Dim price As Decimal = Convert.ToDecimal(rdr("PRICE"))
                            cmbProduct.Items.Add(name)
                            productPrices(name) = price
                        End While
                    End Using
                End Using
            Catch ex As Exception
                MessageBox.Show("Failed to load products: " & ex.Message)
            End Try
        End Using

        If cmbProduct.Items.Count > 0 Then cmbProduct.SelectedIndex = 0
    End Sub

    ' ============================= EVENT HANDLERS =============================
    Private Sub CmbCategory_SelectedIndexChanged(sender As Object, e As EventArgs)
        LoadProducts(cmbCategory.SelectedItem?.ToString())
    End Sub

    Private Sub BtnAddToCart_Click(sender As Object, e As EventArgs)
        If cmbProduct.SelectedIndex = -1 Then
            MessageBox.Show("Please select a product.")
            Return
        End If

        Dim product = cmbProduct.Text
        Dim qty As Integer

        ' 1. Quantity lang ang i-parse
        If Not Integer.TryParse(txtQuantity.Text, qty) OrElse qty <= 0 Then
            MessageBox.Show("Invalid quantity.")
            Return
        End If

        ' 2. Kunin ang presyo
        Dim price As Decimal = If(productPrices.ContainsKey(product), productPrices(product), 0D)

        ' 3. Baguhin ang computation: Qty * Price na lang
        Dim subtotal As Decimal = qty * price

        If dgvCart.Columns.Count = 0 Then SetupCartGrid()

        Dim rowIndex = dgvCart.Rows.Add()
        Dim row = dgvCart.Rows(rowIndex)
        row.Cells("colNo").Value = dgvCart.Rows.Count
        row.Cells("colProduct").Value = product
        row.Cells("colQuantity").Value = qty
        row.Cells("colUnitPrice").Value = price.ToString("N2")
        row.Cells("colSubtotal").Value = subtotal.ToString("N2")

        UpdateTotal()
    End Sub
    Private Sub BtnRemoveSelected_Click(sender As Object, e As EventArgs)
        If dgvCart.SelectedRows.Count = 0 Then
            MessageBox.Show("Select a row to remove.")
            Return
        End If

        For Each r As DataGridViewRow In dgvCart.SelectedRows
            If Not r.IsNewRow Then dgvCart.Rows.Remove(r)
        Next

        Dim i As Integer = 1
        For Each r As DataGridViewRow In dgvCart.Rows
            r.Cells("colNo").Value = i
            i += 1
        Next

        UpdateTotal()
    End Sub

    Private Sub DgvCart_KeyDown(sender As Object, e As KeyEventArgs)
        If e.KeyCode = Keys.Delete Then
            BtnRemoveSelected_Click(sender, EventArgs.Empty)
            e.Handled = True
        End If
    End Sub

    ' ============================= CONFIRM ORDER =============================
    Private Sub BtnConfirm_Click(sender As Object, e As EventArgs)
        ' 1. Check kung may laman ang cart
        If dgvCart.Rows.Count = 0 Then
            MessageBox.Show("Cart is empty!", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        ' Listahan para pansamantalang itago ang data mula sa grid
        Dim items As New List(Of (ProductName As String, Units As Integer, UnitPrice As Decimal, Subtotal As Decimal))()
        Dim grandTotal As Decimal = 0D

        ' 2. Kunin ang data mula sa dgvCart
        For Each r As DataGridViewRow In dgvCart.Rows
            If r.IsNewRow Then Continue For

            Dim prod As String = Convert.ToString(r.Cells("colProduct").Value)
            Dim qty As Integer = 0
            Integer.TryParse(Convert.ToString(r.Cells("colQuantity").Value), qty)

            Dim unitPrice As Decimal = 0
            Decimal.TryParse(Convert.ToString(r.Cells("colUnitPrice").Value), unitPrice)
            Dim subtotal As Decimal = 0
            Decimal.TryParse(Convert.ToString(r.Cells("colSubtotal").Value), subtotal)

            items.Add((prod, qty, unitPrice, subtotal))
            grandTotal += subtotal
        Next

        ' Confirm sa user bago i-process
        If MessageBox.Show("Confirm order. Total: ₱ " & grandTotal.ToString("N2"), "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
            Return
        End If

        ' 3. Simulan ang Database Transaction
        Using conn As New MySqlConnection(connStr)
            conn.Open()
            Using tr = conn.BeginTransaction()
                Try
                    ' A. INSERT SA ORDERS TABLE (HEADER)
                    Dim orderId As Integer
                    Using cmdOrder As New MySqlCommand("INSERT INTO orders (order_date, total_amount) VALUES (NOW(), @total)", conn, tr)
                        cmdOrder.Parameters.AddWithValue("@total", grandTotal)
                        cmdOrder.ExecuteNonQuery()
                        orderId = Convert.ToInt32(cmdOrder.LastInsertedId)
                    End Using

                    Dim categoryTotals As New Dictionary(Of String, Decimal)(StringComparer.InvariantCultureIgnoreCase)

                    ' B. LOOP SA BAWAT ITEM PARA SA INVENTORY AT FINANCIAL TRACKER
                    For Each it In items
                        ' Kunin ang stock at category ng produkto
                        Using cmdProd As New MySqlCommand("SELECT ID, STOCK, CATEGORY FROM tbl_product WHERE PRODUCTNAME = @pname LIMIT 1 FOR UPDATE", conn, tr)
                            cmdProd.Parameters.AddWithValue("@pname", it.ProductName)
                            Using rdr = cmdProd.ExecuteReader()
                                If Not rdr.Read() Then
                                    rdr.Close()
                                    Throw New Exception("Product not found: " & it.ProductName)
                                End If

                                Dim pid As Integer = Convert.ToInt32(rdr("ID"))
                                Dim stockAvailable As Integer = Convert.ToInt32(rdr("STOCK"))
                                Dim category As String = rdr("CATEGORY").ToString()
                                rdr.Close()

                                ' Check kung sapat ang stock
                                If it.Units > stockAvailable Then
                                    Throw New Exception($"Insufficient stock for {it.ProductName}. Available: {stockAvailable}, Requested: {it.Units}")
                                End If

                                ' --- 1. UPDATE STOCK ---
                                Using cmdUpd As New MySqlCommand("UPDATE tbl_product SET STOCK = STOCK - @qty WHERE ID = @id", conn, tr)
                                    cmdUpd.Parameters.AddWithValue("@qty", it.Units)
                                    cmdUpd.Parameters.AddWithValue("@id", pid)
                                    cmdUpd.ExecuteNonQuery()
                                End Using

                                ' --- 2. INSERT SA ORDER_ITEMS ---
                                Using cmdItem As New MySqlCommand("INSERT INTO order_items (order_id, product_id, quantity, unit_price, subtotal) VALUES (@oid, @pid, @qty, @unit, @sub)", conn, tr)
                                    cmdItem.Parameters.AddWithValue("@oid", orderId)
                                    cmdItem.Parameters.AddWithValue("@pid", pid)
                                    cmdItem.Parameters.AddWithValue("@qty", it.Units)
                                    cmdItem.Parameters.AddWithValue("@unit", it.UnitPrice)
                                    cmdItem.Parameters.AddWithValue("@sub", it.Subtotal)
                                    cmdItem.ExecuteNonQuery()
                                End Using

                                ' --- 3. INSERT SA FINANCIAL TRACKER (KADA ITEM) ---
                                ' Ito ang maglalabas ng: "Sold 3 Coke"
                                Dim incomeDesc As String = "Sold " & it.Units & " " & it.ProductName
                                Using cmdFinance As New MySqlCommand("INSERT INTO financial_tracker(`Date`, Description, Amount, `Type`) VALUES (NOW(), @Desc, @Amt, 'Income')", conn, tr)
                                    cmdFinance.Parameters.AddWithValue("@Desc", incomeDesc)
                                    cmdFinance.Parameters.AddWithValue("@Amt", it.Subtotal)
                                    cmdFinance.ExecuteNonQuery()
                                End Using

                                ' I-save ang category total para sa charts
                                If String.IsNullOrWhiteSpace(category) Then category = "Uncategorized"
                                If Not categoryTotals.ContainsKey(category) Then categoryTotals(category) = 0D
                                categoryTotals(category) += it.Subtotal
                            End Using
                        End Using
                    Next

                    ' C. UPDATE SALES CATEGORY (Para sa Reports)
                    Dim saleDate As Date = Date.Today
                    For Each kvp In categoryTotals
                        Dim cat = kvp.Key
                        Dim amount = kvp.Value
                        Using chk As New MySqlCommand("SELECT id, total_amount FROM sales WHERE DATE(sale_date) = @saledate AND category = @category LIMIT 1 FOR UPDATE", conn, tr)
                            chk.Parameters.AddWithValue("@saledate", saleDate)
                            chk.Parameters.AddWithValue("@category", cat)
                            Using rdrChk As MySqlDataReader = chk.ExecuteReader()
                                If rdrChk.Read() Then
                                    Dim existingId As Integer = Convert.ToInt32(rdrChk("id"))
                                    Dim existingTotal As Decimal = Convert.ToDecimal(rdrChk("total_amount"))
                                    rdrChk.Close()
                                    Using upd As New MySqlCommand("UPDATE sales SET total_amount = @newTotal WHERE id = @id", conn, tr)
                                        upd.Parameters.AddWithValue("@newTotal", existingTotal + amount)
                                        upd.Parameters.AddWithValue("@id", existingId)
                                        upd.ExecuteNonQuery()
                                    End Using
                                Else
                                    rdrChk.Close()
                                    Using ins As New MySqlCommand("INSERT INTO sales (sale_date, total_amount, category) VALUES (@saledate, @total, @category)", conn, tr)
                                        ins.Parameters.AddWithValue("@saledate", saleDate)
                                        ins.Parameters.AddWithValue("@total", amount)
                                        ins.Parameters.AddWithValue("@category", cat)
                                        ins.ExecuteNonQuery()
                                    End Using
                                End If
                            End Using
                        End Using
                    Next

                    ' 4. COMMIT - Kapag walang error, i-save lahat permanently
                    tr.Commit()

                    MessageBox.Show("Order saved, inventory updated, and financial records added.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)
                    dgvCart.Rows.Clear()

                Catch ex As Exception
                    ' 5. ROLLBACK - Kapag may kahit isang error, bawiin lahat ng ginawa
                    tr.Rollback()
                    MessageBox.Show("Error processing transaction: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End Try
            End Using
        End Using
    End Sub

    ' ============================= HELPER METHODS =============================
    Private Sub SetupCartGrid()
        dgvCart.Columns.Clear()
        dgvCart.Columns.Add("colNo", "No")
        dgvCart.Columns.Add("colProduct", "Product")
        dgvCart.Columns.Add("colQuantity", "Qty")
        dgvCart.Columns.Add("colUnitPrice", "Price")
        dgvCart.Columns.Add("colSubtotal", "Subtotal")
    End Sub

    Private Sub UpdateTotal()
        Dim total As Decimal = 0
        Dim receiptText As String = ""

        For Each r As DataGridViewRow In dgvCart.Rows
            If Not r.IsNewRow Then
                Dim prod As String = Convert.ToString(r.Cells("colProduct").Value)
                Dim qty As String = Convert.ToString(r.Cells("colQuantity").Value)
                Dim subtotal As Decimal = Convert.ToDecimal(r.Cells("colSubtotal").Value)

                total += subtotal

                ' Format: Product Name (limit to 15 chars) ... Qty ... Price
                Dim displayName = If(prod.Length > 15, prod.Substring(0, 12) & "...", prod.PadRight(15))
                receiptText &= $"{displayName} {qty}x  P{subtotal:N2}" & vbCrLf
            End If
        Next

        lblTotal.Text = total.ToString("N2")
        lblReceiptContent.Text = receiptText ' Ito ang magpapakita ng items sa papel
    End Sub
End Class
