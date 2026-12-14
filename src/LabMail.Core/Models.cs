namespace LabMail.Core;

/// <summary>Cấu hình tài khoản email. Mật khẩu chỉ giữ trong bộ nhớ, không bao giờ ghi ra đĩa hay log.</summary>
public sealed class EmailSettings
{
    public const string DefaultImapHost = "imap.gmail.com";
    public const int DefaultImapPort = 993;
    public const string DefaultSmtpHost = "smtp.gmail.com";
    public const int DefaultSmtpPort = 465;

    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
    public string ImapHost { get; set; } = DefaultImapHost;
    public int ImapPort { get; set; } = DefaultImapPort;
    public string SmtpHost { get; set; } = DefaultSmtpHost;
    public int SmtpPort { get; set; } = DefaultSmtpPort;

    /// <summary>Google hiển thị App Password dạng "abcd efgh ijkl mnop"; với Gmail ta bỏ khoảng trắng.</summary>
    public string EffectivePassword =>
        ImapHost.EndsWith("gmail.com", StringComparison.OrdinalIgnoreCase) ? Password.Replace(" ", "") : Password;

    public EmailSettings Clone() => (EmailSettings)MemberwiseClone();

    /// <returns>Thông báo lỗi tiếng Việt, hoặc null nếu hợp lệ.</returns>
    public string? Validate()
    {
        if (!MailValidator.IsValidAddress(Email)) return "Email tài khoản không hợp lệ.";
        if (string.IsNullOrEmpty(Password)) return "Vui lòng nhập mật khẩu / App Password.";
        if (string.IsNullOrWhiteSpace(ImapHost)) return "Vui lòng nhập IMAP Host.";
        if (string.IsNullOrWhiteSpace(SmtpHost)) return "Vui lòng nhập SMTP Host.";
        if (ImapPort is < 1 or > 65535) return "IMAP Port không hợp lệ.";
        if (SmtpPort is < 1 or > 65535) return "SMTP Port không hợp lệ.";
        return null;
    }

    // Không in mật khẩu.
    public override string ToString() => $"{Email} imap={ImapHost}:{ImapPort} smtp={SmtpHost}:{SmtpPort}";
}

public sealed record MailSummary(uint Uid, int Number, string From, string Subject, DateTimeOffset? Date, bool IsRead);

public sealed record MailDetail(
    uint Uid,
    string From,
    string To,
    string Subject,
    DateTimeOffset Date,
    string Body,
    bool IsHtml,
    string? ReplyAddress,
    string? MessageId,
    IReadOnlyList<string> References,
    IReadOnlyList<string> AttachmentNames);

public sealed class OutgoingMail
{
    public string FromName { get; set; } = "";
    public string To { get; set; } = "";
    public string Subject { get; set; } = "";
    public string Body { get; set; } = "";
    public bool IsHtml { get; set; }
    public List<string> AttachmentPaths { get; set; } = new();
    public string? InReplyTo { get; set; }
    public List<string> References { get; set; } = new();
}

public sealed record FoodContribution(
    long Id,
    string DishName,
    string? ImagePath,          // đường dẫn tương đối so với thư mục dữ liệu, ví dụ "images/abc.png"
    string Contributor,
    string? MessageKey,         // Message-ID (hoặc khóa IMAP dự phòng); null nếu thêm thủ công
    int? LineNumber,            // số dòng trong body email
    DateTime CreatedAtUtc);
