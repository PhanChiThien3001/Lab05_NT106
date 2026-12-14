using System.Net.Mail;

namespace LabMail.Core;

public sealed record RecipientResult(IReadOnlyList<string> Valid, IReadOnlyList<string> Invalid);

public static class MailValidator
{
    public const long MaxTotalAttachmentBytes = 25L * 1024 * 1024; // giới hạn của Gmail

    public static bool IsValidAddress(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return false;
        var text = input.Trim();
        if (text.Contains(' ') || text.Length > 254) return false;
        try
        {
            var addr = new MailAddress(text);
            // Chỉ nhận địa chỉ trần "user@domain.tld" (không nhận "Tên <x@y>").
            return addr.Address == text && addr.Host.Contains('.') && !addr.Host.EndsWith('.');
        }
        catch (FormatException) { return false; }
    }

    /// <summary>Tách danh sách người nhận phân cách bởi dấu phẩy, chấm phẩy hoặc khoảng trắng.</summary>
    public static RecipientResult ParseRecipients(string? input)
    {
        var valid = new List<string>();
        var invalid = new List<string>();
        foreach (var part in (input ?? "").Split(new[] { ',', ';', ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (IsValidAddress(part)) valid.Add(part.Trim()); else invalid.Add(part.Trim());
        }
        return new RecipientResult(valid, invalid);
    }

    /// <returns>Thông báo lỗi tiếng Việt, hoặc null nếu thư hợp lệ để gửi.</returns>
    public static string? ValidateOutgoing(OutgoingMail mail)
    {
        var recipients = ParseRecipients(mail.To);
        if (recipients.Valid.Count == 0 && recipients.Invalid.Count == 0) return "Vui lòng nhập địa chỉ người nhận (To).";
        if (recipients.Invalid.Count > 0) return "Địa chỉ người nhận không hợp lệ: " + string.Join(", ", recipients.Invalid);
        if (string.IsNullOrWhiteSpace(mail.Body) && mail.AttachmentPaths.Count == 0)
            return "Nội dung thư đang trống và không có tệp đính kèm.";

        long total = 0;
        foreach (var path in mail.AttachmentPaths)
        {
            if (!File.Exists(path)) return $"Tệp đính kèm không tồn tại: {path}";
            try { total += new FileInfo(path).Length; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { return $"Không đọc được tệp đính kèm: {path}"; }
        }
        if (total > MaxTotalAttachmentBytes) return "Tổng dung lượng tệp đính kèm vượt quá 25 MB.";
        return null;
    }
}
