namespace LabMail.App;

/// <summary>Form cơ sở: tiện ích dựng bố cục bằng TableLayoutPanel (tự theo cỡ chữ/DPI, không dùng toạ độ pixel cứng).</summary>
public class ScaledForm : Form
{
    public ScaledForm() => AutoScaleMode = AutoScaleMode.None;

    /// <summary>Đổi pixel thiết kế (ở 96 DPI) sang pixel thật của màn hình hiện tại. Chỉ dùng cho cỡ cửa sổ/ảnh.</summary>
    protected int Px(int value) => (int)Math.Round(value * DeviceDpi / 96.0);

    /// <summary>Tạo lưới. "a" = tự co theo nội dung, "*" = chiếm phần còn lại. Ví dụ Grid("a,*", "a,a,*").</summary>
    protected static TableLayoutPanel Grid(string columns, string rows, bool fill = false)
    {
        var cols = columns.Split(',');
        var rws = rows.Split(',');
        var t = new TableLayoutPanel { ColumnCount = cols.Length, RowCount = rws.Length, Margin = Padding.Empty };
        foreach (var c in cols) t.ColumnStyles.Add(c.Trim() == "*" ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.AutoSize));
        foreach (var r in rws) t.RowStyles.Add(r.Trim() == "*" ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));
        if (fill) t.Dock = DockStyle.Fill; else { t.AutoSize = true; t.AutoSizeMode = AutoSizeMode.GrowAndShrink; }
        return t;
    }

    protected static void Put(TableLayoutPanel t, Control c, int col, int row, int colSpan = 1)
    {
        t.Controls.Add(c, col, row);
        if (colSpan > 1) t.SetColumnSpan(c, colSpan);
    }

    protected static Label Lbl(string text) =>
        new() { Text = text, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(3, 6, 10, 6) };

    /// <summary>Cho control kéo giãn theo chiều ngang trong ô lưới (chiều cao theo nội dung).</summary>
    protected static T Stretch<T>(T c) where T : Control
    {
        c.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        c.Margin = new Padding(3, 4, 3, 4);
        return c;
    }

    /// <summary>Đặt độ rộng các cột theo tỷ lệ phần trăm chiều rộng ListView (không phụ thuộc DPI).</summary>
    protected static void FitColumns(ListView list, params int[] percents)
    {
        int usable = Math.Max(100, list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4);
        for (int i = 0; i < percents.Length && i < list.Columns.Count; i++)
            list.Columns[i].Width = usable * percents[i] / 100;
    }
}
