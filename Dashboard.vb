Imports System.Data.SqlClient
Imports System.Drawing
Imports System.Windows.Forms.DataVisualization.Charting
Imports MySql.Data.MySqlClient


Public Class Dashboard
    Dim conn As New MySqlConnection("server=localhost;port=3306;username=root;password=;database=seanta")
    Dim i As Integer
    Dim dr As MySqlDataReader

    Private Sub Dashboard_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Main.Show()
        LoadFinancialData()
        LoadFinancialSummary()
        LoadFinancialChart()

        LoadAlmostExpiredItems()
        LoadRunningLowItems()
        LoadSalesChart()
        StyleSalesChart()
        LoadCategoryChart()
    End Sub

    Private Sub DataGridView1_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellClick
        LoadRunningLowItems()
    End Sub

    Private Sub DataGridView2_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView2.CellClick
        LoadAlmostExpiredItems()
    End Sub

    Private Sub LoadRunningLowItems()
        Try
            conn.Open()
            Dim query As String = "SELECT ID, PRODUCTNAME, STOCK, CATEGORY FROM tbl_product WHERE STOCK <= 100"
            Dim cmd As New MySqlCommand(query, conn)
            dr = cmd.ExecuteReader()

            DataGridView1.Rows.Clear()

            While dr.Read()
                Dim rowIndex As Integer = DataGridView1.Rows.Add()
                With DataGridView1.Rows(rowIndex)
                    .Cells(0).Value = dr("ID").ToString()
                    .Cells(1).Value = dr("PRODUCTNAME").ToString()
                    .Cells(2).Value = dr("STOCK").ToString()
                    .Cells(3).Value = dr("CATEGORY").ToString()

                    Dim stock As Integer = Convert.ToInt32(dr("STOCK"))
                    If stock <= 100 Then
                        .DefaultCellStyle.ForeColor = Color.FromArgb(255, 138, 128) ' Coral Pink
                        .DefaultCellStyle.Font = New Font(DataGridView1.Font, FontStyle.Bold)
                    End If
                End With
            End While

            dr.Close()
            StyleDataGridView(DataGridView1)

        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub

    Private Sub LoadAlmostExpiredItems()
        Try
            Dim query As String = "SELECT ID, PRODUCTNAME, STOCK, CATEGORY, EXPDATE FROM tbl_product WHERE STOCK > 0 AND EXPDATE IS NOT NULL"
            Dim cmd As New MySqlCommand(query, conn)
            conn.Open()
            dr = cmd.ExecuteReader()

            DataGridView2.Rows.Clear()
            While dr.Read()
                Dim expDate As Date
                If Date.TryParse(dr("EXPDATE").ToString(), expDate) Then

                    ' Filter: Ipakita lang ang items mula -5 days (past) hanggang +7 days (future)
                    If expDate <= Date.Today.AddDays(7) AndAlso expDate >= Date.Today.AddDays(-5) Then

                        Dim rowIndex As Integer = DataGridView2.Rows.Add()
                        With DataGridView2.Rows(rowIndex)
                            .Cells(0).Value = dr("ID").ToString()
                            .Cells(1).Value = dr("PRODUCTNAME").ToString()
                            .Cells(2).Value = dr("STOCK").ToString()
                            .Cells(3).Value = dr("CATEGORY").ToString()
                            .Cells(4).Value = expDate.ToShortDateString()

                            ' === COLOR LOGIC START ===

                            If expDate < Date.Today Then
                                ' 1. EXPIRED NA TALAGA (Past the current date)
                                .DefaultCellStyle.ForeColor = Color.Gray
                                .DefaultCellStyle.SelectionForeColor = Color.LightGray ' Para kahit i-click, gray pa rin
                                .DefaultCellStyle.Font = New Font(DataGridView2.Font, FontStyle.Italic) ' Optional: Italic para mukhang "inactive"

                            ElseIf expDate <= Date.Today.AddDays(7) Then
                                ' 2. MALAPIT NA MA-EXPIRE (Within 3 days from today)
                                .DefaultCellStyle.ForeColor = Color.Red
                                .DefaultCellStyle.Font = New Font(DataGridView2.Font, FontStyle.Bold)

                            Else
                                ' 3. WARNING ZONE (4 to 7 days away)
                                .DefaultCellStyle.ForeColor = Color.Black
                            End If

                            ' === COLOR LOGIC END ===

                        End With
                    End If
                End If
            End While

            dr.Close()
            StyleDataGridView(DataGridView2)

        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub

    Private Sub StyleDataGridView(dgv As DataGridView)
        With dgv
            ' Header styling
            .ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(33, 150, 243) ' Medium Blue
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 14, FontStyle.Bold)
            .ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            .EnableHeadersVisualStyles = False
            .ColumnHeadersHeight = 35

            ' Alternating row colors
            .RowsDefaultCellStyle.BackColor = Color.FromArgb(248, 187, 208) ' Pink
            .AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(179, 229, 252) ' Light Blue

            ' Text styling
            .DefaultCellStyle.ForeColor = Color.Black
            .DefaultCellStyle.Font = New Font("Segoe UI", 12, FontStyle.Regular)

            ' Auto-size all cells
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            .AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells
            .RowTemplate.Height = 30
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .MultiSelect = False
        End With
    End Sub

    Private Sub LoadSalesChart()
        Try
            conn.Open()
            ' Query na naka-pangkat sa Buwan at Category
            Dim query As String = "SELECT MONTHNAME(sale_date) AS mname, category, SUM(total_amount) AS total, MONTH(sale_date) AS mnum " &
                             "FROM sales WHERE YEAR(sale_date) = YEAR(CURDATE()) " &
                             "GROUP BY mname, category, mnum ORDER BY mnum ASC"

            Dim cmd As New MySqlCommand(query, conn)
            Dim adapter As New MySqlDataAdapter(cmd)
            Dim dt As New DataTable()
            adapter.Fill(dt)

            ' 1. Clear existing data
            Chart1.Series.Clear()
            Chart1.Titles.Clear()
            Chart1.Titles.Add("Monthly Sales per Category (" & DateTime.Now.Year & ")")

            ' 2. I-enable ang Legend
            Chart1.Legends(0).Enabled = True
            Chart1.Legends(0).Docking = DataVisualization.Charting.Docking.Bottom ' Ilagay sa ilalim para maluwag

            ' 3. Kunin ang listahan ng unique categories para gawan ng kanya-kanyang Series
            Dim categories = dt.AsEnumerable().Select(Function(r) r.Field(Of String)("category")).Distinct().ToList()

            For Each cat In categories
                Dim series As New DataVisualization.Charting.Series(cat)
                series.ChartType = DataVisualization.Charting.SeriesChartType.Column
                series.IsValueShownAsLabel = True ' Ipakita ang benta sa taas ng bar

                ' Kunin ang data para sa kategoryang ito lang
                Dim catData = dt.AsEnumerable().Where(Function(r) r.Field(Of String)("category") = cat)

                For Each row In catData
                    series.Points.AddXY(row("mname").ToString(), row("total"))
                Next

                Chart1.Series.Add(series)
            Next

            Chart1.ChartAreas(0).AxisX.Title = "Months"
            Chart1.ChartAreas(0).AxisY.Title = "Total Sales (₱)"
            Chart1.ChartAreas(0).AxisX.Interval = 1 ' Siguraduhin na lahat ng buwan ay nakasulat

        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub
    Private Sub StyleSalesChart()
        ' Resize the chart
        Chart1.Width = 700
        Chart1.Height = 400

        ' Make background transparent
        Chart1.BackColor = Color.Transparent
        Chart1.ChartAreas(0).BackColor = Color.Transparent
        Chart1.ChartAreas(0).BorderColor = Color.Transparent
        Chart1.ChartAreas(0).ShadowColor = Color.Transparent

        ' Optional: remove gridlines for cleaner look
        With Chart1.ChartAreas(0)
            .AxisX.MajorGrid.LineColor = Color.Transparent
            .AxisY.MajorGrid.LineColor = Color.Transparent
        End With

        ' Optional: style title
        Chart1.Titles(0).Font = New Font("Segoe UI", 14, FontStyle.Bold)
        Chart1.Titles(0).ForeColor = Color.Black
    End Sub

    Private Sub TabControl1_DrawItem(sender As Object, e As DrawItemEventArgs) Handles TabControl1.DrawItem
        Dim tabControl As TabControl = CType(sender, TabControl)
        Dim tabPage As TabPage = tabControl.TabPages(e.Index)
        Dim tabRect As Rectangle = tabControl.GetTabRect(e.Index)

        ' Check if this is the selected tab
        Dim isSelected As Boolean = (e.Index = tabControl.SelectedIndex)

        ' Define custom colors for each tab
        Dim colors() As Color = {Color.Lavender, Color.Thistle, Color.DarkSeaGreen, Color.RosyBrown}
        Dim brush As Brush = New SolidBrush(colors(e.Index Mod colors.Length))

        ' If selected, make the tab taller
        If isSelected Then
            tabRect = New Rectangle(tabRect.X, tabRect.Y - 2, tabRect.Width, tabRect.Height + 10)
        End If

        ' Fill background
        e.Graphics.FillRectangle(brush, tabRect)

        ' Draw tab text
        Dim textBrush As Brush = Brushes.Black
        Dim sf As New StringFormat With {.Alignment = StringAlignment.Center, .LineAlignment = StringAlignment.Center}
        e.Graphics.DrawString(tabPage.Text, tabControl.Font, textBrush, tabRect, sf)
    End Sub

    Private Sub Chart1_Click(sender As Object, e As EventArgs) Handles Chart1.Click
        LoadSalesChart()
        StyleSalesChart()
    End Sub

    Private Sub IconButton4_Click(sender As Object, e As EventArgs) Handles IconButton4.Click
        totalsellingitem.Visible = True
    End Sub

    Private Sub IconButton2_Click(sender As Object, e As EventArgs) Handles IconButton2.Click
        totalsalesthisweek.Visible = True
    End Sub

    Private Sub IconButton3_Click(sender As Object, e As EventArgs) Handles IconButton3.Click
        totalsalesthismonth.Visible = True
    End Sub

    Private Sub IconButton1_Click(sender As Object, e As EventArgs) Handles IconButton1.Click
        totalsalestoday.Visible = True
    End Sub


    '=========== Financial Tracker ==========='

    Private Sub LoadFinancialData()
        Dim dt As New DataTable()
        ' Binago ang SQL: Nagdagdag ng WHERE Type = 'Income' para benta lang ang lumabas
        Dim sql As String = "SELECT id, `Date`, Description, Amount, `Type` " &
                    "FROM financial_tracker " &
                    "WHERE `Type` = 'Income' OR `Type` = 'Expense' " & ' Dagdagan ng OR 'Expense'
                    "ORDER BY `Date` DESC, id DESC"

        Try
            ' 1. Kunin ang data mula sa database
            Using da As New MySqlDataAdapter(sql, conn)
                dt.Clear()
                da.Fill(dt)
            End Using

            ' 2. I-bind ang data sa DataGridView
            DataGridView4.DataSource = dt

            ' 3. Tawagin ang styling pagkatapos magkaroon ng data
            StyleDataGridView4()

            ' 4. I-configure ang mga columns (Dapat ay pagkatapos ng DataSource assignment)
            If DataGridView4.Columns.Count > 0 Then
                If DataGridView4.Columns.Contains("id") Then
                    DataGridView4.Columns("id").Visible = False
                End If

                If DataGridView4.Columns.Contains("Date") Then
                    DataGridView4.Columns("Date").HeaderText = "Date"
                End If

                If DataGridView4.Columns.Contains("Description") Then
                    DataGridView4.Columns("Description").HeaderText = "Description"
                    DataGridView4.Columns("Description").AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill
                End If

                If DataGridView4.Columns.Contains("Amount") Then
                    DataGridView4.Columns("Amount").HeaderText = "Amount"
                    DataGridView4.Columns("Amount").DefaultCellStyle.Format = "N2"
                    DataGridView4.Columns("Amount").DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
                End If

                If DataGridView4.Columns.Contains("Type") Then
                    DataGridView4.Columns("Type").HeaderText = "Type"
                End If
            End If

        Catch ex As Exception
            MessageBox.Show("Error loading financial data: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub

    Private Sub StyleDataGridView4()
        With DataGridView4
            ' 1. General Layout
            .BackgroundColor = Color.AliceBlue ' Light blue background para sa buong grid
            .BorderStyle = BorderStyle.None
            .RowHeadersVisible = False
            .AllowUserToAddRows = False
            .ReadOnly = True
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .GridColor = Color.LightSkyBlue

            ' 2. Font Settings
            .DefaultCellStyle.Font = New Font("Segoe UI", 11)
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 12, FontStyle.Bold)

            ' 3. Ang Blue Header Style (Gaya ng nasa image)
            .EnableHeadersVisualStyles = False
            .ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(33, 150, 243) ' Matapang na Blue
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            .ColumnHeadersHeight = 45
            .ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single
            .ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter

            ' 4. Alignment at Pag-iwas sa "Sagad sa dulo"
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

            ' I-set ang specific alignment para hindi dikit-dikit
            .Columns(0).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft ' Date
            .Columns(1).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft ' Description
            .Columns(2).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight ' Amount
            .Columns(3).DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter ' Type

            ' Padding para sa Amount para hindi dikit sa linya
            .Columns(2).DefaultCellStyle.Padding = New Padding(0, 0, 15, 0)

            ' 5. Row Styling
            .RowTemplate.Height = 35
            .DefaultCellStyle.BackColor = Color.White
            .DefaultCellStyle.ForeColor = Color.Black
            .AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(235, 245, 255) ' Very light blue

            ' Selection Color
            .DefaultCellStyle.SelectionBackColor = Color.FromArgb(186, 104, 200) ' Purple pa rin para sa highlight
            .DefaultCellStyle.SelectionForeColor = Color.White

        End With
    End Sub
    Private Sub LoadFinancialSummary()
        Try
            Dim sqlIncome As String = "SELECT IFNULL(SUM(Amount),0) FROM financial_tracker WHERE Type='Income'"
            Dim sqlExpense As String = "SELECT IFNULL(SUM(Amount),0) FROM financial_tracker WHERE Type='Expense'"

            Dim totalIncome As Decimal
            Dim totalExpense As Decimal

            Using cmdIncome As New MySqlCommand(sqlIncome, conn)
                conn.Open()
                totalIncome = Convert.ToDecimal(cmdIncome.ExecuteScalar())
                conn.Close()
            End Using

            Using cmdExpense As New MySqlCommand(sqlExpense, conn)
                conn.Open()
                totalExpense = Convert.ToDecimal(cmdExpense.ExecuteScalar())
                conn.Close()
            End Using

            Dim profit As Decimal = totalIncome - totalExpense

            lblIncome.Text = "₱ " & totalIncome.ToString("N2")
            lblExpense.Text = "₱ " & totalExpense.ToString("N2")

        Catch ex As Exception
            MessageBox.Show("Error loading summary: " & ex.Message)
            conn.Close()
        End Try
    End Sub

    Private Sub LoadFinancialChart()
        Try
            ' SQL Query: Kinukuha ang Income at Expense sa isang query lang
            Dim sql As String = "
            SELECT 
                MONTH(`Date`) AS MonthNumber,
                DATE_FORMAT(`Date`, '%b') AS MonthName,
                SUM(CASE WHEN `Type` = 'Income' THEN Amount ELSE 0 END) AS TotalIncome,
                SUM(CASE WHEN `Type` = 'Expense' THEN Amount ELSE 0 END) AS TotalExpense
            FROM financial_tracker
            WHERE YEAR(`Date`) = YEAR(CURDATE())
            GROUP BY MonthNumber, MonthName
            ORDER BY MonthNumber
        "

            Dim dt As New DataTable()
            Using da As New MySqlDataAdapter(sql, conn)
                da.Fill(dt)
            End Using

            ' --- Chart Cleanup ---
            ChartExpenses.Series.Clear()
            ChartExpenses.ChartAreas.Clear()
            ChartExpenses.Titles.Clear()
            ChartExpenses.Legends.Clear()

            ' --- Chart Area Setup ---
            Dim chartArea As New ChartArea("MainArea")
            chartArea.BackColor = Color.Transparent ' Para malinis tingnan
            chartArea.AxisX.Title = "Month"
            chartArea.AxisY.Title = "Amount (₱)"
            chartArea.AxisX.Interval = 1
            chartArea.AxisX.MajorGrid.LineColor = Color.LightGray
            chartArea.AxisY.MajorGrid.LineColor = Color.LightGray
            ChartExpenses.ChartAreas.Add(chartArea)

            ' --- Setup Legend ---
            Dim chartLegend As New Legend("MainLegend")
            chartLegend.Docking = Docking.Top ' Nilagay ko sa taas para hindi harang
            chartLegend.Alignment = StringAlignment.Center
            ChartExpenses.Legends.Add(chartLegend)

            ' --- Series 1: Income (Kulay Blue/Green) ---
            Dim seriesIncome As New Series("Income")
            seriesIncome.ChartType = SeriesChartType.Column
            seriesIncome.Color = Color.FromArgb(75, 192, 192) ' Modern Teal/Green
            seriesIncome.IsValueShownAsLabel = True ' Pakita yung amount sa taas ng bar
            seriesIncome.LabelFormat = "N0" ' Format para walang decimals sa label para hindi kalat

            ' --- Series 2: Expenses (Kulay Red) ---
            Dim seriesExpense As New Series("Expenses")
            seriesExpense.ChartType = SeriesChartType.Column
            seriesExpense.Color = Color.FromArgb(255, 99, 132) ' Soft Red
            seriesExpense.IsValueShownAsLabel = True
            seriesExpense.LabelFormat = "N0"

            ' --- Add Data Points ---
            For Each row As DataRow In dt.Rows
                Dim mName As String = row("MonthName").ToString()
                seriesIncome.Points.AddXY(mName, Convert.ToDecimal(row("TotalIncome")))
                seriesExpense.Points.AddXY(mName, Convert.ToDecimal(row("TotalExpense")))
            Next

            ' --- Finalize Chart ---
            ChartExpenses.Series.Add(seriesIncome)
            ChartExpenses.Series.Add(seriesExpense)

            Dim title As New Title("Monthly Financial Overview " & DateTime.Now.Year)
            title.Font = New Font("Segoe UI", 14, FontStyle.Bold)
            ChartExpenses.Titles.Add(title)

            ' Para maging transparent ang background ng buong control
            ChartExpenses.BackColor = Color.Transparent

        Catch ex As Exception
            MessageBox.Show("Error loading chart: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
        End Try
    End Sub
    Private Sub LoadCategoryChart()
        Dim salesByCategory As New Dictionary(Of String, Double)
        Dim connStr As String = "server=localhost;port=3306;username=root;password=;database=seanta"

        Try
            ' 1. Kunin ang data mula sa Database
            Using conn As New MySqlConnection(connStr)
                Dim query As String = "SELECT category, SUM(total_amount) AS total FROM sales GROUP BY category"
                Dim cmd As New MySqlCommand(query, conn)
                conn.Open()
                Using reader As MySqlDataReader = cmd.ExecuteReader()
                    While reader.Read()
                        Dim cat = If(reader("category") Is DBNull.Value, "Others", reader("category").ToString())
                        Dim ttl = If(reader("total") Is DBNull.Value, 0, Convert.ToDouble(reader("total")))
                        salesByCategory(cat) = ttl
                    End While
                End Using
            End Using

            ' 2. CLEANUP (Dapat mauna ito bago mag-add ng kahit ano)
            Chart3.Series.Clear()
            Chart3.Titles.Clear()
            Chart3.Legends.Clear()
            Chart3.BackColor = Color.Transparent

            ' 3. I-SET ANG TITLE (Dapat pagkatapos ng Titles.Clear())
            Dim chartTitle = Chart3.Titles.Add("SALES BY CATEGORY")
            chartTitle.Font = New Font("Segoe UI", 16, FontStyle.Bold)
            chartTitle.ForeColor = Color.Black
            chartTitle.Alignment = ContentAlignment.TopCenter
            chartTitle.Docking = Docking.Top ' Siguradong nasa itaas

            ' 4. CHART AREA SETTINGS
            Chart3.ChartAreas(0).BackColor = Color.Transparent
            Chart3.ChartAreas(0).Position.Auto = True
            Chart3.ChartAreas(0).InnerPlotPosition.Auto = True

            ' 5. SERIES SETTINGS
            Dim pieSeries As New Series("SalesByCategory")
            pieSeries.ChartType = SeriesChartType.Pie
            pieSeries.IsValueShownAsLabel = True
            pieSeries.Label = "#PERCENT{P1}"
            pieSeries.LabelForeColor = Color.Black
            pieSeries.Font = New Font("Segoe UI", 10, FontStyle.Bold)

            ' Design para lumaki ang Pie
            pieSeries("PieLabelStyle") = "Outside"
            pieSeries("PieLineColor") = "Black"
            pieSeries("PieStartAngle") = "270"

            ' 6. DATA BINDING
            For Each kvp In salesByCategory
                Dim p As Integer = pieSeries.Points.AddXY(kvp.Key, kvp.Value)
                pieSeries.Points(p).LegendText = kvp.Key & " (P" & kvp.Value.ToString("N0") & ")"
            Next

            Chart3.Series.Add(pieSeries)

            ' 7. LEGEND (Sa baba para hindi sagabal sa Pie)
            Dim leg As New Legend("MainLegend")
            leg.BackColor = Color.Transparent
            leg.ForeColor = Color.Black
            leg.Docking = Docking.Bottom
            leg.Alignment = StringAlignment.Center
            Chart3.Legends.Add(leg)

            ' 8. 3D EFFECT
            Chart3.ChartAreas(0).Area3DStyle.Enable3D = True
            Chart3.ChartAreas(0).Area3DStyle.Inclination = 15

        Catch ex As Exception
            ' MessageBox.Show(ex.Message)
        End Try
    End Sub

End Class