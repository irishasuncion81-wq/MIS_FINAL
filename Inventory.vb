Imports System.Data.SqlClient
Imports MySql.Data.MySqlClient

Public Class FormInventory
    Dim conn As New MySqlConnection("server=localhost;port=3306;username=root;password=;database=seanta")
    Dim i As Integer

    '============================ LOAD FORM ============================
    Private Sub FormInventory_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        DGV_Load()
        StyleInventoryGrid()
        ColorStatusRows()
        AutoArchiveExpired()
        lblSearch.Visible = True
        txtSearchBox.Visible = True

        ' EXPIRATION DATE CONFIGURATION
        txtExpDate.ShowCheckBox = True
        txtExpDate.Checked = False  ' default: no expiration

        If CurrentUserRole.ToLower() <> "admin" Then
            btnDelete.Visible = False
        End If
    End Sub

    '============================ IMAGE PATH SELECTOR ============================
    Private Sub txtImage_Path_Click(sender As Object, e As EventArgs) Handles txtImage_Path.Click
        Using ofd As New OpenFileDialog()
            ofd.Title = "Select Product Image"
            ofd.Filter = "Image Files|*.jpg;*.jpeg;*.png;*.gif;*.bmp"
            ofd.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)

            If ofd.ShowDialog() = DialogResult.OK Then
                txtImage_Path.Text = ofd.FileName

                ' ✅ Optional: Show image preview beside the textbox (if you have a PictureBox)
                If Me.Controls.ContainsKey("PictureBox1") Then
                    Dim pic As PictureBox = CType(Me.Controls("PictureBox1"), PictureBox)
                    pic.Image = Image.FromFile(ofd.FileName)
                    pic.SizeMode = PictureBoxSizeMode.Zoom
                End If
            End If
        End Using
    End Sub


    '============================ GRID STYLE ============================
    Private Sub StyleInventoryGrid()
        With DataGridView1
            .DefaultCellStyle.Font = New Font("Segoe UI", 15)
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 16, FontStyle.Bold)
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells
            .ColumnHeadersHeight = 45
            .DefaultCellStyle.BackColor = Color.MistyRose
            .DefaultCellStyle.ForeColor = Color.DarkSlateGray
            .ColumnHeadersDefaultCellStyle.BackColor = Color.LightSteelBlue
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.MidnightBlue
            .GridColor = Color.Lavender
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .MultiSelect = False
            .AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(255, 235, 238)
            .DefaultCellStyle.BackColor = Color.White
            .DefaultCellStyle.SelectionBackColor = Color.FromArgb(186, 104, 200)
            .DefaultCellStyle.SelectionForeColor = Color.White
        End With
    End Sub

    '============================ LOAD DATA ============================
    Public Sub DGV_Load()
        ' A. LINISIN MUNA ANG TABLE (Archive muna bago Load)
        AutoArchiveExpired()
        Try
            If conn.State = ConnectionState.Closed Then conn.Open()
            Dim dt As New DataTable

            ' B. LOAD NA NG MALINIS NA DATA
            Dim da As New MySqlDataAdapter("SELECT ID, PRODUCTNAME, STOCK, PRICE, CATEGORY, Brand as BRAND, EXPDATE, STATUS " &
                             "FROM tbl_product WHERE STATUS <> 'Archived' OR STATUS IS NULL", conn)
            da.Fill(dt)

            DataGridView1.DataSource = dt

            ' C. BALIK KULAY (Iwas ube logic)
            DataGridView1.ClearSelection()
            ColorStatusRows()

        Catch ex As Exception
            MessageBox.Show("Failed to load: " & ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub

    '============================ CLEAR ============================
    Public Sub Clear()
        txtProduct_ID.Clear()
        txtProduct_Name.Clear()
        txtStock.Clear()
        txtPrice.Clear()
        txtCategory.Text = ""
        cmbBrand.Text = ""
        txtExpDate.Value = Today
        txtExpDate.Checked = False   ' no expiration by default
        txtImage_Path.Clear()
        txtProduct_ID.ReadOnly = False
        btnSave.Enabled = True
    End Sub


    '============================ SAVE ============================
    Private Sub btnSave_Click(sender As Object, e As EventArgs) Handles btnSave.Click
        SaveRecord()
        DataGridView1.ClearSelection()
    End Sub

    '============================ SAVE ============================
    Private Sub SaveRecord()
        If MsgBox("Are you sure you want to add this product?", vbYesNo + vbQuestion) = vbYes Then
            Try
                ' 1. Logic para sa Brand: Kunin ang value mula sa ComboBox o sa "Others" TextBox
                Dim finalBrand As String = If(cmbBrand.Text = "Others", txtOtherBrand.Text.Trim(), cmbBrand.Text)

                ' Validation check para sa Brand
                If String.IsNullOrEmpty(finalBrand) Then
                    MessageBox.Show("Please select or type a brand first.")
                    Exit Sub
                End If

                conn.Open()

                ' 2. In-update na SQL Query (Idinagdag ang BRAND column)
                Dim cmd As New MySqlCommand("
                INSERT INTO tbl_product (ID, PRODUCTNAME, Brand, STOCK, PRICE, CATEGORY, EXPDATE, STATUS, IMAGE_PATH)
                VALUES (@ID, @PRODUCTNAME, @BRAND, @STOCK, @PRICE, @CATEGORY, @EXPDATE, @STATUS, @IMAGE_PATH)", conn)

                cmd.Parameters.AddWithValue("@ID", txtProduct_ID.Text)
                cmd.Parameters.AddWithValue("@PRODUCTNAME", txtProduct_Name.Text)
                cmd.Parameters.AddWithValue("@BRAND", finalBrand) ' <--- DITO NAIDAGDAG ANG BRAND
                cmd.Parameters.AddWithValue("@STOCK", CInt(txtStock.Text))
                cmd.Parameters.AddWithValue("@PRICE", CDec(txtPrice.Text))
                cmd.Parameters.AddWithValue("@CATEGORY", txtCategory.Text)

                ' EXPDATE handling
                If txtExpDate.Checked Then
                    cmd.Parameters.AddWithValue("@EXPDATE", txtExpDate.Value.Date)
                Else
                    cmd.Parameters.AddWithValue("@EXPDATE", DBNull.Value)
                End If

                cmd.Parameters.AddWithValue("@IMAGE_PATH", txtImage_Path.Text)

                '=== STATUS ===
                Dim status As String
                Dim stockVal As Integer = CInt(txtStock.Text)
                Dim today As Date = Date.Today
                If txtExpDate.Checked AndAlso txtExpDate.Value.Date < today Then
                    status = "Expired"
                ElseIf stockVal = 0 Then
                    status = "Discontinued"
                Else
                    status = "In Stock"
                End If
                cmd.Parameters.AddWithValue("@STATUS", status)

                Dim rowsAffected As Integer = cmd.ExecuteNonQuery()

                '=== FINANCIAL TRACKER ===
                If rowsAffected > 0 Then
                    Dim totalCost As Decimal = CDec(txtPrice.Text) * CInt(txtStock.Text)

                    ' Kasama na rin ang Brand sa description para mas malinaw sa Financial Tracker
                    Dim customDescription As String = "Added " & txtStock.Text & " " & finalBrand & " " & txtProduct_Name.Text & " to the inventory"

                    Dim financeCmd As New MySqlCommand("
                INSERT INTO financial_tracker(`Date`, Description, Amount, `Type`)
                VALUES (@Date, @Desc, @Amt, @Type)", conn)

                    financeCmd.Parameters.AddWithValue("@Date", DateTime.Now)
                    financeCmd.Parameters.AddWithValue("@Desc", customDescription)
                    financeCmd.Parameters.AddWithValue("@Amt", totalCost)
                    financeCmd.Parameters.AddWithValue("@Type", "Expense")
                    financeCmd.ExecuteNonQuery()

                    MessageBox.Show("Product saved and expense recorded: " & vbCrLf & customDescription, "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If

            Catch ex As Exception
                MessageBox.Show("Error saving record: " & ex.Message)
            Finally
                conn.Close()
            End Try

            txtExpDate.Enabled = True
            txtExpDate.Value = DateTime.Now

            Clear()
            DGV_Load()
            StyleInventoryGrid()
            DataGridView1.ClearSelection()
        End If
    End Sub

    '============================ UPDATE ============================
    Private Sub btnUpdate_Click(sender As Object, e As EventArgs) Handles btnUpdate.Click
        UpdateRecord()
        DataGridView1.ClearSelection()
    End Sub

    Private Sub DataGridView1_CellBeginEdit(sender As Object, e As DataGridViewCellCancelEventArgs) Handles DataGridView1.CellBeginEdit
        ' I-check kung ang column na ine-edit ay ang EXPDATE (halimbawa, Column Index 6)
        If DataGridView1.Columns(e.ColumnIndex).Name = "EXPDATE" Then
            Dim rowDate As Date = CDate(DataGridView1.Rows(e.RowIndex).Cells("EXPDATE").Value)

            ' Kung ang date sa row ay nakalipas na, i-cancel ang edit
            If rowDate < Date.Today Then
                MessageBox.Show("Archived/Expired items cannot have their dates modified.")
                e.Cancel = True ' Dito naba-block ang pag-type
            End If
        End If
    End Sub

    Private Sub UpdateRecord()
        If MsgBox("Are you sure you want to update this record?", vbYesNo + vbQuestion) = vbYes Then

            If txtExpDate.Value < Date.Today Then
                MessageBox.Show("This item is already categorized as EXPIRED. " & vbCrLf &
                        "The panel rules strictly prohibit modifying expiration dates of expired goods.",
                        "Security Restriction", MessageBoxButtons.OK, MessageBoxIcon.Stop)

                ' I-reset ang date sa orihinal kung tinangka itong baguhin
                txtExpDate.Value = Date.Today
                Exit Sub ' Hihinto dito ang code, hindi makakarating sa SQL Update
            End If

            Try
                ' 1. Kunin ang tamang Brand value (dropdown o tinype sa textbox)
                Dim finalBrand As String = If(cmbBrand.Text = "Others", txtOtherBrand.Text.Trim(), cmbBrand.Text)

                ' Validation: Siguraduhin na hindi empty ang brand
                If String.IsNullOrEmpty(finalBrand) Then
                    MessageBox.Show("Please select or type a brand first.")
                    Exit Sub
                End If

                conn.Open()

                ' 2. Kunin muna ang lumang stock para malaman ang difference
                Dim currentStock As Integer = 0
                Using getStockCmd As New MySqlCommand("SELECT STOCK FROM tbl_product WHERE ID=@ID", conn)
                    getStockCmd.Parameters.AddWithValue("@ID", txtProduct_ID.Text)
                    Dim result = getStockCmd.ExecuteScalar()
                    If result IsNot Nothing Then currentStock = Convert.ToInt32(result)
                End Using

                Dim newStock As Integer = CInt(txtStock.Text)
                Dim stockChange As Integer = newStock - currentStock

                ' 3. I-update ang tbl_product (Isinama ang BRAND dito)
                Dim sql As String = ""
                If String.IsNullOrWhiteSpace(txtImage_Path.Text) Then
                    ' Idinagdag ang BRAND=@BRAND sa SQL
                    sql = "UPDATE tbl_product SET PRODUCTNAME=@PRODUCTNAME, Brand=@BRAND, STOCK=@STOCK, PRICE=@PRICE, " &
                      "CATEGORY=@CATEGORY, EXPDATE=@EXPDATE, STATUS=@STATUS WHERE ID=@ID"
                Else
                    ' Idinagdag din ang BRAND=@BRAND dito
                    sql = "UPDATE tbl_product SET PRODUCTNAME=@PRODUCTNAME, Brand=@BRAND, STOCK=@STOCK, PRICE=@PRICE, " &
                      "CATEGORY=@CATEGORY, EXPDATE=@EXPDATE, IMAGE_PATH=@IMAGE_PATH, STATUS=@STATUS WHERE ID=@ID"
                End If

                Dim cmd As New MySqlCommand(sql, conn)

                cmd.Parameters.AddWithValue("@ID", txtProduct_ID.Text)
                cmd.Parameters.AddWithValue("@PRODUCTNAME", txtProduct_Name.Text)
                cmd.Parameters.AddWithValue("@BRAND", finalBrand) ' <--- BAGONG PARAMETER PARA SA BRAND
                cmd.Parameters.AddWithValue("@STOCK", newStock)
                cmd.Parameters.AddWithValue("@PRICE", CDec(txtPrice.Text))
                cmd.Parameters.AddWithValue("@CATEGORY", txtCategory.Text)

                ' Image Path handling
                If Not String.IsNullOrWhiteSpace(txtImage_Path.Text) Then
                    cmd.Parameters.AddWithValue("@IMAGE_PATH", txtImage_Path.Text)
                End If

                ' Expiration Date handling
                If txtExpDate.Checked Then
                    cmd.Parameters.AddWithValue("@EXPDATE", txtExpDate.Value.Date)
                Else
                    cmd.Parameters.AddWithValue("@EXPDATE", DBNull.Value)
                End If

                ' Status Logic
                Dim status As String
                If txtExpDate.Checked AndAlso txtExpDate.Value.Date < Date.Today Then
                    status = "Expired"
                ElseIf newStock = 0 Then
                    status = "Out of Stock"
                Else
                    status = "In Stock"
                End If
                cmd.Parameters.AddWithValue("@STATUS", status)

                ' Execute Update
                Dim rowsAffected As Integer = cmd.ExecuteNonQuery()

                If rowsAffected > 0 Then
                    ' 4. Mag-record sa Financial Tracker (Isinama ang Brand sa Description)
                    If stockChange > 0 Then
                        Dim restockCost As Decimal = stockChange * CDec(txtPrice.Text)
                        ' Mas detalyadong description: "Added 5 Bear Brand Milk"
                        Dim restockDesc As String = "Restocked " & stockChange & " " & finalBrand & " " & txtProduct_Name.Text
                        RecordTransaction(restockDesc, restockCost, "Expense")

                    ElseIf stockChange < 0 Then
                        Dim soldQty As Integer = Math.Abs(stockChange)
                        Dim totalIncome As Decimal = soldQty * CDec(txtPrice.Text)
                        Dim saleDesc As String = "Updated/Sold " & soldQty & " " & finalBrand & " " & txtProduct_Name.Text
                        RecordTransaction(saleDesc, totalIncome, "Income")
                    End If

                    MessageBox.Show("Record Updated and Financial Tracker updated!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If

            Catch ex As Exception
                MessageBox.Show("Update Error: " & ex.Message)
            Finally
                conn.Close()
            End Try

            txtExpDate.Enabled = True

            Clear()
            DGV_Load()
            StyleInventoryGrid()
            DataGridView1.ClearSelection()
        End If
    End Sub

    Private Sub RecordTransaction(desc As String, amount As Decimal, type As String)
        Try
            ' Gumamit ng bagong connection instance para hindi mag-conflict sa kasalukuyang nakabukas na connection
            Using c As New MySqlConnection(conn.ConnectionString)
                c.Open()
                Dim q As String = "INSERT INTO financial_tracker (`Date`, Description, Amount, `Type`) VALUES (NOW(), @desc, @amount, @type)"
                Using cmd As New MySqlCommand(q, c)
                    cmd.Parameters.AddWithValue("@desc", desc)
                    cmd.Parameters.AddWithValue("@amount", amount)
                    cmd.Parameters.AddWithValue("@type", type)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            ' Huwag i-stop ang main process, magpakita lang ng error log
            Console.WriteLine("Financial Record Error: " & ex.Message)
        End Try
    End Sub


    '============================ RECORD EXPENSE FUNCTION ============================
    Private Sub RecordExpense(desc As String, amount As Decimal)
        Try
            Dim q As String = "INSERT INTO financial_tracker (`Date`, Description, Amount, `Type`) VALUES (CURDATE(), @desc, @amount, 'Expense')"
            Using c As New MySqlConnection(conn.ConnectionString)
                c.Open()
                Using cmd As New MySqlCommand(q, c)
                    cmd.Parameters.AddWithValue("@desc", desc)
                    cmd.Parameters.AddWithValue("@amount", amount)
                    cmd.ExecuteNonQuery()
                End Using
            End Using
        Catch ex As Exception
            MessageBox.Show("Failed to record expense: " & ex.Message)
        End Try
    End Sub

    '============================ DELETE ============================
    Private Sub btnDelete_Click(sender As Object, e As EventArgs) Handles btnDelete.Click
        If MsgBox("Are you sure you want to delete this record?", vbYesNo + vbQuestion) = vbYes Then
            Try
                conn.Open()
                Dim cmd As New MySqlCommand("DELETE FROM tbl_product WHERE ID=@ID", conn)
                cmd.Parameters.AddWithValue("@ID", txtProduct_ID.Text)
                cmd.ExecuteNonQuery()
                MessageBox.Show("Record Deleted!", "SEANDOG", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Catch ex As Exception
                MessageBox.Show(ex.Message)
            Finally
                conn.Close()
            End Try
            Clear()
            DGV_Load()
            StyleInventoryGrid()
            DataGridView1.ClearSelection()
        End If
    End Sub

    Private Sub DataGridView1_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellClick

        If e.RowIndex >= 0 Then
            Dim row As DataGridViewRow = DataGridView1.Rows(e.RowIndex)

            ' I-check kung NULL o Empty ang EXPDATE
            If IsDBNull(row.Cells("EXPDATE").Value) OrElse row.Cells("EXPDATE").Value.ToString() = "" Then
                ' Kung walang date, enable natin para malagyan mo
                txtExpDate.Enabled = True
                txtExpDate.Value = DateTime.Now ' I-set sa current date bilang starting point
            Else
                ' Kung may date na, i-lock muna natin (View mode)
                txtExpDate.Enabled = False
                txtExpDate.Value = CDate(row.Cells("EXPDATE").Value)
            End If
        End If

        If e.RowIndex >= 0 Then
            Dim row As DataGridViewRow = DataGridView1.Rows(e.RowIndex)

            ' I-load ang basic info
            txtProduct_ID.Text = If(row.Cells("ID").Value IsNot Nothing, row.Cells("ID").Value.ToString(), "")
            txtProduct_Name.Text = If(row.Cells("PRODUCTNAME").Value IsNot Nothing, row.Cells("PRODUCTNAME").Value.ToString(), "")
            txtStock.Text = If(row.Cells("STOCK").Value IsNot Nothing, row.Cells("STOCK").Value.ToString(), "")
            txtPrice.Text = If(row.Cells("PRICE").Value IsNot Nothing, row.Cells("PRICE").Value.ToString(), "")
            txtCategory.Text = If(row.Cells("CATEGORY").Value IsNot Nothing, row.Cells("CATEGORY").Value.ToString(), "")

            ' === BRAND LOGIC START ===
            Dim brandVal As String = If(row.Cells("BRAND").Value IsNot Nothing, row.Cells("BRAND").Value.ToString(), "")

            ' I-check kung ang brand ay nasa listahan ng cmbBrand
            If cmbBrand.Items.Contains(brandVal) Then
                cmbBrand.Text = brandVal
                txtOtherBrand.Visible = False
            Else
                ' Kung wala sa listahan, ibig sabihin ito ay "Others"
                cmbBrand.Text = "Others"
                txtOtherBrand.Visible = True
                txtOtherBrand.Text = brandVal
            End If
            ' === BRAND LOGIC END ===

            ' EXPDATE handling
            Dim expVal = row.Cells("EXPDATE").Value
            If expVal IsNot Nothing AndAlso Not TypeOf expVal Is DBNull Then
                Try
                    txtExpDate.Value = CDate(expVal)
                    txtExpDate.Checked = True
                Catch
                    txtExpDate.Checked = False
                End Try
            Else
                txtExpDate.Checked = False
                txtExpDate.Value = Today
            End If

            txtProduct_ID.ReadOnly = True
            btnSave.Enabled = False
        End If
    End Sub


    '============================ SEARCH ============================
    Private Sub txtSearchBox_TextChanged(sender As Object, e As EventArgs) Handles txtSearchBox.TextChanged
        Try
            Dim dt As New DataTable
            If conn.State = ConnectionState.Closed Then conn.Open() ' Mas safe na check

            ' Idinagdag ang "OR Brand LIKE @search" sa query
            Dim query As String = "SELECT ID, PRODUCTNAME, STOCK, PRICE, CATEGORY, Brand, EXPDATE, STATUS FROM tbl_product " &
                             "WHERE PRODUCTNAME LIKE @search " &
                             "OR CATEGORY LIKE @search " &
                             "OR Brand LIKE @search" ' <--- DITO NAIDAGDAG ANG SEARCH PARA SA BRAND

            Dim cmd As New MySqlCommand(query, conn)
            cmd.Parameters.AddWithValue("@search", "%" & txtSearchBox.Text & "%")

            Dim da As New MySqlDataAdapter(cmd)
            da.Fill(dt)
            DataGridView1.DataSource = dt

            ' Proteksyon sa Columns
            If DataGridView1.Columns.Contains("ID") Then DataGridView1.Columns("ID").ReadOnly = True
            If DataGridView1.Columns.Contains("STATUS") Then DataGridView1.Columns("STATUS").ReadOnly = True

            ColorStatusRows()
        Catch ex As Exception
            MessageBox.Show("Search error: " & ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub

    '============================ COLOR ROWS ============================
    Private Sub ColorStatusRows()
        For Each row As DataGridViewRow In DataGridView1.Rows
            If Not row.IsNewRow AndAlso row.Cells("STATUS").Value IsNot Nothing Then
                Select Case row.Cells("STATUS").Value.ToString()
                    Case "Expired"
                        row.DefaultCellStyle.BackColor = Color.LightGray
                    Case "Discontinued"
                        row.DefaultCellStyle.BackColor = Color.LightSalmon
                    Case "In Stock"
                        row.DefaultCellStyle.BackColor = Color.Honeydew
                End Select
            End If
        Next
    End Sub


    Private Sub txtCategory_SelectedIndexChanged(sender As Object, e As EventArgs) Handles txtCategory.SelectedIndexChanged
        cmbBrand.Items.Clear()
        cmbBrand.Text = ""
        txtOtherBrand.Visible = False

        Select Case txtCategory.Text

            Case "Beverages"
                cmbBrand.Items.AddRange({"Coca-Cola", "PepsiCo", "San Miguel", "C2", "Kopiko", "Zesto", "Nescafe", "Sting", "Nature Spring", "Gatorade", "Mountain Dew", "Redbull", "Wilkins", "Evian", "Arla", "Red Horse", "Alfonso", "Others"})

            Case "Dairy Products"
                cmbBrand.Items.AddRange({"Bear Brand", "Milo", "Birch Tree", "Alaska", "Nido", "Cowbell", "Nestle", "MavenButter", "Gold Creamy Butter", "Eden", "Alaska", "Magnolia", "Jolly Cow", "Magnolia", "Others"})

            Case "Snacks"
                cmbBrand.Items.AddRange({"Oishi", "Alibaba", "Crispy Patata", "Bread Pan", "Potato Chip", "Nova", "Piattos", "Pick-A", "Roller Coaster", "Jack 'n Jill", "Rebisco", "Monde Nissin", "Leslie's", "W.L. Foods", "Others"})

            Case "Canned Foods"
                cmbBrand.Items.AddRange({"Century Tuna", "Hunts", "RoseBowl Sardines", "Purefoods Luncheon Meat", "Libby's", "Reno", "CDO Karne Norte", "San Marino", "555", "Argentina", "Ligo", "Young's Town", "Mega Sardines", "Hormel (SPAM)", "Others"})

            Case "Condiments"
                cmbBrand.Items.AddRange({"Datu Puti", "Silver Swan", "Knorr Chicken Cube", "McCormick", "Crispy Fry", "Lady's Choice", "Datu Puti", "Heinz", "NutriAsia", "UFC", "Mama Sita's", "Knorr", "Maggi", "Others"})

            Case "Grains and Rice"
                cmbBrand.Items.AddRange({"Sinandomeng", "Dinorado", "Jasponica", "Doña Maria", "Golden Grains", "Whole Grain", "Coco Pandan", "Local Farmer's Rice", "Others"})

            Case "Meat and Poultry"
                cmbBrand.Items.AddRange({"Purefoods", "Swift", "CDO", "Mekeni", "Pacific Bay", "Landers Beef Steak", "Bounty Fresh", "S&R Beef", "Purefoods Ham", "SM Bonus Chicken Wings Cut", "Pampanga's Best", "Magnolia Chicken", "Others"})

            Case "School Supplies"
                cmbBrand.Items.AddRange({"HBW", "Crayola", "HBV Eraser", "Monggol", "Ruler", "Highlighter Marker", "Ballpen", "Bond Paper", "Correction Tape", "Index Card", "White Board Marker", "Yellow Paper", "Sterling", "Pilot", "National Book Store", "Paper Mate", "Others"})

            Case "Home Supplies"
                cmbBrand.Items.AddRange({"Unilever", "Scotch Brite", "All Home Basket", "Joy", "Surf", "Zonrox", "Green CrossContextDelegate", "Cream Silk", "P&G", "Colgate-Palmolive", "Johnson & Johnson", "Silka", "Hapee", "Pride", "Others"})

            Case "Instant Noodles"
                cmbBrand.Items.AddRange({"Lucky Me!", "Payless", "Nissin", "Yakult", "Indo Mie", "Jin Ramen", "Cup Noodles", "Pancit Canton", "Maggi", "Ho-Mi", "Others"})

        End Select

    End Sub

    Private Sub cmbBrand_SelectedIndexChanged(sender As Object, e As EventArgs) Handles cmbBrand.SelectedIndexChanged
        ' DITO dapat chine-check kung "Others" ang pinili
        If cmbBrand.Text = "Others" Then
            txtOtherBrand.Visible = True
            txtOtherBrand.Focus()
        Else
            txtOtherBrand.Visible = False
            txtOtherBrand.Clear()
        End If
    End Sub

    Public Sub AutoArchiveExpired()
        Try
            If conn.State = ConnectionState.Closed Then conn.Open()

            ' Mag-insert lang kung ang ID ay wala pa sa archive table
            ' Gamitin ang NOT EXISTS para hindi mag-duplicate ang records
            Dim moveQuery As String = "INSERT INTO archive (ID, PRODUCTNAME, BRAND, STOCK, PRICE, CATEGORY, EXPDATE, STATUS, DeletedAt) " &
                         "SELECT ID, PRODUCTNAME, BRAND, STOCK, PRICE, CATEGORY, EXPDATE, 'Expired', NOW() " &
                         "FROM tbl_product t1 WHERE EXPDATE < @today " &
                         "AND NOT EXISTS (SELECT 1 FROM archive t2 WHERE t2.ID = t1.ID AND t2.STATUS = 'Expired')"

            Using cmdMove As New MySqlCommand(moveQuery, conn)
                cmdMove.Parameters.AddWithValue("@today", Date.Today)
                cmdMove.ExecuteNonQuery()
            End Using

            ' Pagkatapos i-archive, gawing 'Archived' ang status sa main table
            ' para hindi na ito basahin ng benta o inventory
            Dim updateStatus As String = "UPDATE tbl_product SET STATUS = 'Archived' WHERE EXPDATE < @today"
            Using cmdUpdate As New MySqlCommand(updateStatus, conn)
                cmdUpdate.Parameters.AddWithValue("@today", Date.Today)
                cmdUpdate.ExecuteNonQuery()
            End Using

        Catch ex As Exception
            ' Huwag kalimutan ang error handling para sa foreign key
        Finally
            conn.Close()
        End Try
    End Sub
End Class
