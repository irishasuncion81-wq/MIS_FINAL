Imports MySql.Data.MySqlClient
Imports System.Text.RegularExpressions
Public Class CRTACCT
    Dim conn As New MySqlConnection("server=localhost;port=3306;username=root;password=;database=seanta")

    Public Sub New()
        InitializeComponent()
        Me.Text = String.Empty
        Me.ControlBox = False
        Me.DoubleBuffered = True
        Me.MaximizedBounds = Screen.PrimaryScreen.WorkingArea

        TextBox5.ReadOnly = True

        Label31.Text = "Password must be at least 8 characters" & vbCrLf &
           "and include uppercase, lowercase, number and special character"
        Label31.Visible = False
        Label31.ForeColor = Color.Red
        Label31.AutoSize = True
    End Sub

    ' ✅ FIXED: Added Handles btnSubmit.Click so it actually runs
    Private Sub btnSubmit_Click(sender As Object, e As EventArgs) Handles btnSubmit.Click
        ' === Confirm submission ===
        If MsgBox("Submit registration form?", vbYesNo + vbQuestion, "Confirm") = vbYes Then

            If String.IsNullOrWhiteSpace(TextBox1.Text) OrElse      ' First Name *
           String.IsNullOrWhiteSpace(TextBox3.Text) OrElse      ' Middle Name *
           String.IsNullOrWhiteSpace(TextBox2.Text) OrElse      ' Last Name *
           (Not RadioButton1.Checked And Not RadioButton2.Checked) OrElse  ' Gender *
           String.IsNullOrWhiteSpace(TextBox5.Text) OrElse      ' Age *
           String.IsNullOrWhiteSpace(TextBox11.Text) OrElse     ' Username *
           String.IsNullOrWhiteSpace(TextBox12.Text) OrElse     ' Password *
           String.IsNullOrWhiteSpace(ComboBox1.Text) OrElse     ' Title Position *
           String.IsNullOrWhiteSpace(TextBox8.Text) Then        ' Email Address *

                MessageBox.Show("Please fill in all required fields marked with *." & vbCrLf &
                            "Required: First Name*, Middle Name*, Last Name*, Gender*, Age*, Birthdate*, Username*, Password*, Title Position*, Email Address*.",
                            "Missing Info", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Exit Sub
            End If

            ' ==== Email Validation ====

            Dim emailInput As String = TextBox7.Text.Trim()
            ' Pattern na tumatanggap ng standard emails (e.g., name@domain.com)
            Dim emailPattern As String = "^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$"

            If Not Regex.IsMatch(emailInput, emailPattern) Then
                MessageBox.Show("Please enter a valid email address (e.g., name@example.com).", "Invalid Email", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Exit Sub
            End If
            '=== Strenght Password ====
            Dim pwd As String = TextBox12.Text
            If pwd.Length < 8 OrElse
               Not Regex.IsMatch(pwd, "[A-Z]") OrElse
               Not Regex.IsMatch(pwd, "[a-z]") OrElse
               Not Regex.IsMatch(pwd, "[0-9]") OrElse
               Not Regex.IsMatch(pwd, "[!@#$%^&*(),.?""{}|<>]") Then
                MessageBox.Show("Password must be at least 8 characters and include uppercase, lowercase, number, and special character.", "Weak Password", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Exit Sub

            End If
            ' 1. Kunin muna ang computed age mula sa DateTimePicker
            Dim birthDate As DateTime = DateTimePicker1.Value
            Dim age As Integer = DateTime.Now.Year - birthDate.Year
            If birthDate > DateTime.Now.AddYears(-age) Then age -= 1

            If age < 18 Then
                MessageBox.Show("Your age is not applicable for this job.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                Exit Sub
            Else
                MessageBox.Show("Age is applicable!", "Valid Age", MessageBoxButtons.OK, MessageBoxIcon.Information)
            End If

            ' 2. I-declare ang variable para sa input validation
            Dim inputAge As Integer
                ' Gamitin ang TryParse para hindi mag-crash kung may maling text
                If Integer.TryParse(TextBox5.Text.Trim(), inputAge) Then
                    ' I-compare ang manual input sa computed age mula sa Birthdate
                    If inputAge <> age Then
                        MessageBox.Show("Age does not match Birthdate.", "Invalid Age", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                        Exit Sub
                    End If
                Else
                    ' Lalabas ito kung ang nababasa ay "Cavite City" o anumang hindi numero
                    MessageBox.Show("Please enter a valid number for Age.", "Input Error", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                    Exit Sub
                End If


            End If
            Try
            conn.Open()

            ' === Check for duplicate username ===
            Dim checkCmd As New MySqlCommand("SELECT COUNT(*) FROM register_form WHERE UserName = @UserName", conn)
            checkCmd.Parameters.AddWithValue("@UserName", TextBox11.Text.Trim())
            Dim exists As Integer = Convert.ToInt32(checkCmd.ExecuteScalar())

            If exists > 0 Then
                MessageBox.Show("Username already exists. Please choose another one.", "Duplicate Username", MessageBoxButtons.OK, MessageBoxIcon.Warning)
                conn.Close()
                Exit Sub
            End If

            ' === Determine gender ===
            Dim selectedGender As String = If(RadioButton1.Checked, "Male", If(RadioButton2.Checked, "Female", ""))

            ' === Insert query ===
            Dim query As String = "
                                INSERT INTO register_form (
                                FirstName, MiddleName, LastName, Gender, Age, ContactNo, EmailAddress,
                                Address, BirthDate, City, Province, TitlePosition, UserName, Password, AccountStatus
                                ) VALUES (
                                @FirstName, @MiddleName, @LastName, @Gender, @Age, @ContactNo, @EmailAddress,
                                @Address, @BirthDate, @City, @Province, @TitlePosition, @UserName, @Password, 'Pending'
                                )"

            Dim cmd As New MySqlCommand(query, conn)
            cmd.Parameters.AddWithValue("@FirstName", TextBox1.Text.Trim())
            cmd.Parameters.AddWithValue("@MiddleName", TextBox3.Text.Trim())
            cmd.Parameters.AddWithValue("@LastName", TextBox2.Text.Trim())
            cmd.Parameters.AddWithValue("@Gender", selectedGender)
            cmd.Parameters.AddWithValue("@Age", If(String.IsNullOrWhiteSpace(TextBox5.Text), DBNull.Value, CInt(TextBox5.Text)))
            cmd.Parameters.AddWithValue("@ContactNo", TextBox6.Text.Trim())
            cmd.Parameters.AddWithValue("@EmailAddress", TextBox7.Text.Trim())
            cmd.Parameters.AddWithValue("@Address", TextBox8.Text.Trim())
            cmd.Parameters.AddWithValue("@BirthDate", DateTimePicker1.Value.ToString("yyyy-MM-dd"))
            cmd.Parameters.AddWithValue("@City", TextBox4.Text.Trim())
            cmd.Parameters.AddWithValue("@Province", TextBox10.Text.Trim())
            cmd.Parameters.AddWithValue("@TitlePosition", ComboBox1.Text.Trim())
            cmd.Parameters.AddWithValue("@UserName", TextBox11.Text.Trim())
            cmd.Parameters.AddWithValue("@Password", TextBox12.Text.Trim())

            ' === Execute insert ===
            Dim i As Integer = cmd.ExecuteNonQuery()
            If i > 0 Then
                MessageBox.Show("You are under evaluation, please wait...", "Thank you!", MessageBoxButtons.OK, MessageBoxIcon.Information)
                Dim loginForm As New LOG_IN()
                loginForm.Show()
                Me.Hide()
            End If

        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message, "Registration Failed", MessageBoxButtons.OK, MessageBoxIcon.Error)
        Finally
            conn.Close()
        End Try

    End Sub

    Private Sub DateTimePicker1_ValueChanged(sender As Object, e As EventArgs) Handles DateTimePicker1.ValueChanged
        ' Kunin ang petsa ngayon at ang piniling bday
        Dim birthDate As DateTime = DateTimePicker1.Value
        Dim today As DateTime = DateTime.Now

        ' Basic subtraction ng years
        Dim age As Integer = today.Year - birthDate.Year

        ' ✅ I-check kung nag-birthday na siya ngayong taon. 
        ' Kung hindi pa, bawasan ng isa ang age.
        If birthDate > today.AddYears(-age) Then
            age -= 1
        End If

        ' I-display ang resulta sa Age TextBox
        TextBox5.Text = age.ToString()
    End Sub
    Private Sub btnBack_Click(sender As Object, e As EventArgs) Handles btnBack.Click
        ' Gawa ng bagong instance ng LogIn form
        Dim login As New LOG_IN()
        login.Show()

        ' Isara ang kasalukuyang Form (CRTACCT)
        Me.Close()
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Application.Exit()
    End Sub

    Private Sub btnMinimize_Click_1(sender As Object, e As EventArgs) Handles btnMinimize.Click
        WindowState = FormWindowState.Minimized
    End Sub

    Private Sub Label31_Click(sender As Object, e As EventArgs) Handles Label31.Click

    End Sub
End Class
