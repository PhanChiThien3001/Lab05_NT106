using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;

namespace Bai04
{
    /// <summary>Lưu và đọc dữ liệu phim, vé đã đặt dưới dạng file JSON.</summary>
    public static class DataStore
    {
        private static readonly string DataFolder = AppDomain.CurrentDomain.BaseDirectory;

        public static string MoviesPath => Path.Combine(DataFolder, "movies.json");
        public static string BookingsPath => Path.Combine(DataFolder, "bookings.json");
        public static string StatisticsPath => Path.Combine(DataFolder, "output4.txt");
        public static string EmailSettingsPath => Path.Combine(DataFolder, "emailsettings.json");

        public static List<Movie> LoadMovies()
        {
            List<Movie> movies = LoadList<Movie>(MoviesPath);

            // Sửa file movies.json cũ bị lặp phòng chiếu
            foreach (Movie movie in movies)
            {
                movie.Rooms = movie.Rooms.Distinct().ToList();
            }
            return movies;
        }

        public static void SaveMovies(List<Movie> movies)
        {
            SaveList(MoviesPath, movies);
        }

        public static List<BookingRecord> LoadBookings()
        {
            return LoadList<BookingRecord>(BookingsPath);
        }

        public static void SaveBookings(List<BookingRecord> bookings)
        {
            SaveList(BookingsPath, bookings);
        }

        public static EmailSettings LoadEmailSettings()
        {
            if (!File.Exists(EmailSettingsPath))
            {
                return new EmailSettings();
            }

            try
            {
                string json = File.ReadAllText(EmailSettingsPath, Encoding.UTF8);
                return JsonConvert.DeserializeObject<EmailSettings>(json) ?? new EmailSettings();
            }
            catch (JsonException)
            {
                return new EmailSettings();
            }
        }

        public static void SaveEmailSettings(EmailSettings settings)
        {
            string json = JsonConvert.SerializeObject(settings, Formatting.Indented);
            File.WriteAllText(EmailSettingsPath, json, Encoding.UTF8);
        }

        private static List<T> LoadList<T>(string path)
        {
            if (!File.Exists(path))
            {
                return new List<T>();
            }

            try
            {
                string json = File.ReadAllText(path, Encoding.UTF8);
                // Replace: thay thế danh sách mặc định thay vì cộng thêm vào (tránh lặp phòng 1, 2, 3)
                var settings = new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace };
                List<T> items = JsonConvert.DeserializeObject<List<T>>(json, settings);
                return items ?? new List<T>();
            }
            catch (JsonException)
            {
                // File hỏng hoặc sai định dạng: bắt đầu lại với danh sách rỗng
                return new List<T>();
            }
        }

        private static void SaveList<T>(string path, List<T> items)
        {
            string json = JsonConvert.SerializeObject(items, Formatting.Indented);
            File.WriteAllText(path, json, Encoding.UTF8);
        }
    }
}
