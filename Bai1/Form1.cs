using MailKit;
using MailKit.Net.Smtp;
using MimeKit;
using System;
using System.Windows.Forms;

namespace Bai1
{
    public partial class Form1 : Form
    {
        private const string SmtpHost = "smtp.gmail.com";
        private const int SmtpPort = 465;
        private object txtTo;

        public Form1()
        {
            InitializeComponent();
        }

        private void btnSend_Click(object sender, EventArgs e)
        {
            string fromEmail = txtFrom.Text.Trim();
            string appPassword = txtPassword.Text.Trim().Replace(" ", "");
            string toEmail = txtTo.Text.Trim();
            string subject = txtSubject.Text.Trim();
            string bodyText = txtBody.Text;

            if (string.IsNullOrEmpty(fromEmail) || string.IsNullOrEmpty(appPassword) || string.IsNullOrEmpty(toEmail))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ From, App Password và To.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress("", fromEmail));
                message.To.Add(new MailboxAddress("", toEmail));
                message.Subject = subject;
                message.Body = new TextPart("plain")
                {
                    Text = bodyText
                };

                using (var client = new SmtpClient())
                {
                    client.Connect(SmtpHost, SmtpPort, true);
                    client.Authenticate(fromEmail, appPassword);
                    client.Send(message);
                    client.Disconnect(true);
                }

                MessageBox.Show("Gửi email thành công!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi gửi email: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}