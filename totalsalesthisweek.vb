Imports MySql.Data.MySqlClient
Imports System.Windows.Forms.DataVisualization.Charting

Public Class totalsalesthisweek
    Dim connStr As String = "server=localhost;port=3306;username=root;password=;database=seanta"

    Private Sub totalsalesthisweek_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        LoadSalesWeek()
        LoadWeeklySalesChart()
    End Sub

    ' === TOTAL SALES TODAY (unchanged) ===
    Private Sub LoadSalesWeek()
        Try
            Using conn As New MySqlConnection(connStr)
                conn.Open()

                Dim query As String = "
                    SELECT IFNULL(SUM(total_amount), 0) AS total_sales
                    FROM sales
                    WHERE DATE(sale_date) = CURDATE();
                "

                Dim cmd As New MySqlCommand(query, conn)
                Dim totalSales As Double = Convert.ToDouble(cmd.ExecuteScalar())

                lblTotalSalesWeek.Text = "₱" & totalSales.ToString("N2")
            End Using
        Catch ex As Exception
            MessageBox.Show("Error loading total sales today: " & ex.Message)
        End Try
    End Sub

    ' === WEEKLY SALES LINE GRAPH ===
    Private Sub LoadWeeklySalesChart()
        Try
            Using conn As New MySqlConnection(connStr)
                conn.Open()

                ' ✅ Total sales for each day of this week
                Dim query As String = "
                    SELECT DAYNAME(sale_date) AS day_name, SUM(total_amount) AS total_sales
                    FROM sales
                    WHERE YEARWEEK(sale_date, 1) = YEARWEEK(CURDATE(), 1)
                    GROUP BY DAYOFWEEK(sale_date)
                    ORDER BY sale_date;
                "

                Dim cmd As New MySqlCommand(query, conn)
                Dim reader As MySqlDataReader = cmd.ExecuteReader()

                ' --- Setup Chart ---
                Chart1.Series.Clear()
                Chart1.ChartAreas.Clear()
                Chart1.ChartAreas.Add("MainArea")

                Dim series As New Series("Weekly Sales")
                series.ChartType = SeriesChartType.Line
                series.BorderWidth = 3
                series.MarkerStyle = MarkerStyle.Circle
                series.MarkerSize = 8
                series.Color = Color.FromArgb(75, 192, 192)
                series.IsValueShownAsLabel = True

                ' --- Default days of the week ---
                Dim days As String() = {"Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"}
                Dim salesData As New Dictionary(Of String, Decimal)
                For Each day In days
                    salesData(day) = 0
                Next

                ' --- Fill with actual data ---
                While reader.Read()
                    Dim dayName As String = reader("day_name").ToString()
                    Dim totalSales As Decimal = Convert.ToDecimal(reader("total_sales"))
                    If salesData.ContainsKey(dayName) Then
                        salesData(dayName) = totalSales
                    End If
                End While
                reader.Close()

                ' --- Plot Data ---
                For Each day In days
                    series.Points.AddXY(day, salesData(day))
                Next

                Chart1.Series.Add(series)

                ' --- Style ---
                With Chart1.ChartAreas("MainArea")
                    .AxisX.Title = "Day of Week"
                    .AxisY.Title = "Total Sales (₱)"
                    .AxisX.Interval = 1
                    .AxisX.LabelStyle.Angle = -45
                    .AxisX.MajorGrid.LineColor = Color.LightGray
                    .AxisY.MajorGrid.LineColor = Color.LightGray
                End With
            End Using

        Catch ex As Exception
            MessageBox.Show("Error loading weekly sales chart: " & ex.Message)
        End Try
    End Sub
End Class
