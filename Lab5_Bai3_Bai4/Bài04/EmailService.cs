using System;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace Bai04
{
    /// <summary>Gửi email xác nhận vé cho khách hàng qua SMTP của Gmail (Lab 5 - Bài 4).</summary>
    public static class EmailService
    {
        // Thông tin SMTP Gmail theo bảng trong đề Lab 5
        private const string SmtpHost = "smtp.gmail.com";
        private const int SmtpPort = 465;

        private const string CinemaName = "Beta Cinemas";
        private const string Slogan = "Chúc quý khách có những giây phút xem phim thật vui vẻ cùng Beta Cinemas!";

        /// <summary>
        /// Gửi 1 email duy nhất cho mỗi lần đặt vé. Nếu khách đặt nhiều vé thì tất cả số ghế
        /// nằm chung trong 1 email (BookingRecord.Seats chứa toàn bộ ghế của lần đặt đó).
        /// </summary>
        public static async Task SendBookingConfirmationAsync(BookingRecord booking, Movie movie, EmailSettings settings)
        {
            if (!settings.IsConfigured)
            {
                throw new InvalidOperationException(
                    "Chưa cấu hình tài khoản gửi email. Hãy bấm nút \"Cài đặt email\" ở form chính.");
            }

            byte[] posterBytes = await TryDownloadPosterAsync(movie.PosterUrl);

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(CinemaName, settings.SenderEmail));
            message.To.Add(new MailboxAddress(booking.CustomerName, booking.CustomerEmail));
            message.Subject = "Xác nhận đặt vé - " + booking.MovieName;

            var bodyBuilder = new BodyBuilder();
            string posterContentId = null;

            if (posterBytes != null)
            {
                MimeEntity posterImage = bodyBuilder.LinkedResources.Add(
                    "poster", posterBytes, ContentType.Parse(GuessImageMimeType(posterBytes)));
                posterImage.ContentId = MimeKit.Utils.MimeUtils.GenerateMessageId();
                posterContentId = posterImage.ContentId;
            }

            bodyBuilder.HtmlBody = BuildHtmlBody(booking, posterContentId);
            bodyBuilder.TextBody = BuildTextBody(booking);
            message.Body = bodyBuilder.ToMessageBody();

            using (var client = new SmtpClient())
            {
                await client.ConnectAsync(SmtpHost, SmtpPort, SecureSocketOptions.SslOnConnect);
                await client.AuthenticateAsync(settings.SenderEmail, settings.AppPassword);
                await client.SendAsync(message);
                await client.DisconnectAsync(true);
            }
        }

        private static async Task<byte[]> TryDownloadPosterAsync(string posterUrl)
        {
            if (string.IsNullOrEmpty(posterUrl))
            {
                return null;
            }

            try
            {
                return await MovieScraper.DownloadBytesAsync(posterUrl);
            }
            catch (Exception)
            {
                // Không tải được poster thì vẫn gửi email, chỉ là không có ảnh
                return null;
            }
        }

        private static string GuessImageMimeType(byte[] data)
        {
            if (data.Length > 4 && data[0] == 0x89 && data[1] == 0x50)
            {
                return "image/png";
            }
            if (data.Length > 3 && data[0] == 0x47 && data[1] == 0x49 && data[2] == 0x46)
            {
                return "image/gif";
            }
            if (data.Length > 12 && data[8] == 0x57 && data[9] == 0x45 && data[10] == 0x42 && data[11] == 0x50)
            {
                return "image/webp";
            }
            return "image/jpeg";
        }

        private static string BuildHtmlBody(BookingRecord booking, string posterContentId)
        {
            string seats = WebUtility.HtmlEncode(string.Join(", ", booking.Seats));

            var html = new StringBuilder();
            html.Append("<div style=\"font-family:Segoe UI,Arial,sans-serif;max-width:640px;margin:auto;")
                .Append("border:1px solid #ddd;border-radius:8px;overflow:hidden;\">");

            html.Append("<div style=\"background:#c0392b;color:#fff;padding:14px 20px;font-size:20px;font-weight:bold;\">")
                .Append(WebUtility.HtmlEncode(CinemaName)).Append(" - Xác nhận đặt vé</div>");

            html.Append("<table style=\"width:100%;border-collapse:collapse;\"><tr>");

            if (posterContentId != null)
            {
                html.Append("<td style=\"width:200px;padding:16px;vertical-align:top;\">")
                    .Append("<img src=\"cid:").Append(posterContentId)
                    .Append("\" alt=\"Poster\" style=\"width:200px;border-radius:6px;\"/></td>");
            }

            html.Append("<td style=\"padding:16px;vertical-align:top;font-size:15px;line-height:1.7;\">");
            html.Append("<div>Khách hàng: <b>").Append(WebUtility.HtmlEncode(booking.CustomerName)).Append("</b></div>");
            html.Append("<div>Phim: <b style=\"color:#c0392b;\">").Append(WebUtility.HtmlEncode(booking.MovieName)).Append("</b></div>");
            html.Append("<div>Phòng chiếu: <b>").Append(booking.Room).Append("</b></div>");
            html.Append("<div>Số ghế: <b>").Append(seats).Append("</b></div>");
            html.Append("<div>Tổng tiền: <b>").Append(SeatPricing.FormatMoney(booking.TotalPrice)).Append("</b></div>");
            html.Append("<div>Thời gian đặt: ").Append(booking.BookedAt.ToString("dd/MM/yyyy HH:mm")).Append("</div>");
            html.Append("</td></tr></table>");

            html.Append("<div style=\"padding:14px 20px;background:#fafafa;font-style:italic;color:#555;\">")
                .Append(WebUtility.HtmlEncode(Slogan)).Append("</div>");
            html.Append("</div>");

            return html.ToString();
        }

        private static string BuildTextBody(BookingRecord booking)
        {
            return "XÁC NHẬN ĐẶT VÉ - " + CinemaName + "\n\n" +
                   "Khách hàng: " + booking.CustomerName + "\n" +
                   "Phim: " + booking.MovieName + "\n" +
                   "Phòng chiếu: " + booking.Room + "\n" +
                   "Số ghế: " + string.Join(", ", booking.Seats) + "\n" +
                   "Tổng tiền: " + SeatPricing.FormatMoney(booking.TotalPrice) + "\n\n" +
                   Slogan;
        }
    }
}
