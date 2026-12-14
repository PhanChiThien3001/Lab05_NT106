# NT106 – Lab 5: Gửi & Nhận Email trong C# (Bài 5 + Bài 6)

Solution WinForms (.NET 8) gồm hai ứng dụng chạy từ một launcher:

* **Bài 5 – Hôm nay ăn gì? (phiên bản 5):** nhận đóng góp món ăn qua email (IMAP), lưu SQLite, lưu ảnh, chống nhập trùng, đánh dấu đã đọc, chọn món ngẫu nhiên.
* **Bài 6 – Email Client:** đăng nhập, đăng xuất, duyệt thư, đọc thư (text/HTML), Reply, gửi thư (plain/HTML), đính kèm nhiều tệp.

> **Lưu ý về nguồn gốc:** không có project "Hôm nay ăn gì?" từ các bài trước nên phần nền (chọn món ngẫu nhiên, thêm/xóa món thủ công, danh sách món) được **viết mới**. Nếu bạn có project cũ, hãy gộp `LabMail.Core` + `LabMail.Infrastructure` vào và thay lớp `SqliteDishRepository` bằng DB hiện có (chỉ cần implement `IContributionStore`).

## 1. Yêu cầu & cài đặt

* Windows 10/11, **.NET 8 SDK** (hoặc Visual Studio 2022 17.8+ có workload ".NET desktop development").
* Cần Internet lần đầu để NuGet khôi phục: `MailKit 4.9.0` (kéo theo `MimeKit`) và `Microsoft.Data.Sqlite 8.0.10`.

```powershell
dotnet restore LabMail.sln
dotnet build  LabMail.sln -c Release
dotnet run --project src/LabMail.App          # startup project = LabMail.App
dotnet run --project tests/LabMail.Core.Tests # chạy bộ test logic
```

Trong Visual Studio: chuột phải `LabMail.App` → *Set as Startup Project* → F5.

> Tài liệu Lab nhắc `System.Net.Mail`, nhưng code mẫu (`Connect`, `Authenticate`, `MimeMessage`, `TextPart`) là API của **MailKit/MimeKit**, nên project dùng MailKit/MimeKit cho cả IMAP và SMTP, không trộn `System.Net.Mail.SmtpClient`. (`System.Net.Mail.MailAddress` chỉ dùng để kiểm tra định dạng địa chỉ.)

## 2. Cấu hình Gmail / App Password

1. Bật xác minh 2 bước cho tài khoản Google.
2. Vào <https://myaccount.google.com/apppasswords>, tạo App Password (16 ký tự, dạng `abcd efgh ijkl mnop`; có thể dán cả khoảng trắng, app tự bỏ).
3. Đảm bảo IMAP đang bật (Gmail → Settings → Forwarding and POP/IMAP).
4. Nhập tài khoản + App Password vào app. Mặc định:

| Giao thức | Host | Port | SSL |
|---|---|---:|---|
| IMAP | imap.gmail.com | 993 | Có (SSL khi kết nối) |
| SMTP | smtp.gmail.com | 465 | Có (SSL khi kết nối) |

Port 587/143 dùng STARTTLS. **Mật khẩu không bao giờ được lưu ra đĩa/log.** Chỉ email + host/port được lưu tại `%LocalAppData%\HomNayAnGi\settings.json`.

## 3. Cách dùng

### Bài 5
1. Mở *Bài 5*, nhập hộp thư nhận đóng góp + App Password → **Đồng bộ đóng góp từ email**.
2. Email đóng góp: **Subject** `Đóng góp món ăn`; **Body** mỗi dòng `Tên món;Tên-file-ảnh`:
   ```
   Bún bò;bun-bo.jpg
   Cơm tấm;com-tam.jpg
   ```
   **Quy ước ảnh (tự chọn vì đề chưa quy định):** đính kèm các file ảnh vào email; trường thứ hai là *tên file đính kèm* (không phân biệt hoa/thường; nếu ghi đường dẫn máy người gửi như `C:\x\a.jpg` thì chỉ lấy tên file `a.jpg`). Cũng hỗ trợ ảnh nhúng theo Content-ID (`cid:...`) và URL `http(s)://` (giới hạn 10 MB, 15 giây, không theo redirect, chặn localhost/IP nội bộ).
