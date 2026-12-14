using System.Net;
using System.Net.Http;

namespace LabMail.Core;

/// <summary>Tải ảnh từ URL http/https với giới hạn dung lượng, timeout, không theo redirect và chặn địa chỉ nội bộ dạng IP/localhost.</summary>
public sealed class HttpImageFetcher : IRemoteImageFetcher
{
    private static readonly HttpClient Client = new(new HttpClientHandler { AllowAutoRedirect = false })
    { Timeout = TimeSpan.FromSeconds(15) };

    public byte[] Fetch(Uri uri)
    {
        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("Chỉ hỗ trợ URL http/https.");
        if (IsLocalHost(uri.Host)) throw new InvalidOperationException("Không tải ảnh từ địa chỉ nội bộ.");

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        using var response = Client.Send(request, HttpCompletionOption.ResponseHeadersRead);
        if (!response.IsSuccessStatusCode) throw new InvalidOperationException($"Máy chủ trả về HTTP {(int)response.StatusCode}.");
        if (response.Content.Headers.ContentLength > ImageSniffer.MaxImageBytes) throw new InvalidOperationException("Ảnh quá lớn.");

        using var stream = response.Content.ReadAsStream();
        using var ms = new MemoryStream();
        var buffer = new byte[81920];
        int read;
        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            ms.Write(buffer, 0, read);
            if (ms.Length > ImageSniffer.MaxImageBytes) throw new InvalidOperationException("Ảnh quá lớn.");
        }
        return ms.ToArray();
    }

    private static bool IsLocalHost(string host)
    {
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase)) return true;
        if (!IPAddress.TryParse(host, out var ip)) return false;
        if (IPAddress.IsLoopback(ip)) return true;
        if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            var b = ip.GetAddressBytes();
            return b[0] == 10 || b[0] == 127 || b[0] == 0 || (b[0] == 169 && b[1] == 254)
                   || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
        }
        return ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal;
    }
}
