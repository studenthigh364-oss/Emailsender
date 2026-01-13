Imports System.Data.OleDb
Imports System.Data

Public Class frmRecipients

    ' Connection string for Access database
    Private accessConnStr As String =
        "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" &
        Application.StartupPath & "\Recipients.accdb"

    ' Excel file path (set when user uploads)
    Private excelFilePath As String = ""

    ' ===========================
    ' Load all recipients into DataGridView
    ' ===========================
    Private Sub LoadRecipients()
        Dim dt As New DataTable
        Using con As New OleDbConnection(accessConnStr)
            Dim da As New OleDbDataAdapter("SELECT * FROM RecipientMap", con)
            da.Fill(dt)
        End Using
        DataGridView1.DataSource = dt
    End Sub

    ' ===========================
    ' Manual Add Recipient
    ' ===========================
    Private Sub btnAdd_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnAdd.Click
        Try
            If String.IsNullOrWhiteSpace(txtKeyword.Text) OrElse
               String.IsNullOrWhiteSpace(txtEmail.Text) OrElse
               String.IsNullOrWhiteSpace(txtCustomer.Text) Then
                MessageBox.Show("Please enter File Number, Email Address, and Full Name.", "Validation")
                Exit Sub
            End If

            ' Check for duplicate
            If IsDuplicate(txtKeyword.Text, txtEmail.Text, txtCustomer.Text) Then
                MessageBox.Show("Duplicate entry detected. This recipient already exists.", "Duplicate")
                Exit Sub
            End If

            Using con As New OleDbConnection(accessConnStr)
                con.Open()
                Dim cmd As New OleDbCommand(
                    "INSERT INTO RecipientMap (FileNumber, EmailAddress, FullName) VALUES (@FileNumber, @EmailAddress, @FullName)", con)
                cmd.Parameters.AddWithValue("@FileNumber", txtKeyword.Text)    ' txtKeyword maps to FileNumber
                cmd.Parameters.AddWithValue("@EmailAddress", txtEmail.Text)    ' txtEmail maps to EmailAddress
                cmd.Parameters.AddWithValue("@FullName", txtCustomer.Text)     ' txtCustomer maps to FullName
                cmd.ExecuteNonQuery()
            End Using

            MessageBox.Show("Recipient added successfully!", "Success")
            txtKeyword.Clear()
            txtEmail.Clear()
            txtCustomer.Clear()
            LoadRecipients()
        Catch ex As Exception
            MessageBox.Show("Error: " & ex.Message)
        End Try
    End Sub


    ' ===========================
    ' Read Excel Data
    ' ===========================
    Private Function GetExcelData() As DataTable
        Dim dt As New DataTable
        Dim connStr As String =
            "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" & excelFilePath &
            ";Extended Properties='Excel 12.0 Xml;HDR=YES;'"

        Using con As New OleDbConnection(connStr)
            Dim da As New OleDbDataAdapter("SELECT * FROM [Sheet1$]", con)
            da.Fill(dt)
        End Using
        Return dt
    End Function

    ' ===========================
    ' Duplicate Check
    ' ===========================
    Private Function IsDuplicate(ByVal fileNumber As String, ByVal email As String, ByVal fullName As String) As Boolean
        Using con As New OleDbConnection(accessConnStr)
            con.Open()
            Dim cmd As New OleDbCommand(
                "SELECT COUNT(*) FROM RecipientMap WHERE FileNumber=@FileNumber AND EmailAddress=@EmailAddress AND FullName=@FullName", con)
            cmd.Parameters.AddWithValue("@FileNumber", fileNumber)
            cmd.Parameters.AddWithValue("@EmailAddress", email)
            cmd.Parameters.AddWithValue("@FullName", fullName)

            Dim count As Integer = Convert.ToInt32(cmd.ExecuteScalar())
            Return count > 0
        End Using
    End Function

    ' ===========================
    ' Browse Excel File
    ' ===========================
    Private Sub btnBrowse_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnBrowse.Click
        Dim ofd As New OpenFileDialog()
        ofd.Filter = "Excel Files|*.xlsx"
        If ofd.ShowDialog() = DialogResult.OK Then
            excelFilePath = ofd.FileName
            ImportExcelToAccess()
        End If
    End Sub
    ' ===========================
    ' Import Excel Rows into Access
    ' ===========================
    Private Sub ImportExcelToAccess()
        Dim excelData As DataTable = GetExcelData()

        Using con As New OleDbConnection(accessConnStr)
            con.Open()
            For Each row As DataRow In excelData.Rows
                ' Use the exact Excel header names with spaces
                Dim fileNumber As String = row("File Number").ToString()
                Dim email As String = row("Email address").ToString()
                Dim fullName As String = row("Full Name").ToString()

                If Not String.IsNullOrWhiteSpace(fileNumber) AndAlso
                   Not String.IsNullOrWhiteSpace(email) AndAlso
                   Not String.IsNullOrWhiteSpace(fullName) Then

                    ' Check duplicate before insert
                    If Not IsDuplicate(fileNumber, email, fullName) Then
                        Dim cmd As New OleDbCommand(
                            "INSERT INTO RecipientMap (FileNumber, EmailAddress, FullName) VALUES (@FileNumber, @EmailAddress, @FullName)", con)
                        cmd.Parameters.AddWithValue("@FileNumber", fileNumber)
                        cmd.Parameters.AddWithValue("@EmailAddress", email)
                        cmd.Parameters.AddWithValue("@FullName", fullName)
                        cmd.ExecuteNonQuery()
                    End If
                End If
            Next
        End Using

        MessageBox.Show("Excel data imported into Access successfully!", "Success")
        LoadRecipients()
    End Sub

    ' ===========================
    ' Form Load Event
    ' ===========================
    Private Sub frmRecipients_Load(ByVal sender As Object, ByVal e As EventArgs) Handles MyBase.Load
        LoadRecipients()
    End Sub

    ' ===========================
    ' Navigation Button
    ' ===========================
    Private Sub Button1_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Button1.Click
        Form1.Show()
        Me.Hide()
    End Sub

   

    Private Sub DataGridView1_CellDoubleClick(ByVal sender As Object, ByVal e As System.Windows.Forms.DataGridViewCellEventArgs) Handles DataGridView1.CellDoubleClick
        If DataGridView1.CurrentRow IsNot Nothing Then
            Dim selectedRow As DataGridViewRow = DataGridView1.CurrentRow

            ' Get the Keyword from the selected row
            Dim keyword As String = selectedRow.Cells("FileNumber").Value.ToString()

            ' Pass it into Form1.txtRecipient
            Form1.txtRecipient.Text = keyword

            ' Optionally switch to Form1
            Form1.Show()
            Me.Hide()
        Else
            MessageBox.Show("Please select a recipient row first.", "No Selection")
        End If
    End Sub
End Class