namespace LabMail.Core;

public static class ImageSniffer
{
    public const int MaxImageBytes = 10 * 1024 * 1024;

    /// <summary>Nhận dạng ảnh theo nội dung (magic bytes), không tin vào đuôi file. Không hỗ trợ SVG (có thể chứa script).</summary>
    /// <returns>Đuôi file (".png", ".jpg", ".gif", ".bmp", ".webp") hoặc null nếu không phải ảnh hợp lệ.</returns>
    public static string? DetectExtension(byte[]? d)
    {
        if (d is null || d.Length < 12 || d.Length > MaxImageBytes) return null;
        if (d[0] == 0x89 && d[1] == 0x50 && d[2] == 0x4E && d[3] == 0x47) return ".png";
        if (d[0] == 0xFF && d[1] == 0xD8 && d[2] == 0xFF) return ".jpg";
        if (d[0] == 'G' && d[1] == 'I' && d[2] == 'F' && d[3] == '8') return ".gif";
        if (d[0] == 'B' && d[1] == 'M') return ".bmp";
        if (d[0] == 'R' && d[1] == 'I' && d[2] == 'F' && d[3] == 'F' && d[8] == 'W' && d[9] == 'E' && d[10] == 'B' && d[11] == 'P') return ".webp";
        return null;
    }
}
