using System.Text;
using LabMail.Core;

// Bộ test console không cần gói NuGet: chạy bằng `dotnet run --project tests/LabMail.Core.Tests`.
int passed = 0, failed = 0;
void Check(string name, bool condition)
{
    if (condition) { passed++; Console.WriteLine($"  [PASS] {name}"); }
    else { failed++; Console.WriteLine($"  [FAIL] {name}"); }
}
void Section(string title) => Console.WriteLine($"\n== {title} ==");

byte[] Png() => new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0, 1, 2, 3 };
byte[] Jpg() => new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0, 0x10, 0x4A, 0x46, 0x49, 0x46, 0, 1, 2 };

IncomingMessage Msg(string key, string subject, string? sender, string body, params IncomingAttachment[] att) =>
    new(key, subject, sender, body, att);
IncomingAttachment Att(string name, byte[] data, string? cid = null) => new(name, cid, () => data);

(ContributionImporter imp, FakeStore store, FakeImages images, FakeFetcher fetcher) NewImporter(bool storeFails = false)
{
    var s = new FakeStore { FailOnSave = storeFails };
    var i = new FakeImages();
    var f = new FakeFetcher();
    return (new ContributionImporter(s, i, f), s, i, f);
}

Section("ContributionParser");
{
    var r = ContributionParser.Parse("Bún bò;bun-bo.jpg\r\nCơm tấm;com-tam.jpg\r\nPhở bò;pho-bo.jpg");
    Check("3 dòng hợp lệ", r.Lines.Count == 3 && r.Errors.Count == 0);
    Check("Tên món & ảnh đúng", r.Lines[1].DishName == "Cơm tấm" && r.Lines[1].ImageReference == "com-tam.jpg");
    Check("Số dòng đúng", r.Lines[2].LineNumber == 3);
    Check("Bỏ dòng trống, trim khoảng trắng", ContributionParser.Parse("\n  Gỏi cuốn ;  goi.png \n\n").Lines[0].DishName == "Gỏi cuốn");
    Check("Dòng thiếu ';' báo lỗi", ContributionParser.Parse("Bánh mì").Errors.Count == 1);
    Check("Tên món trống báo lỗi", ContributionParser.Parse(";a.jpg").Errors.Count == 1);
    Check("Bỏ dòng trích dẫn '>'", ContributionParser.Parse("> Bún;a.jpg\nPhở;b.jpg").Lines.Count == 1);
    Check("Dừng ở chữ ký '--'", ContributionParser.Parse("Phở;b.jpg\n--\nTên;x.jpg").Lines.Count == 1);
    Check("Body null không lỗi", ContributionParser.Parse(null).Lines.Count == 0);
    Check("Subject đúng", ContributionParser.IsContributionSubject("Đóng góp món ăn"));
    Check("Subject không phân biệt hoa thường/khoảng trắng", ContributionParser.IsContributionSubject("  đóng  góp MÓN ăn "));
    Check("Subject dạng Unicode phân rã (NFD)", ContributionParser.IsContributionSubject("Đóng góp món ăn".Normalize(NormalizationForm.FormD)));
    Check("Subject sai bị loại", !ContributionParser.IsContributionSubject("Re: Đóng góp món ăn") && !ContributionParser.IsContributionSubject("Hello"));
    Check("Người gửi không tên -> Người ẩn danh", ContributionParser.ResolveContributor(null) == "Người ẩn danh" && ContributionParser.ResolveContributor("  ") == "Người ẩn danh");
    Check("Người gửi có tên (bỏ ngoặc kép)", ContributionParser.ResolveContributor("\"Nguyễn Văn A\"") == "Nguyễn Văn A");
}

Section("MailText: HTML -> text (body HTML của bài 5)");
{
    var html = "<html><body><p>Bún bò;bun-bo.jpg</p><div>Cơm tấm;com-tam.jpg</div>Phở&nbsp;bò;pho-bo.jpg<br>Gỏi &amp; cuốn;goi.png</body></html>";
    var r = ContributionParser.Parse(MailText.HtmlToText(html));
    Check("HTML: 4 món", r.Lines.Count == 4);
    Check("HTML: giải mã entity", r.Lines[3].DishName == "Gỏi & cuốn");
    Check("HTML: nbsp được xử lý", r.Lines[2].DishName.Replace('\u00A0', ' ') == "Phở bò");
}

