Imports System.Windows.Forms
Imports MySql.Data.MySqlClient
Imports Org.BouncyCastle.Asn1.Cmp

Public Class OperatingHour
    Dim conn As New MySqlConnection("server=localhost;port=3306;username=root;password=;database=seanta")
    Dim dr As MySqlDataReader
    Dim i As Integer

    Private Sub OperatingHour_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        DGV_Load()
        dgvHours.ReadOnly = True
        dgvHours.AutoGenerateColumns = False
        LoadOperatingHours()
        StyleDataGridView(dgvHours)
        StyleInventoryGrid2()

        Dim isManager As Boolean = (CurrentUserRole.ToLower() = "manager")
        Dim isAdmin As Boolean = (CurrentUserRole.ToLower() = "admin")


        ' I-enable lang ang panel kung siya ay Manager
        Panel3.Enabled = isManager
        Panel3.Enabled = isAdmin

    End Sub

    Public Sub DGV_Load()
        DataGridView1.Rows.Clear()
        Try
            conn.Open()
            Dim cmd As New MySqlCommand("SELECT custom_day, opening_time, closing_time FROM operatingcustomhour", conn)
            dr = cmd.ExecuteReader
            While dr.Read
                ' ✅ I-format ang data bago ilagay sa row para walang '12:00:00 AM'
                Dim dDate As String = CDate(dr("custom_day")).ToString("MM/dd/yyyy")

                ' ✅ I-convert ang TimeSpan sa readable string format
                Dim tOpen As String = DateTime.Today.Add(CType(dr("opening_time"), TimeSpan)).ToString("hh:mm tt")
                Dim tClose As String = DateTime.Today.Add(CType(dr("closing_time"), TimeSpan)).ToString("hh:mm tt")

                DataGridView1.Rows.Add(dDate, tOpen, tClose)
            End While
            dr.Close()

            ' ✅ Apply Style after loading
            StyleInventoryGrid2()
        Catch ex As Exception
            MessageBox.Show("Load Error: " & ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub
    Public Sub Clear()
        CustomDayPicker.Value = Today
        OpeningTimePicker.Value = DateTime.Now
        ClosingTimePicker.Value = DateTime.Now
    End Sub


    Private Sub Add_Click(sender As Object, e As EventArgs) Handles Add.Click
        AddRecord()
        DGV_Load()
    End Sub

    Public Sub AddRecord()
        If MessageBox.Show("Are you sure you want to add this record?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
            Try
                conn.Open()
                Dim cmd As New MySqlCommand("INSERT INTO `operatingcustomhour`(`custom_day`, `opening_time`, `closing_time`) VALUES (@custom_day, @opening_time, @closing_time)", conn)

                cmd.Parameters.Clear()
                ' Sa loob ng AddRecord o UpdateRecord:
                ' Gamitin ang .Date para YYYY-MM-DD lang ang pumasok
                cmd.Parameters.AddWithValue("@custom_day", CustomDayPicker.Value.Date)
                cmd.Parameters.AddWithValue("@opening_time", OpeningTimePicker.Value.TimeOfDay)
                cmd.Parameters.AddWithValue("@closing_time", ClosingTimePicker.Value.TimeOfDay)

                i = cmd.ExecuteNonQuery()
                If i > 0 Then
                    MessageBox.Show("Record Saved! Thank you!", "SEANDOG", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Else
                    MessageBox.Show("Record Not Saved! Please try again.", "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            Catch ex As Exception
                MessageBox.Show("Error: " & ex.Message, "Exception", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                conn.Close()
            End Try
        End If
    End Sub

    Private Sub DataGridView1_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellClick
        If e.RowIndex >= 0 AndAlso e.RowIndex < DataGridView1.Rows.Count Then
            Dim row = DataGridView1.Rows(e.RowIndex)
            Try
                ' ✅ I-set ang Date
                CustomDayPicker.Value = CDate(row.Cells(0).Value)

                ' ✅ I-set ang Times gamit ang DateTime.Parse para sa AM/PM strings
                ' Ito ang mag-aayos sa 'String was not recognized as a valid TimeSpan' error
                OpeningTimePicker.Value = DateTime.Parse(row.Cells(1).Value.ToString())
                ClosingTimePicker.Value = DateTime.Parse(row.Cells(2).Value.ToString())
            Catch ex As Exception
                ' Silence error para sa mga empty cells
            End Try
        End If
    End Sub

    Public Sub UpdateRecord()
        ' Siguraduhin na may napiling row
        If DataGridView1.CurrentRow Is Nothing Then
            MessageBox.Show("Please select a record from the table first.")
            Return
        End If

        If MessageBox.Show("Are you sure you want to update this record?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
            Try
                conn.Open()
                ' Ang query ay tama, pero ang values ng parameters ang kailangang ayusin
                Dim cmd As New MySqlCommand("UPDATE operatingcustomhour SET custom_day = @new_day, opening_time = @opening_time, closing_time = @closing_time WHERE custom_day = @original_day", conn)

                cmd.Parameters.Clear()
                ' Bagong petsa mula sa picker
                cmd.Parameters.AddWithValue("@new_day", CustomDayPicker.Value.ToString("yyyy-MM-dd"))
                cmd.Parameters.AddWithValue("@opening_time", OpeningTimePicker.Value.TimeOfDay)
                cmd.Parameters.AddWithValue("@closing_time", ClosingTimePicker.Value.TimeOfDay)

                ' ✅ ETO ANG SIKRETO: I-parse ang text sa Cell(0) pabalik sa Date format ng MySQL
                Dim originalDate As DateTime = DateTime.Parse(DataGridView1.CurrentRow.Cells(0).Value.ToString())
                cmd.Parameters.AddWithValue("@original_day", originalDate.ToString("yyyy-MM-dd"))

                i = cmd.ExecuteNonQuery()

                If i > 0 Then
                    MessageBox.Show("Record Updated Successfully!", "SEANTA", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Else
                    ' Kung i = 0, ibig sabihin walang nahanap na record na may ganoong 'original_day'
                    MessageBox.Show("Update Failed! No matching record found.", "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            Catch ex As Exception
                MessageBox.Show("Update Error: " & ex.Message)
            Finally
                conn.Close()
                DGV_Load() ' I-refresh ang table para makita ang pagbabago
            End Try
        End If
    End Sub

    Private Sub IconButton2_Click(sender As Object, e As EventArgs) Handles IconButton2.Click
        UpdateRecord()
        DGV_Load()
    End Sub


    Private Sub LoadOperatingHours()
        Try
            conn.Open()
            Dim query As String = "SELECT * FROM operatinghour"
            Dim cmd As New MySqlCommand(query, conn)
            Dim da As New MySqlDataAdapter(cmd)
            Dim dt As New DataTable()

            da.Fill(dt)
            dgvHours.DataSource = dt

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub

    Private Sub dgvHours_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvHours.CellContentClick
        StyleDataGridView(dgvHours)
    End Sub

    Private Sub StyleDataGridView(dgvHours As DataGridView)
        With dgvHours
            ' --- Header Styling (Increased Size) ---
            .ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(76, 175, 80) ' Green Header
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            ' Increased Header Font Size (e.g., from 14 to 16)
            .ColumnHeadersDefaultCellStyle.Font = New Font("Arial", 16, FontStyle.Bold)
            .ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            .EnableHeadersVisualStyles = False
            ' Increased Header Height (e.g., from 40 to 50)
            .ColumnHeadersHeight = 50

            ' --- Row Styling (Increased Size) ---
            .RowsDefaultCellStyle.BackColor = Color.FromArgb(232, 245, 233) ' Very Light Green
            .AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(200, 230, 201) ' Slightly Darker Light Green
            .DefaultCellStyle.ForeColor = Color.Black
            ' Increased Cell Font Size (e.g., from 12 to 14)
            .DefaultCellStyle.Font = New Font("Arial", 14, FontStyle.Regular)
            .DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            .CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal

            ' Increased Row Height
            .RowTemplate.Height = 45

            ' Auto-size and selection
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
        End With
    End Sub

    Private Sub StyleInventoryGrid2()
        With DataGridView1
            ' --- General Settings ---
            .ReadOnly = True
            .AllowUserToAddRows = False
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .MultiSelect = False
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            .RowTemplate.Height = 40

            ' --- Header Style ---
            .EnableHeadersVisualStyles = False
            .ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(76, 175, 80) ' Green Header gaya ng dgvHours
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 13, FontStyle.Bold)
            .ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            .ColumnHeadersHeight = 45

            ' --- Row Style ---
            .DefaultCellStyle.Font = New Font("Segoe UI", 12)
            .DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter
            .DefaultCellStyle.BackColor = Color.White
            .AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(232, 245, 233) ' Light Green alternate

            ' --- Border Style ---
            .CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal
            .GridColor = Color.LightGray
        End With
    End Sub
End Class

