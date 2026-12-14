namespace LabMail.Core;

public interface IContributionStore
{
    bool IsMessageProcessed(string messageKey);

    /// <summary>
    /// Ghi nguyên tử (một transaction): đánh dấu email đã xử lý + thêm các món.
    /// Trả về false (không ghi gì) nếu messageKey đã tồn tại.
    /// </summary>
    bool SaveMessage(string messageKey, IReadOnlyList<FoodContribution> items);
}

public interface IImageStore
{
    /// <returns>Đường dẫn tương đối, ví dụ "images/xxxx.png".</returns>
    string Save(byte[] data, string extension);
    void Delete(string relativePath);
}

public interface IRemoteImageFetcher
{
    /// <summary>Tải ảnh từ URL http/https. Ném exception nếu thất bại.</summary>
    byte[] Fetch(Uri uri);
}

public static class AppPaths
{
    public static string DataDirectory { get; set; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HomNayAnGi");

    public static string DatabasePath => Path.Combine(DataDirectory, "monan.db");
    public static string SettingsPath => Path.Combine(DataDirectory, "settings.json");

    /// <summary>Đổi đường dẫn tương đối trong DB thành đường dẫn tuyệt đối; null nếu thiếu file hoặc nằm ngoài thư mục dữ liệu.</summary>
    public static string? ResolveImage(string? relativePath, string? baseDirectory = null)
    {
        if (string.IsNullOrWhiteSpace(relativePath)) return null;
        var root = Path.GetFullPath(baseDirectory ?? DataDirectory);
        var full = Path.GetFullPath(Path.Combine(root, relativePath));
        if (!full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal)) return null;
        return File.Exists(full) ? full : null;
    }
}

/// <summary>Lưu ảnh vào thư mục dữ liệu ổn định của ứng dụng (%LocalAppData%\HomNayAnGi\images).</summary>
public sealed class FileImageStore : IImageStore
{
    private readonly string _root;
    public FileImageStore(string? rootDirectory = null) => _root = rootDirectory ?? AppPaths.DataDirectory;

    public string Save(byte[] data, string extension)
    {
        var dir = Path.Combine(_root, "images");
        Directory.CreateDirectory(dir);
        var name = Guid.NewGuid().ToString("N") + extension;
        File.WriteAllBytes(Path.Combine(dir, name), data);
        return "images/" + name;
    }

    public void Delete(string relativePath)
    {
        var full = AppPaths.ResolveImage(relativePath, _root);
        if (full is not null) { try { File.Delete(full); } catch (IOException) { } catch (UnauthorizedAccessException) { } }
    }
}
