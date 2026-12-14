using System.Net.Sockets;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Net.Smtp;
using MailKit.Security;

namespace LabMail.Infrastructure;

public static class MailErrors
{
    /// <summary>Chuyển exception của MailKit/mạng thành thông báo tiếng Việt dễ hiểu. Không chứa mật khẩu.</summary>
    public static string ToUserMessage(Exception ex) => ex switch
    {
        MailKit.Security.AuthenticationException =>
            "Đăng nhập thất bại: sai tài khoản hoặc mật khẩu. Với Gmail hãy dùng App Password (không dùng mật khẩu Google) và bật IMAP.",
        SslHandshakeException =>
            "Không thiết lập được kết nối bảo mật (SSL/TLS). Kiểm tra lại host/port hoặc chứng chỉ của máy chủ.",
        ServiceNotConnectedException or ServiceNotAuthenticatedException =>
            "Mất kết nối tới máy chủ. Vui lòng thử lại hoặc đăng nhập lại.",
        SmtpCommandException smtp => $"Máy chủ SMTP từ chối ({smtp.StatusCode}): {smtp.Message}",
        ImapCommandException imap => $"Máy chủ IMAP từ chối: {imap.Message}",
        FileNotFoundException fnf => $"Không tìm thấy tệp: {fnf.FileName}",
        OperationCanceledException or TimeoutException => "Thao tác bị hủy hoặc quá thời gian chờ.",
        SocketException or IOException =>
            "Không kết nối được tới máy chủ. Kiểm tra mạng, host và port.",
        _ => $"Lỗi: {ex.Message}",
    };

    /// <summary>Cổng 993/465 dùng SSL ngay khi kết nối; 143/587 dùng STARTTLS; còn lại để thư viện tự chọn.</summary>
    public static SecureSocketOptions SocketOptionsFor(int port) => port switch
    {
        993 or 465 => SecureSocketOptions.SslOnConnect,
        143 or 587 => SecureSocketOptions.StartTls,
        _ => SecureSocketOptions.Auto,
    };
}