3. **Chọn ngẫu nhiên** hiển thị tên món, ảnh, người đóng góp. Chưa có món → thông báo.

Dữ liệu: `%LocalAppData%\HomNayAnGi\monan.db` và `...\images\` (ổn định sau khi đóng/mở lại; DB lưu đường dẫn *tương đối* `images/xxx.png`).

**Quy tắc xử lý:**
* Người đóng góp = display name trong `From`; trống → `Người ẩn danh`.
* Body hỗ trợ text/plain và text/html (HTML được đổi sang text trước khi tách dòng).
* Ảnh thiếu/không phải ảnh hợp lệ (kiểm tra bằng magic bytes: png/jpg/gif/bmp/webp, không nhận SVG) → **vẫn nhập món nhưng không có ảnh**, kèm cảnh báo trong nhật ký.
* **Chống trùng:** khóa = `Message-ID` (dự phòng: `imap:tài khoản:UIDVALIDITY:UID`) lưu ở bảng `ProcessedMessages`; mỗi món có khóa `(MessageKey, số dòng)` UNIQUE. Ghi DB trong **một transaction**; lỗi thì không lưu dở và ảnh đã ghi được dọn. Hai người cùng đóng góp "Bún bò" được giữ thành hai bản (để giữ tên người đóng góp).
* **Đánh dấu đã đọc (\Seen) chỉ sau khi ghi DB thành công.** Nếu bước này lỗi, lần đồng bộ sau vẫn không nhập trùng và sẽ thử đánh dấu lại. Tìm theo Subject chứ không lọc "chưa đọc" (vì thư đã đọc trên web mà chưa nhập vẫn phải được nhập). **Không bao giờ xóa email.**
* Xóa một món trong app không xóa email; email đó sẽ không bị nhập lại.
* Migration: `PRAGMA user_version` (hiện là 1); phiên bản sau thêm bước nâng cấp, không xóa dữ liệu.

### Bài 6
Đăng nhập → danh sách `# / From / Subject / Datetime` (mới nhất trước, tối đa 200 thư gần nhất, thư chưa đọc in đậm). Double-click/Enter để đọc; **Reply** trong cửa sổ đọc; **Gửi mail** để soạn mới (From = tài khoản đăng nhập, không sửa được; Name; To nhiều địa chỉ phân cách `,` `;`; HTML; Browse chọn nhiều file). Gửi lỗi → nội dung giữ nguyên để gửi lại. Refresh dùng lại **một kết nối IMAP** của phiên và thay toàn bộ danh sách (không nhân đôi).

Ghi chú: Reply dùng `Reply-To` nếu có, nếu không thì `From`; thêm đúng một `Re:`; trích dẫn thư cũ; gắn `In-Reply-To/References`. Thư HTML hiển thị bằng `WebBrowser` sau khi bỏ script/iframe/on*/javascript: (lớp làm sạch cơ bản; ảnh từ xa vẫn có thể tải; nên thay bằng WebView2 + sanitizer chuyên dụng nếu dùng thực tế).

## 4. Cấu trúc

```
src/LabMail.Core            Logic thuần, KHÔNG phụ thuộc gói ngoài (build/test được mọi nơi)
  Models.cs                 EmailSettings, MailSummary, MailDetail, OutgoingMail, FoodContribution
  ContributionParser.cs     Subject, tách "Tên;Ảnh", người đóng góp
  ContributionImporter.cs   Quy trình nhập 1 email (chống trùng, ghép ảnh, dọn dẹp khi lỗi)
  Storage.cs                IContributionStore/IImageStore/IRemoteImageFetcher, AppPaths, FileImageStore
  HttpImageFetcher.cs ImageSniffer.cs MailText.cs MailValidator.cs
src/LabMail.Infrastructure  MailKit/MimeKit + SQLite
  ImapMailService.cs        Bài 6: đăng nhập, danh sách, đọc thư (1 kết nối, tự nối lại)
  SmtpMailService.cs        Bài 6: gửi, HTML, nhiều đính kèm
  ContributionEmailService.cs  Bài 5: đồng bộ IMAP, đánh dấu đã đọc
  SqliteDishRepository.cs   DB, transaction, migration
  MailErrors.cs             Thông báo lỗi tiếng Việt (sai mật khẩu, mất mạng, ...)
src/LabMail.App             WinForms: Launcher, FoodForm, AddDishForm, MailClientForm, ReadMailForm, ComposeForm
tests/LabMail.Core.Tests    71 test console không cần NuGet
```

