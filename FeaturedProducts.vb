Imports MySql.Data.MySqlClient
Imports System.Drawing

Public Class FeaturedProducts

    Private Sub FeaturedProducts_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        pnlTableContainer.Visible = False
        btnBack.Visible = False
    End Sub
    Private Sub Dashboard_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' Pag-assign ng Categories sa bawat maliit na pulang button
        btnRed1.Tag = "Grains and Rice"
        btnRed2.Tag = "Beverages"
        btnRed3.Tag = "Snacks"
        btnRed4.Tag = "Instant Noodles"
        btnRed5.Tag = "Meat and Poultry"
        btnRed6.Tag = "School Supplies"
        btnRed7.Tag = "Canned Foods"
        btnRed8.Tag = "Condiments"
        btnRed9.Tag = "Frozen Foods"
        btnRed10.Tag = "Home Supplies"
    End Sub

    ' FIXED: Isang event handler para sa lahat ng red buttons
    Private Sub btnRed_Click(sender As Object, e As EventArgs) Handles _
    btnRed1.Click, btnRed2.Click, btnRed3.Click, btnRed4.Click, btnRed5.Click,
    btnRed6.Click, btnRed7.Click, btnRed8.Click, btnRed9.Click, btnRed10.Click

        Try
            Dim clickedButton = DirectCast(sender, Button)
            Dim selectedCategory As String = clickedButton.Tag.ToString()

            ' 1. Load at Filter ang Data
            Dim dtInventory As DataTable = GetInventoryData()
            Dim filteredTable As DataTable = FilterByCategory(dtInventory, selectedCategory)

            ' 2. I-setup ang DataGridView sa loob ng panel
            SetupCategoryDGV(DGV_MainDisplay, filteredTable, hideCategory:=True)

            ' 3. Eto ang magpapalabas sa panel pagka-click
            pnlTableContainer.Visible = True
            pnlTableContainer.BringToFront()
            btnBack.Visible = True

        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message)
        End Try
    End Sub
    Private Sub btnBack_Click(sender As Object, e As EventArgs) Handles btnBack.Click
        ' Itatago ulit ang panel para makita ang mga Category Cards
        pnlTableContainer.Visible = False
    End Sub
    Function GetInventoryData() As DataTable
        Dim dt As New DataTable()
        Dim query As String = "SELECT * FROM tbl_product"

        Using connection As New MySqlConnection("server=localhost;port=3306;username=root;password=;database=seanta")
            Try
                connection.Open()
                Using cmd As New MySqlCommand(query, connection)
                    Using adapter As New MySqlDataAdapter(cmd)
                        adapter.Fill(dt)
                    End Using
                End Using

                ' Add an Image column to the DataTable to hold a loaded image (if any)
                If Not dt.Columns.Contains("IMAGE_DISPLAY") Then
                    dt.Columns.Add("IMAGE_DISPLAY", GetType(System.Drawing.Image))
                End If

                ' Populate IMAGE_DISPLAY from IMAGE_PATH (safe loading, clone to avoid file locks)
                For Each r As DataRow In dt.Rows
                    Try
                        If Not IsDBNull(r("IMAGE_PATH")) AndAlso Not String.IsNullOrWhiteSpace(r("IMAGE_PATH").ToString()) Then
                            Dim path As String = r("IMAGE_PATH").ToString()
                            If IO.File.Exists(path) Then
                                Using fs As New IO.FileStream(path, IO.FileMode.Open, IO.FileAccess.Read)
                                    Using imgSrc As System.Drawing.Image = System.Drawing.Image.FromStream(fs)
                                        r("IMAGE_DISPLAY") = New System.Drawing.Bitmap(imgSrc) ' store a copy
                                    End Using
                                End Using
                            Else
                                r("IMAGE_DISPLAY") = Nothing
                            End If
                        Else
                            r("IMAGE_DISPLAY") = Nothing
                        End If
                    Catch
                        r("IMAGE_DISPLAY") = Nothing
                    End Try
                Next

            Catch ex As Exception
                MessageBox.Show("Error loading inventory: " & ex.Message)
            End Try
        End Using

        Return dt
    End Function

    Private Function FilterByCategory(dt As DataTable, category As String) As DataTable
        Dim rows() As DataRow = dt.Select("Category = '" & category & "'")
        If rows.Length > 0 Then
            Return rows.CopyToDataTable()
        Else
            Return dt.Clone()
        End If
    End Function

    Private Sub SetupCategoryDGV(
    dgv As DataGridView,
    data As DataTable,
    Optional hideExpDate As Boolean = False,
    Optional hideCategory As Boolean = False)

        ' ================= BASIC SETTINGS =================
        dgv.AutoGenerateColumns = True
        dgv.ColumnHeadersVisible = True

        ' ================= DATA =================
        If data IsNot Nothing AndAlso Not data.Columns.Contains("IMAGE_DISPLAY") Then
            data.Columns.Add("IMAGE_DISPLAY", GetType(Image))
        End If

        dgv.DataSource = Nothing
        dgv.DataSource = data

        ' ================= COLORS =================
        Dim supermarketNavy As Color = Color.FromArgb(44, 62, 80)
        Dim successGreen As Color = Color.FromArgb(39, 174, 96)
        Dim warningRed As Color = Color.FromArgb(231, 76, 60)

        ' ================= TABLE =================
        dgv.BackgroundColor = Color.White
        dgv.BorderStyle = BorderStyle.None
        dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
        dgv.GridColor = Color.FromArgb(236, 240, 241)

        ' ================= HEADER =================
        dgv.EnableHeadersVisualStyles = False
        dgv.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None
        dgv.ColumnHeadersDefaultCellStyle.BackColor = supermarketNavy
        dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        dgv.ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 12, FontStyle.Bold)
        dgv.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
        dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing
        dgv.ColumnHeadersHeight = 55

        ' ================= ROW =================
        dgv.RowTemplate.Height = 130
        dgv.DefaultCellStyle.Font = New Font("Segoe UI", 11)
        dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(235, 239, 245)
        dgv.DefaultCellStyle.SelectionForeColor = supermarketNavy
        dgv.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
        dgv.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 249, 250)

        ' ================= BEHAVIOR =================
        dgv.ReadOnly = True
        dgv.RowHeadersVisible = False
        dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect
        dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

        ' ================= IMAGE COLUMN =================
        If dgv.Columns.Contains("IMAGE_DISPLAY") Then
            Dim imgCol = TryCast(dgv.Columns("IMAGE_DISPLAY"), DataGridViewImageColumn)
            If imgCol IsNot Nothing Then
                imgCol.HeaderText = "Product"
                imgCol.ImageLayout = DataGridViewImageCellLayout.Zoom
                imgCol.Width = 130
                imgCol.DisplayIndex = 0
                imgCol.Frozen = True
            End If
        End If

        ' ================= HEADERS TEXT =================
        Dim headers As New Dictionary(Of String, String) From {
        {"ProductName", "Product Name"},
        {"Stock", "Stock"},
        {"Price", "Price (₱)"},
        {"Category", "Category"},
        {"Status", "Status"},
        {"ExpDate", "Expiration Date"}
    }

        For Each h In headers
            If dgv.Columns.Contains(h.Key) Then
                dgv.Columns(h.Key).HeaderText = h.Value
            End If
        Next

        ' ================= FORMAT =================
        If dgv.Columns.Contains("Price") Then
            dgv.Columns("Price").DefaultCellStyle.Format = "₱#,##0.00"
        End If

        ' ================= HIDE TECH =================
        For Each c In {"IMAGE_PATH", "Image_Path", "ID"}
            If dgv.Columns.Contains(c) Then dgv.Columns(c).Visible = False
        Next

        ' ================= EVENTS =================
        RemoveHandler dgv.CellFormatting, AddressOf CategoryDGV_CellFormatting
        AddHandler dgv.CellFormatting, AddressOf CategoryDGV_CellFormatting

    End Sub


    Private Sub CategoryDGV_CellFormatting(
    sender As Object,
    e As DataGridViewCellFormattingEventArgs)

        Dim dgv = DirectCast(sender, DataGridView)
        If e.RowIndex < 0 Then Return

        Dim successGreen As Color = Color.FromArgb(39, 174, 96)
        Dim warningRed As Color = Color.FromArgb(231, 76, 60)

        ' STATUS
        If dgv.Columns(e.ColumnIndex).Name.ToUpper() = "STATUS" AndAlso e.Value IsNot Nothing Then
            If e.Value.ToString().Contains("IN STOCK") Then
                e.CellStyle.ForeColor = successGreen
                e.CellStyle.Font = New Font(dgv.Font, FontStyle.Bold)
            Else
                e.CellStyle.ForeColor = warningRed
            End If
        End If

        ' PRICE
        If dgv.Columns(e.ColumnIndex).Name.ToUpper() = "PRICE" Then
            e.CellStyle.ForeColor = Color.FromArgb(192, 57, 43)
            e.CellStyle.Font = New Font("Segoe UI Semibold", 12)
        End If

    End Sub


End Class