Imports FontAwesome.Sharp
Imports System.Data.SqlClient
Imports MySql.Data.MySqlClient
Public Class FormStore
    Dim conn As New MySqlConnection("server=localhost;port=3306;username=root;password=;database=seanta")
    Dim i As Integer
    Dim dr As MySqlDataReader
    Private currentBtn As IconButton

    Private Sub FormStore_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        DGV_Load()
        StyleInventoryGrid()

        If CurrentUserRole.ToLower() = "manager" Or CurrentUserRole.ToLower() <> "admin" Then
            btnDelete.Visible = False
        End If
    End Sub

    Private Sub StyleInventoryGrid()
        With DataGridView1
            ' Make the grid fill its container so it becomes visually larger
            .Dock = DockStyle.Fill
            .Anchor = AnchorStyles.Top Or AnchorStyles.Bottom Or AnchorStyles.Left Or AnchorStyles.Right

            ' Use Fill so columns expand to available width
            .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill

            ' Larger, readable fonts and header
            .DefaultCellStyle.Font = New Font("Segoe UI", 16)
            .ColumnHeadersDefaultCellStyle.Font = New Font("Segoe UI", 18, FontStyle.Bold)

            ' Taller header and much taller rows for better visual density
            .ColumnHeadersHeight = 52
            .RowTemplate.Height = 120
            .RowHeadersVisible = False

            ' Keep other styling consistent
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

            ' Prevent row height resizing by users (keeps layout stable)
            .AllowUserToResizeRows = False

            ' Prevent row height resizing by users (keeps layout stable)
            .AllowUserToResizeRows = False

            ' Prevent row height resizing by users (keeps layout stable)
            .AllowUserToResizeRows = False

            ' Prevent row height resizing by users (keeps layout stable)
            .AllowUserToResizeRows = False
        End With
    End Sub
    ' Activate tab button with custom color
    Private Sub ActivateButton(senderBtn As Object, customColor As Color)
        If senderBtn IsNot Nothing Then
            DisableButton()
            currentBtn = CType(senderBtn, IconButton)
            currentBtn.BackColor = Color.FromArgb(255, 204, 226, 203)
            currentBtn.ForeColor = customColor
            currentBtn.TextAlign = ContentAlignment.MiddleCenter
            currentBtn.IconColor = customColor
            currentBtn.TextImageRelation = TextImageRelation.ImageAboveText
            currentBtn.ImageAlign = ContentAlignment.MiddleCenter
        End If
    End Sub

    ' Reset previous button style
    Private Sub DisableButton()
        If currentBtn IsNot Nothing Then
            currentBtn.BackColor = Color.White
            currentBtn.ForeColor = Color.Black
            currentBtn.TextAlign = ContentAlignment.MiddleCenter
            currentBtn.IconColor = Color.Gainsboro
            currentBtn.TextImageRelation = TextImageRelation.ImageAboveText
            currentBtn.ImageAlign = ContentAlignment.MiddleCenter
        End If
    End Sub
    Public Sub DGV_Load()
        DataGridView1.Rows.Clear()
        Try
            conn.Open()
            Dim cmd As New MySqlCommand("SELECT * FROM sales", conn)
            dr = cmd.ExecuteReader
            While dr.Read
                Dim saleDateStr As String = ""
                If Not IsDBNull(dr.Item("sale_date")) Then
                    Try
                        saleDateStr = CDate(dr.Item("sale_date")).ToString("yyyy-MM-dd")
                    Catch
                        saleDateStr = dr.Item("sale_date").ToString()
                    End Try
                End If

                DataGridView1.Rows.Add(dr.Item("id"), saleDateStr, dr.Item("total_amount"), dr.Item("category"))
            End While
        Catch ex As Exception
            MsgBox(ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub
    Public Sub Clear()
        txtID.Clear()
        txtSalesDate.Value = Today
        txtTotalAmount.Clear()
        ComboBox_Category.Text = ""
    End Sub

    Private Sub DataGridView1_CellClick(sender As Object, e As DataGridViewCellEventArgs) Handles DataGridView1.CellClick
        If DataGridView1.CurrentRow Is Nothing Then Return

        txtID.Text = DataGridView1.CurrentRow.Cells(0).Value?.ToString()

        Dim cellVal = DataGridView1.CurrentRow.Cells(1).Value
        If cellVal IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(cellVal.ToString()) Then
            Try
                ' If grid stores a yyyy-MM-dd string, parse; if a Date, cast.
                txtSalesDate.Value = Date.Parse(cellVal.ToString())
            Catch
                ' fallback to Today
                txtSalesDate.Value = Today
            End Try
        Else
            txtSalesDate.Value = Today
        End If

        txtTotalAmount.Text = DataGridView1.CurrentRow.Cells(2).Value?.ToString()
        ComboBox_Category.Text = DataGridView1.CurrentRow.Cells(3).Value?.ToString()

        txtID.ReadOnly = True
    End Sub

    Private Sub btnUpdate_Click(sender As Object, e As EventArgs) Handles btnUpdate.Click
        Update()
        Clear()
        DGV_Load()
    End Sub

    Overloads Sub Update()
        If MsgBox("Are you sure you want to update this record?", vbYesNo + vbQuestion) = vbYes Then
            Try
                conn.Open()

                Dim cmd As New MySqlCommand("UPDATE `sales` SET `sale_date`= @sale_date, `total_amount`= @total_amount, `category`= @category WHERE `id`= @id", conn)
                cmd.Parameters.Clear()
                cmd.Parameters.AddWithValue("@id", txtID.Text)
                cmd.Parameters.AddWithValue("@sale_date", CDate(txtSalesDate.Text))
                cmd.Parameters.AddWithValue("@total_amount", CDec(txtTotalAmount.Text))
                cmd.Parameters.AddWithValue("@category", ComboBox_Category.Text)

                i = cmd.ExecuteNonQuery
                If i > 0 Then
                    MessageBox.Show("Record Updated!, Thank You!", "SEANDOG", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Else
                    MessageBox.Show("Record does NOT Update!, Please Try Again!", "ERROR", MessageBoxButtons.OK, MessageBoxIcon.Error)
                End If
            Catch ex As Exception
                MessageBox.Show(ex.Message)
            Finally
                conn.Close()
            End Try
        Else
            Return
        End If

    End Sub

    Public Sub Delete()
        If String.IsNullOrEmpty(txtID.Text) Then
            MessageBox.Show("Please select a record from the table first.", "Selection Required", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If

        Dim result As DialogResult = MessageBox.Show("Are you sure you want to delete and ARCHIVE this transaction?",
                                               "Confirm Archive", MessageBoxButtons.YesNo, MessageBoxIcon.Question)

        If result = DialogResult.Yes Then
            Try
                conn.Open()

                ' STEP 1: I-map ang Sales data sa TAMA at SPECIFIC columns sa Archive Table
                ' Gagamitin natin ang sale_date, total_amount, at category columns sa archive table.
                Dim archiveQuery As String = "INSERT INTO archive (EmployeeID, sale_date, total_amount, category, DeletedAt) " &
                                       "VALUES (@id, @sdate, @amt, @cat, NOW())"

                Using cmdArchive As New MySqlCommand(archiveQuery, conn)
                    cmdArchive.Parameters.AddWithValue("@id", txtID.Text)
                    cmdArchive.Parameters.AddWithValue("@sdate", txtSalesDate.Value.ToString("yyyy-MM-dd")) ' Map sa sale_date column
                    cmdArchive.Parameters.AddWithValue("@amt", CDec(txtTotalAmount.Text)) ' Map sa total_amount column
                    cmdArchive.Parameters.AddWithValue("@cat", ComboBox_Category.Text) ' Map sa category column
                    cmdArchive.ExecuteNonQuery()
                End Using

                ' STEP 2: Burahin sa main sales table
                Dim deleteQuery As String = "DELETE FROM sales WHERE ID = @id"
                Using cmdDelete As New MySqlCommand(deleteQuery, conn)
                    cmdDelete.Parameters.AddWithValue("@id", txtID.Text)
                    i = cmdDelete.ExecuteNonQuery()
                End Using

                If i > 0 Then
                    MessageBox.Show("Transaction moved to Archive!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information)
                End If

            Catch ex As Exception
                MessageBox.Show("Database Error: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
            Finally
                conn.Close()
                Clear()
                DGV_Load()
            End Try
        End If
    End Sub

    Private Sub btnDelete_Click(sender As Object, e As EventArgs) Handles btnDelete.Click
        Delete()
        Clear()
    End Sub

    Private Sub btnSale_Click(sender As Object, e As EventArgs)
        Dim ChildForm As New AllSales
        ChildForm.Show()
        ActivateButton(sender, RGBColors.color3)
    End Sub

    Private Sub ComboBox_Category_DropDown(sender As Object, e As EventArgs) Handles ComboBox_Category.DropDown
        ComboBox_Category.DropDownStyle = ComboBoxStyle.DropDownList
    End Sub

    Private Sub Panel2_Paint(sender As Object, e As PaintEventArgs) Handles Panel2.Paint

    End Sub
End Class