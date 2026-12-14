using LabMail.Core;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MimeKit;

namespace LabMail.Infrastructure;

public sealed record SyncSummary(
    int CandidateEmails,
    int ImportedEmails,
    int ImportedDishes,
    int SkippedAlreadyImported,
    int MarkedAsRead,
    IReadOnlyList<string> Problems);

/// <summary>
/// Bài 5: tải email "Đóng góp món ăn" qua IMAP, chuyển cho <see cref="ContributionImporter"/> xử lý/ghi DB,
/// và CHỈ đánh dấu đã đọc (cờ \Seen) sau khi đã ghi DB thành công. Không bao giờ xóa email gốc.
/// </summary>
public sealed class ContributionEmailService
{
    private readonly ContributionImporter _importer;
    private readonly IContributionStore _store;

    public ContributionEmailService(ContributionImporter importer, IContributionStore store)
    {
        _importer = importer;
        _store = store;
    }

    public async Task<SyncSummary> SyncAsync(EmailSettings settings, IProgress<string>? progress = null, CancellationToken ct = default)
    {
        var problems = new List<string>();
        int candidates = 0, importedEmails = 0, dishes = 0, skipped = 0, marked = 0;

        using var client = new ImapClient { Timeout = 30_000 };
        progress?.Report($"Đang kết nối {settings.ImapHost}:{settings.ImapPort} ...");
        await client.ConnectAsync(settings.ImapHost, settings.ImapPort, MailErrors.SocketOptionsFor(settings.ImapPort), ct).ConfigureAwait(false);
        await client.AuthenticateAsync(settings.Email, settings.EffectivePassword, ct).ConfigureAwait(false);

        var inbox = client.Inbox;
        await inbox.OpenAsync(FolderAccess.ReadWrite, ct).ConfigureAwait(false);   // cần ReadWrite để đặt cờ \Seen

        var uids = await FindCandidateUidsAsync(inbox, ct).ConfigureAwait(false);
        var summaries = uids.Count == 0
            ? new List<IMessageSummary>()
            : (await inbox.FetchAsync(uids, MessageSummaryItems.UniqueId | MessageSummaryItems.Envelope | MessageSummaryItems.Flags, ct).ConfigureAwait(false))
                .Where(s => ContributionParser.IsContributionSubject(s.Envelope?.Subject))
                .OrderBy(s => s.UniqueId.Id)
                .ToList();

        candidates = summaries.Count;
        progress?.Report($"Tìm thấy {candidates} email đóng góp.");

        foreach (var summary in summaries)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                // Bỏ qua sớm (không tải nội dung) nếu Message-ID đã được nhập trước đó.
                var earlyKey = NormalizeId(summary.Envelope?.MessageId);
                bool alreadyKnown = earlyKey is not null && _store.IsMessageProcessed(earlyKey);

                ImportResult? result = null;
                if (!alreadyKnown)
                {
                    using var message = await inbox.GetMessageAsync(summary.UniqueId, ct).ConfigureAwait(false);
                    var incoming = ToIncoming(message, settings.Email, inbox.UidValidity, summary.UniqueId.Id);
                    result = _importer.Import(incoming);       // ghi DB nguyên tử; ném exception nếu lỗi
                    foreach (var w in result.Warnings) problems.Add($"UID {summary.UniqueId.Id}: {w}");
                }

                if (result is { Status: ImportStatus.Imported or ImportStatus.NoValidLines })
                {
                    importedEmails++;
                    dishes += result.ImportedCount;
                    progress?.Report($"Đã nhập {result.ImportedCount} món từ email UID {summary.UniqueId.Id}.");
                }
                else skipped++;

                // Đánh dấu đã đọc SAU khi dữ liệu đã được lưu. Nếu bước này lỗi, lần đồng bộ sau vẫn không nhập trùng.
                bool needMark = result?.CanMarkAsRead ?? alreadyKnown;
                if (needMark && summary.Flags?.HasFlag(MessageFlags.Seen) != true)
                {
                    try
                    {
                        await inbox.AddFlagsAsync(summary.UniqueId, MessageFlags.Seen, true, ct).ConfigureAwait(false);
                        marked++;
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException)
                    {
                        problems.Add($"UID {summary.UniqueId.Id}: nhập xong nhưng không đánh dấu đã đọc được ({MailErrors.ToUserMessage(ex)}).");
                    }
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // Lỗi một email không làm hỏng cả đợt; email lỗi không bị đánh dấu đã đọc nên sẽ được thử lại.
                problems.Add($"UID {summary.UniqueId.Id}: bỏ qua do lỗi - {MailErrors.ToUserMessage(ex)}");
            }
        }

        await client.DisconnectAsync(true, ct).ConfigureAwait(false);
        return new SyncSummary(candidates, importedEmails, dishes, skipped, marked, problems);
    }

    private static async Task<IList<UniqueId>> FindCandidateUidsAsync(IMailFolder inbox, CancellationToken ct)
    {
        try
        {
            return await inbox.SearchAsync(SearchQuery.SubjectContains(ContributionParser.RequiredSubject), ct).ConfigureAwait(false);
        }
        catch (MailKit.Net.Imap.ImapCommandException)
        {
            // Máy chủ không hỗ trợ tìm kiếm UTF-8: lấy 500 thư mới nhất, bộ lọc Subject chính xác được áp dụng sau.
            var all = await inbox.SearchAsync(SearchQuery.All, ct).ConfigureAwait(false);
            return all.Skip(Math.Max(0, all.Count - 500)).ToList();
        }
    }

    private static string? NormalizeId(string? id)
    {
        var t = id?.Trim().Trim('<', '>').Trim();
        return string.IsNullOrEmpty(t) ? null : t;
    }

    private static IncomingMessage ToIncoming(MimeMessage message, string account, uint uidValidity, uint uid)
    {
        // Khóa chống trùng: Message-ID; nếu thiếu thì dùng tài khoản + UIDVALIDITY + UID.
        var key = NormalizeId(message.MessageId) ?? $"imap:{account.ToLowerInvariant()}:{uidValidity}:{uid}";
        var senderName = message.From.Mailboxes.FirstOrDefault()?.Name;

        var text = message.TextBody;
        var body = !string.IsNullOrWhiteSpace(text) ? text : MailText.HtmlToText(message.HtmlBody);

        var attachments = new List<IncomingAttachment>();
        foreach (var part in message.BodyParts.OfType<MimePart>())
        {
            var fileName = part.FileName ?? part.ContentType.Name;
            bool isTextBody = part.ContentType.IsMimeType("text", "*") && string.IsNullOrEmpty(fileName);
            if (isTextBody) continue;
            if (string.IsNullOrEmpty(fileName) && string.IsNullOrEmpty(part.ContentId)) continue;

            var captured = part;
            attachments.Add(new IncomingAttachment(fileName, part.ContentId, () =>
            {
                using var ms = new MemoryStream();
                captured.Content.DecodeTo(ms);          // giải mã base64/quoted-printable
                return ms.ToArray();
            }));
        }
        return new IncomingMessage(key, message.Subject, senderName, body ?? "", attachments);
    }
}
