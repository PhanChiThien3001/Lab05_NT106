using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using HtmlAgilityPack;

namespace Bai04
{
    /// <summary>Trích xuất thông tin phim (tên, link chi tiết, poster, nội dung, diễn viên, thời lượng...) từ website Beta Cinemas.</summary>
    public static class MovieScraper
    {
        public const string MovieListUrl = "https://betacinemas.vn/phim.htm";

        private static readonly string[] IgnoredTexts =
        {
            "mua vé", "đặt vé", "chi tiết", "xem chi tiết", "trailer", "xem trailer"
        };

        private static readonly HttpClient httpClient = CreateHttpClient();

        private static HttpClient CreateHttpClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;

            var client = new HttpClient();
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/120.0 Safari/537.36");
            client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("vi-VN,vi;q=0.9,en;q=0.8");
            return client;
        }

        /// <summary>
        /// Bước 1: lấy danh sách phim từ trang danh sách (0 - 10%).
        /// Bước 2: vào trang chi tiết của từng phim để lấy ảnh poster và tên đầy đủ (10 - 100%).
        /// </summary>
        public static async Task<List<Movie>> ScrapeAsync(IProgress<int> progress)
        {
            string listHtml = await httpClient.GetStringAsync(MovieListUrl);
            progress?.Report(5);

            List<Movie> movies = ParseMovieList(listHtml);
            progress?.Report(10);

            for (int index = 0; index < movies.Count; index++)
            {
                await FillFromDetailPageAsync(movies[index]);
                await Task.Delay(500); // chỉ để chụp ảnh, xóa sau khi chụp xong
                progress?.Report(10 + (index + 1) * 90 / movies.Count);
            }

            progress?.Report(100);
            return movies;
        }

        private static List<Movie> ParseMovieList(string html)
        {
            var document = new HtmlAgilityPack.HtmlDocument();
            document.LoadHtml(html);

            HtmlNodeCollection links = document.DocumentNode.SelectNodes("//a[contains(@href,'chi-tiet-phim')]");
            if (links == null)
            {
                throw new InvalidOperationException(
                    "Không tìm thấy phim nào trong trang web. Có thể cấu trúc trang đã thay đổi hoặc trang tải phim bằng JavaScript.");
            }

            var moviesByUrl = new Dictionary<string, Movie>();
            var orderedMovies = new List<Movie>();

            foreach (HtmlNode link in links)
            {
                string detailUrl = ToAbsoluteUrl(link.GetAttributeValue("href", ""), MovieListUrl);
                if (detailUrl.Length == 0)
                {
                    continue;
                }

                Movie movie;
                if (!moviesByUrl.TryGetValue(detailUrl, out movie))
                {
                    movie = new Movie { Name = "", PosterUrl = "", DetailUrl = detailUrl };
                    moviesByUrl[detailUrl] = movie;
                    orderedMovies.Add(movie);
                }

                if (movie.Name.Length == 0)
                {
                    movie.Name = ExtractName(link);
                }
                if (movie.PosterUrl.Length == 0)
                {
                    movie.PosterUrl = ExtractPosterUrl(link);
                }
            }

            return orderedMovies.Where(m => m.Name.Length > 0).ToList();
        }

        /// <summary>Vào trang chi tiết phim lấy ảnh poster (og:image) và tên đầy đủ. Lỗi một phim không làm dừng cả quá trình.</summary>
        private static async Task FillFromDetailPageAsync(Movie movie)
        {
            try
            {
                string html = await httpClient.GetStringAsync(movie.DetailUrl);
                var document = new HtmlAgilityPack.HtmlDocument();
                document.LoadHtml(html);

                if (movie.PosterUrl.Length == 0)
                {
                    movie.PosterUrl = FindPosterOnDetailPage(document, movie.DetailUrl);
                }
                movie.Name = FindFullName(document, movie.Name);
                FillDetails(movie, document);
            }
            catch (Exception)
            {
                // Giữ nguyên dữ liệu lấy được từ trang danh sách
            }
        }

