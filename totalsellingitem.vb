Imports System.IO
Imports MySql.Data.MySqlClient

Public Class totalsellingitem
    Dim conn As New MySqlConnection("server=localhost;port=3306;username=root;password=;database=seanta")

    Private Sub totalsellingitem_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        LoadTopProducts()
    End Sub

    Private Sub LoadTopProducts()
        Try
            conn.Open()

            ' 🔹 Show the 3 products with the LOWEST stock (fastest to run out)
            Dim query As String = "
                SELECT PRODUCTNAME, IMAGE_PATH, STOCK
                FROM tbl_product
                WHERE STOCK > 0
                ORDER BY STOCK ASC
                LIMIT 3;
            "

            Dim cmd As New MySqlCommand(query, conn)
            Dim reader As MySqlDataReader = cmd.ExecuteReader()

            Dim rank As Integer = 1

            While reader.Read()
                Dim name As String = reader("PRODUCTNAME").ToString()
                Dim imgPath As String = If(IsDBNull(reader("IMAGE_PATH")), "", reader("IMAGE_PATH").ToString())

                Select Case rank
                    Case 1
                        firstitem.Text = name
                        DisplayImage(PictureBox1, imgPath)
                    Case 2
                        seconditem.Text = name
                        DisplayImage(PictureBox2, imgPath)
                    Case 3
                        thirditem.Text = name
                        DisplayImage(PictureBox3, imgPath)
                End Select

                rank += 1
            End While

            reader.Close()

        Catch ex As Exception
            MessageBox.Show("Error loading products: " & ex.Message)
        Finally
            conn.Close()
        End Try
    End Sub

    Private Sub DisplayImage(pic As PictureBox, imgPath As String)
        Try
            If Not String.IsNullOrEmpty(imgPath) AndAlso File.Exists(imgPath) Then
                pic.Image = Image.FromFile(imgPath)
                pic.SizeMode = PictureBoxSizeMode.Zoom
            Else
                pic.Image = Nothing
                Console.WriteLine("Image not found or empty path: " & imgPath)
            End If
        Catch ex As Exception
            MessageBox.Show("Error displaying image: " & ex.Message)
        End Try
    End Sub
End Class
