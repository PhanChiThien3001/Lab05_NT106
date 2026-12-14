using System.Diagnostics;
using LabMail.Core;

namespace LabMail.App;

/// <summary>Hiển thị một email: From, To, Subject, thời gian và nội dung (text/plain hoặc text/html).</summary>
public sealed class ReadMailForm : ScaledForm
{
    private readonly MailDetail _detail;
    private WebBrowser? _browser;
    private bool _htmlLoaded;

    public ReadMailForm(MailDetail detail, Action<MailDetail> onReply)
    {
        _detail = detail;
        Text = string.IsNullOrWhiteSpace(detail.Subject) ? "(không có tiêu đề)" : detail.Subject;
        if (detail.AttachmentNames.Count > 0) Text += $"  [{detail.AttachmentNames.Count} tệp đính kèm]";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(Px(860), Px(620));
        MinimumSize = new Size(Px(500), Px(350));

        var btnReply = new Button { Text = "Reply", AutoSize = true, MinimumSize = new Size(Px(90), Px(32)), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        var subject = ValueBox(detail.Subject);
        subject.Font = new Font(Font.FontFamily, 12f, FontStyle.Bold);

        var header = Grid("a,*,a", "a,a,a,a", fill: false);
        header.Dock = DockStyle.Top;
        header.Padding = new Padding(10, 8, 10, 8);
        header.BackColor = Color.FromArgb(245, 245, 245);
        Put(header, Lbl("From:"), 0, 0); Put(header, ValueBox(detail.From), 1, 0); Put(header, btnReply, 2, 0);
        Put(header, Lbl("To:"), 0, 1); Put(header, ValueBox(detail.To), 1, 1, 2);
        Put(header, Lbl("Date:"), 0, 2); Put(header, ValueBox(detail.Date.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss")), 1, 2, 2);
        Put(header, subject, 0, 3, 3);

        Control body;
        if (detail.IsHtml)
        {
            _browser = new WebBrowser
            {
                Dock = DockStyle.Fill,
                AllowWebBrowserDrop = false,
                IsWebBrowserContextMenuEnabled = false,
                ScriptErrorsSuppressed = true,
                WebBrowserShortcutsEnabled = false,
                AllowNavigation = true,
            };
            _browser.Navigating += OnNavigating;
            _browser.DocumentCompleted += (_, _) => _htmlLoaded = true;
            body = _browser;
            Load += (_, _) => _browser.DocumentText = MailText.SanitizeHtml(detail.Body);
        }
        else
        {
            body = new TextBox
            {
                Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Color.White, Font = new Font(Font.FontFamily, 10f),
                Text = MailText.NormalizeNewlines(detail.Body),
            };
        }
        Controls.Add(body);
        Controls.Add(header);       // thêm sau để Dock=Top nằm trên cùng
        btnReply.Click += (_, _) => onReply(_detail);
    }

    private TextBox ValueBox(string value) => Stretch(new TextBox
    {
        Text = value, ReadOnly = true, BorderStyle = BorderStyle.None, BackColor = Color.FromArgb(245, 245, 245),
    });

    /// <summary>Chỉ cho phép lần nạp nội dung đầu tiên; liên kết trong thư mở bằng trình duyệt mặc định.</summary>
    private void OnNavigating(object? sender, WebBrowserNavigatingEventArgs e)
    {
        if (!_htmlLoaded) return;
        e.Cancel = true;
        if (e.Url is { Scheme: "http" or "https" } url)
        {
            try { Process.Start(new ProcessStartInfo(url.ToString()) { UseShellExecute = true }); }
            catch (Exception) { /* không mở được liên kết */ }
        }
    }
}
