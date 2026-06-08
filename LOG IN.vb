Imports MySql.Data.MySqlClient
Imports FontAwesome.Sharp
Imports System.Drawing.Text

Public Class LOG_IN
    Dim conn As New MySqlConnection("server=localhost;port=3306;username=root;password=;database=seanta")

    ' Store the real password char
    Private Const PASSWORD_CHAR As Char = "•"c

    Public Sub New()
        InitializeComponent()

        Me.Text = String.Empty
        Me.ControlBox = False
        Me.DoubleBuffered = True
        Me.MaximizedBounds = Screen.PrimaryScreen.WorkingArea

        ' Set textbox password character
        TextBox2.PasswordChar = PASSWORD_CHAR

        ' Eye icon settings
        ToggleEye.IconChar = IconChar.Eye
        ToggleEye.Cursor = Cursors.Hand
        ToggleEye.Visible = False
        ToggleEye.TabStop = False
    End Sub



    Private Sub LogIn_Click(sender As Object, e As EventArgs) Handles LogIn.Click

        If MsgBox("Proceed with login?", vbYesNo + vbQuestion, "Confirm") = vbNo Then Exit Sub
        Dim pwd As String = TextBox2.Text.Trim()
        'If pwd.Length < 8 OrElse
        '  Not System.Text.RegularExpressions.Regex.IsMatch(pwd, "[A-Z]") OrElse
        ' Not System.Text.RegularExpressions.Regex.IsMatch(pwd, "[a-z]") OrElse
        'Not System.Text.RegularExpressions.Regex.IsMatch(pwd, "[0-9]") OrElse
        'Not System.Text.RegularExpressions.Regex.IsMatch(pwd, "[!@#$%^&*(),.?""{}|<>]") Then
        'MessageBox.Show("Password must be at least 8 characters and include uppercase, lowercase, number, and special character.", "Weak Password")
        'Exit Sub
        'End If
        Try
            conn.Open()

            Dim query As String = "
                SELECT FirstName, LastName, TitlePosition 
                FROM register_form 
                WHERE TRIM(UserName) = @UserName 
                AND TRIM(Password) = @Password 
                AND AccountStatus = 'Approved'
            "

            Dim cmd As New MySqlCommand(query, conn)
            cmd.Parameters.AddWithValue("@UserName", TextBox1.Text.Trim())
            cmd.Parameters.AddWithValue("@Password", TextBox2.Text.Trim())

            Dim reader As MySqlDataReader = cmd.ExecuteReader()

            If reader.Read() Then
                ' ✅ SUCCESS: Approved account found
                CurrentUserName = reader("FirstName").ToString() & " " & reader("LastName").ToString()
                CurrentUserRole = reader("TitlePosition").ToString()
                Main.Show()
                Me.Hide()
            Else
                ' ❌ FAILED: Either wrong credentials OR not yet approved
                reader.Close() ' Isara muna ang reader para makapag-execute ng panibagong check

                ' Check natin kung pending ba talaga ang account
                Dim checkStatusCmd As New MySqlCommand("SELECT AccountStatus FROM register_form WHERE UserName=@User", conn)
                checkStatusCmd.Parameters.AddWithValue("@User", TextBox1.Text.Trim())
                Dim status = checkStatusCmd.ExecuteScalar()

                If status IsNot Nothing AndAlso status.ToString() = "Pending" Then
                    MessageBox.Show("Your account is still pending approval. Please contact the Admin.", "Pending Approval")
                Else
                    MessageBox.Show("Invalid username or password.", "Login Failed")
                End If
            End If

            ' ✅ ITO ANG NAWALA: Catch block para sa error handling
        Catch ex As Exception
            MessageBox.Show("Database Error: " & ex.Message, "Error")

            ' ✅ ITO ANG NAWALA: Finally block para siguradong laging sarado ang connection
        Finally
            If conn.State = ConnectionState.Open Then conn.Close()
        End Try
    End Sub

    Private Sub CreateAccount_Click(sender As Object, e As EventArgs) Handles CreateAccount.Click
        Dim registerForm As New CRTACCT()
        registerForm.Show()
        Me.Hide()
    End Sub

    Private Sub btnMinimize_Click(sender As Object, e As EventArgs) Handles btnMinimize.Click
        WindowState = FormWindowState.Minimized
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Application.Exit()
    End Sub

    ' Show/hide eye based on text
    Private Sub TextBox2_TextChanged(sender As Object, e As EventArgs) Handles TextBox2.TextChanged
        ToggleEye.Visible = TextBox2.Text.Length > 0
        If TextBox2.Text.Length = 0 Then
            TextBox2.PasswordChar = PASSWORD_CHAR
            ToggleEye.IconChar = IconChar.Eye
        End If
    End Sub

    ' Toggle password visibility
    Private Sub ToggleEye_Click(sender As Object, e As EventArgs) Handles ToggleEye.Click
        If TextBox2.PasswordChar = PASSWORD_CHAR Then
            ' SHOW password
            TextBox2.PasswordChar = ControlChars.NullChar
            ToggleEye.IconChar = IconChar.EyeSlash
        Else
            ' HIDE password
            TextBox2.PasswordChar = PASSWORD_CHAR
            ToggleEye.IconChar = IconChar.Eye
        End If
    End Sub

    Private Sub ToggleEye_Enter(sender As Object, e As EventArgs) Handles TextBox2.Enter
        ToggleEye.Visible = True
    End Sub

End Class
