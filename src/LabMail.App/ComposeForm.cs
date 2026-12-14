using LabMail.Core;
using LabMail.Infrastructure;

namespace LabMail.App;

/// <summary>Soạn / trả lời / gửi email, hỗ trợ HTML và nhiều tệp đính kèm.</summary>
public sealed class ComposeForm : ScaledForm
{
    private readonly EmailSettings _settings;
    private readonly SmtpMailService _smtp;
    private readonly MailDetail? _replyTo;

    private readonly TextBox _txtFrom = new() { ReadOnly = true };
    private readonly TextBox _txtName = new();
    private readonly TextBox _txtTo = new();
    private readonly TextBox _txtSubject = new();
    private readonly CheckBox _chkHtml = new() { Text = "HTML", AutoSize = true };
    private readonly TextBox _txtBody = new() { Multiline = true, ScrollBars = ScrollBars.Both, AcceptsReturn = true, AcceptsTab = true, WordWrap = true, Dock = DockStyle.Fill };
    private readonly ListBox _lstAttachments = new() { HorizontalScrollbar = true, SelectionMode = SelectionMode.MultiExtended };
    private readonly Button _btnBrowse = new() { Text = "Browse...", AutoSize = true };
    private readonly Button _btnRemove = new() { Text = "Gỡ", AutoSize = true };
    private readonly Button _btnSend = new() { Text = "Send", AutoSize = true };
    private bool _sending;

    public ComposeForm(EmailSettings settings, SmtpMailService smtp, MailDetail? replyTo)
    {
        _settings = settings;
        _smtp = smtp;
        _replyTo = replyTo;

        Text = replyTo is null ? "Send Mail" : "Reply";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(Px(720), Px(640));
        MinimumSize = new Size(Px(560), Px(500));

        _lstAttachments.Height = Px(76);
        _btnBrowse.MinimumSize = _btnRemove.MinimumSize = new Size(Px(90), Px(30));
        _btnSend.MinimumSize = new Size(Px(110), Px(34));
        _txtBody.Margin = new Padding(3, 4, 3, 4);

        var attachButtons = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.TopDown, Margin = new Padding(3), WrapContents = false };
        attachButtons.Controls.AddRange(new Control[] { _btnBrowse, _btnRemove });

        var lblBody = Lbl("Body");
        lblBody.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        var lblAtt = Lbl("Attachment");
        lblAtt.Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _btnSend.Anchor = AnchorStyles.Right;
        _btnSend.Margin = new Padding(3, 10, 3, 3);

        var g = Grid("a,*,a", "a,a,a,a,a,*,a,a", fill: true);
        g.Padding = new Padding(12);
        Put(g, Lbl("From"), 0, 0); Put(g, Stretch(_txtFrom), 1, 0, 2);
        Put(g, Lbl("Name"), 0, 1); Put(g, Stretch(_txtName), 1, 1, 2);
        Put(g, Lbl("To"), 0, 2); Put(g, Stretch(_txtTo), 1, 2, 2);
        Put(g, Lbl("Subject"), 0, 3); Put(g, Stretch(_txtSubject), 1, 3, 2);
        _chkHtml.Anchor = AnchorStyles.Left;
        Put(g, _chkHtml, 1, 4, 2);
        Put(g, lblBody, 0, 5); Put(g, _txtBody, 1, 5, 2);
        Put(g, lblAtt, 0, 6); Put(g, Stretch(_lstAttachments), 1, 6); Put(g, attachButtons, 2, 6);
        Put(g, _btnSend, 2, 7);
        Controls.Add(g);

        _txtFrom.Text = settings.Email;        // luôn là tài khoản đã đăng nhập
        if (replyTo is not null)
        {
            _txtTo.Text = replyTo.ReplyAddress ?? "";
            _txtSubject.Text = MailText.NormalizeReplySubject(replyTo.Subject);
            var original = replyTo.IsHtml ? MailText.HtmlToText(replyTo.Body) : replyTo.Body;
            _txtBody.Text = MailText.QuoteForReply(replyTo.From, replyTo.Date, original);   // người dùng có thể sửa
            Shown += (_, _) => { _txtBody.Focus(); _txtBody.SelectionStart = 0; _txtBody.SelectionLength = 0; };
        }

        _btnBrowse.Click += (_, _) => BrowseFiles();
        _btnRemove.Click += (_, _) =>
        {
            foreach (var item in _lstAttachments.SelectedItems.Cast<object>().ToList()) _lstAttachments.Items.Remove(item);
        };
        _btnSend.Click += async (_, _) => await SendAsync();
    }

    private void BrowseFiles()
    {
        using var ofd = new OpenFileDialog { Multiselect = true, Title = "Chọn tệp đính kèm" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        foreach (var f in ofd.FileNames)
            if (!_lstAttachments.Items.Contains(f)) _lstAttachments.Items.Add(f);
    }

    private async Task SendAsync()
    {
        if (_sending) return;
        var mail = new OutgoingMail
        {
            FromName = _txtName.Text,
            To = _txtTo.Text,
            Subject = _txtSubject.Text,
            Body = _txtBody.Text,
            IsHtml = _chkHtml.Checked,
            AttachmentPaths = _lstAttachments.Items.Cast<string>().ToList(),
        };
        if (_replyTo?.MessageId is { Length: > 0 } id)
        {
            mail.InReplyTo = id;
            mail.References = _replyTo.References.ToList();
        }

        var error = MailValidator.ValidateOutgoing(mail);
        if (error is not null) { MessageBox.Show(error, "Không thể gửi", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

        _sending = true;
        _btnSend.Enabled = false;
        Text += " - đang gửi...";
        try
        {
            await Task.Run(() => _smtp.SendAsync(_settings, mail));
            MessageBox.Show("Gửi email thành công.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
        catch (Exception ex)
        {
            // Giữ nguyên toàn bộ nội dung để người dùng sửa và gửi lại.
            MessageBox.Show(ex is ArgumentException ? ex.Message : MailErrors.ToUserMessage(ex), "Gửi thất bại", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Text = _replyTo is null ? "Send Mail" : "Reply";
            _btnSend.Enabled = true;
            _sending = false;
        }
    }
}
