namespace LabMail.App;

/// <summary>Màn hình chọn bài: Bài 5 (Hôm nay ăn gì?) hoặc Bài 6 (Email Client).</summary>
public sealed class LauncherForm : ScaledForm
{
    public LauncherForm()
    {
        Text = "NT106 - Lab 5: Gửi & Nhận Email";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        ClientSize = new Size(Px(380), Px(230));

        var title = new Label { Text = "Chọn ứng dụng", AutoSize = true, Font = new Font(Font.FontFamily, 13f, FontStyle.Bold), Margin = new Padding(0, 0, 0, 12) };
        var btnFood = new Button { Text = "Bài 5 - Hôm nay ăn gì?", Dock = DockStyle.Fill, MinimumSize = new Size(0, Px(52)), Margin = new Padding(0, 0, 0, 10) };
        var btnMail = new Button { Text = "Bài 6 - Email Client", Dock = DockStyle.Fill, MinimumSize = new Size(0, Px(52)) };
        btnFood.Click += (_, _) => ShowChild(() => new FoodForm());
        btnMail.Click += (_, _) => ShowChild(() => new MailClientForm());

        var root = Grid("*", "a,a,a", fill: true);
        root.Padding = new Padding(20);
        Put(root, title, 0, 0);
        Put(root, btnFood, 0, 1);
        Put(root, btnMail, 0, 2);
        Controls.Add(root);
    }

    private void ShowChild(Func<Form> create)
    {
        try { create().Show(this); }
        catch (Exception ex)
        {
            MessageBox.Show("Không mở được cửa sổ: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
