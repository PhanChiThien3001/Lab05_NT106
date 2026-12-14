using LabMail.Core;
using MailKit.Net.Smtp;
using MimeKit;

namespace LabMail.Infrastructure;

/// <summary>Gửi email qua SMTP của tài khoản đang đăng nhập; đính kèm tệp thật vào MIME message.</summary>
public sealed class SmtpMailService
{
    public async Task SendAsync(EmailSettings settings, OutgoingMail mail, CancellationToken ct = default)
    {
        var error = MailValidator.ValidateOutgoing(mail);
        if (error is not null) throw new ArgumentException(error);
        var recipients = MailValidator.ParseRecipients(mail.To).Valid;

        using var message = new MimeMessage();
        // From luôn là tài khoản đã xác thực, không lấy từ ô nhập của người dùng.
        message.From.Add(new MailboxAddress(mail.FromName?.Trim() ?? "", settings.Email));
        foreach (var r in recipients) message.To.Add(MailboxAddress.Parse(r));
        message.Subject = mail.Subject ?? "";

        if (!string.IsNullOrWhiteSpace(mail.InReplyTo))
        {
            message.InReplyTo = mail.InReplyTo;
            foreach (var reference in mail.References) message.References.Add(reference);
            if (!message.References.Contains(mail.InReplyTo)) message.References.Add(mail.InReplyTo);
        }

        var builder = new BodyBuilder();
        if (mail.IsHtml)
        {
            builder.HtmlBody = mail.Body;
            builder.TextBody = MailText.HtmlToText(mail.Body);      // phần dự phòng cho client không đọc được HTML
        }
        else
        {
            builder.TextBody = mail.Body;
        }
        foreach (var path in mail.AttachmentPaths) builder.Attachments.Add(path);   // đọc file thực vào MIME
        message.Body = builder.ToMessageBody();

        using var client = new SmtpClient { Timeout = 30_000 };
        await client.ConnectAsync(settings.SmtpHost, settings.SmtpPort, MailErrors.SocketOptionsFor(settings.SmtpPort), ct).ConfigureAwait(false);
        await client.AuthenticateAsync(settings.Email, settings.EffectivePassword, ct).ConfigureAwait(false);
        await client.SendAsync(message, ct).ConfigureAwait(false);
        await client.DisconnectAsync(true, ct).ConfigureAwait(false);
    }
}
