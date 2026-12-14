namespace LabMail.Core;

public sealed record IncomingAttachment(string? FileName, string? ContentId, Func<byte[]> ReadBytes);

/// <param name="MessageKey">Message-ID (hoặc khóa IMAP dự phòng) – định danh duy nhất của email, dùng để chống nhập trùng.</param>
public sealed record IncomingMessage(
    string MessageKey,
    string? Subject,
    string? SenderName,
    string Body,
    IReadOnlyList<IncomingAttachment> Attachments);

public enum ImportStatus { NotContribution, AlreadyProcessed, Imported, NoValidLines }

public sealed record ImportResult(ImportStatus Status, int ImportedCount, IReadOnlyList<string> Warnings)
{
    /// <summary>Chỉ đánh dấu đã đọc khi email là email đóng góp và đã được xử lý/ghi DB xong (hoặc đã xử lý từ trước).</summary>
    public bool CanMarkAsRead => Status != ImportStatus.NotContribution;
}

/// <summary>Quy trình nhập một email đóng góp: kiểm tra subject → chống trùng → tách dòng → ghép ảnh → lưu nguyên tử.</summary>
public sealed class ContributionImporter
{
    private readonly IContributionStore _store;
    private readonly IImageStore _images;
    private readonly IRemoteImageFetcher? _fetcher;

    public ContributionImporter(IContributionStore store, IImageStore images, IRemoteImageFetcher? fetcher = null)
    {
        _store = store;
        _images = images;
        _fetcher = fetcher;
    }

    public ImportResult Import(IncomingMessage message)
    {
        var warnings = new List<string>();
        if (!ContributionParser.IsContributionSubject(message.Subject))
            return new ImportResult(ImportStatus.NotContribution, 0, warnings);
        if (_store.IsMessageProcessed(message.MessageKey))
            return new ImportResult(ImportStatus.AlreadyProcessed, 0, warnings);

        var parsed = ContributionParser.Parse(message.Body);
        warnings.AddRange(parsed.Errors);
        var contributor = ContributionParser.ResolveContributor(message.SenderName);

        var savedImages = new List<string>();
        try
        {
            var items = new List<FoodContribution>();
            foreach (var line in parsed.Lines)
            {
                var imagePath = ResolveImage(line, message, warnings);
                if (imagePath is not null) savedImages.Add(imagePath);
                items.Add(new FoodContribution(0, line.DishName, imagePath, contributor,
                    message.MessageKey, line.LineNumber, DateTime.UtcNow));
            }

            if (!_store.SaveMessage(message.MessageKey, items))
            {
                DeleteAll(savedImages);                       // người khác vừa nhập xong email này
                return new ImportResult(ImportStatus.AlreadyProcessed, 0, warnings);
            }
            return new ImportResult(items.Count == 0 ? ImportStatus.NoValidLines : ImportStatus.Imported, items.Count, warnings);
        }
        catch
        {
            DeleteAll(savedImages);                           // không để lại ảnh mồ côi nếu ghi DB lỗi
            throw;
        }
    }

    private void DeleteAll(IEnumerable<string> paths)
    {
        foreach (var p in paths) _images.Delete(p);
    }

    private string? ResolveImage(ContributionLine line, IncomingMessage message, List<string> warnings)
    {
        var reference = line.ImageReference.Trim();
        var prefix = $"Dòng {line.LineNumber} ({line.DishName})";
        if (reference.Length == 0) { warnings.Add($"{prefix}: không có thông tin hình ảnh."); return null; }

        try
        {
            byte[]? data = null;
            if (Uri.TryCreate(reference, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                if (_fetcher is null) { warnings.Add($"{prefix}: không hỗ trợ tải ảnh từ URL."); return null; }
                data = _fetcher.Fetch(uri);
            }
            else
            {
                // Chỉ lấy tên file; đường dẫn trên máy người gửi (C:\...) không có giá trị trên máy nhận.
                var fileName = Path.GetFileName(reference.Replace('\\', '/'));
                var contentId = reference.StartsWith("cid:", StringComparison.OrdinalIgnoreCase) ? reference[4..] : reference;
                contentId = contentId.Trim('<', '>');
                var attachment =
                    message.Attachments.FirstOrDefault(a => !string.IsNullOrEmpty(a.FileName) &&
                        string.Equals(a.FileName, fileName, StringComparison.OrdinalIgnoreCase))
                    ?? message.Attachments.FirstOrDefault(a => !string.IsNullOrEmpty(a.ContentId) &&
                        string.Equals(a.ContentId.Trim('<', '>'), contentId, StringComparison.OrdinalIgnoreCase));
                if (attachment is null) { warnings.Add($"{prefix}: không tìm thấy tệp đính kèm '{fileName}'."); return null; }
                data = attachment.ReadBytes();
            }

            var ext = ImageSniffer.DetectExtension(data);
            if (ext is null) { warnings.Add($"{prefix}: tệp '{reference}' không phải ảnh hợp lệ (png/jpg/gif/bmp/webp, tối đa 10 MB)."); return null; }
            return _images.Save(data!, ext);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            warnings.Add($"{prefix}: lỗi xử lý ảnh ({ex.Message}).");
            return null;
        }
    }
}
