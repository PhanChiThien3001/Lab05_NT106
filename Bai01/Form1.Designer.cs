namespace Bai01
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            btnSend = new Button();
            txtFrom = new TextBox();
            txtPassword = new TextBox();
            txtTo = new TextBox();
            txtSubject = new TextBox();
            txtBody = new TextBox();
            SuspendLayout();
            // 
            // btnSend
            // 
            btnSend.Location = new Point(355, 291);
            btnSend.Name = "btnSend";
            btnSend.Size = new Size(94, 29);
            btnSend.TabIndex = 0;
            btnSend.Text = "SEND";
            btnSend.UseVisualStyleBackColor = true;
            btnSend.Click += btnSend_Click;
            // 
            // txtFrom
            // 
            txtFrom.Location = new Point(22, 12);
            txtFrom.Name = "txtFrom";
            txtFrom.Size = new Size(180, 27);
            txtFrom.TabIndex = 1;
            txtFrom.Text = "25521872@gm.uit.edu.vn";
            // 
            // txtPassword
            // 
            txtPassword.Location = new Point(251, 12);
            txtPassword.Name = "txtPassword";
            txtPassword.Size = new Size(185, 27);
            txtPassword.TabIndex = 2;
            txtPassword.UseSystemPasswordChar = true;
            // 
            // txtTo
            // 
            txtTo.Location = new Point(22, 55);
            txtTo.Name = "txtTo";
            txtTo.Size = new Size(213, 27);
            txtTo.TabIndex = 3;
            txtTo.Text = "trongtoan30122007@gmail.com";
            // 
            // txtSubject
            // 
            txtSubject.Location = new Point(22, 101);
            txtSubject.Name = "txtSubject";
            txtSubject.Size = new Size(209, 27);
            txtSubject.TabIndex = 4;
            // 
            // txtBody
            // 
            txtBody.Location = new Point(12, 143);
            txtBody.Multiline = true;
            txtBody.Name = "txtBody";
            txtBody.Size = new Size(437, 132);
            txtBody.TabIndex = 5;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(8F, 20F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(800, 450);
            Controls.Add(txtBody);
            Controls.Add(txtSubject);
            Controls.Add(txtTo);
            Controls.Add(txtPassword);
            Controls.Add(txtFrom);
            Controls.Add(btnSend);
            Name = "Form1";
            Text = "Form1";
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Button btnSend;
        private TextBox txtFrom;
        private TextBox txtPassword;
        private TextBox txtTo;
        private TextBox txtSubject;
        private TextBox txtBody;
    }
}
