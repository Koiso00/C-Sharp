using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using System.Drawing;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    public class UcEmployees : UserControl
    {
        private readonly int _currentAdminId;
        private DataGridView dgvEmployees = null!;
        private TextBox txtSearch = null!;
        private Button btnAdd = null!;
        private Button btnEdit = null!;
        private Button btnToggleLock = null!;
        private Button btnResetPass = null!;

        public UcEmployees(int currentAdminId = 0)
        {
            _currentAdminId = currentAdminId;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(15);

            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 60 };

            txtSearch = new TextBox
            {
                Location = new Point(0, 15),
                Size = new Size(240, 28),
                Font = new Font("Segoe UI", 10),
                PlaceholderText = "Tìm tên, email, SĐT..."
            };
            txtSearch.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) await LoadDataAsync(); };

            var btnFilter = new Button
            {
                Text = "Tìm",
                Location = new Point(250, 14),
                Size = new Size(65, 30),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnFilter.Click += async (s, e) => await LoadDataAsync();

            btnAdd = new Button
            {
                Text = "+ Thêm nhân viên",
                Location = new Point(325, 14),
                Size = new Size(130, 30),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAdd.Click += (s, e) => ShowAddEditDialog(null);

            btnEdit = new Button
            {
                Text = "Sửa",
                Location = new Point(465, 14),
                Size = new Size(70, 30),
                BackColor = Color.FromArgb(255, 193, 7),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnEdit.Click += async (s, e) => await OpenEditSelectedAsync();

            btnToggleLock = new Button
            {
                Text = "Khóa / Mở khóa",
                Location = new Point(545, 14),
                Size = new Size(120, 30),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnToggleLock.Click += async (s, e) => await DoToggleLockAsync();

            btnResetPass = new Button
            {
                Text = "Đặt lại mật khẩu",
                Location = new Point(675, 14),
                Size = new Size(130, 30),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnResetPass.Click += async (s, e) => await DoResetPasswordAsync();

            pnlTop.Controls.AddRange(new Control[] { txtSearch, btnFilter, btnAdd, btnEdit, btnToggleLock, btnResetPass });

            dgvEmployees = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.WhiteSmoke,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                Font = new Font("Segoe UI", 9)
            };

            this.Controls.Add(dgvEmployees);
            this.Controls.Add(pnlTop);

            this.Load += async (s, e) => await LoadDataAsync();
        }

        public async Task LoadDataAsync()
        {
            try
            {
                using var context = new ComputerStoreContext();
                var empService = new EmployeeService(context);
                var list = await empService.GetEmployeesAsync(txtSearch.Text.Trim());

                dgvEmployees.DataSource = list.Select(u => new
                {
                    u.MaNd,
                    Họ_Tên = u.HoTen,
                    u.Email,
                    Số_Điện_Thoại = u.Sdt,
                    Vai_Trò = u.VaiTro,
                    Trạng_Thái = u.TrangThai ? "Đang hoạt động" : "BỊ KHÓA"
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải nhân viên: " + ex.Message);
            }
        }

        private int? GetSelectedUserId()
        {
            if (dgvEmployees.SelectedRows.Count == 0) return null;
            return (int)dgvEmployees.SelectedRows[0].Cells["MaNd"].Value;
        }

        private async Task OpenEditSelectedAsync()
        {
            var id = GetSelectedUserId();
            if (!id.HasValue)
            {
                MessageBox.Show("Vui lòng chọn nhân viên cần chỉnh sửa.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var context = new ComputerStoreContext();
            var user = await context.NguoiDungs.FindAsync(id.Value);
            if (user == null)
            {
                MessageBox.Show("Tài khoản nhân viên không tồn tại.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                await LoadDataAsync();
                return;
            }

            ShowAddEditDialog(user);
        }

        private async Task DoToggleLockAsync()
        {
            var id = GetSelectedUserId();
            if (!id.HasValue)
            {
                MessageBox.Show("Vui lòng chọn nhân viên cần thao tác.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string currentStatus = dgvEmployees.SelectedRows[0].Cells["Trạng_Thái"].Value?.ToString() ?? "";
            string actionName = currentStatus == "BỊ KHÓA" ? "mở khóa" : "khóa";
            if (MessageBox.Show($"Bạn có chắc chắn muốn {actionName} tài khoản này?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            using var context = new ComputerStoreContext();
            var empService = new EmployeeService(context);
            var (succ, msg) = await empService.ToggleLockEmployeeAsync(id.Value, _currentAdminId > 0 ? _currentAdminId : null);
            MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            await LoadDataAsync();
        }

        private async Task DoResetPasswordAsync()
        {
            var id = GetSelectedUserId();
            if (!id.HasValue)
            {
                MessageBox.Show("Vui lòng chọn nhân viên.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string newPass = NguoiDung.DefaultResetPassword;
            if (MessageBox.Show($"Bạn có chắc muốn đặt lại mật khẩu của tài khoản này thành '{newPass}'?\n(Thao tác này không tự mở khóa tài khoản nếu đang bị khóa)", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                using var context = new ComputerStoreContext();
                var empService = new EmployeeService(context);
                var (succ, msg) = await empService.ResetPasswordAsync(id.Value, newPass);
                MessageBox.Show(msg, "Kết quả", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            }
        }

        private void ShowAddEditDialog(NguoiDung? user)
        {
            bool isNew = user == null;
            var dlg = new Form
            {
                Text = isNew ? "Cấp tài khoản nhân viên mới" : "Cập nhật thông tin nhân viên",
                Size = new Size(420, isNew ? 420 : 365),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblName = new Label { Text = "Họ và tên (*):", Location = new Point(30, 20), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtName = new TextBox { Text = user?.HoTen ?? "", Location = new Point(30, 42), Size = new Size(340, 25) };

            var lblEmail = new Label { Text = "Email (*):", Location = new Point(30, 75), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtEmail = new TextBox { Text = user?.Email ?? "", Location = new Point(30, 97), Size = new Size(340, 25) };

            var lblPhone = new Label { Text = "Số điện thoại (*):", Location = new Point(30, 130), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtPhone = new TextBox { Text = user?.Sdt ?? "", Location = new Point(30, 152), Size = new Size(340, 25) };

            var lblRole = new Label { Text = "Vai trò:", Location = new Point(30, 185), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var cbRole = new ComboBox { Location = new Point(30, 207), Size = new Size(340, 25), DropDownStyle = ComboBoxStyle.DropDownList };
            cbRole.Items.AddRange(new object[] { "NhanVien", "Admin" });
            cbRole.SelectedItem = user?.VaiTro ?? "NhanVien";

            TextBox? txtPass = null;
            if (isNew)
            {
                var lblPass = new Label { Text = "Mật khẩu ban đầu (tối thiểu 5 ký tự):", Location = new Point(30, 240), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
                txtPass = new TextBox { Text = "nv123", Location = new Point(30, 262), Size = new Size(340, 25) };
                dlg.Controls.Add(lblPass);
                dlg.Controls.Add(txtPass);
            }

            int btnY = isNew ? 315 : 260;
            var btnSave = new Button
            {
                Text = isNew ? "CẤP TÀI KHOẢN" : "LƯU THAY ĐỔI",
                Location = new Point(65, btnY),
                Size = new Size(155, 40),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            var btnCancel = new Button
            {
                Text = "Hủy",
                Location = new Point(235, btnY),
                Size = new Size(100, 40),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnCancel.Click += (s, e) => dlg.Close();

            btnSave.Click += async (s, e) =>
            {
                using var context = new ComputerStoreContext();
                var empService = new EmployeeService(context);
                string role = cbRole.SelectedItem?.ToString() ?? "NhanVien";

                bool succ;
                string msg;
                if (isNew)
                {
                    (succ, msg, _) = await empService.CreateEmployeeAsync(txtName.Text, txtEmail.Text, txtPhone.Text, txtPass!.Text, role);
                }
                else
                {
                    (succ, msg) = await empService.UpdateEmployeeAsync(user!.MaNd, txtName.Text, txtEmail.Text, txtPhone.Text, role);
                }

                MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                if (succ)
                {
                    dlg.Close();
                    await LoadDataAsync();
                }
            };

            dlg.Controls.AddRange(new Control[] { lblName, txtName, lblEmail, txtEmail, lblPhone, txtPhone, lblRole, cbRole, btnSave, btnCancel });
            dlg.ShowDialog(this);
        }
    }
}
