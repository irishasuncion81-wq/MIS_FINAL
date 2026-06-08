Imports MySql.Data.MySqlClient
Imports System.Windows.Forms.DataVisualization.Charting

Public Class totalsalesthismonth
    Dim connStr As String = "server=localhost;port=3306;username=root;password=;database=seanta"

    Private Sub totalsalesthismonth_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        LoadMonthSales()
        LoadWeeklySalesChart()
    End Sub

    ' === TOTAL SALES THIS MONTH ===
    Private Sub LoadMonthSales()
        Try
            Using conn As New MySqlConnection(connStr)
                conn.Open()

                Dim query As String = "
                    SELECT IFNULL(SUM(total_amount), 0) AS total_sales
                    FROM sales
                    WHERE YEAR(sale_date) = YEAR(CURDATE())
                      AND MONTH(sale_date) = MONTH(CURDATE());
                "

                Dim cmd As New MySqlCommand(query, conn)
                Dim totalSales As Double = Convert.ToDouble(cmd.ExecuteScalar())

                lblSalesThisMonth.Text = "₱" & totalSales.ToString("N2") & " (This Month)"
            End Using
        Catch ex As Exception
            MessageBox.Show("Error loading total sales this month: " & ex.Message)
        End Try
    End Sub

    ' === WEEKLY SALES LINE GRAPH (1ST–LAST WEEK OF THE MONTH) ===
    Private Sub LoadWeeklySalesChart()
        Try
            Using conn As New MySqlConnection(connStr)
                conn.Open()

                Dim query As String = "
                    SELECT 
                        WEEK(sale_date, 1) - WEEK(DATE_SUB(sale_date, INTERVAL DAY(sale_date)-1 DAY), 1) + 1 AS week_in_month,
                        SUM(total_amount) AS total_sales
                    FROM sales
                    WHERE YEAR(sale_date) = YEAR(CURDATE())
                      AND MONTH(sale_date) = MONTH(CURDATE())
                    GROUP BY week_in_month
                    ORDER BY week_in_month;
                "

                Dim cmd As New MySqlCommand(query, conn)
                Dim reader As MySqlDataReader = cmd.ExecuteReader()

                Chart1.Series.Clear()
                Chart1.ChartAreas.Clear()
                Chart1.ChartAreas.Add("MainArea")

                Dim series As New Series("Weekly Sales (₱)")
                series.ChartType = SeriesChartType.Line
                series.BorderWidth = 3
                series.MarkerStyle = MarkerStyle.Circle
                series.MarkerSize = 8
                series.Color = Color.FromArgb(75, 192, 192)
                series.IsValueShownAsLabel = True

                Dim hasData As Boolean = False
                While reader.Read()
                    hasData = True
                    Dim weekNum As Integer = Convert.ToInt32(reader("week_in_month"))
                    Dim totalSales As Decimal = Convert.ToDecimal(reader("total_sales"))
                    series.Points.AddXY("Week " & weekNum, totalSales)
                End While

                reader.Close()
                Chart1.Series.Add(series)

                With Chart1.ChartAreas("MainArea")
                    .AxisX.Title = "Weeks in Current Month"
                    .AxisY.Title = "Total Sales (₱)"
                    .AxisX.Interval = 1
                    .AxisX.LabelStyle.Angle = -45
                    .AxisX.MajorGrid.LineColor = Color.LightGray
                    .AxisY.MajorGrid.LineColor = Color.LightGray
                End With

                If Not hasData Then
                    MessageBox.Show("No sales recorded this month.")
                End If
            End Using
        Catch ex As Exception
            MessageBox.Show("Error loading weekly sales chart: " & ex.Message)
        End Try
    End Sub
End Class
