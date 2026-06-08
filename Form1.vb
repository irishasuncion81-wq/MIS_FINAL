Imports System.Runtime.InteropServices
Imports FontAwesome.Sharp

Public Class Main
    Dim currentBtn As IconButton
    Dim leftBorderBtn As Panel
    Private currentchildForm As Form

    Public Sub New()
        InitializeComponent()

        ' Enable Scrollbar sa Sidebar
        PanelMenu.AutoScroll = True

        ' Iwasan ang horizontal scrollbar, vertical lang dapat
        PanelMenu.HorizontalScroll.Maximum = 0
        PanelMenu.HorizontalScroll.Visible = False
        PanelMenu.AutoScrollMinSize = New Size(0, 0)

        ' Initialize left border highlight
        leftBorderBtn = New Panel()
        leftBorderBtn.Size = New Size(7, 60)
        PanelMenu.Controls.Add(leftBorderBtn)

        ' Drag form
        Me.Text = String.Empty
        Me.ControlBox = False
        Me.DoubleBuffered = True
        Me.MaximizedBounds = Screen.PrimaryScreen.WorkingArea
    End Sub

    ' ================= FORM LOAD =================
    Private Sub Main_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ' Display User Info
        lblUserAccount.Text = CurrentUserName
        lblRole.Text = CurrentUserRole

        ' 1. I-reset muna lahat sa False (Security First)
        btnDashboard.Visible = False
        btnStore.Visible = False ' Palitan ang pangalan kung IconButton2 ito
        btnInventory.Visible = False
        IconButton2.Visible = False ' Palitan ang pangalan kung IconButton3 ito
        IconButton1.Visible = False ' Palitan ang pangalan kung IconButton1 ito
        btnEmployee.Visible = False
        IconButton3.Visible = False
        btnArchive.Visible = False

        ' 2. Role-Based Permissions Logic
        Dim role As String = CurrentUserRole.ToLower()

        ' Lahat ng Roles ay may access sa Products at Opening Hours
        IconButton2.Visible = True
        IconButton3.Visible = True

        Select Case role
            Case "admin"
                btnDashboard.Visible = True
                btnStore.Visible = True
                btnInventory.Visible = True
                btnEmployee.Visible = True
                btnArchive.Visible = True

            Case "manager"
                btnDashboard.Visible = True
                btnStore.Visible = True
                btnInventory.Visible = True
                IconButton1.Visible = True
                btnEmployee.Visible = True

            Case "cashier"
                IconButton1.Visible = True

            Case "staff"
                btnInventory.Visible = True
        End Select

        If role = "admin" Or role = "manager" Then
            ActivateButton(btnDashboard, RGBColors.color1)
            OpenChildForm(New Dashboard())
        ElseIf role = "cashier" Then
            ActivateButton(IconButton1, RGBColors.color1)
            OpenChildForm(New FormOrders())
        ElseIf role = "staff" Then
            ActivateButton(btnInventory, RGBColors.color1)
            OpenChildForm(New FormInventory())
        Else
            ActivateButton(IconButton2, RGBColors.color1)
            OpenChildForm(New FeaturedProducts())
        End If
    End Sub

    ' ================= BUTTON STYLES =================
    Private Sub ActivateButton(senderBtn As Object, customColor As Color)
        If senderBtn IsNot Nothing Then
            DisableButton()

            currentBtn = CType(senderBtn, IconButton)
            currentBtn.BackColor = Color.FromArgb(37, 36, 81)
            currentBtn.ForeColor = customColor

            ' ✅ SAME ALIGNMENT SA LAHAT (FIX)
            currentBtn.TextAlign = ContentAlignment.MiddleLeft
            currentBtn.TextImageRelation = TextImageRelation.ImageBeforeText
            currentBtn.ImageAlign = ContentAlignment.MiddleLeft

            currentBtn.IconColor = customColor

            ' ✅ LEFT BORDER FIX
            leftBorderBtn.BackColor = customColor
            leftBorderBtn.Height = currentBtn.Height
            leftBorderBtn.Location = New Point(0, currentBtn.Top)
            leftBorderBtn.Visible = True
            leftBorderBtn.BringToFront()

            IconCurrentForm.IconChar = currentBtn.IconChar
            IconCurrentForm.IconColor = customColor
        End If
    End Sub


    Private Sub DisableButton()
        If currentBtn IsNot Nothing Then
            currentBtn.BackColor = Color.FromArgb(31, 30, 68)
            currentBtn.ForeColor = Color.Gainsboro
            currentBtn.TextAlign = ContentAlignment.MiddleLeft
            currentBtn.IconColor = Color.Gainsboro
            currentBtn.TextImageRelation = TextImageRelation.ImageBeforeText
            currentBtn.ImageAlign = ContentAlignment.MiddleLeft
        End If
    End Sub

    ' ================= CHILD FORM LOADER =================

   Private Sub OpenChildForm(childForm As Form)
        If currentchildForm IsNot Nothing Then
            currentchildForm.Close()
        End If
        currentchildForm = childForm

        childForm.TopLevel = False
        childForm.FormBorderStyle = FormBorderStyle.None
        childForm.Dock = DockStyle.Fill
        PanelDesktop.Controls.Add(childForm)
        PanelDesktop.Tag = childForm
        childForm.BringToFront()
        childForm.Show()
        LabelHome.Text = childForm.Text
    End Sub

    ' ================= MENU BUTTONS =================
    Private Sub btnDashboard_Click(sender As Object, e As EventArgs) Handles btnDashboard.Click
        ActivateButton(sender, RGBColors.color1)
        OpenChildForm(New Dashboard)
    End Sub

    Private Sub btnStore_Click(sender As Object, e As EventArgs) Handles btnStore.Click
        ActivateButton(sender, RGBColors.color2)
        OpenChildForm(New FormStore)
    End Sub

    Private Sub btnInventory_Click(sender As Object, e As EventArgs) Handles btnInventory.Click
        ActivateButton(sender, RGBColors.color3)
        OpenChildForm(New FormInventory)
    End Sub

    Private Sub btnEmployee_Click(sender As Object, e As EventArgs) Handles btnEmployee.Click
        ActivateButton(sender, RGBColors.color4)
        OpenChildForm(New Employee)
    End Sub

    'Private Sub btnAdmin_Click(sender As Object, e As EventArgs) Handles btnAdmin.Click
    'ActivateButton(sender, RGBColors.color5)
    'OpenChildForm(New FormAdmin)
    'End Sub

    Private Sub btnArchive_Click(sender As Object, e As EventArgs) Handles btnArchive.Click
        ActivateButton(sender, RGBColors.color6)
        OpenChildForm(New FormArchive)
    End Sub

    Private Sub IconButton1_Click_1(sender As Object, e As EventArgs) Handles IconButton1.Click
        ActivateButton(sender, RGBColors.color6)
        OpenChildForm(New FormOrders)
    End Sub

    ' ================= FORM DRAG & WINDOW CONTROLS =================
    Private Sub PanelTitleBar_MouseDown(sender As Object, e As MouseEventArgs) Handles PanelTitleBar.MouseDown
        ReleaseCapture()
        SendMessage(Me.Handle, &H112&, &HF012&, 0)
    End Sub

    <DllImport("user32.DLL", EntryPoint:="ReleaseCapture")>
    Private Shared Sub ReleaseCapture()
    End Sub

    <DllImport("user32.DLL", EntryPoint:="SendMessage")>
    Private Shared Sub SendMessage(ByVal hWnd As IntPtr, ByVal wMsg As Integer, ByVal wParam As Integer, ByVal lParam As Integer)
    End Sub

    Private Sub Main_Resize(sender As Object, e As EventArgs) Handles MyBase.Resize
        If WindowState = FormWindowState.Maximized Then
            FormBorderStyle = FormBorderStyle.None
        Else
            FormBorderStyle = FormBorderStyle.Sizable
        End If
    End Sub

    Private Sub btnClose_Click(sender As Object, e As EventArgs) Handles btnClose.Click
        Application.Exit()
    End Sub

    Private Sub btnMaximize_Click(sender As Object, e As EventArgs) Handles btnMaximize.Click
        If WindowState = FormWindowState.Normal Then
            WindowState = FormWindowState.Maximized
        Else
            WindowState = FormWindowState.Normal
        End If
    End Sub

    Private Sub btnMinimize_Click(sender As Object, e As EventArgs) Handles btnMinimize.Click
        WindowState = FormWindowState.Minimized
    End Sub

    Private Sub btnLogOut_Click(sender As Object, e As EventArgs) Handles btnLogOut.Click
        LOG_IN.Show()
        Me.Close()
    End Sub

    Private Sub IconButton2_Click(sender As Object, e As EventArgs) Handles IconButton2.Click
        ActivateButton(sender, RGBColors.color4)
        OpenChildForm(New FeaturedProducts)
    End Sub

    Private Sub IconButton3_Click(sender As Object, e As EventArgs) Handles IconButton3.Click
        ActivateButton(sender, RGBColors.color5)
        OpenChildForm(New OperatingHour)
    End Sub
End Class
