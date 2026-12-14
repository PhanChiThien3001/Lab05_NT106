using System.Text;

namespace LabMail.Core;

public sealed record ContributionLine(int LineNumber, string DishName, string ImageReference);
public sealed record ParseResult(IReadOnlyList<ContributionLine> Lines, IReadOnlyList<string> Errors);

public static class ContributionParser
{
    public const string RequiredSubject = "Đóng góp món ăn";
    public const string AnonymousName = "Người ẩn danh";
    public const int MaxDishNameLength = 200;

    private static string Canonical(string? text)
    {
        var s = (text ?? "").Normalize(NormalizationForm.FormC);
        return string.Join(' ', s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>So khớp Subject "Đóng góp món ăn" (không phân biệt hoa/thường, chuẩn hóa Unicode và khoảng trắng).</summary>
    public static bool IsContributionSubject(string? subject) =>
        string.Equals(Canonical(subject), Canonical(RequiredSubject), StringComparison.OrdinalIgnoreCase);

    /// <summary>Tên người đóng góp: lấy display name của người gửi, rỗng thì là "Người ẩn danh".</summary>
    public static string ResolveContributor(string? displayName)
    {
        var name = (displayName ?? "").Trim().Trim('"', '\'').Trim();
        return name.Length == 0 ? AnonymousName : name;
    }

    /// <summary>Tách body (plain text) thành các dòng "&lt;Tên món&gt;;&lt;Hình ảnh&gt;".</summary>
    public static ParseResult Parse(string? body)
    {
        var lines = new List<ContributionLine>();
        var errors = new List<string>();
        var text = (body ?? "").Replace("\uFEFF", "").Replace("\u200B", "")
                               .Replace("\r\n", "\n").Replace('\r', '\n');
        var rawLines = text.Split('\n');
        for (int i = 0; i < rawLines.Length; i++)
        {
            int lineNumber = i + 1;
            var line = rawLines[i].Trim();
            if (line.Length == 0 || line.StartsWith('>')) continue;   // dòng trống / trích dẫn
            if (line == "--") break;                                  // chữ ký email

            int sep = line.IndexOf(';');
            if (sep < 0) { errors.Add($"Dòng {lineNumber}: thiếu dấu ';' giữa tên món và hình ảnh."); continue; }

            var dish = line[..sep].Trim();
            var image = line[(sep + 1)..].Trim();
            if (dish.Length == 0) { errors.Add($"Dòng {lineNumber}: tên món ăn trống."); continue; }
            if (dish.Length > MaxDishNameLength) { errors.Add($"Dòng {lineNumber}: tên món quá dài."); continue; }
            lines.Add(new ContributionLine(lineNumber, dish, image));
        }
        return new ParseResult(lines, errors);
    }
}
