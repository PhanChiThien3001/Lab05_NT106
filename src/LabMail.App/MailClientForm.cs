using LabMail.Core;
using LabMail.Infrastructure;

namespace LabMail.App;

/// <summary>Bài 6 - Email Client: đăng nhập/đăng xuất, danh sách thư, đọc thư, gửi thư.</summary>
public sealed class MailClientForm : ScaledForm
{
    private readonly ImapMailService _imap = new();
    private readonly SmtpMailService _smtp = new();
    private EmailSettings? _session;
    private bool _busy;

    private readonly TextBox _txtEmail = new();
    private readonly TextBox _txtPassword = new() { UseSystemPasswordChar = true };
    private readonly TextBox _txtImapHost = new();
    private readonly NumericUpDown _numImapPort = new() { Minimum = 1, Maximum = 65535 };
    private readonly TextBox _txtSmtpHost = new();
    private readonly NumericUpDown _numSmtpPort = new() { Minimum = 1, Maximum = 65535 };

    private readonly Button _btnLogin = new() { Text = "Đăng nhập", AutoSize = true };
    private readonly Button _btnCompose = new() { Text = "Gửi mail", AutoSize = true };
    private readonly Button _btnRefresh = new() { Text = "Refresh", AutoSize = true };
    private readonly Button _btnLogout = new() { Text = "Đăng xuất", AutoSize = true };

    private readonly ListView _list = new() { View = View.Details, FullRowSelect = true, GridLines = true, HideSelection = false, Dock = DockStyle.Fill };
    private readonly Label _status = new() { AutoSize = true, Margin = new Padding(3, 6, 3, 3) };

    public MailClientForm()
    {
        Text = "Bài 6 - Email Client";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(Px(1000), Px(640));
        MinimumSize = new Size(Px(820), Px(460));

        foreach (var b in new[] { _btnLogin, _btnCompose, _btnRefresh, _btnLogout })
        {
            b.MinimumSize = new Size(Px(96), Px(32));
            b.Margin = new Padding(3, 6, 3, 3);
        }
        _txtEmail.Width = _txtPassword.Width = Px(240);
        _txtEmail.Anchor = _txtPassword.Anchor = AnchorStyles.Left;
        _numImapPort.Width = _numSmtpPort.Width = Px(90);
        _numImapPort.Anchor = _numSmtpPort.Anchor = AnchorStyles.Left;

        // --- Nhóm Đăng nhập ---
        var buttons = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
        buttons.Controls.AddRange(new Control[] { _btnLogin, _btnCompose, _btnRefresh, _btnLogout });
        var gl = Grid("a,a", "a,a,a");
        Put(gl, Lbl("Tài khoản"), 0, 0); Put(gl, _txtEmail, 1, 0);
        Put(gl, Lbl("Mật khẩu"), 0, 1); Put(gl, _txtPassword, 1, 1);
        Put(gl, buttons, 0, 2, 2);
        var grpLogin = new GroupBox { Text = "Đăng nhập", AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 8) };
        gl.Dock = DockStyle.Top;
        grpLogin.Controls.Add(gl);

