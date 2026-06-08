Imports MySql.Data.MySqlClient

Public Class Employee

    Private connStr As String = "server=localhost;port=3306;username=root;password=;database=seanta"
    Private conn As New MySqlConnection(connStr)

    Public Shared ArchiveTable As DataTable

    ' ✅ Load Data On Form Load
    Private Sub Employee_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        LoadEmployees()
        StyleEmployeeGrid()
        LoadTables()
        StyleAcceptedGrid()

        If CurrentUserRole.ToLower() = "manager" Or CurrentUserRole.ToLower() <> "admin" Then
            Delete.Visible = False
        End If
    End Sub

    Private Sub StyleEmployeeGrid()
        With dgvEmployees
            .ReadOnly = True
            .AllowUserToAddRows = False
            .BorderStyle = BorderStyle.None
            .BackgroundColor = Color.White

            ' ✅ ITO ANG SOLUSYON SA SIKSIKAN:
            ' Huwag gamitin ang .Fill kung marami ang columns.
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells

            ' Palawakin ang row height para hindi dikit-dikit ang text
            .RowTemplate.Height = 35

            ' Header Style
            .EnableHeadersVisualStyles = False
            .ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(76, 175, 80) ' Green Header
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 10, FontStyle.Bold)
            .ColumnHeadersHeight = 45

            ' Row Style
            .DefaultCellStyle.SelectionBackColor = Color.FromArgb(200, 230, 201)
            .DefaultCellStyle.SelectionForeColor = Color.Black
            .AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245)
        End With
    End Sub

    Private Sub StyleAcceptedGrid()
        With acceptedemployeedgv
            .ReadOnly = True
            .AllowUserToAddRows = False
            .BorderStyle = BorderStyle.None
            .BackgroundColor = Color.White
            .RowTemplate.Height = 35 ' Mas maluwag na row para madaling basahin

            ' ✅ SOLUSYON SA SIKSIKAN: AllCells para mag-scroll pakanan kung kailangan
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells
            .SelectionMode = DataGridViewSelectionMode.FullRowSelect
            .MultiSelect = False

            ' Header Design (Blue theme para maiba sa Pending Green)
            .EnableHeadersVisualStyles = False
            .ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(41, 128, 185) ' Blue Header
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.White
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 10, FontStyle.Bold)
            .ColumnHeadersHeight = 45
            If .Columns.Contains("EmailAddress") Then .Columns("EmailAddress").Visible = False
            If .Columns.Contains("MiddleName") Then .Columns("MiddleName").Visible = False

            ' Header Style - Blue naman para maiba sa Pending
            .EnableHeadersVisualStyles = False
            .ColumnHeadersDefaultCellStyle.BackColor = Color.DodgerBlue
            .ColumnHeadersDefaultCellStyle.ForeColor = Color.White
        End With
    End Sub
    Private Sub dgvEmployees_CellContentClick(sender As Object, e As DataGridViewCellEventArgs) Handles dgvEmployees.CellContentClick
        If e.RowIndex < 0 Then Return

        Dim colName As String = dgvEmployees.Columns(e.ColumnIndex).Name
        Dim empID As String = dgvEmployees.Rows(e.RowIndex).Cells("EmployeeID").Value.ToString()

        If colName = "Accept" Then
            ' ✅ I-approve ang account
            UpdateAccountStatus(empID, "Approved")
            MessageBox.Show("Employee " & empID & " has been Approved!")
            LoadEmployees() ' Refresh ang listahan

        ElseIf colName = "Reject" Then
            ' ❌ Burahin ang request
            If MessageBox.Show("Reject this request?", "Confirm", MessageBoxButtons.YesNo) = DialogResult.Yes Then
                DeleteRequest(empID)
                MessageBox.Show("Request Rejected and Deleted.")
                LoadEmployees() ' Refresh
            End If
        End If
    End Sub
    Public Sub LoadEmployees()
        Try
            conn.Open()
            ' ✅ I-filter natin para 'Pending' lang ang lumabas para sa Approval view
            Dim query As String = "SELECT EmployeeID, FirstName, MiddleName, LastName, Gender, BirthDate, Age, " &
                             "ContactNo, EmailAddress, City, Province, Address, " &
                             "TitlePosition AS 'Position' " &
                             "FROM register_form WHERE AccountStatus = 'Pending'"

            Dim adapter As New MySqlDataAdapter(query, conn)
            Dim dt As New DataTable
            adapter.Fill(dt)
            dgvEmployees.DataSource = dt
        Catch ex As Exception
            MessageBox.Show("Error loading pending accounts: " & ex.Message)
        Finally
            conn.Close()
            StyleEmployeeGrid()
            AddActionButtons() ' ✅ Tawagin ito dito para laging may buttons
        End Try
    End Sub

    ' ✅ UPDATE EMPLOYEE (Admin/Manager Action)
    Private Sub Update_Click(sender As Object, e As EventArgs) Handles Update.Click
        If MessageBox.Show("Are you sure you want to update this employee's info?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) = DialogResult.Yes Then
            Try
                conn.Open()
                ' Update logic para sa existing employees
                Dim query As String = "UPDATE register_form SET " &
                     "FirstName=@FirstName, MiddleName=@MiddleName, LastName=@LastName, " &
                     "EmailAddress=@EmailAddress, ContactNo=@ContactNo, " &
                     "TitlePosition=@Position " &
                     "WHERE EmployeeID=@EmployeeID"

                Using cmd As New MySqlCommand(query, conn)
                    cmd.Parameters.AddWithValue("@EmployeeID", TextBox1.Text)
                    cmd.Parameters.AddWithValue("@FirstName", TextBox2.Text)
                    cmd.Parameters.AddWithValue("@MiddleName", TextBox4.Text)
                    cmd.Parameters.AddWithValue("@LastName", TextBox3.Text)
                    cmd.Parameters.AddWithValue("@Salary", Convert.ToDecimal(TextBox5.Text))
                    cmd.Parameters.AddWithValue("@Position", Roles.Text)
                    cmd.Parameters.AddWithValue("@ShiftStart", ComboBox1.Text)
                    cmd.Parameters.AddWithValue("@ShiftEnd", ComboBox2.Text)

                    cmd.ExecuteNonQuery()
                    MessageBox.Show("Employee Updated Successfully! ✅")
                End Using
            Catch ex As Exception
                MessageBox.Show("Update Error: " & ex.Message)
            Finally
                conn.Close()
                LoadEmployees() ' Refresh ang table para makita ang pagbabago
                ClearFields()   ' Optional: Burahin ang laman ng textboxes pagkatapos
            End Try
        End If
    End Sub

    Private Sub ClearFields()
        TextBox1.Clear()
        TextBox2.Clear()
        TextBox3.Clear()
        TextBox4.Clear()
        TextBox5.Clear()
        Roles.SelectedIndex = -1
        ComboBox1.SelectedIndex = -1
        ComboBox2.SelectedIndex = -1
        TextBox1.ReadOnly = False ' Ibalik sa normal para sa bagong input
    End Sub

    Private Sub Delete_Click(sender As Object, e As EventArgs) Handles Delete.Click
        ' 1. Siguraduhin na may naka-select o may laman ang EmployeeID box
        If dgvEmployees.SelectedRows.Count = 0 AndAlso String.IsNullOrEmpty(TextBox1.Text) Then
            MessageBox.Show("Please select an employee to delete/archive.")
            Exit Sub
        End If

        If MsgBox("Archive this employee? They will no longer be able to log in.", vbYesNo + vbQuestion, "Confirm Archive") = vbNo Then Exit Sub

        Try
            If conn.State = ConnectionState.Closed Then conn.Open()

            ' Kunin ang ID mula sa Textbox o Selected Row
            Dim targetID As String = If(dgvEmployees.SelectedRows.Count > 0,
                                    dgvEmployees.SelectedRows(0).Cells("EmployeeID").Value.ToString(),
                                    TextBox1.Text.Trim())

            ' 2. ARCHIVE: Ilipat muna ang details sa archive table
            ' Siguraduhin na ang column names sa SELECT ay tumutugma sa register_form
            Dim archiveQuery As String = "INSERT INTO archive (EmployeeID, FirstName, LastName, Position, category, DeletedAt) " &
                                     "SELECT EmployeeID, FirstName, LastName, TitlePosition, 'Employee', NOW() " &
                                     "FROM register_form WHERE EmployeeID = @id"

            Using archCmd As New MySqlCommand(archiveQuery, conn)
                archCmd.Parameters.AddWithValue("@id", targetID)
                archCmd.ExecuteNonQuery()
            End Using

            ' 3. DELETE: Burahin sa main table para hindi na makapag-login
            ' Kapag wala na ito sa register_form, 'Invalid Login' na ang lalabas sa kanila.
            Dim deleteQuery As String = "DELETE FROM register_form WHERE EmployeeID = @id"
            Using delCmd As New MySqlCommand(deleteQuery, conn)
                delCmd.Parameters.AddWithValue("@id", targetID)
                delCmd.ExecuteNonQuery()
            End Using

            MessageBox.Show("Employee archived and login access revoked successfully ✅")

        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message)
        Finally
            conn.Close()
            LoadTables() ' I-refresh ang grid para makita ang pagbabago
            ClearFields() ' Linisin ang textboxes sa gilid
        End Try
    End Sub

    Public Sub LoadTables()
        Try
            If conn.State = ConnectionState.Closed Then conn.Open()

            ' 1. PENDING
            Dim dt1 As New DataTable
            Using adp1 As New MySqlDataAdapter("SELECT EmployeeID, FirstName, MiddleName, LastName, Gender, Address, BirthDate, Age, ContactNo, EmailAddress, TitlePosition AS 'Position' FROM register_form WHERE AccountStatus = 'Pending'", conn)
                adp1.Fill(dt1)
            End Using
            dgvEmployees.DataSource = dt1

            ' 2. APPROVED
            Dim dt2 As New DataTable

            Dim approvedQuery As String = "SELECT EmployeeID, FirstName, MiddleName, LastName, Gender, Address, BirthDate, Age, ContactNo, EmailAddress, " &
                                     "COALESCE(Salary, 'Pending') AS 'Salary', " &
                                     "COALESCE(ShiftStart, 'Pending') AS 'StartShift', " &
                                     "COALESCE(ShiftEnd, 'Pending') AS 'EndShift', " &
                                     "TitlePosition AS 'Position' " &
                                     "FROM register_form " &
                                     "WHERE AccountStatus = 'Approved' AND EmployeeID <> @me"

            Using cmd As New MySqlCommand(approvedQuery, conn)
                ' CurrentUserID ay dapat nasa Module mo para hindi ito mag-error
                cmd.Parameters.AddWithValue("@me", CurrentUserID)

                Using adp2 As New MySqlDataAdapter(cmd)
                    adp2.Fill(dt2) ' Dito ipapasok ang data sa dt2
                End Using
            End Using
            acceptedemployeedgv.DataSource = dt2

            ' Ayusin ang DisplayIndex para sigurado ang pwesto
            If dgvEmployees.Columns.Contains("Address") Then dgvEmployees.Columns("Address").DisplayIndex = 5
            If dgvEmployees.Columns.Contains("BirthDate") Then dgvEmployees.Columns("BirthDate").DisplayIndex = 6

        Catch ex As Exception
            MessageBox.Show(ex.Message)
        Finally
            conn.Close()
            AddActionButtons() ' Isang beses lang tatawagin
        End Try
    End Sub

    Private Sub acceptedemployeedgv_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles acceptedemployeedgv.CellClick
        If e.RowIndex >= 0 Then
            Dim row As DataGridViewRow = acceptedemployeedgv.Rows(e.RowIndex)

            ' I-map ang bawat column value sa tamang Textbox sa gilid
            TextBox1.Text = row.Cells("EmployeeID").Value.ToString()
            TextBox2.Text = row.Cells("FirstName").Value.ToString()
            TextBox3.Text = row.Cells("MiddleName").Value.ToString()
            TextBox4.Text = row.Cells("LastName").Value.ToString()
            TextBox6.Text = row.Cells("Address").Value.ToString()


            Roles.Text = row.Cells("Position").Value.ToString()

            ' Gawing ReadOnly ang EmployeeID para hindi aksidenteng mabago
            TextBox1.ReadOnly = True
        End If
    End Sub

    Private Sub SetupApprovalButtons()
        ' Siguraduhin na hindi doble ang columns kapag nag-refresh
        If dgvEmployees.Columns.Contains("Accept") Then dgvEmployees.Columns.Remove("Accept")
        If dgvEmployees.Columns.Contains("Reject") Then dgvEmployees.Columns.Remove("Reject")

        ' ✅ Gawa ng Accept Button Column
        Dim btnAccept As New DataGridViewButtonColumn()
        btnAccept.HeaderText = "Action"
        btnAccept.Text = "Accept"
        btnAccept.Name = "Accept"
        btnAccept.UseColumnTextForButtonValue = True
        btnAccept.FlatStyle = FlatStyle.Flat
        btnAccept.DefaultCellStyle.BackColor = Color.ForestGreen
        btnAccept.DefaultCellStyle.ForeColor = Color.White
        dgvEmployees.Columns.Add(btnAccept)

        ' ✅ Gawa ng Reject Button Column
        Dim btnReject As New DataGridViewButtonColumn()
        btnReject.HeaderText = "Action"
        btnReject.Text = "Reject"
        btnReject.Name = "Reject"
        btnReject.UseColumnTextForButtonValue = True
        btnReject.FlatStyle = FlatStyle.Flat
        btnReject.DefaultCellStyle.BackColor = Color.Crimson
        btnReject.DefaultCellStyle.ForeColor = Color.White
        dgvEmployees.Columns.Add(btnReject)
    End Sub

    Private Sub dgvApprovalQueue_CellContentClick(sender As Object, e As DataGridViewCellEventArgs)
        ' Tiyakin na button ang na-click at hindi header
        If e.RowIndex < 0 Then Return

        Dim selectedID As String = dgvEmployees.Rows(e.RowIndex).Cells("EmployeeID").Value.ToString()
        Dim colName As String = dgvEmployees.Columns(e.ColumnIndex).Name

        If colName = "Accept" Then
            ' ✅ ACCEPT LOGIC: I-update ang status sa Approved
            UpdateAccountStatus(selectedID, "Approved")
            MessageBox.Show("Employee Accepted! ✅")

        ElseIf colName = "Reject" Then
            ' ✅ REJECT LOGIC: Burahin ang request sa database
            If MessageBox.Show("Are you sure you want to REJECT and DELETE this request?", "Confirm", MessageBoxButtons.YesNo) = DialogResult.Yes Then
                DeleteRequest(selectedID)
            End If
        End If
    End Sub

    ' Sub para sa pag-approve
    Private Sub UpdateAccountStatus(id As String, status As String)
        Try
            conn.Open()
            Dim query As String = "UPDATE register_form SET AccountStatus = @status WHERE EmployeeID = @id"
            Using cmd As New MySqlCommand(query, conn)
                cmd.Parameters.AddWithValue("@status", status)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.ExecuteNonQuery()
            End Using
        Finally
            conn.Close()
            LoadTables()
        End Try
    End Sub

    Private Sub DeleteRequest(id As String)
        Try
            conn.Open()
            Dim query As String = "DELETE FROM register_form WHERE EmployeeID = @id"
            Using cmd As New MySqlCommand(query, conn)
                cmd.Parameters.AddWithValue("@id", id)
                cmd.ExecuteNonQuery()
            End Using
        Finally
            conn.Close()
            LoadTables()
        End Try
    End Sub

    Private Sub AddActionButtons()
        ' Iwasan ang pagdodoble ng buttons kapag nag-refresh
        If dgvEmployees.Columns.Contains("Accept") Then dgvEmployees.Columns.Remove("Accept")
        If dgvEmployees.Columns.Contains("Reject") Then dgvEmployees.Columns.Remove("Reject")

        ' ✅ Accept Button
        Dim btnAccept As New DataGridViewButtonColumn()
        btnAccept.Name = "Accept"
        btnAccept.HeaderText = "Approval"
        btnAccept.Text = "Accept"
        btnAccept.UseColumnTextForButtonValue = True
        btnAccept.FlatStyle = FlatStyle.Flat
        btnAccept.DefaultCellStyle.BackColor = Color.ForestGreen
        btnAccept.DefaultCellStyle.ForeColor = Color.White
        dgvEmployees.Columns.Add(btnAccept)

        ' ✅ Reject Button
        Dim btnReject As New DataGridViewButtonColumn()
        btnReject.Name = "Reject"
        btnReject.HeaderText = "Action"
        btnReject.Text = "Reject"
        btnReject.UseColumnTextForButtonValue = True
        btnReject.FlatStyle = FlatStyle.Flat
        btnReject.DefaultCellStyle.BackColor = Color.Crimson
        btnReject.DefaultCellStyle.ForeColor = Color.White
        dgvEmployees.Columns.Add(btnReject)
    End Sub

End Class
