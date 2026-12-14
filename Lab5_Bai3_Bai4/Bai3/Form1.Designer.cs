namespace Lab05_Bai03
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            this.lblEmail = new System.Windows.Forms.Label();
            this.txtEmail = new System.Windows.Forms.TextBox();
            this.lblPassword = new System.Windows.Forms.Label();
            this.txtPassword = new System.Windows.Forms.TextBox();
            this.lblProtocol = new System.Windows.Forms.Label();
            this.cboProtocol = new System.Windows.Forms.ComboBox();
            this.lblLimit = new System.Windows.Forms.Label();
            this.nudLimit = new System.Windows.Forms.NumericUpDown();
            this.btnLogin = new System.Windows.Forms.Button();
            this.lblTotal = new System.Windows.Forms.Label();
            this.lblTotalValue = new System.Windows.Forms.Label();
            this.lblRecent = new System.Windows.Forms.Label();
            this.lblRecentValue = new System.Windows.Forms.Label();
            this.lvMails = new System.Windows.Forms.ListView();
            this.colSubject = new System.Windows.Forms.ColumnHeader();
            this.colFrom = new System.Windows.Forms.ColumnHeader();
            this.colDate = new System.Windows.Forms.ColumnHeader();
            this.txtBody = new System.Windows.Forms.TextBox();
            ((System.ComponentModel.ISupportInitialize)(this.nudLimit)).BeginInit();
            this.SuspendLayout();
            // 
            // lblEmail
            // 
            this.lblEmail.AutoSize = true;
            this.lblEmail.Location = new System.Drawing.Point(20, 20);
            this.lblEmail.Name = "lblEmail";
            this.lblEmail.Text = "Email:";
            // 
            // txtEmail
            // 
            this.txtEmail.Location = new System.Drawing.Point(100, 17);
            this.txtEmail.Name = "txtEmail";
            this.txtEmail.Size = new System.Drawing.Size(380, 22);
            // 
            // lblPassword
            // 
            this.lblPassword.AutoSize = true;
            this.lblPassword.Location = new System.Drawing.Point(20, 52);
            this.lblPassword.Name = "lblPassword";
            this.lblPassword.Text = "Password:";
            // 
            // txtPassword
            // 
            this.txtPassword.Location = new System.Drawing.Point(100, 49);
            this.txtPassword.Name = "txtPassword";
            this.txtPassword.Size = new System.Drawing.Size(380, 22);
            this.txtPassword.UseSystemPasswordChar = true;
            // 
            // lblProtocol
            // 
            this.lblProtocol.AutoSize = true;
            this.lblProtocol.Location = new System.Drawing.Point(510, 20);
            this.lblProtocol.Name = "lblProtocol";
            this.lblProtocol.Text = "Giao thức:";
            // 
            // cboProtocol
            // 
            this.cboProtocol.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cboProtocol.Items.AddRange(new object[] { "POP3", "IMAP" });
            this.cboProtocol.Location = new System.Drawing.Point(585, 17);
            this.cboProtocol.Name = "cboProtocol";
            this.cboProtocol.Size = new System.Drawing.Size(100, 24);
            this.cboProtocol.SelectedIndex = 0;
            // 
            // lblLimit
            // 
            this.lblLimit.AutoSize = true;
            this.lblLimit.Location = new System.Drawing.Point(510, 52);
            this.lblLimit.Name = "lblLimit";
            this.lblLimit.Text = "Số mail:";
            // 
            // nudLimit
            // 
            this.nudLimit.Location = new System.Drawing.Point(585, 49);
            this.nudLimit.Maximum = new decimal(new int[] { 200, 0, 0, 0 });
            this.nudLimit.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
            this.nudLimit.Name = "nudLimit";
            this.nudLimit.Size = new System.Drawing.Size(100, 22);
            this.nudLimit.Value = new decimal(new int[] { 10, 0, 0, 0 });
            // 
            // btnLogin
            // 
            this.btnLogin.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.btnLogin.Location = new System.Drawing.Point(710, 17);
            this.btnLogin.Name = "btnLogin";
            this.btnLogin.Size = new System.Drawing.Size(150, 54);
            this.btnLogin.Text = "LOGIN";
            this.btnLogin.UseVisualStyleBackColor = true;
            this.btnLogin.Click += new System.EventHandler(this.btnLogin_Click);
            // 
            // lblTotal
            // 
            this.lblTotal.AutoSize = true;
            this.lblTotal.Location = new System.Drawing.Point(20, 90);
            this.lblTotal.Name = "lblTotal";
            this.lblTotal.Text = "Total:";
            // 
            // lblTotalValue
            // 
            this.lblTotalValue.AutoSize = true;
            this.lblTotalValue.Location = new System.Drawing.Point(100, 90);
            this.lblTotalValue.Name = "lblTotalValue";
            this.lblTotalValue.Text = "0";
            // 
            // lblRecent
            // 
            this.lblRecent.AutoSize = true;
            this.lblRecent.Location = new System.Drawing.Point(200, 90);
            this.lblRecent.Name = "lblRecent";
            this.lblRecent.Text = "Recent:";
            // 
            // lblRecentValue
            // 
            this.lblRecentValue.AutoSize = true;
            this.lblRecentValue.Location = new System.Drawing.Point(270, 90);
            this.lblRecentValue.Name = "lblRecentValue";
            this.lblRecentValue.Text = "0";
            // 
            // lvMails
            // 
            this.lvMails.Anchor = ((System.Windows.Forms.AnchorStyles)((((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Bottom)
            | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.lvMails.Columns.AddRange(new System.Windows.Forms.ColumnHeader[] {
            this.colSubject,
            this.colFrom,
            this.colDate});
            this.lvMails.FullRowSelect = true;
            this.lvMails.GridLines = true;
            this.lvMails.HideSelection = false;
            this.lvMails.Location = new System.Drawing.Point(20, 120);
            this.lvMails.MultiSelect = false;
            this.lvMails.Name = "lvMails";
            this.lvMails.Size = new System.Drawing.Size(840, 250);
            this.lvMails.UseCompatibleStateImageBehavior = false;
            this.lvMails.View = System.Windows.Forms.View.Details;
            this.lvMails.SelectedIndexChanged += new System.EventHandler(this.lvMails_SelectedIndexChanged);
            // 
            // colSubject
            // 
            this.colSubject.Text = "Email";
            this.colSubject.Width = 360;
            // 
            // colFrom
            // 
            this.colFrom.Text = "From";
            this.colFrom.Width = 280;
            // 
            // colDate
            // 
            this.colDate.Text = "Thời gian";
            this.colDate.Width = 170;
            // 
            // txtBody
            // 
            this.txtBody.Anchor = ((System.Windows.Forms.AnchorStyles)(((System.Windows.Forms.AnchorStyles.Bottom | System.Windows.Forms.AnchorStyles.Left)
            | System.Windows.Forms.AnchorStyles.Right)));
            this.txtBody.Location = new System.Drawing.Point(20, 380);
            this.txtBody.Multiline = true;
            this.txtBody.Name = "txtBody";
            this.txtBody.ReadOnly = true;
            this.txtBody.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtBody.Size = new System.Drawing.Size(840, 150);
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(884, 551);
            this.Controls.Add(this.txtBody);
            this.Controls.Add(this.lvMails);
            this.Controls.Add(this.lblRecentValue);
            this.Controls.Add(this.lblRecent);
            this.Controls.Add(this.lblTotalValue);
            this.Controls.Add(this.lblTotal);
            this.Controls.Add(this.btnLogin);
            this.Controls.Add(this.nudLimit);
            this.Controls.Add(this.lblLimit);
            this.Controls.Add(this.cboProtocol);
            this.Controls.Add(this.lblProtocol);
            this.Controls.Add(this.txtPassword);
            this.Controls.Add(this.lblPassword);
            this.Controls.Add(this.txtEmail);
            this.Controls.Add(this.lblEmail);
            this.Name = "Form1";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Text = "Lab05 - Bài 3: Đọc mail (POP3 / IMAP)";
            ((System.ComponentModel.ISupportInitialize)(this.nudLimit)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion

        private System.Windows.Forms.Label lblEmail;
        private System.Windows.Forms.TextBox txtEmail;
        private System.Windows.Forms.Label lblPassword;
        private System.Windows.Forms.TextBox txtPassword;
        private System.Windows.Forms.Label lblProtocol;
        private System.Windows.Forms.ComboBox cboProtocol;
        private System.Windows.Forms.Label lblLimit;
        private System.Windows.Forms.NumericUpDown nudLimit;
        private System.Windows.Forms.Button btnLogin;
        private System.Windows.Forms.Label lblTotal;
        private System.Windows.Forms.Label lblTotalValue;
        private System.Windows.Forms.Label lblRecent;
        private System.Windows.Forms.Label lblRecentValue;
        private System.Windows.Forms.ListView lvMails;
        private System.Windows.Forms.ColumnHeader colSubject;
        private System.Windows.Forms.ColumnHeader colFrom;
        private System.Windows.Forms.ColumnHeader colDate;
        private System.Windows.Forms.TextBox txtBody;
    }
}
