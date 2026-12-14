using System;
using System.Drawing;
using System.Windows.Forms;

namespace Bai04
{
    /// <summary>
    /// Form nhập tài khoản Gmail dùng để gửi email xác nhận vé.
    /// Mật khẩu là App password (không phải mật khẩu Gmail), lưu trong emailsettings.json cạnh file .exe
    /// để không bị đưa lên GitHub cùng source code.
    /// </summary>
    public class FormEmailSettings : Form
    {
        private readonly TextBox txtSenderEmail = new TextBox();
        private readonly TextBox txtAppPassword = new TextBox();

        public FormEmailSettings(EmailSettings current)
        {
            BuildLayout();
            txtSenderEmail.Text = current.SenderEmail;
            txtAppPassword.Text = current.AppPassword;
        }

        private void BuildLayout()
        {
            Text = "Cài đặt email gửi vé";
            Font = new Font("Segoe UI", 10F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(480, 220);
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;

            Controls.Add(new Label { Text = "Gmail gửi:", Left = 20, Top = 23, AutoSize = true });
            txtSenderEmail.SetBounds(140, 20, 320, 28);
            Controls.Add(txtSenderEmail);

            Controls.Add(new Label { Text = "App password:", Left = 20, Top = 63, AutoSize = true });
            txtAppPassword.SetBounds(140, 60, 320, 28);
            txtAppPassword.UseSystemPasswordChar = true;
            Controls.Add(txtAppPassword);

            Controls.Add(new Label
            {
                Text = "Tạo App password tại myaccount.google.com/apppasswords\n(cần bật xác minh 2 bước). Không dùng mật khẩu Gmail.",
                Left = 20,
                Top = 100,
                Width = 440,
                Height = 45,
                ForeColor = Color.DimGray
            });

            var btnSave = new Button { Text = "Lưu", Left = 250, Top = 165, Width = 100, Height = 36 };
            btnSave.Click += btnSave_Click;

            var btnCancel = new Button { Text = "Hủy", Left = 360, Top = 165, Width = 100, Height = 36 };
            btnCancel.Click += (sender, e) => Close();

            Controls.Add(btnSave);
            Controls.Add(btnCancel);
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            string senderEmail = txtSenderEmail.Text.Trim();
            string appPassword = txtAppPassword.Text.Replace(" ", "");

            if (senderEmail.Length == 0 || appPassword.Length == 0)
            {
                MessageBox.Show("Vui lòng nhập đầy đủ Gmail và App password.", "Thiếu thông tin",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DataStore.SaveEmailSettings(new EmailSettings { SenderEmail = senderEmail, AppPassword = appPassword });
            MessageBox.Show("Đã lưu cài đặt email.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
    }
}
