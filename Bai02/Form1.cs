using System;
using System.Windows.Forms;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MimeKit;

namespace Bai02
{
    public partial class Form1 : Form
    {
        private const string ImapHost = "imap.gmail.com";
        private const int ImapPort = 993;

        public Form1()
        {
            InitializeComponent();
            InitializeUiDefaults();

            // Đảm bảo nút LOGIN luôn gắn đúng hàm xử lý Click
            btnLogin.Click -= btnLogin_Click;
            btnLogin.Click += btnLogin_Click;

            // Nháy đúp vào một email trên danh sách để xem nội dung chi tiết
            listView1.DoubleClick -= ListView1_DoubleClick;
            listView1.DoubleClick += ListView1_DoubleClick;
        }

        private void InitializeUiDefaults()
        {
            lblTotal.Text = "Total: 0";
            lblRecent.Text = "Recent: 0";

            listView1.View = View.Details;
            listView1.FullRowSelect = true;
            listView1.Columns.Clear();
            listView1.Columns.Add("Email", 340);
            listView1.Columns.Add("From", 220);
            listView1.Columns.Add("Thời gian", 160);
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            string email = txtEmail.Text.Trim();
            string appPassword = txtPassword.Text.Trim().Replace(" ", "");

            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(appPassword))
            {
                MessageBox.Show("Vui lòng nhập đầy đủ Email và App Password.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                btnLogin.Enabled = false;
                listView1.Items.Clear();

                using (var client = new ImapClient())
                {
                    client.Connect(ImapHost, ImapPort, true);
                    client.Authenticate(email, appPassword);

                    var inbox = client.Inbox;
                    inbox.Open(FolderAccess.ReadOnly);

                    int total = inbox.Count;
                    int recent = inbox.Search(SearchQuery.Recent).Count;

                    lblTotal.Text = $"Total: {total}";
                    lblRecent.Text = $"Recent: {recent}";

                    int startIndex = Math.Max(0, total - 20);
                    for (int i = total - 1; i >= startIndex; i--)
                    {
                        var message = inbox.GetMessage(i);
                        string subject = string.IsNullOrEmpty(message.Subject) ? "(Không có tiêu đề)" : message.Subject;
                        string from = message.From.ToString();
                        string dateText = message.Date == DateTimeOffset.MinValue
                            ? "01/01/0001 12:00:00"
                            : message.Date.LocalDateTime.ToString("dd/MM/yyyy HH:mm:ss");

                        string previewBody = !string.IsNullOrWhiteSpace(message.TextBody)
                            ? message.TextBody
                            : (message.HtmlBody ?? "(Không có nội dung văn bản)");

                        var item = new ListViewItem(subject);
                        item.SubItems.Add(from);
                        item.SubItems.Add(dateText);
                        item.Tag = previewBody;
                        listView1.Items.Add(item);
                    }

                    client.Disconnect(true);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi khi đọc mail IMAP: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnLogin.Enabled = true;
                Cursor = Cursors.Default;
            }
        }

        private void ListView1_DoubleClick(object sender, EventArgs e)
        {
            if (listView1.SelectedItems.Count == 0)
            {
                return;
            }

            var selected = listView1.SelectedItems[0];
            string subject = selected.Text;
            string from = selected.SubItems.Count > 1 ? selected.SubItems[1].Text : "";
            string dateText = selected.SubItems.Count > 2 ? selected.SubItems[2].Text : "";
            string body = selected.Tag as string ?? "";

            string content = $"From: {from}\nThời gian: {dateText}\nSubject: {subject}\n\n{body}";
            MessageBox.Show(content, subject, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}