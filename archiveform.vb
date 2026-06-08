Public Class archiveform
    Private Sub archiveform_Load(sender As Object, e As EventArgs) Handles MyBase.Load
        ArchiveTable.AutoGenerateColumns = True
        ArchiveTable.DataSource = Employee.ArchiveTable
    End Sub
End Class