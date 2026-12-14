using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace LabMail.Core;

public static class MailText
{
    private const RegexOptions Ci = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

    /// <summary>Thêm đúng một tiền tố "Re: " (không lặp "Re: Re: ...").</summary>
    public static string NormalizeReplySubject(string? subject)
    {
        var core = Regex.Replace(subject ?? "", @"^\s*(re\s*:\s*)+", "", Ci).Trim();
        return core.Length == 0 ? "Re:" : "Re: " + core;
    }

    /// <summary>Trích dẫn nội dung thư gốc (dạng "> ...") để đặt dưới phần trả lời.</summary>
    public static string QuoteForReply(string sender, DateTimeOffset date, string plainBody)
    {
        var sb = new StringBuilder();
        sb.Append("\r\n\r\n");
        sb.Append($"Vào {date.ToLocalTime():dd/MM/yyyy HH:mm}, {sender} đã viết:\r\n");
        foreach (var line in NormalizeNewlines(plainBody).Split("\r\n"))
            sb.Append("> ").Append(line).Append("\r\n");
        return sb.ToString();
    }

    public static string NormalizeNewlines(string? text) =>
        (text ?? "").Replace("\r\n", "\n").Replace('\r', '\n').Replace("\n", "\r\n");

    /// <summary>Chuyển HTML thành văn bản thuần, giữ ngắt dòng ở br/p/div/li/tr/h1-h6.</summary>
    public static string HtmlToText(string? html)
    {
        if (string.IsNullOrEmpty(html)) return "";
        var s = Regex.Replace(html, @"<!--.*?-->", "", Ci | RegexOptions.Singleline);
        s = Regex.Replace(s, @"<(script|style|head)\b[^>]*>.*?</\1\s*>", "", Ci | RegexOptions.Singleline);
        s = Regex.Replace(s, @"<br\s*/?>|</(p|div|li|tr|h[1-6]|ul|ol|table)\s*>", "\n", Ci);
        s = Regex.Replace(s, @"<[^>]+>", "");
        s = WebUtility.HtmlDecode(s);
        s = Regex.Replace(s, @"[ \t\u00A0]+\n", "\n");
        s = Regex.Replace(s, @"\n{3,}", "\n\n");
        return s.Trim();
    }

    /// <summary>
    /// Làm sạch HTML cơ bản trước khi hiển thị trong WebBrowser: bỏ script/iframe/object..., thuộc tính on*, URL javascript:.
    /// Đây là lớp phòng vệ cơ bản, không thay thế một thư viện sanitizer chuyên dụng.
    /// </summary>
    public static string SanitizeHtml(string? html)
    {
        var s = html ?? "";
        s = Regex.Replace(s, @"<!--.*?-->", "", Ci | RegexOptions.Singleline);
        s = Regex.Replace(s, @"<(script|iframe|object|embed|applet|frameset|noscript)\b[^>]*>.*?</\1\s*>", "", Ci | RegexOptions.Singleline);
        s = Regex.Replace(s, @"<\s*/?\s*(script|iframe|object|embed|applet|frame|frameset|base|link|meta)\b[^>]*>", "", Ci);
        s = Regex.Replace(s, @"\son[a-z]+\s*=\s*(""[^""]*""|'[^']*'|[^\s>]+)", "", Ci);
        s = Regex.Replace(s, @"(javascript|vbscript)\s*:", "blocked:", Ci);
        return "<html><head><meta charset=\"utf-8\"><style>body{font-family:Segoe UI,Arial,sans-serif;font-size:10pt;word-wrap:break-word}</style></head><body>"
               + s + "</body></html>";
    }
}
