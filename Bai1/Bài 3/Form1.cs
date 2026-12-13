using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Pop3;
using MailKit.Security;
using MimeKit;
using System;
using System.Collections.Generic;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Lab05_Bai03
{
    public partial class Form1 : Form
    {
        // Cấu hình Gmail (xem bảng trong đề Lab 5)
        private const string Pop3Host = "pop.gmail.com";
        private const int Pop3Port = 995;
        private const string ImapHost = "imap.gmail.com";
        private const int ImapPort = 993;

        // Lưu danh sách mail đã tải để hiển thị nội dung khi chọn
        private List<MimeMessage> loadedMessages = new List<MimeMessage>();

        // Kết quả trả về sau khi tải mail
        private class MailResult
        {
            public int Total;
            public List<MimeMessage> Messages = new List<MimeMessage>();
        }

        public Form1()
        {
            InitializeComponent();
        }

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text;
            string protocol = cboProtocol.SelectedItem.ToString();
            int limit = (int)nudLimit.Value;

            if (email == "" || password == "")
            {
                MessageBox.Show("Vui lòng nhập Email và Password (App password).",
                    "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            btnLogin.Enabled = false;
            btnLogin.Text = "Đang tải...";
            lvMails.Items.Clear();
            txtBody.Clear();

            try
            {
                // Chạy ở luồng nền để giao diện không bị đơ
                MailResult result = await Task.Run(() =>
                    protocol == "POP3"
                        ? FetchMailsByPop3(email, password, limit)
                        : FetchMailsByImap(email, password, limit));

                loadedMessages = result.Messages;
                ShowMailsOnListView(result);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể đọc mail:\n" + ex.Message,
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnLogin.Enabled = true;
                btnLogin.Text = "LOGIN";
            }
        }

        // ===== Đọc mail bằng POP3 (Bài 3) =====
        private MailResult FetchMailsByPop3(string email, string password, int limit)
        {
            var result = new MailResult();

            using (var client = new Pop3Client())
            {
                client.Connect(Pop3Host, Pop3Port, SecureSocketOptions.SslOnConnect);

                // Gmail POP3: thêm tiền tố "recent:" để lấy mail 30 ngày gần nhất,
                // kể cả mail đã tải trước đó.
                client.Authenticate("recent:" + email, password);

                result.Total = client.Count;
                int firstIndex = Math.Max(0, result.Total - limit);

                // Lấy từ mail mới nhất trở về trước
                for (int i = result.Total - 1; i >= firstIndex; i--)
                {
                    result.Messages.Add(client.GetMessage(i));
                }

                client.Disconnect(true);
            }

            return result;
        }

        // ===== Đọc mail bằng IMAP (Bài 2) =====
        private MailResult FetchMailsByImap(string email, string password, int limit)
        {
            var result = new MailResult();

            using (var client = new ImapClient())
            {
                client.Connect(ImapHost, ImapPort, SecureSocketOptions.SslOnConnect);
                client.Authenticate(email, password);

                var inbox = client.Inbox;
                inbox.Open(FolderAccess.ReadOnly);

                result.Total = inbox.Count;
                int firstIndex = Math.Max(0, result.Total - limit);

                for (int i = result.Total - 1; i >= firstIndex; i--)
                {
                    result.Messages.Add(inbox.GetMessage(i));
                }

                client.Disconnect(true);
            }

            return result;
        }

        private void ShowMailsOnListView(MailResult result)
        {
            lblTotalValue.Text = result.Total.ToString();
            lblRecentValue.Text = result.Messages.Count.ToString();

            foreach (MimeMessage message in result.Messages)
            {
                string subject = string.IsNullOrEmpty(message.Subject)
                    ? "(Không có tiêu đề)"
                    : message.Subject;

                var item = new ListViewItem(subject);
                item.SubItems.Add(message.From.ToString());
                item.SubItems.Add(message.Date.LocalDateTime.ToString("dd/MM/yyyy HH:mm:ss"));
                lvMails.Items.Add(item);
            }
        }

        // Chọn một mail trong danh sách thì hiển thị nội dung bên dưới
        private void lvMails_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lvMails.SelectedIndices.Count == 0)
            {
                return;
            }

            int index = lvMails.SelectedIndices[0];
            MimeMessage message = loadedMessages[index];

            string body = message.TextBody ?? message.HtmlBody ?? "(Mail không có nội dung)";
            txtBody.Text = body.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
        }
    }
}

