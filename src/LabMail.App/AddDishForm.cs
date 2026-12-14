using LabMail.Core;

namespace LabMail.App;

/// <summary>Hộp thoại thêm món thủ công (chức năng cơ bản của ứng dụng Hôm nay ăn gì).</summary>
public sealed class AddDishForm : ScaledForm
{
    private readonly TextBox _txtName = new();
    private readonly TextBox _txtContributor = new() { Text = ContributionParser.AnonymousName };
    private readonly TextBox _txtImage = new() { ReadOnly = true };

    public string DishName => _txtName.Text.Trim();
    public string Contributor => ContributionParser.ResolveContributor(_txtContributor.Text);
    public string? ImagePath => string.IsNullOrWhiteSpace(_txtImage.Text) ? null : _txtImage.Text;

    public AddDishForm()
    {
        Text = "Thêm món ăn";
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = false;
        ClientSize = new Size(Px(480), Px(210));

        var btnBrowse = new Button { Text = "Chọn ảnh...", AutoSize = true, Margin = new Padding(3, 2, 3, 2) };
        var btnOk = new Button { Text = "Thêm", AutoSize = true, MinimumSize = new Size(Px(86), 0) };
        var btnCancel = new Button { Text = "Hủy", AutoSize = true, MinimumSize = new Size(Px(86), 0), DialogResult = DialogResult.Cancel };
        var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right, FlowDirection = FlowDirection.LeftToRight, Margin = new Padding(0, 10, 0, 0) };
        buttons.Controls.AddRange(new Control[] { btnOk, btnCancel });

        var g = Grid("a,*,a", "a,a,a,a", fill: true);
        g.Padding = new Padding(14);
        Put(g, Lbl("Tên món ăn:"), 0, 0); Put(g, Stretch(_txtName), 1, 0, 2);
        Put(g, Lbl("Người đóng góp:"), 0, 1); Put(g, Stretch(_txtContributor), 1, 1, 2);
        Put(g, Lbl("Hình ảnh:"), 0, 2); Put(g, Stretch(_txtImage), 1, 2); Put(g, btnBrowse, 2, 2);
        Put(g, buttons, 0, 3, 3);
        Controls.Add(g);
        CancelButton = btnCancel;
        AcceptButton = btnOk;

        btnBrowse.Click += (_, _) =>
        {
            using var ofd = new OpenFileDialog { Filter = "Ảnh|*.png;*.jpg;*.jpeg;*.gif;*.bmp;*.webp|Tất cả|*.*" };
            if (ofd.ShowDialog(this) == DialogResult.OK) _txtImage.Text = ofd.FileName;
        };
        btnOk.Click += (_, _) =>
        {
            if (DishName.Length == 0) { MessageBox.Show("Vui lòng nhập tên món ăn.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
            DialogResult = DialogResult.OK;
        };
    }
}
