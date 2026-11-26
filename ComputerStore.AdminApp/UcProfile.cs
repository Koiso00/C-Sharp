using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using System.Drawing;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    public class UcProfile : UserControl
    {
        private readonly NguoiDung _currentUser;
        private readonly Action<NguoiDung>? _onProfileUpdated;

        private TextBox txtName = null!;
        private TextBox txtEmail = null!;
        private TextBox txtPhone = null!;
        private Label lblRole = null!;

        private TextBox txtOldPass = null!;
        private TextBox txtNewPass = null!;
        private TextBox txtConfirmPass = null!;

        public UcProfile(NguoiDung currentUser, Action<NguoiDung>? onProfileUpdated = null)
        {
            _currentUser = currentUser;
            _onProfileUpdated = onProfileUpdated;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(25);

            // Group 1: Thông tin cá nhân (UC01.02)
            var grpProfile = new GroupBox
            {
                Text = "Cập nhật thông tin cá nhân",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(25, 20),
                Size = new Size(440, 320),
                ForeColor = Color.FromArgb(15, 23, 42)
            };

            var lblName = new Label { Text = "Họ và tên:", Location = new Point(20, 35), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            txtName = new TextBox { Location = new Point(20, 57), Size = new Size(390, 28), Font = new Font("Segoe UI", 10), Text = _currentUser.HoTen };

            var lblEmail = new Label { Text = "Email:", Location = new Point(20, 95), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            txtEmail = new TextBox { Location = new Point(20, 117), Size = new Size(390, 28), Font = new Font("Segoe UI", 10), Text = _currentUser.Email };

            var lblPhone = new Label { Text = "Số điện thoại:", Location = new Point(20, 155), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            txtPhone = new TextBox { Location = new Point(20, 177), Size = new Size(390, 28), Font = new Font("Segoe UI", 10), Text = _currentUser.Sdt };

            lblRole = new Label
            {
                Text = $"Vai trò hiện tại: {_currentUser.VaiTro} (Không thể tự thay đổi)",
                Location = new Point(20, 215),
                AutoSize = true,
                Font = new Font("Segoe UI", 9, FontStyle.Italic),
                ForeColor = Color.DimGray
            };

            var btnSaveProfile = new Button
            {
                Text = "LƯU THÔNG TIN",
                Location = new Point(20, 255),
                Size = new Size(165, 38),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSaveProfile.Click += async (s, e) => await SaveProfileAsync();

            var btnCancelProfile = new Button
            {
                Text = "Hủy thay đổi",
                Location = new Point(195, 255),
                Size = new Size(120, 38),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCancelProfile.Click += (s, e) => ResetProfileFields();

            grpProfile.Controls.AddRange(new Control[]
            {
                lblName, txtName, lblEmail, txtEmail, lblPhone, txtPhone, lblRole, btnSaveProfile, btnCancelProfile
            });

            // Group 2: Đổi mật khẩu (UC01.03)
            var grpPass = new GroupBox
            {
                Text = "Đổi mật khẩu tài khoản",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                Location = new Point(490, 20),
                Size = new Size(420, 320),
                ForeColor = Color.FromArgb(15, 23, 42)
            };

            var lblOld = new Label { Text = "Mật khẩu cũ:", Location = new Point(20, 35), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            txtOldPass = new TextBox { Location = new Point(20, 57), Size = new Size(370, 28), Font = new Font("Segoe UI", 10), UseSystemPasswordChar = true };

            var lblNew = new Label { Text = "Mật khẩu mới (tối thiểu 5 ký tự):", Location = new Point(20, 95), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            txtNewPass = new TextBox { Location = new Point(20, 117), Size = new Size(370, 28), Font = new Font("Segoe UI", 10), UseSystemPasswordChar = true };

            var lblConfirm = new Label { Text = "Xác nhận mật khẩu mới:", Location = new Point(20, 155), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            txtConfirmPass = new TextBox { Location = new Point(20, 177), Size = new Size(370, 28), Font = new Font("Segoe UI", 10), UseSystemPasswordChar = true };

            var btnSavePass = new Button
            {
                Text = "ĐỔI MẬT KHẨU",
                Location = new Point(20, 255),
                Size = new Size(165, 38),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSavePass.Click += async (s, e) => await ChangePasswordAsync();

            var btnCancelPass = new Button
            {
                Text = "Hủy",
                Location = new Point(195, 255),
                Size = new Size(100, 38),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCancelPass.Click += (s, e) => ClearPasswordFields();

            grpPass.Controls.AddRange(new Control[]
            {
                lblOld, txtOldPass, lblNew, txtNewPass, lblConfirm, txtConfirmPass, btnSavePass, btnCancelPass
            });

            this.Controls.Add(grpProfile);
            this.Controls.Add(grpPass);
        }

        private void ResetProfileFields()
        {
            txtName.Text = _currentUser.HoTen;
            txtEmail.Text = _currentUser.Email;
            txtPhone.Text = _currentUser.Sdt;
        }

        private void ClearPasswordFields()
        {
            txtOldPass.Clear();
            txtNewPass.Clear();
            txtConfirmPass.Clear();
        }

        private async Task SaveProfileAsync()
        {
            try
            {
                using var context = new ComputerStoreContext();
                var authService = new AuthService(context);
                var (succ, msg) = await authService.UpdateProfileAsync(_currentUser.MaNd, txtName.Text, txtEmail.Text, txtPhone.Text);
                MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

                if (succ)
                {
                    var updated = await authService.GetUserByIdAsync(_currentUser.MaNd);
                    if (updated != null)
                    {
                        _currentUser.HoTen = updated.HoTen;
                        _currentUser.Email = updated.Email;
                        _currentUser.Sdt = updated.Sdt;
                        ResetProfileFields();
                        _onProfileUpdated?.Invoke(_currentUser);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi cập nhật thông tin: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task ChangePasswordAsync()
        {
            if (txtNewPass.Text != txtConfirmPass.Text)
            {
                MessageBox.Show("Mật khẩu mới và xác nhận mật khẩu không khớp.", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtConfirmPass.Focus();
                return;
            }

            try
            {
                using var context = new ComputerStoreContext();
                var authService = new AuthService(context);
                var (succ, msg) = await authService.ChangePasswordAsync(_currentUser.MaNd, txtOldPass.Text, txtNewPass.Text);
                MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                if (succ)
                {
                    ClearPasswordFields();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi đổi mật khẩu: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
