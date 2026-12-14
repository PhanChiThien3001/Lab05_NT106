using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace Bai04
{
    /// <summary>Form đặt vé cho khách: mỗi lần đặt chỉ chọn ghế trong 1 phòng chiếu, ghế đã bán không thể chọn lại.</summary>
    public class FormBooking : Form
    {
        private readonly Movie movie;
        private readonly List<BookingRecord> bookings;
        private readonly List<string> seatCodes = SeatPricing.AllSeats().ToList();

        private readonly ComboBox cboRoom = new ComboBox();
        private readonly TextBox txtCustomer = new TextBox();
        private readonly TextBox txtEmail = new TextBox();
        private readonly Button btnBook = new Button();
        private readonly CheckedListBox clbSeats = new CheckedListBox();
        private readonly Label lblTotal = new Label();

        // Thông tin phim hiển thị bên trái
        private readonly Label lblDuration = new Label();
        private readonly Label lblGenre = new Label();
        private readonly Label lblDirector = new Label();
        private readonly Label lblCast = new Label();
        private readonly TextBox txtDescription = new TextBox();

        private HashSet<string> soldSeatsInRoom = new HashSet<string>();

        /// <summary>True nếu form vừa tải thêm thông tin phim (để form danh sách lưu lại movies.json).</summary>
        public bool MovieUpdated { get; private set; }

        public FormBooking(Movie movie, List<BookingRecord> bookings)
        {
            this.movie = movie;
            this.bookings = bookings;

            BuildLayout();
            ShowMovieInfo();
            LoadRooms();
            Shown += FormBooking_Shown;
        }

        private void BuildLayout()
        {
            const int RightX = 440; // cột đặt vé nằm bên phải, cột thông tin phim nằm bên trái

            Text = "Đặt vé";
            Font = new Font("Segoe UI", 10F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.WhiteSmoke;
            ClientSize = new Size(880, 590);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            // ===== Cột trái: thông tin phim =====
            var lblMovie = new Label
            {
                Text = movie.Name,
                Left = 20,
                Top = 15,
                Width = 390,
                Height = 56,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.OrangeRed
            };

            AddInfoRow("Thời lượng:", lblDuration, 80, 24);
            AddInfoRow("Thể loại:", lblGenre, 108, 24);
            AddInfoRow("Đạo diễn:", lblDirector, 136, 24);
            AddInfoRow("Diễn viên:", lblCast, 164, 60);

            var lblDescriptionCaption = new Label
            {
                Text = "Nội dung:",
                Left = 20,
                Top = 232,
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };

            txtDescription.SetBounds(20, 258, 390, 312);
            txtDescription.Multiline = true;
            txtDescription.ReadOnly = true;
            txtDescription.ScrollBars = ScrollBars.Vertical;
            txtDescription.BorderStyle = BorderStyle.FixedSingle;
            txtDescription.BackColor = Color.White;
            txtDescription.ForeColor = Color.Black;

            var separator = new Panel { Left = 425, Top = 20, Width = 1, Height = 550, BackColor = Color.Silver };

            // ===== Cột phải: đặt vé =====
            AddCaption("Phòng chiếu", RightX, 20);
            cboRoom.SetBounds(RightX + 110, 16, 120, 28);
            cboRoom.DropDownStyle = ComboBoxStyle.DropDownList;
            cboRoom.BackColor = Color.White;
            cboRoom.ForeColor = Color.Black;
            cboRoom.FlatStyle = FlatStyle.Standard;
            cboRoom.SelectedIndexChanged += (sender, e) => LoadSeats();

            AddCaption("Họ và tên", RightX, 62);
            txtCustomer.SetBounds(RightX + 110, 58, 310, 28);
            txtCustomer.BorderStyle = BorderStyle.FixedSingle;
            txtCustomer.BackColor = Color.White;
            txtCustomer.ForeColor = Color.Black;

            AddCaption("Email", RightX, 102);
            txtEmail.SetBounds(RightX + 110, 98, 310, 28);
            txtEmail.BorderStyle = BorderStyle.FixedSingle;
            txtEmail.BackColor = Color.White;
            txtEmail.ForeColor = Color.Black;

            AddCaption("Chọn ghế (vé vớt 1/4, thường 1, VIP 2 lần giá chuẩn):", RightX, 140);
            clbSeats.SetBounds(RightX, 168, 420, 302);
            clbSeats.CheckOnClick = true;
            clbSeats.ItemCheck += clbSeats_ItemCheck;

            lblTotal.SetBounds(RightX, 485, 420, 28);
            lblTotal.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

            btnBook.Text = "Đặt vé";
            btnBook.SetBounds(RightX + 210, 530, 100, 40);
            btnBook.Click += btnBook_Click;

            var btnClose = new Button { Text = "Đóng", Left = RightX + 320, Top = 530, Width = 100, Height = 40 };
            btnClose.Click += (sender, e) => Close();

            Controls.Add(lblMovie);
            Controls.Add(lblDescriptionCaption);
            Controls.Add(txtDescription);
            Controls.Add(separator);
            Controls.Add(cboRoom);
            Controls.Add(txtCustomer);
            Controls.Add(txtEmail);
            Controls.Add(clbSeats);
            Controls.Add(lblTotal);
            Controls.Add(btnBook);
            Controls.Add(btnClose);
        }

        /// <summary>Thêm một dòng "Tiêu đề: giá trị" ở cột thông tin phim (giá trị tự xuống dòng nếu dài).</summary>
        private void AddInfoRow(string caption, Label valueLabel, int top, int height)
        {
            Controls.Add(new Label
            {
                Text = caption,
                Left = 20,
                Top = top,
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            });

            valueLabel.SetBounds(120, top, 290, height);
            Controls.Add(valueLabel);
        }

        /// <summary>Hiển thị nội dung, diễn viên, thời lượng... của phim lên cột bên trái.</summary>
        private void ShowMovieInfo()
        {
            lblDuration.Text = OrDefault(movie.Duration);
            lblGenre.Text = OrDefault(movie.Genre);
            lblDirector.Text = OrDefault(movie.Director);
            lblCast.Text = OrDefault(movie.Cast);
            txtDescription.Text = OrDefault(movie.Description);
        }

        private static string OrDefault(string text)
        {
            return string.IsNullOrWhiteSpace(text) ? "Chưa có thông tin" : text;
        }

        /// <summary>Phim lưu từ phiên bản cũ chưa có thông tin chi tiết thì tải bổ sung từ trang chi tiết phim.</summary>
        private async void FormBooking_Shown(object sender, EventArgs e)
        {
            if (movie.DetailsLoaded)
            {
                return;
            }

            txtDescription.Text = "Đang tải thông tin phim từ website...";
            try
            {
                await MovieScraper.LoadDetailsAsync(movie);
                MovieUpdated = movie.DetailsLoaded;
            }
            catch (Exception)
            {
                if (!IsDisposed)
                {
                    txtDescription.Text = "Không tải được thông tin phim. Vui lòng kiểm tra kết nối mạng.";
                }
                return;
            }

            if (!IsDisposed)
            {
                ShowMovieInfo();
            }
        }

        private void AddCaption(string text, int left, int top)
        {
            // AutoSize để nhãn chỉ rộng vừa chữ, không đè lên ô nhập bên cạnh
            Controls.Add(new Label { Text = text, Left = left, Top = top, AutoSize = true });
        }

        private void LoadRooms()
        {
            List<int> rooms = (movie.Rooms != null && movie.Rooms.Count > 0)
                ? movie.Rooms
                : new List<int> { 1, 2, 3 };

            foreach (int room in rooms)
            {
                cboRoom.Items.Add(room);
            }
            cboRoom.SelectedIndex = 0;
        }

        private int SelectedRoom
        {
            get { return (int)cboRoom.SelectedItem; }
        }

        private void LoadSeats()
        {
            soldSeatsInRoom = GetSoldSeats(SelectedRoom);

            clbSeats.Items.Clear();
            foreach (string seat in seatCodes)
            {
                if (soldSeatsInRoom.Contains(seat))
                {
                    clbSeats.Items.Add(seat + " - ĐÃ BÁN");
                }
                else
                {
                    int price = SeatPricing.GetPrice(seat, movie.StandardPrice);
                    clbSeats.Items.Add(seat + " - " + SeatPricing.GetTierName(seat) + " - " + SeatPricing.FormatMoney(price));
                }
            }
            UpdateTotal();
        }

        private HashSet<string> GetSoldSeats(int room)
        {
            IEnumerable<string> seats = bookings
                .Where(b => b.MovieUrl == movie.DetailUrl && b.Room == room)
                .SelectMany(b => b.Seats);
            return new HashSet<string>(seats);
        }

        private void clbSeats_ItemCheck(object sender, ItemCheckEventArgs e)
        {
            bool isSold = soldSeatsInRoom.Contains(seatCodes[e.Index]);
            if (isSold && e.NewValue == CheckState.Checked)
            {
                e.NewValue = e.CurrentValue; // ghế đã bán thì không cho chọn
                return;
            }

            // Trạng thái tick chỉ cập nhật sau sự kiện này nên tính tổng tiền ở lượt kế tiếp
            BeginInvoke(new Action(UpdateTotal));
        }

        private List<string> GetCheckedSeats()
        {
            var checkedSeats = new List<string>();
            foreach (int index in clbSeats.CheckedIndices)
            {
                checkedSeats.Add(seatCodes[index]);
            }
            return checkedSeats;
        }

        private int CalculateTotal(List<string> seats)
        {
            return seats.Sum(seat => SeatPricing.GetPrice(seat, movie.StandardPrice));
        }

        private void UpdateTotal()
        {
            lblTotal.Text = "Tổng tiền: " + SeatPricing.FormatMoney(CalculateTotal(GetCheckedSeats()));
        }

        private async void btnBook_Click(object sender, EventArgs e)
        {
            string customerName = txtCustomer.Text.Trim();
            if (!IsValidName(customerName))
            {
                MessageBox.Show("Vui lòng nhập họ và tên hợp lệ (chỉ gồm chữ cái và khoảng trắng).",
                    "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtCustomer.Focus();
                return;
            }

            string customerEmail = txtEmail.Text.Trim();
            if (!IsValidEmail(customerEmail))
            {
                MessageBox.Show("Vui lòng nhập địa chỉ email hợp lệ (ví dụ: tenban@gmail.com).",
                    "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtEmail.Focus();
                return;
            }

            List<string> seats = GetCheckedSeats();
            if (seats.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn ít nhất 1 ghế.", "Thiếu thông tin",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var booking = new BookingRecord
            {
                CustomerName = customerName,
                CustomerEmail = customerEmail,
                MovieUrl = movie.DetailUrl,
                MovieName = movie.Name,
                Room = SelectedRoom,
                Seats = seats,
                TotalPrice = CalculateTotal(seats),
                BookedAt = DateTime.Now
            };

            bookings.Add(booking);
            DataStore.SaveBookings(bookings);

            // Gửi đúng 1 email cho cả lần đặt (nhiều vé thì gộp chung số ghế trong 1 email)
            btnBook.Enabled = false;
            btnBook.Text = "Đang gửi...";
            string emailStatus = await SendConfirmationEmailAsync(booking);
            btnBook.Text = "Đặt vé";
            btnBook.Enabled = true;

            // Thông báo ngay thông tin khách hàng, vé và tiền thanh toán
            MessageBox.Show(
                "ĐẶT VÉ THÀNH CÔNG\n\n" +
                "Khách hàng: " + booking.CustomerName + "\n" +
                "Email: " + booking.CustomerEmail + "\n" +
                "Phim: " + booking.MovieName + "\n" +
                "Phòng chiếu: " + booking.Room + "\n" +
                "Vé đã chọn: " + string.Join(", ", booking.Seats) + "\n" +
                "Số tiền cần thanh toán: " + SeatPricing.FormatMoney(booking.TotalPrice) + "\n\n" +
                emailStatus,
                "Thông tin vé", MessageBoxButtons.OK, MessageBoxIcon.Information);

            txtCustomer.Clear();
            txtEmail.Clear();
            LoadSeats();
        }

        /// <summary>Gửi email xác nhận vé; trả về dòng thông báo kết quả (vé vẫn được đặt dù gửi mail lỗi).</summary>
        private async System.Threading.Tasks.Task<string> SendConfirmationEmailAsync(BookingRecord booking)
        {
            try
            {
                EmailSettings settings = DataStore.LoadEmailSettings();
                await EmailService.SendBookingConfirmationAsync(booking, movie, settings);
                return "Email xác nhận đã được gửi tới " + booking.CustomerEmail;
            }
            catch (Exception ex)
            {
                return "Chưa gửi được email xác nhận: " + ex.Message;
            }
        }

        private static bool IsValidEmail(string email)
        {
            return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$");
        }

        private static bool IsValidName(string name)
        {
            return name.Length >= 2 && Regex.IsMatch(name, @"^[\p{L}\s]+$");
        }
    }
}
