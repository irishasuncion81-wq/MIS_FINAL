Imports System.Drawing
Imports System.Windows.Forms
Imports MySql.Data.MySqlClient

Public Class FormFinancials
    Inherits Form

    Private ReadOnly connStr As String = "server=localhost;port=3306;username=root;password=;database=seanta"

    Private dgv As DataGridView
    Private dtpDate As DateTimePicker
    Private txtDescription As TextBox
    Private txtAmount As TextBox
    Private cmbType As ComboBox
    Private btnAdd As Button
    Private btnDelete As Button

    Public Sub New()
        ' Remove form border so it looks natural inside dashboard panel
        Me.FormBorderStyle = FormBorderStyle.None
        Me.TopLevel = False
        Me.Dock = DockStyle.Fill
        InitializeComponent()
        LoadFinancialData()
    End Sub

    Private Sub InitializeComponent()
        ' === Form settings ===
        Me.BackColor = Color.White
        Me.Font = New Font("Segoe UI", 10)

        ' === Date picker ===
        dtpDate = New DateTimePicker With {
        .Location = New Point(20, 20),
        .Width = 150,
        .Format = DateTimePickerFormat.Custom,
        .CustomFormat = "yyyy-MM-dd"
    }

        ' === Description textbox ===
        txtDescription = New TextBox With {
        .Location = New Point(190, 20),
        .Width = 360
    }

        ' === Amount textbox ===
        txtAmount = New TextBox With {
        .Location = New Point(570, 20),
        .Width = 100
    }

        ' === Type dropdown ===
        cmbType = New ComboBox With {
        .Location = New Point(690, 20),
        .Width = 120,
        .DropDownStyle = ComboBoxStyle.DropDownList
    }
        cmbType.Items.AddRange(New String() {"Income", "Expense"})
        cmbType.SelectedIndex = 0

        ' === Add button ===
        btnAdd = New Button With {
        .Text = "Add",
        .Location = New Point(20, 60),
        .Width = 100
    }
        AddHandler btnAdd.Click, AddressOf BtnAdd_Click

        ' === Delete button ===
        btnDelete = New Button With {
        .Text = "Delete Selected",
        .Location = New Point(140, 60),
        .Width = 140
    }
        AddHandler btnDelete.Click, AddressOf BtnDelete_Click

        ' === DataGridView ===
        dgv = New DataGridView With {
        .Location = New Point(20, 110),
        .Size = New Size(820, 420),
        .ReadOnly = True,
        .AllowUserToAddRows = False,
        .SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        .AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
    }

        ' === Add all controls to the form ===
        Me.Controls.AddRange(New Control() {dtpDate, txtDescription, txtAmount, cmbType, btnAdd, btnDelete, dgv})
    End Sub


    Private Sub LoadFinancialData()
        Dim dt As New DataTable()
        Dim sql As String = "SELECT id, `Date`, Description, Amount, Type FROM financial_tracker ORDER BY `Date` DESC, id DESC"

        Using conn As New MySqlConnection(connStr)
            Try
                conn.Open()
                Using cmd As New MySqlCommand(sql, conn)
                    Using da As New MySqlDataAdapter(cmd)
                        da.Fill(dt)
                    End Using
                End Using
            Catch ex As Exception
                MessageBox.Show("Failed to load financial data: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End Try
        End Using

        dgv.DataSource = dt

        If dgv.Columns.Contains("id") Then dgv.Columns("id").Visible = False
        If dgv.Columns.Contains("Date") Then dgv.Columns("Date").HeaderText = "Date"
        If dgv.Columns.Contains("Description") Then dgv.Columns("Description").HeaderText = "Description"
        If dgv.Columns.Contains("Amount") Then
            dgv.Columns("Amount").HeaderText = "Amount"
            dgv.Columns("Amount").DefaultCellStyle.Format = "N2"
            dgv.Columns("Amount").DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight
        End If
        If dgv.Columns.Contains("Type") Then dgv.Columns("Type").HeaderText = "Type"
    End Sub

    Private Sub BtnAdd_Click(sender As Object, e As EventArgs)
        Dim desc = txtDescription.Text.Trim()
        Dim amountDec As Decimal
        If String.IsNullOrWhiteSpace(desc) Then
            MessageBox.Show("Enter a description.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        If Not Decimal.TryParse(txtAmount.Text.Trim(), amountDec) Then
            MessageBox.Show("Enter a valid amount.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning)
            Return
        End If
        Dim type = If(cmbType.SelectedItem IsNot Nothing, cmbType.SelectedItem.ToString(), "Expense")
        Dim dateVal = dtpDate.Value.Date

        Using conn As New MySqlConnection(connStr)
            Try
                conn.Open()
                Using cmd As New MySqlCommand("INSERT INTO financial_tracker (`Date`, Description, Amount, `Type`) VALUES (@d, @desc, @amt, @type)", conn)
                    cmd.Parameters.AddWithValue("@d", dateVal)
                    cmd.Parameters.AddWithValue("@desc", desc)
                    cmd.Parameters.AddWithValue("@amt", amountDec)
                    cmd.Parameters.AddWithValue("@type", type)
                    cmd.ExecuteNonQuery()
                End Using
            Catch ex As Exception
                MessageBox.Show("Failed to add entry: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End Try
        End Using

        txtDescription.Clear()
        txtAmount.Clear()
        LoadFinancialData()
    End Sub

    Private Sub BtnDelete_Click(sender As Object, e As EventArgs)
        If dgv.SelectedRows.Count = 0 Then
            MessageBox.Show("Select a row to delete.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information)
            Return
        End If

        Dim idVal = dgv.SelectedRows(0).Cells("id").Value
        If idVal Is Nothing Then Return

        If MessageBox.Show("Delete selected record?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) <> DialogResult.Yes Then
            Return
        End If

        Using conn As New MySqlConnection(connStr)
            Try
                conn.Open()
                Using cmd As New MySqlCommand("DELETE FROM financial_tracker WHERE id = @id", conn)
                    cmd.Parameters.AddWithValue("@id", Convert.ToInt32(idVal))
                    cmd.ExecuteNonQuery()
                End Using
            Catch ex As Exception
                MessageBox.Show("Delete failed: " & ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error)
                Return
            End Try
        End Using

        LoadFinancialData()
    End Sub
End Class
