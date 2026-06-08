Imports MySql.Data.MySqlClient
Imports System.Windows.Forms.DataVisualization.Charting

Public Class AllSales
    Private Sub AllSales_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        Dim connStr As String = "server=localhost;port=3306;username=root;password=;database=seanta"
        LoadDashboardStats()

        ' --- Sales This Week ---
        Dim daysOfWeek As String() = {"Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"}
        Dim salesByDay As New Dictionary(Of String, Double)
        For Each day As String In daysOfWeek
            salesByDay(day) = 0
        Next

        Using conn As New MySqlConnection(connStr)
            Dim query As String = "
                SELECT sale_date, total_amount FROM sales
                WHERE YEARWEEK(sale_date, 1) = YEARWEEK(CURDATE(), 1)
                ORDER BY sale_date;
            "
            Dim cmd As New MySqlCommand(query, conn)
            conn.Open()
            Using reader As MySqlDataReader = cmd.ExecuteReader()
                While reader.Read()
                    Dim saleDate As DateTime = Convert.ToDateTime(reader("sale_date"))
                    Dim total As Double = If(IsDBNull(reader("total_amount")), 0, Convert.ToDouble(reader("total_amount")))
                    Dim dayName As String = saleDate.ToString("dddd")
                    If salesByDay.ContainsKey(dayName) Then
                        salesByDay(dayName) += total
                    End If
                End While
            End Using
            conn.Close()
        End Using

        Dim salesSeries As New Series("Sales This Week")
        salesSeries.ChartType = SeriesChartType.Column
        For Each day As String In daysOfWeek
            salesSeries.Points.AddXY(day, salesByDay(day))
        Next
        Chart1.Series.Clear()
        Chart1.Series.Add(salesSeries)

        ' --- Sales This Year ---
        Dim months As String() = {"January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"}
        Dim salesByMonth As New Dictionary(Of String, Double)
        For Each monthName As String In months
            salesByMonth(monthName) = 0
        Next

        Using conn As New MySqlConnection(connStr)
            Dim query As String = "
                SELECT MONTH(sale_date) AS month_num, SUM(total_amount) AS total
                FROM sales
                WHERE YEAR(sale_date) = YEAR(CURDATE())
                GROUP BY month_num
                ORDER BY month_num;
            "
            Dim cmd As New MySqlCommand(query, conn)
            conn.Open()
            Using reader As MySqlDataReader = cmd.ExecuteReader()
                While reader.Read()
                    Dim monthNum As Integer = Convert.ToInt32(reader("month_num"))
                    Dim total As Double = If(IsDBNull(reader("total")), 0, Convert.ToDouble(reader("total")))
                    Dim monthName As String = months(monthNum - 1)
                    salesByMonth(monthName) = total
                End While
            End Using
        End Using

        Dim yearSeries As New Series("Sales This Year")
        yearSeries.ChartType = SeriesChartType.Column
        For Each monthName As String In months
            yearSeries.Points.AddXY(monthName, salesByMonth(monthName))
        Next
        Chart2.Series.Clear()
        Chart2.Series.Add(yearSeries)

        ' --- Sales by Category Pie Chart ---
        Dim salesByCategory As New Dictionary(Of String, Double)

        Using conn As New MySqlConnection(connStr)
            Dim query As String = "
        SELECT category, SUM(total_amount) AS total
        FROM sales
        GROUP BY category;
    "
            Dim cmd As New MySqlCommand(query, conn)
            conn.Open()
            Using reader As MySqlDataReader = cmd.ExecuteReader()
                While reader.Read()
                    Dim category As String = reader("category").ToString()
                    Dim total As Double = If(IsDBNull(reader("total")), 0, Convert.ToDouble(reader("total")))
                    salesByCategory(category) = total
                End While
            End Using
        End Using

        Dim pieSeries As New Series("Sales By Category")
        pieSeries.ChartType = SeriesChartType.Pie

        For Each kvp In salesByCategory
            pieSeries.Points.AddXY(kvp.Key, kvp.Value)
        Next

        Chart3.Series.Clear()
        Chart3.Series.Add(pieSeries)
        Chart3.Titles.Clear()
        Chart3.Titles.Add("Sales By Category")

    End Sub

    Sub LoadDashboardStats()
        Dim connStr As String = "server=localhost;port=3306;username=root;password=;database=seanta"
        Using conn As New MySqlConnection(connStr)

            Try
                conn.Open()

                ' Total Sales Today
                Dim cmdTotal As New MySqlCommand("SELECT SUM(total_amount) FROM sales WHERE sale_date = CURDATE()", conn)
                Dim totalSalesToday As Object = cmdTotal.ExecuteScalar()
                lblTotalSalesToday.Text = If(IsDBNull(totalSalesToday), "₱0.00", "₱" & Format(CDec(totalSalesToday), "#,##0.00"))

                ' Number of Transactions
                Dim cmdCount As New MySqlCommand("SELECT COUNT(*) FROM sales WHERE sale_date = CURDATE()", conn)
                Dim transactionCount As Object = cmdCount.ExecuteScalar()
                lblTransactionCount.Text = If(IsDBNull(transactionCount), "0", transactionCount.ToString())

                ' Top Selling Category
                Dim cmdTop As New MySqlCommand("SELECT category FROM sales GROUP BY category ORDER BY COUNT(*) DESC LIMIT 1", conn)
                Dim topItem As Object = cmdTop.ExecuteScalar()
                lblTopSellingItem.Text = If(IsDBNull(topItem), "None", topItem.ToString())

            Catch ex As Exception
                MessageBox.Show("Dashboard load error: " & ex.Message)
            Finally
                conn.Close()
            End Try


        End Using
    End Sub

    Private Sub FlowLayoutPanel2_Paint(sender As Object, e As PaintEventArgs) Handles FlowLayoutPanel2.Paint

    End Sub

    Private Sub Chart3_Click(sender As Object, e As EventArgs) Handles Chart3.Click

    End Sub
End Class