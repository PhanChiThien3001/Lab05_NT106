using LabMail.Core;
using MailKit;
using MailKit.Net.Imap;
using MimeKit;

namespace LabMail.Infrastructure;

/// <summary>
/// Email Client (Bài 6) phía nhận: một kết nối IMAP duy nhất cho cả phiên đăng nhập, được tái sử dụng cho Refresh/đọc thư
/// (không mở kết nối thừa) và tự kết nối lại khi bị ngắt. Mọi thao tác được tuần tự hóa bằng SemaphoreSlim.
/// </summary>
public sealed class ImapMailService : IDisposable
{
    private const int TimeoutMs = 30_000;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private ImapClient? _client;
    private EmailSettings? _settings;

    public bool IsLoggedIn => _settings is not null && _client?.IsAuthenticated == true;

    public async Task LoginAsync(EmailSettings settings, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            DisposeClient();
            _settings = settings.Clone();
            await ConnectCoreAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            DisposeClient();
            _settings = null;
            throw;
        }
        finally { _gate.Release(); }
    }

    public async Task LogoutAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            DisposeClient();
            _settings = null;   // xóa mật khẩu khỏi bộ nhớ của service
        }
        finally { _gate.Release(); }
    }

    /// <summary>Lấy tối đa <paramref name="limit"/> thư mới nhất, thư mới nhất xếp trước.</summary>
    public async Task<IReadOnlyList<MailSummary>> ListAsync(int limit = 200, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var inbox = await EnsureInboxAsync(ct).ConfigureAwait(false);
            await _client!.NoOpAsync(ct).ConfigureAwait(false);          // để server báo thư mới
            int count = inbox.Count;
            if (count == 0) return Array.Empty<MailSummary>();

            int start = Math.Max(0, count - limit);
            var items = await inbox.FetchAsync(start, -1,
                MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope | MessageSummaryItems.InternalDate | MessageSummaryItems.Flags,
                ct).ConfigureAwait(false);

            var sorted = items
                .OrderByDescending(i => i.InternalDate ?? i.Envelope?.Date ?? DateTimeOffset.MinValue)
                .ToList();

            var result = new List<MailSummary>(sorted.Count);
            for (int n = 0; n < sorted.Count; n++)
            {
                var s = sorted[n];
                var subject = string.IsNullOrWhiteSpace(s.Envelope?.Subject) ? "(không có tiêu đề)" : s.Envelope!.Subject;
                var date = (s.InternalDate ?? s.Envelope?.Date)?.ToLocalTime();
                bool read = s.Flags?.HasFlag(MessageFlags.Seen) == true;
                result.Add(new MailSummary(s.UniqueId.Id, n + 1, FormatAddresses(s.Envelope?.From), subject, date, read));
            }
            return result;
        }
        finally { _gate.Release(); }
    }

    /// <summary>Tải toàn bộ nội dung một thư (mở ở chế độ chỉ đọc nên không làm đổi cờ đã đọc).</summary>
    public async Task<MailDetail> GetDetailAsync(uint uid, CancellationToken ct = default)
    {
        await _gate.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            var inbox = await EnsureInboxAsync(ct).ConfigureAwait(false);
            using var message = await inbox.GetMessageAsync(new UniqueId(uid), ct).ConfigureAwait(false);

            var html = message.HtmlBody;
            bool isHtml = !string.IsNullOrWhiteSpace(html);
            var body = isHtml ? html! : message.TextBody ?? "";

            var replyTo = message.ReplyTo.Mailboxes.FirstOrDefault() ?? message.From.Mailboxes.FirstOrDefault();
            var replyAddress = replyTo is not null && MailValidator.IsValidAddress(replyTo.Address) ? replyTo.Address : null;

            var attachments = message.Attachments.OfType<MimePart>()
                .Select(p => p.FileName ?? "(tệp không tên)").ToList();

            return new MailDetail(uid, FormatAddresses(message.From), FormatAddresses(message.To),
                message.Subject ?? "", message.Date, body, isHtml, replyAddress, message.MessageId,
                message.References.ToList(), attachments);
        }
        finally { _gate.Release(); }
    }

    private static string FormatAddresses(InternetAddressList? list) =>
        list is null ? "" : string.Join(", ", list.Mailboxes.Select(m =>
            string.IsNullOrWhiteSpace(m.Name) ? m.Address : $"{m.Name} <{m.Address}>"));

    private async Task<IMailFolder> EnsureInboxAsync(CancellationToken ct)
    {
        if (_settings is null) throw new InvalidOperationException("Chưa đăng nhập.");
        if (_client is null || !_client.IsConnected || !_client.IsAuthenticated)
        {
            DisposeClient();
            await ConnectCoreAsync(ct).ConfigureAwait(false);   // tự kết nối lại khi mất kết nối
        }
        var inbox = _client!.Inbox;
        if (!inbox.IsOpen) await inbox.OpenAsync(FolderAccess.ReadOnly, ct).ConfigureAwait(false);
        return inbox;
    }

    private async Task ConnectCoreAsync(CancellationToken ct)
    {
        var s = _settings!;
        var client = new ImapClient { Timeout = TimeoutMs };
        try
        {
            await client.ConnectAsync(s.ImapHost, s.ImapPort, MailErrors.SocketOptionsFor(s.ImapPort), ct).ConfigureAwait(false);
            await client.AuthenticateAsync(s.Email, s.EffectivePassword, ct).ConfigureAwait(false);
            await client.Inbox.OpenAsync(FolderAccess.ReadOnly, ct).ConfigureAwait(false);
        }
        catch
        {
            client.Dispose();
            throw;
        }
        _client = client;
    }

    private void DisposeClient()
    {
        var c = _client;
        _client = null;
        if (c is null) return;
        try { if (c.IsConnected) c.Disconnect(true); } catch { /* bỏ qua lỗi khi đóng */ }
        c.Dispose();
    }

    public void Dispose()
    {
        DisposeClient();
        _settings = null;
        _gate.Dispose();
    }
}