        private static string FindPosterOnDetailPage(HtmlAgilityPack.HtmlDocument document, string pageUrl)
        {
            string[] metaXPaths =
            {
                "//meta[@property='og:image']",
                "//meta[@name='og:image']",
                "//meta[@name='twitter:image']",
                "//meta[@property='twitter:image']"
            };

            foreach (string xpath in metaXPaths)
            {
                HtmlNode meta = document.DocumentNode.SelectSingleNode(xpath);
                if (meta != null)
                {
                    string url = ToAbsoluteUrl(meta.GetAttributeValue("content", ""), pageUrl);
                    if (url.Length > 0)
                    {
                        return url;
                    }
                }
            }
            return "";
        }

        /// <summary>Tên trên trang danh sách bị rút gọn (có "..."), nên lấy tên đầy đủ ở trang chi tiết nếu khớp phần đầu.</summary>
        private static string FindFullName(HtmlAgilityPack.HtmlDocument document, string currentName)
        {
            string prefix = currentName.TrimEnd('.', ' ');
            if (prefix.Length == 0)
            {
                return currentName;
            }

            var candidates = new List<string>();
            HtmlNode heading = document.DocumentNode.SelectSingleNode("//h1");
            if (heading != null)
            {
                candidates.Add(heading.InnerText);
            }
            HtmlNode ogTitle = document.DocumentNode.SelectSingleNode("//meta[@property='og:title']");
            if (ogTitle != null)
            {
                candidates.Add(ogTitle.GetAttributeValue("content", ""));
            }
            HtmlNode title = document.DocumentNode.SelectSingleNode("//title");
            if (title != null)
            {
                candidates.Add(title.InnerText);
            }

            foreach (string candidate in candidates)
            {
                string name = RemoveSiteSuffix(CleanText(candidate));
                if (name.Length >= prefix.Length && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return name;
                }
            }
            return currentName;
        }

        // ---------- Thông tin chi tiết: nội dung, diễn viên, thời lượng... ----------

