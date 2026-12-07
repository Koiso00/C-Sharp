using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using System.Drawing;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    public class UcOrders : UserControl
    {
        private readonly int _currentAdminId;
        private DateTimePicker dtpFrom = null!;
        private DateTimePicker dtpTo = null!;
        private ComboBox cbStatus = null!;
        private ComboBox cbStaff = null!;
        private DataGridView dgvOrders = null!;
        private bool _isLoading = false;

        public UcOrders(int currentAdminId)
        {
            _currentAdminId = currentAdminId;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(15);

            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 85 };

            var lblFrom = new Label { Text = "Từ:", Location = new Point(0, 14), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            dtpFrom = new DateTimePicker
            {
                Location = new Point(32, 10),
                Size = new Size(125, 28),
                Format = DateTimePickerFormat.Short,
                Value = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1)
            };

            var lblTo = new Label { Text = "Đến:", Location = new Point(165, 14), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            dtpTo = new DateTimePicker
            {
                Location = new Point(200, 10),
                Size = new Size(125, 28),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Now
            };

            var lblStatus = new Label { Text = "Trạng thái:", Location = new Point(335, 14), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            cbStatus = new ComboBox
            {
                Location = new Point(410, 10),
                Size = new Size(150, 28),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cbStatus.Items.Add(new { Value = "", Text = "-- Tất cả --" });
            cbStatus.Items.Add(new { Value = "ChoThanhToan", Text = "Chờ thanh toán" });
            cbStatus.Items.Add(new { Value = "HoanTat", Text = "Hoàn tất" });
            cbStatus.Items.Add(new { Value = "DaHuy", Text = "Đã hủy" });
            cbStatus.DisplayMember = "Text";
            cbStatus.ValueMember = "Value";
            cbStatus.SelectedIndex = 0;

            var lblStaff = new Label { Text = "Khách hàng:", Location = new Point(570, 14), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            cbStaff = new ComboBox
            {
                Location = new Point(645, 10),
                Size = new Size(180, 28),
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            var btnFilter = new Button
            {
                Text = "Lọc",
                Location = new Point(0, 46),
                Size = new Size(80, 30),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnFilter.Click += async (s, e) => await LoadDataAsync();

            var btnReset = new Button
            {
                Text = "Đặt lại",
                Location = new Point(90, 46),
                Size = new Size(80, 30),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnReset.Click += async (s, e) =>
            {
                _isLoading = true;
                dtpFrom.Value = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
                dtpTo.Value = DateTime.Now;
                cbStatus.SelectedIndex = 0;
                if (cbStaff.Items.Count > 0) cbStaff.SelectedIndex = 0;
                _isLoading = false;
                await LoadDataAsync();
            };

            var btnDetail = new Button
            {
                Text = "Xem chi tiết",
                Location = new Point(185, 46),
                Size = new Size(115, 30),
                BackColor = Color.FromArgb(13, 202, 240),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnDetail.Click += async (s, e) => await ShowDetailAsync();

            var btnPrint = new Button
            {
                Text = "In hóa đơn",
                Location = new Point(310, 46),
                Size = new Size(105, 30),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnPrint.Click += async (s, e) => await PrintInvoiceAsync();

            var btnCancel = new Button
            {
                Text = "Hủy đơn chờ",
                Location = new Point(425, 46),
                Size = new Size(115, 30),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnCancel.Click += async (s, e) => await CancelSelectedOrderAsync();

            var btnApprove = new Button { Text = "Xác nhận đã thu", Location = new Point(550, 46), Size = new Size(135, 30) };
            btnApprove.Click += async (s, e) => await ProcessSelectedAsync(false);
            var btnPending = new Button { Text = "Chờ đối soát", Location = new Point(690, 46), Size = new Size(115, 30) };
            btnPending.Click += async (s, e) => await ProcessSelectedAsync(true);

            pnlTop.Controls.AddRange(new Control[]
            {
                lblFrom, dtpFrom, lblTo, dtpTo, lblStatus, cbStatus, lblStaff, cbStaff,
                btnFilter, btnReset, btnDetail, btnPrint, btnCancel, btnApprove, btnPending
            });

            dgvOrders = new DataGridView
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
            dgvOrders.DoubleClick += async (s, e) => await ShowDetailAsync();

            this.Controls.Add(dgvOrders);
            this.Controls.Add(pnlTop);

            this.Load += async (s, e) =>
            {
                _isLoading = true;
                await LoadStaffFilterAsync();
                _isLoading = false;
                await LoadDataAsync();
            };
        }

        private async Task LoadStaffFilterAsync()
        {
            using var context = new ComputerStoreContext();
            var staffList = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(context.NguoiDungs.Where(u => u.VaiTro == "KhachHang"));

            cbStaff.Items.Clear();
            cbStaff.Items.Add(new { Id = 0, Name = "-- Tất cả khách hàng --" });
            foreach (var u in staffList)
            {
                cbStaff.Items.Add(new { Id = u.MaNd, Name = u.HoTen });
            }
            cbStaff.DisplayMember = "Name";
            cbStaff.ValueMember = "Id";
            cbStaff.SelectedIndex = 0;
        }

        public async Task LoadDataAsync()
        {
            if (_isLoading) return;

            var from = dtpFrom.Value.Date;
            var to = dtpTo.Value.Date.AddDays(1).AddSeconds(-1);
            if (!ReportService.IsValidDateRange(from, to))
            {
                MessageBox.Show("Khoảng thời gian không hợp lệ (Từ ngày phải nhỏ hơn hoặc bằng Đến ngày).", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string? status = null;
                if (cbStatus.SelectedItem != null)
                {
                    dynamic st = cbStatus.SelectedItem;
                    if (!string.IsNullOrEmpty(st.Value)) status = st.Value;
                }

                int? staffId = null;
                if (cbStaff.SelectedItem != null)
                {
                    dynamic stf = cbStaff.SelectedItem;
                    if (stf.Id > 0) staffId = stf.Id;
                }

                using var context = new ComputerStoreContext();
                var orderService = new OrderService(context, new VoucherService(context));
                var orders = await orderService.GetOrdersAsync(staffId, status, from, to, _currentAdminId, "Admin");

                dgvOrders.DataSource = orders.Select(o => new
                {
                    o.MaDh,
                    Mã_Đơn = "#DH" + o.MaDh.ToString("D5"),
                    Thời_Gian = o.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                    Khách_Hàng = o.KhachHang?.HoTen ?? "Khách lẻ",
                    Người_Nhận = o.TenNguoiNhan,
                    Điện_Thoại = o.SdtNguoiNhan,
                    Địa_Chỉ = o.DiaChiGiaoHang,
                    Tiền_Hàng = o.TongTienHang.ToString("N0") + " đ",
                    Giảm_Giá = o.TienGiamGia.ToString("N0") + " đ",
                    Tổng_Tiền = o.TongTien.ToString("N0") + " đ",
                    Phương_Thức = AdminDialogs.FormatPaymentMethod(o.PhuongThucThanhToan),
                    Trạng_Thái = AdminDialogs.FormatOrderStatus(o.TrangThai)
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh sách đơn hàng: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task ProcessSelectedAsync(bool pending)
        {
            var order = await GetSelectedOrderAsync();
            if (order == null) return;
            if (pending && order.PhuongThucThanhToan != "ChuyenKhoan") { MessageBox.Show("Chỉ chuyển khoản được ghi chờ đối soát."); return; }
            if (MessageBox.Show(pending ? "Ghi nhận chờ đối soát?" : "Xác nhận đã thu tiền và hoàn tất đơn?", "Xác nhận", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            using var context = new ComputerStoreContext();
            var service = new OrderService(context, new VoucherService(context));
            var result = await service.ProcessPaymentAsync(order.MaDh, order.PhuongThucThanhToan, order.TongTien, markForReconciliation: pending, adminId: _currentAdminId);
            MessageBox.Show(result.Message);
            await LoadDataAsync();
        }

        private async Task<DonHang?> GetSelectedOrderAsync()
        {
            if (dgvOrders.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một đơn hàng.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

            int orderId = (int)dgvOrders.SelectedRows[0].Cells["MaDh"].Value;
            using var context = new ComputerStoreContext();
            var orderService = new OrderService(context, new VoucherService(context));
            var order = await orderService.GetOrderByIdAsync(orderId, _currentAdminId, "Admin");
            if (order == null)
            {
                MessageBox.Show("Đơn hàng không còn tồn tại.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                await LoadDataAsync();
            }
            return order;
        }

        private async Task ShowDetailAsync()
        {
            var order = await GetSelectedOrderAsync();
            if (order != null)
            {
                AdminDialogs.ShowOrderDetailDialog(this, order);
            }
        }

        private async Task PrintInvoiceAsync()
        {
            var order = await GetSelectedOrderAsync();
            if (order != null)
            {
                AdminDialogs.ShowInvoicePreview(this, order);
            }
        }

        private async Task CancelSelectedOrderAsync()
        {
            var order = await GetSelectedOrderAsync();
            if (order == null) return;

            if (order.TrangThai != "ChoThanhToan")
            {
                MessageBox.Show($"Không thể hủy đơn đã ở trạng thái '{AdminDialogs.FormatOrderStatus(order.TrangThai)}'.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                $"Bạn có chắc chắn muốn hủy đơn hàng #DH{order.MaDh:D5}?\n(Đơn chờ thanh toán chưa trừ tồn kho)",
                "Xác nhận hủy đơn",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            using var context = new ComputerStoreContext();
            var orderService = new OrderService(context, new VoucherService(context));
            var (succ, msg) = await orderService.CancelOrderAsync(order.MaDh, _currentAdminId, "Admin");
            MessageBox.Show(msg, "Kết quả", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            await LoadDataAsync();
        }
    }
}
