using LabMail.Core;
using LabMail.Infrastructure;

namespace LabMail.App;

/// <summary>Bài 5 - Hôm nay ăn gì? Chọn món ngẫu nhiên + nhận đóng góp món ăn qua email.</summary>
public sealed class FoodForm : ScaledForm
{
    private readonly PictureBox _picture = new() { SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle, Anchor = AnchorStyles.Left | AnchorStyles.Right };
    private readonly Label _lblDish = new() { AutoSize = true, Text = "Bấm \"Chọn ngẫu nhiên\"", Margin = new Padding(3, 10, 3, 2) };
    private readonly Label _lblContributor = new() { AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(3, 2, 3, 8) };
    private readonly Button _btnRandom = new() { Text = "Chọn ngẫu nhiên", Dock = DockStyle.Fill };

    private readonly TextBox _txtEmail = new();
    private readonly TextBox _txtPassword = new() { UseSystemPasswordChar = true };
    private readonly TextBox _txtImapHost = new();
    private readonly NumericUpDown _numImapPort = new() { Minimum = 1, Maximum = 65535 };
    private readonly Button _btnSync = new() { Text = "Đồng bộ đóng góp từ email", AutoSize = true };
    private readonly TextBox _log = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };

    private readonly ListView _list = new() { View = View.Details, FullRowSelect = true, GridLines = true, Dock = DockStyle.Fill };
    private readonly Button _btnAdd = new() { Text = "Thêm món thủ công...", AutoSize = true };
    private readonly Button _btnDelete = new() { Text = "Xóa món đã chọn", AutoSize = true };
    private readonly Label _lblCount = new() { AutoSize = true, ForeColor = Color.DimGray, Anchor = AnchorStyles.Left, Margin = new Padding(12, 6, 3, 6) };

    private bool _syncing;

    public FoodForm()
    {
        Text = "Bài 5 - Hôm nay ăn gì?";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(Px(960), Px(700));
        MinimumSize = new Size(Px(800), Px(600));

        _lblDish.Font = new Font(Font.FontFamily, 15f, FontStyle.Bold);
        _lblDish.MaximumSize = new Size(Px(400), 0);
        _picture.Height = Px(260);
        _btnRandom.MinimumSize = new Size(0, Px(40));
        _btnSync.MinimumSize = new Size(0, Px(32));
        _btnSync.Anchor = AnchorStyles.Left;
        _numImapPort.Width = Px(80);
        _numImapPort.Anchor = AnchorStyles.Left;
        _btnAdd.MinimumSize = _btnDelete.MinimumSize = new Size(0, Px(30));

        // --- Cột trái: ảnh + tên món + người đóng góp + nút ---
        var left = Grid("*", "a,a,a,a", fill: false);
        left.Dock = DockStyle.Fill;
        left.MinimumSize = new Size(Px(380), 0);
        Put(left, _picture, 0, 0);
        Put(left, _lblDish, 0, 1);
        Put(left, _lblContributor, 0, 2);
        Put(left, _btnRandom, 0, 3);

        // --- Cột phải: nhóm đồng bộ + nhật ký ---
        var gs = Grid("a,*,a", "a,a,a,a");
        Put(gs, Lbl("Hộp thư nhận:"), 0, 0); Put(gs, Stretch(_txtEmail), 1, 0, 2);
        Put(gs, Lbl("App Password:"), 0, 1); Put(gs, Stretch(_txtPassword), 1, 1, 2);
        Put(gs, Lbl("IMAP Host / Port:"), 0, 2); Put(gs, Stretch(_txtImapHost), 1, 2); Put(gs, _numImapPort, 2, 2);
        Put(gs, _btnSync, 1, 3, 2);
        gs.Dock = DockStyle.Top;
        var grp = new GroupBox { Text = "Nhận đóng góp món ăn qua email (IMAP)", AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Dock = DockStyle.Fill, Padding = new Padding(8, 4, 8, 8) };
        grp.Controls.Add(gs);
        var lblLog = Lbl("Nhật ký đồng bộ:");
        var right = Grid("*", "a,a,*", fill: true);
        right.Padding = new Padding(10, 0, 0, 0);
        Put(right, grp, 0, 0);
        Put(right, lblLog, 0, 1);
        Put(right, _log, 0, 2);

        var topRow = Grid("a,*", "*", fill: true);
        topRow.Controls.Add(left, 0, 0);
        topRow.Controls.Add(right, 1, 0);

        // --- Hàng nút + danh sách ---
        var bar = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0, 8, 0, 4) };
        bar.Controls.AddRange(new Control[] { _btnAdd, _btnDelete, _lblCount });

        var root = Grid("*", "a,a,*", fill: true);
        root.Padding = new Padding(10);
        root.RowStyles[0] = new RowStyle(SizeType.Percent, 55);
        root.RowStyles[1] = new RowStyle(SizeType.AutoSize);
        root.RowStyles[2] = new RowStyle(SizeType.Percent, 45);
        Put(root, topRow, 0, 0);
        Put(root, bar, 0, 1);
        Put(root, _list, 0, 2);
        Controls.Add(root);

        _list.Columns.Add("Món ăn");
        _list.Columns.Add("Người đóng góp");
        _list.Columns.Add("Ảnh");
        _list.Columns.Add("Nguồn");
        _list.SizeChanged += (_, _) => FitColumns(_list, 38, 30, 10, 20);
        Load += (_, _) => FitColumns(_list, 38, 30, 10, 20);

        var s = AppServices.LoadSettings();
        _txtEmail.Text = s.Email;
        _txtImapHost.Text = s.ImapHost;
        _numImapPort.Value = s.ImapPort;

        _btnRandom.Click += (_, _) => PickRandom();
        _btnSync.Click += async (_, _) => await SyncAsync();
        _btnAdd.Click += (_, _) => AddManual();
        _btnDelete.Click += (_, _) => DeleteSelected();
        _list.SelectedIndexChanged += (_, _) => { if (_list.SelectedItems.Count > 0 && _list.SelectedItems[0].Tag is FoodContribution d) ShowDish(d); };
        Load += (_, _) => ReloadList();
        FormClosed += (_, _) => _picture.Image?.Dispose();
    }

    private void Log(string text) => _log.AppendText(text + Environment.NewLine);

    private void ReloadList()
    {
        try
        {
            var dishes = AppServices.Repository.GetAll();
            _list.BeginUpdate();
            _list.Items.Clear();
            foreach (var d in dishes)
            {
                var item = new ListViewItem(d.DishName) { Tag = d };
                item.SubItems.Add(d.Contributor);
                item.SubItems.Add(AppPaths.ResolveImage(d.ImagePath) is null ? "không" : "có");
                item.SubItems.Add(d.MessageKey is null ? "Thêm thủ công" : "Email");
                _list.Items.Add(item);
            }
            _list.EndUpdate();
            _lblCount.Text = $"Tổng số món: {dishes.Count}";
        }
        catch (Exception ex) { MessageBox.Show("Không đọc được cơ sở dữ liệu: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void PickRandom()
    {
        try
        {
            var dish = AppServices.Repository.GetRandom();
            if (dish is null)
            {
                _lblDish.Text = "Chưa có món ăn nào";
                _lblContributor.Text = "Hãy đồng bộ đóng góp từ email hoặc thêm món thủ công.";
                SetPicture(null);
                MessageBox.Show("Chưa có món ăn nào trong cơ sở dữ liệu.", "Hôm nay ăn gì?", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            ShowDish(dish);
        }
        catch (Exception ex) { MessageBox.Show("Lỗi khi chọn món: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private void ShowDish(FoodContribution dish)
    {
        _lblDish.Text = dish.DishName;
        _lblContributor.Text = "Người đóng góp: " + dish.Contributor;
        SetPicture(AppPaths.ResolveImage(dish.ImagePath));
    }

    private void SetPicture(string? path)
    {
        var old = _picture.Image;
        _picture.Image = null;
        old?.Dispose();
        if (path is null) return;
        try
        {
            // Đọc vào bộ nhớ để không khóa file ảnh.
            using var ms = new MemoryStream(File.ReadAllBytes(path));
            using var img = Image.FromStream(ms);
            _picture.Image = new Bitmap(img);
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or OutOfMemoryException) { /* ảnh hỏng: để trống */ }
    }

    private async Task SyncAsync()
    {
        if (_syncing) return;
        var settings = new EmailSettings
        {
            Email = _txtEmail.Text.Trim(),
            Password = _txtPassword.Text,
            ImapHost = _txtImapHost.Text.Trim(),
            ImapPort = (int)_numImapPort.Value,
        };
        var error = settings.Validate();
        if (error is not null) { MessageBox.Show(error, "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }

        _syncing = true;
        _btnSync.Enabled = false;
        Cursor = Cursors.WaitCursor;
        var progress = new Progress<string>(Log);
        try
        {
            AppServices.SaveSettings(settings);
            var service = AppServices.CreateContributionService();
            var summary = await Task.Run(() => service.SyncAsync(settings, progress));   // không khóa UI
            Log($"Hoàn tất: {summary.ImportedEmails} email mới, {summary.ImportedDishes} món được thêm, {summary.SkippedAlreadyImported} email bỏ qua (đã nhập), {summary.MarkedAsRead} email đã đánh dấu đã đọc.");
            foreach (var p in summary.Problems) Log("  ! " + p);
            ReloadList();
        }
        catch (Exception ex)
        {
            Log("Lỗi đồng bộ: " + MailErrors.ToUserMessage(ex));
            MessageBox.Show(MailErrors.ToUserMessage(ex), "Đồng bộ thất bại", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _txtPassword.Clear();                 // không giữ mật khẩu lâu hơn cần thiết
            Cursor = Cursors.Default;
            _btnSync.Enabled = true;
            _syncing = false;
        }
    }

    private void AddManual()
    {
        using var dlg = new AddDishForm();
        if (dlg.ShowDialog(this) != DialogResult.OK) return;
        string? savedImage = null;
        try
        {
            if (dlg.ImagePath is not null)
            {
                var data = File.ReadAllBytes(dlg.ImagePath);
                var ext = ImageSniffer.DetectExtension(data);
                if (ext is null) { MessageBox.Show("Tệp không phải ảnh hợp lệ (png/jpg/gif/bmp/webp, tối đa 10 MB).", "Ảnh không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                savedImage = AppServices.ImageStore.Save(data, ext);
            }
            AppServices.Repository.AddManual(dlg.DishName, savedImage, dlg.Contributor);
            ReloadList();
        }
        catch (Exception ex)
        {
            if (savedImage is not null) AppServices.ImageStore.Delete(savedImage);
            MessageBox.Show("Không thêm được món: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void DeleteSelected()
    {
        if (_list.SelectedItems.Count == 0 || _list.SelectedItems[0].Tag is not FoodContribution d) return;
        if (MessageBox.Show($"Xóa món \"{d.DishName}\"?\n(Email gốc không bị xóa; email đó sẽ không được nhập lại.)", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            var path = AppServices.Repository.Delete(d.Id);
            if (path is not null) AppServices.ImageStore.Delete(path);
            ReloadList();
        }
        catch (Exception ex) { MessageBox.Show("Không xóa được: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}
