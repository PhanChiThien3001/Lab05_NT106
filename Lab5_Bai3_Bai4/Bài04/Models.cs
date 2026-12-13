using System;
using System.Collections.Generic;

namespace Bai04
{
    /// <summary>Thông tin tóm tắt của một bộ phim (được lưu vào movies.json).</summary>
    public class Movie
    {
        public string Name { get; set; }
        public string DetailUrl { get; set; }
        public string PosterUrl { get; set; }
        public int StandardPrice { get; set; } = 70000;
        public List<int> Rooms { get; set; } = new List<int> { 1, 2, 3 };

        // Thông tin chi tiết lấy từ trang chi tiết phim trên website
        public string Description { get; set; } = "";
        public string Director { get; set; } = "";
        public string Cast { get; set; } = "";
        public string Genre { get; set; } = "";
        public string Duration { get; set; } = "";
        public bool DetailsLoaded { get; set; }
    }

    /// <summary>Một lần đặt vé của khách hàng (được lưu vào bookings.json).</summary>
    public class BookingRecord
    {
        public string CustomerName { get; set; }
        public string CustomerEmail { get; set; } = "";
        public string MovieUrl { get; set; }
        public string MovieName { get; set; }
        public int Room { get; set; }
        public List<string> Seats { get; set; } = new List<string>();
        public int TotalPrice { get; set; }
        public DateTime BookedAt { get; set; }
    }

    /// <summary>Tài khoản Gmail dùng để gửi email xác nhận vé (lưu vào emailsettings.json).</summary>
    public class EmailSettings
    {
        public string SenderEmail { get; set; } = "";
        public string AppPassword { get; set; } = "";

        public bool IsConfigured
        {
            get { return !string.IsNullOrWhiteSpace(SenderEmail) && !string.IsNullOrWhiteSpace(AppPassword); }
        }
    }
}