## 5. Đối chiếu yêu cầu

| Yêu cầu | Xử lý tại | Trạng thái |
|---|---|---|
| B5: nhận email Subject `Đóng góp món ăn` qua IMAP | `ContributionEmailService` | Code xong; **chưa test với Gmail thật** |
| B5: tách `Tên;Ảnh`, text+HTML | `ContributionParser`, `MailText.HtmlToText` | Đã test |
| B5: ảnh (đính kèm/cid/URL), kiểm tra, lưu ổn định | `ContributionImporter`, `FileImageStore`, `ImageSniffer` | Đã test |
| B5: tên người đóng góp / `Người ẩn danh` | `ContributionParser.ResolveContributor` | Đã test |
| B5: chống trùng, transaction | `ContributionImporter`, `SqliteDishRepository` | Logic đã test (store giả); **SQL SQLite chưa chạy** |
| B5: đánh dấu đã đọc sau khi lưu | `ContributionEmailService` | Code xong; chưa test thật |
| B5: chọn ngẫu nhiên + tên/ảnh/người đóng góp | `SqliteDishRepository.GetRandom`, `FoodForm` | Code xong; chưa chạy |
| B6: đăng nhập/đăng xuất/duyệt/đọc/reply/gửi/đính kèm | `ImapMailService`, `SmtpMailService`, các Form | Code xong; **chưa chạy** |
| Bảo mật: không hard-code, che mật khẩu, không log mật khẩu | `UseSystemPasswordChar`, `AppServices.SaveSettings` | Đã rà soát code |
| UI không đơ khi gọi mạng | `async/await`, `Task.Run` | Code xong |

## 6. Kiểm thử

**Đã chạy (tự động, `tests/LabMail.Core.Tests`): 71/71 đạt** – gồm: tách một/nhiều món, dòng sai định dạng, body HTML/plain, Subject đúng/sai (hoa thường, Unicode NFD), có/không tên người gửi, ảnh hợp lệ/thiếu/hỏng/không phải ảnh, đường dẫn máy người gửi, Content-ID, ảnh URL (thành công/lỗi), chặn localhost/scheme lạ, đồng bộ lặp (không trùng), hai người cùng tên món, lỗi ghi DB (dọn ảnh, không lưu dở), email không có dòng hợp lệ, path traversal, `Re:` không lặp, trích dẫn, kiểm tra địa chỉ To, tệp đính kèm không tồn tại, nhiều tệp, sanitize HTML, mặc định Gmail, mật khẩu không lộ qua `ToString`.

**Cần bạn kiểm tra thủ công trên Windows với Gmail/App Password thật** (chưa thể xác minh trong môi trường phát triển vì không có tài khoản, NuGet và Windows):

1. Build solution, chạy `LabMail.App`.
2. B5: gửi từ tài khoản khác 1 email đúng Subject (1 món, rồi nhiều món, có/không đính kèm ảnh, body HTML) → Đồng bộ → kiểm tra món, ảnh, người đóng góp; đồng bộ lần 2 không tăng số món; email chuyển sang đã đọc; đóng/mở lại app vẫn còn dữ liệu & ảnh; email sai Subject không bị nhập/không bị đánh dấu.
3. B6: đăng nhập sai (kiểm tra thông báo) và đúng; Refresh; hộp thư rỗng; đọc thư text/HTML tiếng Việt; Reply (To, `Re:`, trích dẫn); gửi plain/HTML; đính kèm 1 và nhiều file; To sai; file bị xóa trước khi gửi; ngắt mạng khi gửi/refresh; đăng xuất rồi đăng nhập lại.
4. Xác nhận `GetMessage` của MailKit không tự đặt \Seen (đã dùng BODY.PEEK trong MailKit; kiểm tra bằng mắt trên Gmail).

## 7. Bảo mật

Không commit `settings.json`, `*.db`, `bin/`, `obj/` (xem `.gitignore`). Không đưa App Password, dữ liệu hộp thư thật vào ZIP/GitHub. Khi nộp bài đặt tên ZIP theo quy tắc `Mã lớp-Lab05-MSSV1-MSSV2`.
