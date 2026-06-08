Imports FontAwesome.Sharp
Imports MySql.Data.MySqlClient

Public Class FormArchive

    ' Idinagdag ang "Convert Zero Datetime=True" para hindi mag-error sa dates
    Dim conn As New MySqlConnection("server=localhost;port=3306;username=root;password=;database=seanta;Convert Zero Datetime=True")
    Private Sub FormArchive_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ApplyUnifiedStyle(Sales_Archive)
        ApplyUnifiedStyle(Employee_Archive)
        ApplyUnifiedStyle(dgvArchive)

        LoadArchiveData()
        LoadEmployeeArchive()
        LoadExpiredArchive()


    End Sub

    ' --- STYLING METHODS ---
    Private Sub StyleInventoryGrid()
        With Sales_Archive
            .DefaultCellStyle.Font = New Font("Segoe UI", 12)
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 13, FontStyle.Bold)
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .MultiSelect = False
            .ReadOnly = True
            .AllowUserToAddRows = False
        End With
    End Sub

    Private Sub StyleInventoryGrid2()
        With Employee_Archive
            .DefaultCellStyle.Font = New Font("Segoe UI", 12)
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 13, FontStyle.Bold)
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .MultiSelect = False
            .ReadOnly = True
            .AllowUserToAddRows = False
        End With
    End Sub

    ' --- SALES ARCHIVE LOGIC ---
    Public Sub LoadArchiveData()
        Try
            If conn.State = ConnectionState.Closed Then conn.Open()
            Dim dt As New DataTable

            ' WHERE total_amount IS NOT NULL para Sales records lang ang lumabas
            Dim query As String = "SELECT ArchiveID as 'ID', sale_date as 'Date', " &
                             "total_amount as 'Amount', category as 'Category', " &
                             "DeletedAt as 'Archived Date' FROM archive " &
                             "WHERE total_amount IS NOT NULL ORDER BY DeletedAt DESC"

            Dim adapter As New MySqlDataAdapter(query, conn)
            adapter.Fill(dt)
            Sales_Archive.DataSource = dt

            ' Auto-scroll sa pinakababa (last record)
            If Sales_Archive.Rows.Count > 0 Then
                Sales_Archive.FirstDisplayedScrollingRowIndex = Sales_Archive.Rows.Count - 1
            End If



        Catch ex As Exception
            MessageBox.Show("Load Sales Error: " & ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub

    ' Button para sa Restore ng Sales
    Private Sub IconButton1_Click(sender As Object, e As EventArgs) Handles IconButton1.Click
        If Sales_Archive.CurrentRow Is Nothing Then Return
        Dim archID As String = Sales_Archive.CurrentRow.Cells("ID").Value.ToString()

        Try
            conn.Open()
            ' Siniguradong kasama ang sale_date at total_amount para hindi maging blank
            Dim restoreSales As String = "INSERT INTO sales (sale_date, total_amount, category) " &
                                       "SELECT sale_date, total_amount, category FROM archive WHERE ArchiveID = @id"
            Using cmd As New MySqlCommand(restoreSales, conn)
                cmd.Parameters.AddWithValue("@id", archID)
                cmd.ExecuteNonQuery()
            End Using

            Dim delCmd As New MySqlCommand("DELETE FROM archive WHERE ArchiveID = @id", conn)
            delCmd.Parameters.AddWithValue("@id", archID)
            delCmd.ExecuteNonQuery()

            MessageBox.Show("Sales record restored successfully!")
        Catch ex As Exception
            MessageBox.Show("Restore Failed: " & ex.Message)
        Finally
            conn.Close()
            LoadArchiveData()
        End Try
    End Sub

    ' Button para sa Permanent Delete ng Sales
    Private Sub IconButton2_Click(sender As Object, e As EventArgs) Handles IconButton2.Click
        If Sales_Archive.CurrentRow Is Nothing Then Return
        Dim archID As String = Sales_Archive.CurrentRow.Cells("ID").Value.ToString()
        ExecuteDelete(archID, "Sales")
    End Sub


    ' --- EMPLOYEE ARCHIVE LOGIC ---
    Public Sub LoadEmployeeArchive()
        Try
            conn.Open()
            Dim query As String = "SELECT ArchiveID as 'Archive ID', EmployeeID as 'Employee ID', " &
                                 "FirstName as 'First Name', LastName as 'Last Name', " &
                                 "Position as 'Position', DeletedAt as 'Archived Date' " &
                                 "FROM archive WHERE category = 'Employee' " &
                                 "ORDER BY DeletedAt DESC"

            Dim adapter As New MySqlDataAdapter(query, conn)
            Dim dt As New DataTable
            adapter.Fill(dt)
            Employee_Archive.DataSource = dt

            If Employee_Archive.Rows.Count > 0 Then
                Employee_Archive.FirstDisplayedScrollingRowIndex = Employee_Archive.Rows.Count - 1
            End If

        Catch ex As Exception
            MessageBox.Show("Load Employee Error: " & ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub

    ' Button para sa Restore ng Employee (Dapat itong IconButton3 ay nasa tapat ng Employee grid)
    Private Sub IconButton3_Click(sender As Object, e As EventArgs) Handles IconButton3.Click
        If Employee_Archive.CurrentRow Is Nothing Then Return
        Dim archID As String = Employee_Archive.CurrentRow.Cells("Archive ID").Value.ToString()
        If MsgBox("Restore this employee record?", vbYesNo + vbQuestion) = vbYes Then
            Try
                conn.Open()
                Dim restoreEmp As String = "INSERT INTO employee_table (EmployeeID, FirstName, MiddleName, LastName, Salary, Position, ShiftStart, ShiftEnd) " &
                                           "SELECT EmployeeID, FirstName, MiddleName, LastName, Salary, Position, ShiftStart, ShiftEnd " &
                                           "FROM archive WHERE ArchiveID = @id"

                Using cmdRestore As New MySqlCommand(restoreEmp, conn)
                    cmdRestore.Parameters.AddWithValue("@id", archID)
                    cmdRestore.ExecuteNonQuery()
                End Using

                Dim deleteArchive As String = "DELETE FROM archive WHERE ArchiveID = @id"
                Using cmdDel As New MySqlCommand(deleteArchive, conn)
                    cmdDel.Parameters.AddWithValue("@id", archID)
                    cmdDel.ExecuteNonQuery()
                End Using

                MessageBox.Show("Employee restored successfully!")
            Catch ex As Exception
                MessageBox.Show("Restore Employee Failed: " & ex.Message)
            Finally
                conn.Close()
                LoadEmployeeArchive()
            End Try
        End If
    End Sub

    ' Button para sa Permanent Delete ng Employee (Dapat itong IconButton4 ay nasa tapat ng Employee grid)
    Private Sub IconButton4_Click(sender As Object, e As EventArgs) Handles IconButton4.Click
        If Employee_Archive.CurrentRow Is Nothing Then Return
        Dim archID As String = Employee_Archive.CurrentRow.Cells("Archive ID").Value.ToString()
        ExecuteDelete(archID, "Employee")
    End Sub

    ' SHARED DELETE LOGIC
    Private Sub ExecuteDelete(id As String, type As String)
        If MsgBox("WARNING: Permanently delete this " & type & " record? This cannot be undone.", vbYesNo + vbCritical) = vbYes Then
            Try
                conn.Open()
                Dim deleteQuery As String = "DELETE FROM archive WHERE ArchiveID = @id"
                Using cmd As New MySqlCommand(deleteQuery, conn)
                    cmd.Parameters.AddWithValue("@id", id)
                    cmd.ExecuteNonQuery()
                End Using
                MessageBox.Show(type & " record has been permanently removed.")
            Catch ex As Exception
                MessageBox.Show("Error deleting: " & ex.Message)
            Finally
                conn.Close()
                LoadArchiveData()
                LoadEmployeeArchive()
            End Try
        End If
    End Sub

    Private Sub StyleArchiveGrid()
        With dgvArchive
            .DefaultCellStyle.Font = New Font("Segoe UI", 12)
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 13, FontStyle.Bold)
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .ReadOnly = True
            .AllowUserToAddRows = False
        End With
    End Sub
    Public Sub LoadExpiredArchive()
        Try
            If conn.State = ConnectionState.Closed Then conn.Open()
            Dim dt As New DataTable

            ' Gagamit ng GROUP BY ID para mawala ang duplicates sa display
            Dim query As String = "SELECT ID, PRODUCTNAME, BRAND, STOCK, PRICE, CATEGORY, EXPDATE, STATUS " &
                             "FROM archive WHERE PRODUCTNAME IS NOT NULL AND total_amount IS NULL " &
                             "GROUP BY ID ORDER BY DeletedAt ASC"

            Dim da As New MySqlDataAdapter(query, conn)
            da.Fill(dt)
            dgvArchive.DataSource = dt

            ' AUTOSCROLL: Dadalhin ang view sa pinaka-huling record
            If dgvArchive.Rows.Count > 0 Then
                dgvArchive.FirstDisplayedScrollingRowIndex = dgvArchive.Rows.Count - 1
            End If

            ' Halimbawa sa LoadExpiredArchive
            dgvArchive.DataSource = dt
            For Each col As DataGridViewColumn In dgvArchive.Columns
                col.MinimumWidth = 120 ' Siguradong may sapat na space bawat column para mag-trigger ang scrollbar
            Next

        Catch ex As Exception
            MessageBox.Show("Error loading archive: " & ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub

    Private Sub ApplyGridStyle(dgv As DataGridView)
        With dgv
            ' Mahalaga: I-set ito sa None o DisplayedCells para lumitaw ang scrollbar sa ilalim
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            .ScrollBars = ScrollBars.Both ' Siguraduhin na naka-enable ang horizontal at vertical

            ' Iba pang visual settings para sa malinis na grid
            .ReadOnly = True
            .AllowUserToAddRows = False
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .RowHeadersVisible = False
            .BackgroundColor = Color.White
            .BorderStyle = BorderStyle.None

            ' Header Style
            .ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(41, 128, 185)
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI Semibold", 11)
            .ColumnHeadersHeight = 40
            .EnableHeadersVisualStyles = False

            ' Cell Style
            .DefaultCellStyle.Font = New Font("Segoe UI", 10)
            .AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245)
            .RowTemplate.Height = 30
        End With
    End Sub

    Private Sub ApplyUnifiedStyle(dgv As DataGridView)
        With dgv
            ' Mahalaga: Gawin itong DisplayedCells para pareho sila ng Expired Items
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells
            .ScrollBars = ScrollBars.Both ' Siguraduhin na may scrollbars

            ' Visual styling na katulad ng nasa screenshot mo
            .BackgroundColor = Color.White
            .BorderStyle = BorderStyle.None
            .RowHeadersVisible = False
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .EnableHeadersVisualStyles = False

            ' Header Design: Dark Blue background with White text
            .ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(41, 128, 185)
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI Semibold", 11)
            .ColumnHeadersHeight = 40

            ' Row Design: Clean spacing and alternating colors
            .DefaultCellStyle.Font = New Font("Segoe UI", 10)
            .AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245)
            .RowTemplate.Height = 35
        End With
    End Sub
End Class