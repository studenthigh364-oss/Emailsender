Imports System.Net
Imports System.Net.Mail
Imports System.IO
Imports System.Data.OleDb

Public Class Form1
    Dim con As New OleDbConnection(
        "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" &
        Application.StartupPath & "\Recipients.accdb;"
    )
    Private ReadOnly RECIPIENT_FILE As String = System.IO.Path.Combine(Application.StartupPath, "recipient.txt")
    Private ReadOnly TEMPLATE_PATH As String = System.IO.Path.Combine(Application.StartupPath, "letter.txt")
    Private generatedEmail As MailMessage = Nothing

    Private Sub Form1_Load(ByVal sender As Object, ByVal e As EventArgs) Handles MyBase.Load
        Try
            If File.Exists(RECIPIENT_FILE) Then
                txtRecipient.Text = File.ReadAllText(RECIPIENT_FILE).Trim()
                lblStatus.Text = "Recipient file found."
            Else
                lblStatus.Text = "Recipient file not found."
            End If
            txtRecipient.Text = ""
        Catch ex As Exception
            lblStatus.Text = "Error reading recipient file: " & ex.Message
        End Try
    End Sub

    Private Sub btnGenerate_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnGenerate.Click
        Try
            If String.IsNullOrWhiteSpace(txtRecipient.Text) Then
                lblStatus.Text = "Please enter a recipient File Number or email first!"
                Exit Sub
            End If

            Dim resolvedEmail As String = txtRecipient.Text.Trim()
            Dim fullName As String = "Customer"

            ' 🔍 Lookup from Access database
            Try
                con.Open()
                Dim cmd As New OleDbCommand("SELECT EmailAddress, FullName FROM RecipientMap WHERE FileNumber = ?", con)
                cmd.Parameters.AddWithValue("?", resolvedEmail)

                Using reader As OleDbDataReader = cmd.ExecuteReader()
                    If reader.Read() Then
                        resolvedEmail = reader("EmailAddress").ToString()
                        fullName = reader("FullName").ToString()
                    End If
                End Using
            Catch dbEx As Exception
                lblStatus.Text = "Database error: " & dbEx.Message
            Finally
                If con.State = ConnectionState.Open Then con.Close()
            End Try

            ' ✅ Validate email format
            Try
                Dim temp As New MailAddress(resolvedEmail)
            Catch
                lblStatus.Text = "Invalid email address format."
                Exit Sub
            End Try

            ' 📄 Load and personalize template
            If Not File.Exists(TEMPLATE_PATH) Then
                lblStatus.Text = "Default email template not found."
                Exit Sub
            End If

            txtBody.Text = File.ReadAllText(TEMPLATE_PATH)
            txtBody.Text = txtBody.Text.Replace("[Customer Name]", fullName)

            txtSubject.Text = "Payment Reminder Notice"

            generatedEmail = New MailMessage()
            generatedEmail.To.Add(resolvedEmail)
            generatedEmail.Subject = txtSubject.Text
            generatedEmail.Body = txtBody.Text
            generatedEmail.IsBodyHtml = False

            lblStatus.Text = "Email generated for " & resolvedEmail & ". Ready to send."

        Catch ex As Exception
            lblStatus.Text = "Error generating email: " & ex.Message
        End Try
    End Sub

    Private Sub btnSend_Click(ByVal sender As Object, ByVal e As EventArgs) Handles btnSend.Click
        Try
            If String.IsNullOrWhiteSpace(txtSubject.Text) OrElse String.IsNullOrWhiteSpace(txtBody.Text) Then
                lblStatus.Text = "Please generate the email first!"
                Exit Sub
            End If

            ' ✅ Use Gmail App Password here
            Const senderEmail As String = "zvincentbuan@gmail.com"
            Const senderAppPassword As String = "woxp uzxg jgid qrqi"

            Dim emailToSend As New MailMessage()
            emailToSend.To.Add(generatedEmail.To(0).Address)   ' keep recipient from Generate
            emailToSend.Subject = txtSubject.Text              ' use updated subject
            emailToSend.Body = txtBody.Text                    ' use updated body
            emailToSend.IsBodyHtml = False
            emailToSend.From = New MailAddress(senderEmail)

            Using smtp As New SmtpClient("smtp.gmail.com", 587)
                smtp.Credentials = New NetworkCredential(senderEmail, senderAppPassword)
                smtp.EnableSsl = True
                smtp.Send(emailToSend)
            End Using

            lblStatus.Text = "Email sent successfully to " & emailToSend.To(0).Address & "!"

        Catch ex As Exception
            lblStatus.Text = "Error sending email: " & ex.Message
        End Try
    End Sub

    Private Sub Button1_Click(ByVal sender As System.Object, ByVal e As System.EventArgs) Handles Button1.Click
        frmRecipients.Show()
        Me.Hide()
        txtBody.Text = ""
        txtRecipient.Text = ""
        txtSubject.Text = ""
        lblStatus.Text = "Recipient file found."
    End Sub

   
End Class