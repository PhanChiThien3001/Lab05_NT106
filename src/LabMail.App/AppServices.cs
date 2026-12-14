using System.Text.Json;
using LabMail.Core;
using LabMail.Infrastructure;

namespace LabMail.App;

/// <summary>Khởi tạo và dùng chung các service. Không chứa thông tin đăng nhập.</summary>
internal static class AppServices
{
    private static readonly Lazy<SqliteDishRepository> LazyRepository = new(() => new SqliteDishRepository(AppPaths.DatabasePath));
    public static SqliteDishRepository Repository => LazyRepository.Value;
    public static IImageStore ImageStore { get; } = new FileImageStore();

    public static ContributionEmailService CreateContributionService() =>
        new(new ContributionImporter(Repository, ImageStore, new HttpImageFetcher()), Repository);

    // ----- Lưu cấu hình KHÔNG gồm mật khẩu -----
    private sealed record StoredSettings(string Email, string ImapHost, int ImapPort, string SmtpHost, int SmtpPort);

    public static EmailSettings LoadSettings()
    {
        var s = new EmailSettings();
        try
        {
            if (File.Exists(AppPaths.SettingsPath))
            {
                var st = JsonSerializer.Deserialize<StoredSettings>(File.ReadAllText(AppPaths.SettingsPath));
                if (st is not null)
                {
                    s.Email = st.Email ?? "";
                    s.ImapHost = string.IsNullOrWhiteSpace(st.ImapHost) ? EmailSettings.DefaultImapHost : st.ImapHost;
                    s.ImapPort = st.ImapPort is > 0 and <= 65535 ? st.ImapPort : EmailSettings.DefaultImapPort;
                    s.SmtpHost = string.IsNullOrWhiteSpace(st.SmtpHost) ? EmailSettings.DefaultSmtpHost : st.SmtpHost;
                    s.SmtpPort = st.SmtpPort is > 0 and <= 65535 ? st.SmtpPort : EmailSettings.DefaultSmtpPort;
                }
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { /* dùng mặc định */ }
        return s;
    }

    public static void SaveSettings(EmailSettings s)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataDirectory);
            File.WriteAllText(AppPaths.SettingsPath,
                JsonSerializer.Serialize(new StoredSettings(s.Email, s.ImapHost, s.ImapPort, s.SmtpHost, s.SmtpPort)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* không quan trọng */ }
    }
}