Section("ContributionImporter: luồng bài 5");
{
    var (imp, store, images, _) = NewImporter();
    var m = Msg("id-1@x", "Đóng góp món ăn", "Nguyễn Văn A", "Bún bò;bun-bo.jpg\nCơm tấm;com-tam.png",
        Att("bun-bo.jpg", Jpg()), Att("COM-TAM.PNG", Png()));
    var r = imp.Import(m);
    Check("Một email nhiều món -> Imported 2", r.Status == ImportStatus.Imported && r.ImportedCount == 2);
    Check("Lưu 2 món vào store", store.Items.Count == 2);
    Check("Người đóng góp đúng", store.Items.All(i => i.Contributor == "Nguyễn Văn A"));
    Check("Ảnh khớp tên file (không phân biệt hoa thường)", store.Items.All(i => i.ImagePath != null) && images.Files.Count == 2);
    Check("Đường dẫn ảnh tương đối", store.Items.All(i => i.ImagePath!.StartsWith("images/")));
    Check("Đúng ảnh cho đúng món (jpg cho Bún bò, png cho Cơm tấm)",
        store.Items.First(i => i.DishName == "Bún bò").ImagePath!.EndsWith(".jpg") &&
        store.Items.First(i => i.DishName == "Cơm tấm").ImagePath!.EndsWith(".png"));
    Check("Có thể đánh dấu đã đọc", r.CanMarkAsRead);

    var again = imp.Import(m);
    Check("Đồng bộ lần 2: AlreadyProcessed, không thêm trùng", again.Status == ImportStatus.AlreadyProcessed && store.Items.Count == 2);
    Check("Đồng bộ lần 2 vẫn cho phép đánh dấu đã đọc (retry khi lần trước lỗi)", again.CanMarkAsRead);

    var other = imp.Import(Msg("id-2@x", "Đóng góp món ăn", "Trần B", "Bún bò;b.jpg", Att("b.jpg", Jpg())));
    Check("Hai người cùng tên món -> giữ cả hai", other.Status == ImportStatus.Imported && store.Items.Count(i => i.DishName == "Bún bò") == 2);
}
{
    var (imp, store, _, _) = NewImporter();
    var r = imp.Import(Msg("a", "Hello", "X", "Bún bò;a.jpg"));
    Check("Email sai Subject -> NotContribution, không lưu, không đánh dấu đọc", r.Status == ImportStatus.NotContribution && !r.CanMarkAsRead && store.Items.Count == 0);
}
{
    var (imp, store, _, _) = NewImporter();
    var r = imp.Import(Msg("a", "Đóng góp món ăn", null, "Mì Quảng;mi.jpg", Att("mi.jpg", Jpg())));
    Check("Không có tên người gửi -> Người ẩn danh", store.Items[0].Contributor == "Người ẩn danh" && r.Status == ImportStatus.Imported);
}
{
    var (imp, store, images, _) = NewImporter();
    var r = imp.Import(Msg("a", "Đóng góp món ăn", "A", "Bún riêu;khong-co.jpg\nBánh xèo;hong.jpg\nChè;che.png",
        Att("hong.jpg", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13 }), Att("che.png", Png())));
    Check("Ảnh thiếu/lỗi: vẫn nhập món, ảnh = null, có cảnh báo",
        r.ImportedCount == 3 && store.Items[0].ImagePath == null && store.Items[1].ImagePath == null && store.Items[2].ImagePath != null && r.Warnings.Count == 2);
    Check("Chỉ lưu ảnh hợp lệ", images.Files.Count == 1);
}
{
    var (imp, store, _, _) = NewImporter();
    var r = imp.Import(Msg("a", "Đóng góp món ăn", "A", "Phở;C:\\Users\\A\\Desktop\\pho.jpg", Att("khac.jpg", Jpg())));
    Check("Đường dẫn máy người gửi: chỉ lấy tên file, không khớp thì không có ảnh", store.Items[0].ImagePath == null);
    var r2 = imp.Import(Msg("b", "Đóng góp món ăn", "A", "Phở;C:\\Users\\A\\Desktop\\pho.jpg", Att("pho.jpg", Jpg())));
    Check("Đường dẫn máy người gửi: khớp theo tên file đính kèm", store.Items[1].ImagePath != null && r2.Status == ImportStatus.Imported);
}
{
    var (imp, store, _, _) = NewImporter();
    imp.Import(Msg("a", "Đóng góp món ăn", "A", "Hủ tiếu;logo", Att("x.jpg", Jpg(), "<logo>")));
    Check("Ảnh nhúng khớp Content-ID", store.Items[0].ImagePath != null);
}
{
    var (imp, store, _, fetcher) = NewImporter();
    fetcher.Data = Png();
    imp.Import(Msg("a", "Đóng góp món ăn", "A", "Bánh cuốn;https://example.com/b.png"));
    Check("Ảnh từ URL http(s) qua fetcher", store.Items[0].ImagePath != null && fetcher.LastUri?.Host == "example.com");
    fetcher.Throw = true;
    var r = imp.Import(Msg("b", "Đóng góp món ăn", "A", "Bánh bèo;https://example.com/c.png"));
    Check("Lỗi tải URL: vẫn nhập món, có cảnh báo", store.Items[1].ImagePath == null && r.Warnings.Count == 1);
}
{
    var (imp, store, images, _) = NewImporter(storeFails: true);
    bool threw = false;
    try { imp.Import(Msg("a", "Đóng góp món ăn", "A", "Phở;p.jpg", Att("p.jpg", Jpg()))); } catch (InvalidOperationException) { threw = true; }
    Check("Lỗi ghi DB: ném exception (không đánh dấu đã đọc)", threw);
    Check("Lỗi ghi DB: dọn ảnh mồ côi, không lưu dở dang", images.Files.Count == 0 && store.Items.Count == 0 && !store.IsMessageProcessed("a"));
}
{
    var (imp, store, _, _) = NewImporter();
    var r = imp.Import(Msg("a", "Đóng góp món ăn", "A", "xin chào, không có dòng hợp lệ"));
    Check("Email đúng subject nhưng không có dòng hợp lệ -> NoValidLines, vẫn ghi nhận đã xử lý", r.Status == ImportStatus.NoValidLines && store.IsMessageProcessed("a") && r.CanMarkAsRead);
}