        private static readonly HashSet<string> BlockTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "div", "p", "li", "ul", "ol", "tr", "td", "th", "table", "br", "hr",
            "h1", "h2", "h3", "h4", "h5", "h6", "section", "article", "header", "footer",
            "blockquote", "dt", "dd", "dl"
        };

        // Dòng dạng "ĐẠO DIỄN: Lý Hải" hoặc "ĐẠO DIỄN:" (giá trị nằm ở dòng kế tiếp)
        private static readonly Regex DetailLabelRegex = new Regex(
            @"^(?<label>đạo diễn|diễn viên|thể loại|thời lượng|khởi chiếu|ngôn ngữ|kiểm duyệt)\s*:\s*(?<value>.*)$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        private static readonly Regex ContentHeadingRegex = new Regex(
            @"^(nội dung( phim)?|tóm tắt( nội dung)?|mô tả)\s*:?$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        /// <summary>Vào trang chi tiết của phim và lấy nội dung, đạo diễn, diễn viên, thể loại, thời lượng.</summary>
        public static async Task LoadDetailsAsync(Movie movie)
        {
            string html = await httpClient.GetStringAsync(movie.DetailUrl);
            var document = new HtmlAgilityPack.HtmlDocument();
            document.LoadHtml(html);
            FillDetails(movie, document);
        }

        private static void FillDetails(Movie movie, HtmlAgilityPack.HtmlDocument document)
        {
            HtmlNode root = document.DocumentNode.SelectSingleNode("//body") ?? document.DocumentNode;
            List<string> lines = ExtractLines(root);

            var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int firstLabelIndex = -1;

            for (int index = 0; index < lines.Count; index++)
            {
                Match match = DetailLabelRegex.Match(lines[index]);
                if (!match.Success)
                {
                    continue;
                }

                string label = match.Groups["label"].Value;
                if (fields.ContainsKey(label))
                {
                    continue;
                }

                string value = match.Groups["value"].Value.Trim();
                bool valueOnNextLine = value.Length == 0
                    && index + 1 < lines.Count
                    && !DetailLabelRegex.IsMatch(lines[index + 1]);
                if (valueOnNextLine)
                {
                    value = lines[index + 1];
                }

                if (value.Length == 0)
                {
                    continue;
                }

                fields[label] = value;
                if (firstLabelIndex < 0)
                {
                    firstLabelIndex = index;
                }
            }

            movie.Director = GetField(fields, "đạo diễn");
            movie.Cast = GetField(fields, "diễn viên");
            movie.Genre = GetField(fields, "thể loại");
            movie.Duration = GetField(fields, "thời lượng");
            movie.Description = FindDescription(lines, firstLabelIndex, document);

            // Chỉ đánh dấu đã tải khi lấy được ít nhất một thông tin, nếu không lần sau sẽ thử tải lại
            movie.DetailsLoaded = movie.Director.Length > 0 || movie.Cast.Length > 0
                || movie.Genre.Length > 0 || movie.Duration.Length > 0 || movie.Description.Length > 0;
        }

        private static string GetField(Dictionary<string, string> fields, string key)
        {
            string value;
            return fields.TryGetValue(key, out value) ? value : "";
        }

        /// <summary>Chuyển HTML thành danh sách các dòng văn bản (mỗi thẻ khối: div, p, li... là một dòng).</summary>
        private static List<string> ExtractLines(HtmlNode root)
        {
            var builder = new StringBuilder();
            AppendText(root, builder);

            return builder.ToString()
                .Split('\n')
                .Select(line => CleanText(line).Normalize(NormalizationForm.FormC))
                .Where(line => line.Length > 0)
                .ToList();
        }

        private static void AppendText(HtmlNode node, StringBuilder builder)
        {
            if (node.NodeType == HtmlNodeType.Text)
            {
                builder.Append(Regex.Replace(node.InnerText, @"\s+", " "));
                return;
            }
            if (node.NodeType == HtmlNodeType.Comment)
            {
                return;
            }

            string tag = node.Name.ToLowerInvariant();
            if (tag == "script" || tag == "style" || tag == "noscript" || tag == "svg")
            {
                return;
            }

            bool isBlock = BlockTags.Contains(tag);
            if (isBlock)
            {
                builder.Append('\n');
            }
            foreach (HtmlNode child in node.ChildNodes)
            {
                AppendText(child, builder);
            }
            if (isBlock)
            {
                builder.Append('\n');
            }
        }

        /// <summary>Nội dung phim: đoạn văn nằm ngay trên dòng "ĐẠO DIỄN", hoặc mục "Nội dung", hoặc thẻ meta description.</summary>
        private static string FindDescription(List<string> lines, int firstLabelIndex, HtmlAgilityPack.HtmlDocument document)
        {
            const int MinParagraphLength = 40;

            if (firstLabelIndex > 0)
            {
                int lowestIndex = Math.Max(0, firstLabelIndex - 6);
                for (int index = firstLabelIndex - 1; index >= lowestIndex; index--)
                {
                    if (lines[index].Length < MinParagraphLength)
                    {
                        continue;
                    }

                    var paragraphs = new List<string>();
                    int current = index;
                    while (current >= 0 && lines[current].Length >= MinParagraphLength && paragraphs.Count < 3)
                    {
                        paragraphs.Insert(0, lines[current]);
                        current--;
                    }
                    return TrimQuotes(string.Join("\r\n\r\n", paragraphs));
                }
            }

            for (int index = 0; index < lines.Count - 1; index++)
            {
                if (!ContentHeadingRegex.IsMatch(lines[index]))
                {
                    continue;
                }

                var paragraphs = new List<string>();
                int last = Math.Min(lines.Count, index + 7);
                for (int next = index + 1; next < last && paragraphs.Count < 4; next++)
                {
                    if (lines[next].Length >= 30)
                    {
                        paragraphs.Add(lines[next]);
                    }
                    else if (paragraphs.Count > 0)
                    {
                        break;
                    }
                }

                if (paragraphs.Count > 0)
                {
                    return TrimQuotes(string.Join("\r\n\r\n", paragraphs));
                }
            }

            string[] metaXPaths = { "//meta[@name='description']", "//meta[@property='og:description']" };
            foreach (string xpath in metaXPaths)
            {
                HtmlNode meta = document.DocumentNode.SelectSingleNode(xpath);
                if (meta != null)
                {
                    string text = CleanText(meta.GetAttributeValue("content", ""));
                    if (text.Length > 0)
                    {
                        return TrimQuotes(text);
                    }
                }
            }
            return "";
        }

        private static string TrimQuotes(string text)
        {
            return text.Trim().Trim('"', '“', '”', ' ');
        }

        private static string RemoveSiteSuffix(string text)
        {
            return Regex.Replace(text, @"\s*[\|\-–]\s*Beta\s*Cinemas.*$", "", RegexOptions.IgnoreCase).Trim();
        }

        /// <summary>Tải dữ liệu thô của ảnh poster (dùng để đính kèm poster vào email xác nhận vé).</summary>
        public static async Task<byte[]> DownloadBytesAsync(string imageUrl)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, imageUrl))
            {
                request.Headers.Referrer = new Uri(MovieListUrl);
                using (HttpResponseMessage response = await httpClient.SendAsync(request))
                {
                    response.EnsureSuccessStatusCode();
                    return await response.Content.ReadAsByteArrayAsync();
                }
            }
        }

        /// <summary>Tải ảnh poster bằng HttpClient (có User-Agent, Referer) vì nhiều website chặn tải ảnh trực tiếp.</summary>
        public static async Task<Image> DownloadImageAsync(string imageUrl)
        {
            using (var request = new HttpRequestMessage(HttpMethod.Get, imageUrl))
            {
                request.Headers.Referrer = new Uri(MovieListUrl);
                using (HttpResponseMessage response = await httpClient.SendAsync(request))
                {
                    response.EnsureSuccessStatusCode();
                    byte[] imageBytes = await response.Content.ReadAsByteArrayAsync();
                    using (var stream = new MemoryStream(imageBytes))
                    using (var original = Image.FromStream(stream))
                    {
                        // Sao chép sang Bitmap mới để có thể đóng stream
                        return new Bitmap(original);
                    }
                }
            }
        }

        private static string ExtractName(HtmlNode link)
        {
            HtmlNode image = link.SelectSingleNode(".//img");

            var candidates = new List<string>
            {
                link.GetAttributeValue("title", ""),
                image != null ? image.GetAttributeValue("alt", "") : "",
                link.InnerText
            };

            foreach (string candidate in candidates)
            {
                string text = CleanText(candidate);
                bool isIgnored = IgnoredTexts.Contains(text.ToLowerInvariant());
                if (text.Length >= 2 && !isIgnored)
                {
                    return text;
                }
            }
            return "";
        }

        private static string ExtractPosterUrl(HtmlNode link)
        {
            HtmlNode image = link.SelectSingleNode(".//img");
            if (image == null)
            {
                return "";
            }

            string[] attributes = { "src", "data-src", "data-lazy-src", "data-original" };
            foreach (string attribute in attributes)
            {
                string url = ToAbsoluteUrl(image.GetAttributeValue(attribute, ""), MovieListUrl);
                if (url.Length > 0)
                {
                    return url;
                }
            }
            return "";
        }

        private static string CleanText(string text)
        {
            string decoded = HtmlEntity.DeEntitize(text ?? "");
            return Regex.Replace(decoded, @"\s+", " ").Trim();
        }

        private static string ToAbsoluteUrl(string url, string baseUrl)
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                return "";
            }

            string decoded = HtmlEntity.DeEntitize(url.Trim());
            if (decoded.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                return "";
            }

            Uri absoluteUri;
            if (Uri.TryCreate(new Uri(baseUrl), decoded, out absoluteUri))
            {
                return absoluteUri.AbsoluteUri;
            }
            return "";
        }
    }
}