        // --- Nhóm Cài đặt ---
        var gs = Grid("a,*,a,*", "a,a");
        Put(gs, Lbl("IMAP"), 0, 0); Put(gs, Stretch(_txtImapHost), 1, 0);
        Put(gs, Lbl("SMTP"), 2, 0); Put(gs, Stretch(_txtSmtpHost), 3, 0);
        Put(gs, Lbl("Port"), 0, 1); Put(gs, _numImapPort, 1, 1);
        Put(gs, Lbl("Port"), 2, 1); Put(gs, _numSmtpPort, 3, 1);
        var grpSettings = new GroupBox { Text = "Cài đặt", AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 8) };
        gs.Dock = DockStyle.Top;
        gs.AutoSize = true;
        grpSettings.Controls.Add(gs);

        // --- Bố cục tổng ---
        var top = Grid("a,*", "a", fill: false);
        grpLogin.MinimumSize = new Size(Px(400), 0);
        top.Dock = DockStyle.Fill;
        Put(top, grpLogin, 0, 0);
        Put(top, grpSettings, 1, 0);
        var root = Grid("*", "a,*,a", fill: true);
        root.Padding = new Padding(10);
        Put(root, top, 0, 0);
        top.Dock = DockStyle.Fill;
        Put(root, _list, 0, 1);
        Put(root, _status, 0, 2);
        Controls.Add(root);

        _list.Columns.Add("#");
        _list.Columns.Add("From");
        _list.Columns.Add("Subject");
        _list.Columns.Add("Datetime");
        _list.SizeChanged += (_, _) => FitColumns(_list, 6, 30, 46, 18);
        Load += (_, _) => FitColumns(_list, 6, 30, 46, 18);

        var s = AppServices.LoadSettings();     // chỉ email + host/port; không có mật khẩu
        _txtEmail.Text = s.Email;
        _txtImapHost.Text = s.ImapHost;
        _numImapPort.Value = s.ImapPort;
        _txtSmtpHost.Text = s.SmtpHost;
        _numSmtpPort.Value = s.SmtpPort;
        SetLoggedIn(false);

        _btnLogin.Click += async (_, _) => await LoginAsync();
        _btnLogout.Click += async (_, _) => await LogoutAsync();
        _btnRefresh.Click += async (_, _) => await RefreshAsync();
        _btnCompose.Click += (_, _) => OpenCompose(null);
        _list.DoubleClick += async (_, _) => await OpenSelectedAsync();
        _list.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter) await OpenSelectedAsync(); };
        _txtPassword.KeyDown += async (_, e) => { if (e.KeyCode == Keys.Enter && _session is null) await LoginAsync(); };
        FormClosed += (_, _) => _imap.Dispose();
    }

    private void SetLoggedIn(bool loggedIn)
    {
        _btnLogin.Visible = !loggedIn;
        _btnCompose.Visible = _btnRefresh.Visible = _btnLogout.Visible = loggedIn;
        _txtEmail.Enabled = _txtPassword.Enabled = !loggedIn;
        _txtImapHost.Enabled = _numImapPort.Enabled = _txtSmtpHost.Enabled = _numSmtpPort.Enabled = !loggedIn;
        _status.Text = loggedIn ? "Đã đăng nhập: " + _session!.Email : "Chưa đăng nhập.";
    }

    private void SetBusy(bool busy)
    {
        _busy = busy;
        UseWaitCursor = busy;
        _btnLogin.Enabled = _btnCompose.Enabled = _btnRefresh.Enabled = _btnLogout.Enabled = !busy;
    }

    private async Task LoginAsync()
    {
        if (_busy) return;
        var settings = new EmailSettings
        {
            Email = _txtEmail.Text.Trim(),
            Password = _txtPassword.Text,
            ImapHost = _txtImapHost.Text.Trim(),
            ImapPort = (int)_numImapPort.Value,
            SmtpHost = _txtSmtpHost.Text.Trim(),
            SmtpPort = (int)_numSmtpPort.Value,
        };
        var error = settings.Validate();
        if (error is not null) { MessageBox.Show(error, "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

        SetBusy(true);
        _status.Text = "Đang đăng nhập...";
        try
        {
            await _imap.LoginAsync(settings);
            _session = settings;
            AppServices.SaveSettings(settings);        // chỉ lưu email/host/port
            SetLoggedIn(true);
            await RefreshCoreAsync();
        }
        catch (Exception ex)
        {
            _session = null;
            SetLoggedIn(false);
            _status.Text = "Đăng nhập thất bại.";
            MessageBox.Show(MailErrors.ToUserMessage(ex), "Đăng nhập thất bại", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private async Task LogoutAsync()
    {
        if (_busy) return;
        await _imap.LogoutAsync();
        _session = null;
        _list.Items.Clear();
        _txtPassword.Clear();                      // xóa mật khẩu khỏi giao diện
        SetLoggedIn(false);
    }

    private async Task RefreshAsync()
    {
        if (_busy) return;
        SetBusy(true);
        try { await RefreshCoreAsync(); }
        finally { SetBusy(false); }
    }

    private async Task RefreshCoreAsync()
    {
        _status.Text = "Đang tải danh sách thư...";
        try
        {
            var mails = await _imap.ListAsync(200);        // dùng lại kết nối IMAP đang mở
            _list.BeginUpdate();
            _list.Items.Clear();                           // thay toàn bộ danh sách => không nhân đôi
            foreach (var m in mails)
            {
                var item = new ListViewItem(m.Number.ToString()) { Tag = m };
                item.SubItems.Add(m.From);
                item.SubItems.Add(m.Subject);
                item.SubItems.Add(m.Date?.ToString("g") ?? "");
                if (!m.IsRead) item.Font = new Font(_list.Font, FontStyle.Bold);
                _list.Items.Add(item);
            }
            _list.EndUpdate();
            _status.Text = mails.Count == 0
                ? $"Đã đăng nhập: {_session!.Email} - Hộp thư trống."
                : $"Đã đăng nhập: {_session!.Email} - {mails.Count} thư (mới nhất ở trên).";
        }
        catch (Exception ex)
        {
            _status.Text = "Không tải được danh sách thư.";
            MessageBox.Show(MailErrors.ToUserMessage(ex), "Lỗi tải thư", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task OpenSelectedAsync()
    {
        if (_busy || _list.SelectedItems.Count == 0 || _list.SelectedItems[0].Tag is not MailSummary summary) return;
        SetBusy(true);
        _status.Text = "Đang tải nội dung thư...";
        try
        {
            var detail = await _imap.GetDetailAsync(summary.Uid);
            _status.Text = $"Đã đăng nhập: {_session!.Email}";
            var reader = new ReadMailForm(detail, d => OpenCompose(d));
            reader.Show(this);
        }
        catch (Exception ex)
        {
            _status.Text = "Không tải được thư.";
            MessageBox.Show(MailErrors.ToUserMessage(ex), "Lỗi đọc thư", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    /// <param name="replyTo">null = soạn thư mới; khác null = trả lời thư này.</param>
    private void OpenCompose(MailDetail? replyTo)
    {
        if (_session is null) return;
        if (replyTo is not null && replyTo.ReplyAddress is null)
        {
            MessageBox.Show("Thư này không có địa chỉ người gửi hợp lệ nên không thể trả lời.", "Không thể Reply", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        new ComposeForm(_session.Clone(), _smtp, replyTo).Show(this);
    }
}
