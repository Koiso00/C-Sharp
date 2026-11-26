using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using Microsoft.EntityFrameworkCore;
using System.Drawing;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    public class UcCustomers : UserControl
    {
        private DataGridView dgvCustomers = null!;
        private TextBox txtSearch = null!;
        private Button btnAdd = null!;
        private Button btnEdit = null!;
        private Button btnDelete = null!;
        private Button btnHistory = null!;

        public UcCustomers()
        {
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
                Size = new Size(250, 28),
                Font = new Font("Segoe UI", 10),
                PlaceholderText = "Tìm tên, SĐT, mã (#KH...)..."
            };
            txtSearch.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) await LoadDataAsync(); };

            var btnFilter = new Button
            {
                Text = "Tìm",
                Location = new Point(260, 14),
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
                Text = "+ Thêm",
                Location = new Point(335, 14),
                Size = new Size(75, 30),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAdd.Click += async (s, e) => await ShowAddEditDialogAsync(null);

            btnEdit = new Button
            {
                Text = "Sửa",
                Location = new Point(420, 14),
                Size = new Size(65, 30),
                BackColor = Color.FromArgb(255, 193, 7),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnEdit.Click += async (s, e) =>
            {
                var cust = await GetSelectedCustomerAsync();
                if (cust != null) await ShowAddEditDialogAsync(cust);
            };

            btnDelete = new Button
            {
                Text = "Xóa",
                Location = new Point(495, 14),
                Size = new Size(65, 30),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnDelete.Click += async (s, e) => await DoDeleteCustomerAsync();

            btnHistory = new Button
            {
                Text = "Xem Lịch Sử Mua",
                Location = new Point(570, 14),
                Size = new Size(135, 30),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnHistory.Click += async (s, e) => await ShowPurchaseHistoryAsync();

            pnlTop.Controls.AddRange(new Control[] { txtSearch, btnFilter, btnAdd, btnEdit, btnDelete, btnHistory });

            dgvCustomers = new DataGridView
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

            this.Controls.Add(dgvCustomers);
            this.Controls.Add(pnlTop);

            this.Load += async (s, e) => await LoadDataAsync();
        }

        public async Task LoadDataAsync()
        {
            try
            {
                using var context = new ComputerStoreContext();
                var customerService = new CustomerService(context);
                var list = await customerService.GetCustomersAsync(txtSearch.Text.Trim());

                var customerIds = list.Select(c => c.MaKh).ToList();
                var orderCounts = await context.DonHangs
                    .Where(d => d.MaKh.HasValue && customerIds.Contains(d.MaKh.Value))
                    .GroupBy(d => d.MaKh!.Value)
                    .Select(g => new { CustomerId = g.Key, Count = g.Count() })
                    .ToDictionaryAsync(x => x.CustomerId, x => x.Count);

                dgvCustomers.DataSource = list.Select(c => new
                {
                    c.MaKh,
                    Mã_KH = "#KH" + c.MaKh.ToString("D4"),
                    Họ_Và_Tên = c.HoTen,
                    Số_Điện_Thoại = c.Sdt,
                    Email = c.Email ?? "-",
                    Địa_Chỉ = c.DiaChi ?? "-",
                    Số_Đơn_Đã_Mua = orderCounts.ContainsKey(c.MaKh) ? orderCounts[c.MaKh] : 0,
                    Ghi_Chú = c.GhiChu ?? "-"
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh sách khách hàng: " + ex.Message);
            }
        }

        private async Task<KhachHang?> GetSelectedCustomerAsync()
        {
            if (dgvCustomers.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một khách hàng.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

            int id = (int)dgvCustomers.SelectedRows[0].Cells["MaKh"].Value;
            using var context = new ComputerStoreContext();
            var customerService = new CustomerService(context);
            var cust = await customerService.GetCustomerByIdAsync(id);
            if (cust == null)
            {
                MessageBox.Show("Hồ sơ khách hàng không còn tồn tại.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                await LoadDataAsync();
            }
            return cust;
        }

        private async Task ShowAddEditDialogAsync(KhachHang? c)
        {
            bool isNew = c == null;
            var dlg = new Form
            {
                Text = isNew ? "Thêm khách hàng mới" : "Chỉnh sửa thông tin khách hàng",
                Size = new Size(430, 470),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblName = new Label { Text = "Họ và tên (*):", Location = new Point(30, 20), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtName = new TextBox { Text = c?.HoTen ?? "", Location = new Point(30, 42), Size = new Size(350, 25) };

            var lblPhone = new Label { Text = "Số điện thoại (*):", Location = new Point(30, 75), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtPhone = new TextBox { Text = c?.Sdt ?? "", Location = new Point(30, 97), Size = new Size(350, 25) };

            var lblEmail = new Label { Text = "Email:", Location = new Point(30, 130), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtEmail = new TextBox { Text = c?.Email ?? "", Location = new Point(30, 152), Size = new Size(350, 25) };

            var lblAddress = new Label { Text = "Địa chỉ:", Location = new Point(30, 185), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtAddress = new TextBox { Text = c?.DiaChi ?? "", Location = new Point(30, 207), Size = new Size(350, 25) };

            var lblNote = new Label { Text = "Ghi chú:", Location = new Point(30, 240), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtNote = new TextBox { Text = c?.GhiChu ?? "", Location = new Point(30, 262), Size = new Size(350, 55), Multiline = true };

            var btnSave = new Button
            {
                Text = "LƯU KHÁCH HÀNG",
                Location = new Point(65, 345),
                Size = new Size(165, 40),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            var btnCancel = new Button
            {
                Text = "Hủy",
                Location = new Point(245, 345),
                Size = new Size(100, 40),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
            };
            btnCancel.Click += (s, e) => dlg.Close();

            btnSave.Click += async (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtPhone.Text))
                {
                    MessageBox.Show("Vui lòng nhập họ tên và số điện thoại.", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                btnSave.Enabled = false;
                btnSave.Text = "Đang lưu...";
                try
                {
                    using var context = new ComputerStoreContext();
                    var customerService = new CustomerService(context);

                    if (isNew)
                    {
                        var newC = new KhachHang
                        {
                            HoTen = txtName.Text.Trim(),
                            Sdt = txtPhone.Text.Trim(),
                            Email = string.IsNullOrWhiteSpace(txtEmail.Text) ? null : txtEmail.Text.Trim(),
                            DiaChi = string.IsNullOrWhiteSpace(txtAddress.Text) ? null : txtAddress.Text.Trim(),
                            GhiChu = string.IsNullOrWhiteSpace(txtNote.Text) ? null : txtNote.Text.Trim()
                        };
                        var (succ, msg, _) = await customerService.AddCustomerAsync(newC);
                        MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                        if (succ) dlg.Close();
                    }
                    else
                    {
                        c!.HoTen = txtName.Text.Trim();
                        c.Sdt = txtPhone.Text.Trim();
                        c.Email = string.IsNullOrWhiteSpace(txtEmail.Text) ? null : txtEmail.Text.Trim();
                        c.DiaChi = string.IsNullOrWhiteSpace(txtAddress.Text) ? null : txtAddress.Text.Trim();
                        c.GhiChu = string.IsNullOrWhiteSpace(txtNote.Text) ? null : txtNote.Text.Trim();

                        var (succ, msg) = await customerService.UpdateCustomerAsync(c);
                        MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                        if (succ) dlg.Close();
                    }
                    await LoadDataAsync();
                }
                finally
                {
                    btnSave.Enabled = true;
                    btnSave.Text = "LƯU KHÁCH HÀNG";
                }
            };

            dlg.Controls.AddRange(new Control[]
            {
                lblName, txtName, lblPhone, txtPhone, lblEmail, txtEmail,
                lblAddress, txtAddress, lblNote, txtNote, btnSave, btnCancel
            });
            dlg.ShowDialog(this);
        }

        private async Task DoDeleteCustomerAsync()
        {
            var cust = await GetSelectedCustomerAsync();
            if (cust == null) return;

            var confirm = MessageBox.Show($"Bạn có chắc chắn muốn xóa khách hàng '{cust.HoTen}'?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            using var context = new ComputerStoreContext();
            var customerService = new CustomerService(context);
            var (succ, msg) = await customerService.DeleteCustomerAsync(cust.MaKh);
            MessageBox.Show(msg, "Kết quả", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            if (succ) await LoadDataAsync();
        }

        private async Task ShowPurchaseHistoryAsync()
        {
            var cust = await GetSelectedCustomerAsync();
            if (cust == null) return;

            using var context = new ComputerStoreContext();
            var customerService = new CustomerService(context);
            var orders = await customerService.GetCustomerOrdersAsync(cust.MaKh);

            var dlg = new Form
            {
                Text = $"Lịch sử mua hàng - Khách hàng: {cust.HoTen} ({cust.Sdt})",
                Size = new Size(760, 470),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var dgv = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.WhiteSmoke,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                DataSource = orders.Select(d => new
                {
                    d.MaDh,
                    Mã_Đơn = "#DH" + d.MaDh.ToString("D5"),
                    Ngày_Đặt = d.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                    Nhân_Viên = d.NguoiDung?.HoTen ?? "-",
                    Tổng_Tiền = d.TongTien.ToString("N0") + " đ",
                    Trạng_Thái = AdminDialogs.FormatOrderStatus(d.TrangThai),
                    Phương_Thức = AdminDialogs.FormatPaymentMethod(d.PhuongThucThanhToan)
                }).ToList()
            };

            var pnlBottom = new Panel { Dock = DockStyle.Bottom, Height = 50, Padding = new Padding(10) };
            var lblHint = new Label
            {
                Text = orders.Any() ? "Chọn một đơn hàng và nhấn 'Xem chi tiết đơn' (hoặc nhấp đúp) để xem sản phẩm & thanh toán." : "Khách hàng chưa có đơn hàng nào.",
                Location = new Point(12, 16),
                AutoSize = true,
                ForeColor = Color.DimGray
            };
            var btnOrderDetail = new Button
            {
                Text = "Xem chi tiết đơn",
                Location = new Point(590, 9),
                Size = new Size(140, 32),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Enabled = orders.Any()
            };

            void OpenSelectedOrder()
            {
                if (dgv.SelectedRows.Count == 0) return;
                int maDh = (int)dgv.SelectedRows[0].Cells["MaDh"].Value;
                var ord = orders.FirstOrDefault(o => o.MaDh == maDh);
                if (ord != null) AdminDialogs.ShowOrderDetailDialog(dlg, ord);
            }

            btnOrderDetail.Click += (s, e) => OpenSelectedOrder();
            dgv.DoubleClick += (s, e) => OpenSelectedOrder();

            pnlBottom.Controls.AddRange(new Control[] { lblHint, btnOrderDetail });
            dlg.Controls.Add(dgv);
            dlg.Controls.Add(pnlBottom);
            dlg.ShowDialog(this);
        }
    }
}
