Imports MySql.Data.MySqlClient
Imports System.Windows.Forms.DataVisualization.Charting

Public Class totalsalestoday
    Dim connStr As String = "server=localhost;port=3306;username=root;password=;database=seanta"

    Private Sub totalsalestoday_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        LoadSalesToday()
        LoadTodaysSalesChart()
    End Sub

    Private Sub LoadSalesToday()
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

                lblTotalSalesToday.Text = "₱" & totalSales.ToString("N2")
            End Using
        Catch ex As Exception
            MessageBox.Show("Error loading total sales today: " & ex.Message)
        End Try
    End Sub

    Private Sub LoadTodaysSalesChart()
        Dim conn As New MySqlConnection("server=localhost;port=3306;username=root;password=;database=seanta")
        Try
            conn.Open()

            ' ✅ Get total sales per category for today
            Dim query As String = "
                SELECT category, SUM(total_amount) AS total_price
                FROM sales
                WHERE DATE(sale_date) = CURDATE()
                GROUP BY category;
            "

            Dim cmd As New MySqlCommand(query, conn)
            Dim reader As MySqlDataReader = cmd.ExecuteReader()

            Chart1.Series.Clear()
            Chart1.ChartAreas.Clear()
            Chart1.ChartAreas.Add("MainArea")

            Dim series As New Series("Today's Category Sales")
            series.ChartType = SeriesChartType.Line
            series.BorderWidth = 3
            series.MarkerStyle = MarkerStyle.Circle
            series.MarkerSize = 8
            series.Color = Color.FromArgb(255, 99, 132)
            series.IsValueShownAsLabel = True

            Dim hasData As Boolean = False

            While reader.Read()
                hasData = True
                Dim category As String = reader("category").ToString()
                Dim totalPrice As Decimal = Convert.ToDecimal(reader("total_price"))
                series.Points.AddXY(category, totalPrice)
            End While

            reader.Close()
            Chart1.Series.Add(series)

            With Chart1.ChartAreas("MainArea")
                .AxisX.Title = "Categories Sold Today"
                .AxisY.Title = "Total Sales (₱)"
                .AxisX.Interval = 1
                .AxisX.LabelStyle.Angle = -45
                .AxisX.MajorGrid.LineColor = Color.LightGray
                .AxisY.MajorGrid.LineColor = Color.LightGray
            End With

            If Not hasData Then
                MessageBox.Show("No categories sold today.")
            End If

        Catch ex As Exception
            MessageBox.Show("Error loading today's sales: " & ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub
End Class
