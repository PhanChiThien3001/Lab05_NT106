using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bai04
{
    /// <summary>Thống kê theo phim: vé bán ra, vé tồn, tỉ lệ bán, doanh thu, xếp hạng doanh thu (xuất ra output4.txt).</summary>
    public class FormStatistics : Form
    {
        private class MovieStatistic
        {
            public int Rank { get; set; }
            public string Name { get; set; }
            public int SoldTickets { get; set; }
            public int RemainingTickets { get; set; }
            public double SoldPercent { get; set; }
            public int Revenue { get; set; }
        }

        private readonly List<MovieStatistic> statistics;
        private readonly DataGridView gridStatistics = new DataGridView();
        private readonly ProgressBar progressBar = new ProgressBar();
        private readonly Button btnExport = new Button();
        private readonly Label lblStatus = new Label();

        public FormStatistics(List<Movie> movies, List<BookingRecord> bookings)
        {
            statistics = BuildStatistics(movies, bookings);
            BuildLayout();
            FillGrid();
        }

        private static List<MovieStatistic> BuildStatistics(List<Movie> movies, List<BookingRecord> bookings)
        {
            var result = new List<MovieStatistic>();

            foreach (Movie movie in movies)
            {
                List<BookingRecord> movieBookings = bookings.Where(b => b.MovieUrl == movie.DetailUrl).ToList();

                int roomCount = (movie.Rooms != null && movie.Rooms.Count > 0) ? movie.Rooms.Count : 3;
                int capacity = roomCount * SeatPricing.SeatsPerRoom;
                int sold = movieBookings.Sum(b => b.Seats.Count);

                result.Add(new MovieStatistic
                {
                    Name = movie.Name,
                    SoldTickets = sold,
                    RemainingTickets = capacity - sold,
                    SoldPercent = capacity == 0 ? 0 : (double)sold * 100 / capacity,
                    Revenue = movieBookings.Sum(b => b.TotalPrice)
                });
            }

            result = result.OrderByDescending(s => s.Revenue).ToList();

            // Xếp hạng theo doanh thu từ cao đến thấp (doanh thu bằng nhau thì cùng hạng)
            foreach (MovieStatistic statistic in result)
            {
                statistic.Rank = 1 + result.Count(other => other.Revenue > statistic.Revenue);
            }
            return result;
        }

        private void BuildLayout()
        {
            Text = "Thống kê phòng vé";
            ClientSize = new Size(820, 520);
            StartPosition = FormStartPosition.CenterParent;

            gridStatistics.SetBounds(15, 15, 790, 390);
            gridStatistics.ReadOnly = true;
            gridStatistics.AllowUserToAddRows = false;
            gridStatistics.RowHeadersVisible = false;
            gridStatistics.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridStatistics.Columns.Add("Rank", "Hạng");
            gridStatistics.Columns.Add("Name", "Tên phim");
            gridStatistics.Columns.Add("Sold", "Vé bán ra");
            gridStatistics.Columns.Add("Remaining", "Vé tồn");
            gridStatistics.Columns.Add("Percent", "Tỉ lệ bán");
            gridStatistics.Columns.Add("Revenue", "Doanh thu");
            gridStatistics.Columns["Name"].FillWeight = 250;
            gridStatistics.Columns["Rank"].FillWeight = 40;

            btnExport.Text = "Xuất output4.txt";
            btnExport.SetBounds(15, 420, 180, 40);
            btnExport.Click += btnExport_Click;

            progressBar.SetBounds(210, 430, 595, 20);
            progressBar.Minimum = 0;
            progressBar.Maximum = 100;

            lblStatus.SetBounds(15, 470, 790, 40);

            Controls.Add(gridStatistics);
            Controls.Add(btnExport);
            Controls.Add(progressBar);
            Controls.Add(lblStatus);
        }

        private void FillGrid()
        {
            foreach (MovieStatistic statistic in statistics)
            {
                gridStatistics.Rows.Add(
                    statistic.Rank,
                    statistic.Name,
                    statistic.SoldTickets,
                    statistic.RemainingTickets,
                    statistic.SoldPercent.ToString("0.##") + "%",
                    SeatPricing.FormatMoney(statistic.Revenue));
            }
        }

        private async void btnExport_Click(object sender, EventArgs e)
        {
            btnExport.Enabled = false;
            progressBar.Value = 0;
            string path = DataStore.StatisticsPath;

            try
            {
                using (var writer = new StreamWriter(path, false, Encoding.UTF8))
                {
                    await writer.WriteLineAsync("THỐNG KÊ PHÒNG VÉ (xếp hạng theo doanh thu giảm dần)");
                    await writer.WriteLineAsync(string.Empty);

                    for (int index = 0; index < statistics.Count; index++)
                    {
                        MovieStatistic statistic = statistics[index];
                        await writer.WriteLineAsync("Hạng " + statistic.Rank + ": " + statistic.Name);
                        await writer.WriteLineAsync("  Số lượng vé bán ra: " + statistic.SoldTickets);
                        await writer.WriteLineAsync("  Số lượng vé tồn: " + statistic.RemainingTickets);
                        await writer.WriteLineAsync("  Tỉ lệ vé bán ra: " + statistic.SoldPercent.ToString("0.##") + "%");
                        await writer.WriteLineAsync("  Doanh thu: " + SeatPricing.FormatMoney(statistic.Revenue));
                        await writer.WriteLineAsync(string.Empty);

                        progressBar.Value = (index + 1) * 100 / statistics.Count;
                        await Task.Delay(30); // làm chậm nhẹ để người dùng thấy tiến trình
                    }
                }

                lblStatus.Text = "Đã xuất file: " + path;
                MessageBox.Show("Xuất thống kê thành công!\n" + path, "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Xuất file thất bại.";
                MessageBox.Show("Không ghi được file:\n" + ex.Message, "Lỗi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnExport.Enabled = true;
            }
        }
    }
}