Section("ImageSniffer / HttpImageFetcher / FileImageStore");
{
    Check("PNG", ImageSniffer.DetectExtension(Png()) == ".png");
    Check("JPEG", ImageSniffer.DetectExtension(Jpg()) == ".jpg");
    Check("File văn bản không phải ảnh", ImageSniffer.DetectExtension(Encoding.UTF8.GetBytes("<svg><script>alert(1)</script></svg>")) == null);
    Check("null / quá ngắn", ImageSniffer.DetectExtension(null) == null && ImageSniffer.DetectExtension(new byte[3]) == null);

    bool blocked = false;
    try { new HttpImageFetcher().Fetch(new Uri("http://127.0.0.1/x.png")); } catch (InvalidOperationException) { blocked = true; }
    Check("Chặn tải ảnh từ 127.0.0.1", blocked);
    blocked = false;
    try { new HttpImageFetcher().Fetch(new Uri("ftp://example.com/x.png")); } catch (InvalidOperationException) { blocked = true; }
    Check("Chặn scheme không phải http(s)", blocked);

    var tmp = Path.Combine(Path.GetTempPath(), "lab5-test-" + Guid.NewGuid().ToString("N"));
    try
    {
        var fs = new FileImageStore(tmp);
        var rel = fs.Save(Png(), ".png");
        Check("FileImageStore lưu file & ResolveImage tìm thấy", AppPaths.ResolveImage(rel, tmp) != null);
        Check("ResolveImage chặn path traversal", AppPaths.ResolveImage("../../etc/passwd", tmp) == null);
        fs.Delete(rel);
        Check("FileImageStore xóa file", AppPaths.ResolveImage(rel, tmp) == null);
    }
    finally { if (Directory.Exists(tmp)) Directory.Delete(tmp, true); }
}

