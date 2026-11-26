using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using System.Drawing;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    public class FormLogin : Form
    {
        private TextBox txtUsername = null!;
        private TextBox txtPassword = null!;
        private Button btnLogin = null!;
        private Label lblError = null!;
        private readonly AuthService _authService;

        public NguoiDung? LoggedInUser { get; private set; }

        public FormLogin(AuthService authService)
        {
            _authService = authService;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Hệ thống Quản Trị - Đăng nhập";
            this.Size = new Size(420, 480);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.BackColor = Color.FromArgb(245, 247, 250);

            var pnlTop = new Panel
            {
                Dock = DockStyle.Top,
                Height = 120,
                BackColor = Color.FromArgb(30, 60, 114)
            };

            var lblTitle = new Label
            {
                Text = "ADMINISTRATOR",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 16, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 60
            };

            var lblSub = new Label
            {
                Text = "Cửa hàng Máy tính SGU",
                ForeColor = Color.FromArgb(200, 220, 255),
                Font = new Font("Segoe UI", 10),
                TextAlign = ContentAlignment.TopCenter,
                Dock = DockStyle.Fill
            };
            pnlTop.Controls.Add(lblSub);
            pnlTop.Controls.Add(lblTitle);

            var lblUser = new Label
            {
                Text = "Tài khoản (Email / SĐT):",
                Location = new Point(40, 145),
                Size = new Size(200, 20),
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            txtUsername = new TextBox
            {
                Location = new Point(40, 170),
                Size = new Size(320, 30),
                Font = new Font("Segoe UI", 11),
                PlaceholderText = "admin@computerstore.com hoặc SĐT"
            };

            var lblPass = new Label
            {
                Text = "Mật khẩu:",
                Location = new Point(40, 215),
                Size = new Size(200, 20),
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            txtPassword = new TextBox
            {
                Location = new Point(40, 240),
                Size = new Size(320, 30),
                Font = new Font("Segoe UI", 11),
                UseSystemPasswordChar = true,
                PlaceholderText = "Nhập mật khẩu..."
            };

            lblError = new Label
            {
                Location = new Point(40, 280),
                Size = new Size(320, 35),
                ForeColor = Color.Red,
                Font = new Font("Segoe UI", 9),
                Text = ""
            };

            btnLogin = new Button
            {
                Text = "ĐĂNG NHẬP",
                Location = new Point(40, 325),
                Size = new Size(320, 45),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += async (s, e) => await DoLoginAsync();

            this.Controls.Add(pnlTop);
            this.Controls.Add(lblUser);
            this.Controls.Add(txtUsername);
            this.Controls.Add(lblPass);
            this.Controls.Add(txtPassword);
            this.Controls.Add(lblError);
            this.Controls.Add(btnLogin);

            this.AcceptButton = btnLogin;
        }

        private async Task DoLoginAsync()
        {
            lblError.Text = "";

            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                lblError.Text = "Vui lòng nhập tài khoản (Email hoặc SĐT).";
                txtUsername.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPassword.Text))
            {
                lblError.Text = "Vui lòng nhập mật khẩu.";
                txtPassword.Focus();
                return;
            }

            btnLogin.Enabled = false;
            btnLogin.Text = "Đang kiểm tra...";

            try
            {
                var (success, message, user) = await _authService.LoginAsync(txtUsername.Text.Trim(), txtPassword.Text);
                if (!success || user == null)
                {
                    lblError.Text = message;
                    btnLogin.Enabled = true;
                    btnLogin.Text = "ĐĂNG NHẬP";
                    return;
                }

                if (user.VaiTro != "Admin")
                {
                    lblError.Text = "Bạn không có quyền truy cập ứng dụng Admin!";
                    btnLogin.Enabled = true;
                    btnLogin.Text = "ĐĂNG NHẬP";
                    return;
                }

                LoggedInUser = user;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            catch (Exception ex)
            {
                lblError.Text = "Lỗi kết nối CSDL: " + ex.Message;
                btnLogin.Enabled = true;
                btnLogin.Text = "ĐĂNG NHẬP";
            }
        }
    }
}
