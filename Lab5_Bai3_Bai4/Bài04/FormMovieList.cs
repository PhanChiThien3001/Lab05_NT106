using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Bai04
{
    /// <summary>Form chính (form điều hướng): hiển thị phim đang chiếu, mở form đặt vé và form thống kê.</summary>
    public class FormMovieList : Form
    {
        private readonly FlowLayoutPanel flowMovies = new FlowLayoutPanel();
        private readonly ProgressBar progressBar = new ProgressBar();
        private readonly Button btnScrape = new Button();
        private readonly Button btnStatistics = new Button();
        private readonly Button btnEmailSettings = new Button();
        private readonly Label lblStatus = new Label();

        private List<Movie> movies = new List<Movie>();
        private List<BookingRecord> bookings = new List<BookingRecord>();

        public FormMovieList()
        {
            BuildLayout();
            LoadSavedData();
        }

        private void BuildLayout()
        {
            Text = "Quản lý phòng vé - Beta Cinemas";
            ClientSize = new Size(740, 700);
            StartPosition = FormStartPosition.CenterScreen;

            var topPanel = new Panel { Dock = DockStyle.Top, Height = 70 };
            var lblTitle = new Label
            {
                Text = "Phim Đang Chiếu",
                Left = 15,
                Top = 18,
                Width = 220,
                Height = 34,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.IndianRed
            };

            btnEmailSettings.Text = "Cài đặt email";
            btnEmailSettings.SetBounds(245, 15, 120, 40);
            btnEmailSettings.Click += btnEmailSettings_Click;

            btnScrape.Text = "Lấy dữ liệu từ website";
            btnScrape.SetBounds(375, 15, 170, 40);
            btnScrape.Click += btnScrape_Click;

            btnStatistics.Text = "Thống kê";
            btnStatistics.SetBounds(555, 15, 160, 40);
            btnStatistics.Click += btnStatistics_Click;

            topPanel.Controls.Add(lblTitle);
            topPanel.Controls.Add(btnEmailSettings);
            topPanel.Controls.Add(btnScrape);
            topPanel.Controls.Add(btnStatistics);

            var bottomPanel = new Panel { Dock = DockStyle.Bottom, Height = 55 };
            progressBar.SetBounds(15, 8, 710, 18);
            progressBar.Minimum = 0;
            progressBar.Maximum = 100;
            lblStatus.SetBounds(15, 30, 710, 20);
            bottomPanel.Controls.Add(progressBar);
            bottomPanel.Controls.Add(lblStatus);

            flowMovies.Dock = DockStyle.Fill;
            flowMovies.AutoScroll = true;
            flowMovies.FlowDirection = FlowDirection.TopDown;
            flowMovies.WrapContents = false;

            Controls.Add(flowMovies);
            Controls.Add(topPanel);
            Controls.Add(bottomPanel);
            flowMovies.BringToFront();
        }

        private void LoadSavedData()
        {
            movies = DataStore.LoadMovies();
            bookings = DataStore.LoadBookings();
            RenderMovies();

            lblStatus.Text = movies.Count > 0
                ? "Đã đọc " + movies.Count + " phim từ movies.json"
                : "Chưa có dữ liệu. Bấm \"Lấy dữ liệu từ website\" để tải danh sách phim.";
        }

        private async void btnScrape_Click(object sender, EventArgs e)
        {
            btnScrape.Enabled = false;
            progressBar.Value = 0;
            lblStatus.Text = "Đang lấy dữ liệu từ website...";

            try
            {
                var progress = new Progress<int>(percent => progressBar.Value = Math.Min(100, percent));
                List<Movie> scrapedMovies = await MovieScraper.ScrapeAsync(progress);

                KeepExistingMovieSettings(scrapedMovies);
                movies = scrapedMovies;
                DataStore.SaveMovies(movies);
                RenderMovies();

                lblStatus.Text = "Đã lấy " + movies.Count + " phim và lưu vào movies.json";
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Lấy dữ liệu thất bại.";
                MessageBox.Show("Không lấy được dữ liệu từ website:\n" + ex.Message,
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnScrape.Enabled = true;
            }
        }

        /// <summary>Giữ lại giá vé chuẩn và phòng chiếu đã có khi tải lại dữ liệu.</summary>
        private void KeepExistingMovieSettings(List<Movie> scrapedMovies)
        {
            foreach (Movie scraped in scrapedMovies)
            {
                Movie existing = movies.FirstOrDefault(m => m.DetailUrl == scraped.DetailUrl);
                if (existing != null)
                {
                    scraped.StandardPrice = existing.StandardPrice;
                    scraped.Rooms = existing.Rooms;
                }
            }
        }

        private void RenderMovies()
        {
            flowMovies.SuspendLayout();
            flowMovies.Controls.Clear();
            foreach (Movie movie in movies)
            {
                flowMovies.Controls.Add(CreateMovieItem(movie));
            }
            flowMovies.ResumeLayout();
        }

        private Panel CreateMovieItem(Movie movie)
        {
            var item = new Panel
            {
                Width = 690,
                Height = 110,
                BorderStyle = BorderStyle.FixedSingle,
                Margin = new Padding(6),
                Cursor = Cursors.Hand
            };

            var poster = new PictureBox
            {
                Left = 8,
                Top = 8,
                Width = 70,
                Height = 92,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.Gainsboro
            };
            LoadPoster(poster, movie.PosterUrl);

            var lblName = new Label
            {
                Left = 90,
                Top = 10,
                Width = 480,
                Height = 28,
                Text = movie.Name,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.OrangeRed,
                AutoEllipsis = true
            };

            var lblUrl = new Label
            {
                Left = 90,
                Top = 42,
                Width = 480,
                Height = 20,
                Text = movie.DetailUrl,
                Font = new Font("Segoe UI", 8F),
                ForeColor = Color.DimGray,
                AutoEllipsis = true
            };

            var lblInfo = new Label
            {
                Left = 90,
                Top = 70,
                Width = 480,
                Height = 20,
                Text = "Giá vé chuẩn: " + SeatPricing.FormatMoney(movie.StandardPrice)
                       + "  |  Phòng chiếu: " + string.Join(", ", movie.Rooms)
            };

            var btnBook = new Button { Text = "Đặt vé", Left = 580, Top = 33, Width = 95, Height = 42 };
            btnBook.Click += (sender, e) => OpenBookingForm(movie);

            // Bấm vào banner/tên phim sẽ mở trang chi tiết phim trên website
            EventHandler openDetail = (sender, e) => OpenDetailPage(movie);
            item.Click += openDetail;
            poster.Click += openDetail;
            lblName.Click += openDetail;
            lblUrl.Click += openDetail;
            lblInfo.Click += openDetail;

            item.Controls.AddRange(new Control[] { poster, lblName, lblUrl, lblInfo, btnBook });
            return item;
        }

        private static async void LoadPoster(PictureBox poster, string posterUrl)
        {
            if (string.IsNullOrEmpty(posterUrl))
            {
                return;
            }

            try
            {
                Image image = await MovieScraper.DownloadImageAsync(posterUrl);
                if (poster.IsDisposed)
                {
                    image.Dispose();
                    return;
                }
                poster.Image = image;
            }
            catch (Exception)
            {
                // Không tải được ảnh thì để ô xám, không ảnh hưởng chức năng khác
            }
        }

        private void OpenDetailPage(Movie movie)
        {
            try
            {
                Process.Start(new ProcessStartInfo(movie.DetailUrl) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không mở được trang chi tiết phim:\n" + ex.Message,
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OpenBookingForm(Movie movie)
        {
            using (var bookingForm = new FormBooking(movie, bookings))
            {
                bookingForm.ShowDialog(this);

                // Nếu vừa tải thêm nội dung/diễn viên/thời lượng của phim thì lưu lại vào movies.json
                if (bookingForm.MovieUpdated)
                {
                    DataStore.SaveMovies(movies);
                }
            }
        }

        private void btnEmailSettings_Click(object sender, EventArgs e)
        {
            using (var settingsForm = new FormEmailSettings(DataStore.LoadEmailSettings()))
            {
                settingsForm.ShowDialog(this);
            }
        }

        private void btnStatistics_Click(object sender, EventArgs e)
        {
            if (movies.Count == 0)
            {
                MessageBox.Show("Chưa có dữ liệu phim để thống kê.", "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var statisticsForm = new FormStatistics(movies, bookings))
            {
                statisticsForm.ShowDialog(this);
            }
        }
    }
}