Section("Bài 6: Reply / validate / sanitize");
{
    Check("Re: thêm một lần", MailText.NormalizeReplySubject("Hello") == "Re: Hello");
    Check("Re: không lặp", MailText.NormalizeReplySubject("Re: Re: RE: Hello") == "Re: Hello");
    Check("Re: viết thường có khoảng trắng", MailText.NormalizeReplySubject("re : Hello") == "Re: Hello");
    Check("Subject rỗng", MailText.NormalizeReplySubject(null) == "Re:");
    var q = MailText.QuoteForReply("A <a@x.com>", DateTimeOffset.Now, "dòng 1\ndòng 2");
    Check("Trích dẫn có tiền tố '> '", q.Contains("> dòng 1") && q.Contains("> dòng 2"));

    Check("Email hợp lệ", MailValidator.IsValidAddress("a.b@gm.uit.edu.vn"));
    Check("Email thiếu @", !MailValidator.IsValidAddress("abc"));
    Check("Email thiếu domain", !MailValidator.IsValidAddress("a@"));
    Check("Email dạng 'Tên <x@y.com>' không nhận", !MailValidator.IsValidAddress("Tên <x@y.com>"));
    Check("Email không có dấu chấm trong domain", !MailValidator.IsValidAddress("a@localhost"));
    var rc = MailValidator.ParseRecipients("a@x.com; b@y.vn, sai");
    Check("Tách nhiều người nhận (2 hợp lệ, 1 sai)", rc.Valid.Count == 2 && rc.Invalid.Count == 1);

    Check("Gửi: To sai -> lỗi", MailValidator.ValidateOutgoing(new OutgoingMail { To = "abc", Body = "x" }) is { } e1 && e1.Contains("không hợp lệ"));
    Check("Gửi: To trống -> lỗi", MailValidator.ValidateOutgoing(new OutgoingMail { To = "", Body = "x" }) != null);
    Check("Gửi: file đính kèm không tồn tại -> lỗi", MailValidator.ValidateOutgoing(new OutgoingMail { To = "a@x.com", Body = "x", AttachmentPaths = { "/khong/ton/tai.png" } }) is { } e2 && e2.Contains("không tồn tại"));
    var f1 = Path.GetTempFileName(); var f2 = Path.GetTempFileName();
    Check("Gửi: nhiều file hợp lệ -> OK", MailValidator.ValidateOutgoing(new OutgoingMail { To = "a@x.com", Body = "x", AttachmentPaths = { f1, f2 } }) == null);
    File.Delete(f1); File.Delete(f2);

    var bad = new EmailSettings { Email = "abc", Password = "x" };
    Check("Settings: email sai -> lỗi", bad.Validate() != null);
    Check("Settings: mặc định Gmail", new EmailSettings().ImapHost == "imap.gmail.com" && new EmailSettings().ImapPort == 993 && new EmailSettings().SmtpHost == "smtp.gmail.com" && new EmailSettings().SmtpPort == 465);
    Check("Settings: App Password Gmail bỏ khoảng trắng", new EmailSettings { Password = "nfcf xnjy gfvj wlyh" }.EffectivePassword == "nfcfxnjygfvjwlyh");
    Check("Settings.ToString không lộ mật khẩu", !new EmailSettings { Email = "a@x.com", Password = "BIMAT123" }.ToString().Contains("BIMAT123"));

    var dirty = "<p onclick=\"x()\">Chào <b>bạn</b></p><script>alert(1)</script><a href=\"javascript:evil()\">link</a><iframe src=x></iframe>";
    var clean = MailText.SanitizeHtml(dirty);
    Check("Sanitize: bỏ script/iframe", !clean.Contains("<script", StringComparison.OrdinalIgnoreCase) && !clean.Contains("<iframe", StringComparison.OrdinalIgnoreCase));
    Check("Sanitize: bỏ onclick & javascript:", !clean.Contains("onclick", StringComparison.OrdinalIgnoreCase) && !clean.Contains("javascript:", StringComparison.OrdinalIgnoreCase));
    Check("Sanitize: giữ nội dung & tiếng Việt", clean.Contains("Chào <b>bạn</b>"));
}

Console.WriteLine($"\n==== KẾT QUẢ: {passed} đạt, {failed} lỗi ====");
return failed == 0 ? 0 : 1;

// ---------- Fakes ----------
sealed class FakeStore : IContributionStore
{
    public List<FoodContribution> Items { get; } = new();
    private readonly HashSet<string> _keys = new();
    public bool FailOnSave { get; set; }
    public bool IsMessageProcessed(string key) => _keys.Contains(key);
    public bool SaveMessage(string key, IReadOnlyList<FoodContribution> items)
    {
        if (FailOnSave) throw new InvalidOperationException("DB lỗi giả lập");
        if (!_keys.Add(key)) return false;
        Items.AddRange(items);
        return true;
    }
}
sealed class FakeImages : IImageStore
{
    public Dictionary<string, byte[]> Files { get; } = new();
    public string Save(byte[] data, string ext) { var p = $"images/{Files.Count + 1}-{Guid.NewGuid():N}{ext}"; Files[p] = data; return p; }
    public void Delete(string path) => Files.Remove(path);
}
sealed class FakeFetcher : IRemoteImageFetcher
{
    public byte[] Data { get; set; } = Array.Empty<byte>();
    public bool Throw { get; set; }
    public Uri? LastUri { get; private set; }
    public byte[] Fetch(Uri uri) { LastUri = uri; if (Throw) throw new InvalidOperationException("HTTP 404"); return Data; }
}
