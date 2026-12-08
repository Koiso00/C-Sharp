using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using Microsoft.EntityFrameworkCore;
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
        private ComboBox cbCreator = null!;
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
                Location = new Point(30, 10),
                Size = new Size(110, 28),
                Format = DateTimePickerFormat.Short,
                Value = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1)
            };

            var lblTo = new Label { Text = "Đến:", Location = new Point(148, 14), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            dtpTo = new DateTimePicker
            {
                Location = new Point(182, 10),
                Size = new Size(110, 28),
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Now
            };

            var lblStatus = new Label { Text = "Trạng thái:", Location = new Point(302, 14), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            cbStatus = new ComboBox
            {
                Location = new Point(372, 10),
                Size = new Size(135, 28),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cbStatus.Items.Add(new { Value = "", Text = "-- Tất cả --" });
            cbStatus.Items.Add(new { Value = "ChoThanhToan", Text = "Chờ thanh toán" });
            cbStatus.Items.Add(new { Value = "HoanTat", Text = "Hoàn tất" });
            cbStatus.Items.Add(new { Value = "DaHuy", Text = "Đã hủy" });
            cbStatus.DisplayMember = "Text";
            cbStatus.ValueMember = "Value";
            cbStatus.SelectedIndex = 0;

            var lblCreator = new Label { Text = "Người đặt:", Location = new Point(517, 14), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            cbCreator = new ComboBox
            {
                Location = new Point(592, 10),
                Size = new Size(185, 28),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cbCreator.Items.Add(new { Id = 0, Text = "-- Tất cả --" });
            cbCreator.DisplayMember = "Text";
            cbCreator.ValueMember = "Id";
            cbCreator.SelectedIndex = 0;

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
                if (cbCreator.Items.Count > 0) cbCreator.SelectedIndex = 0;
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

            var btnApprove = new Button
            {
                Text = "Duyệt / Thu tiền",
                Location = new Point(550, 46),
                Size = new Size(135, 30),
                BackColor = Color.FromArgb(255, 193, 7),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnApprove.Click += async (s, e) => await ApproveSelectedOrderAsync();

            pnlTop.Controls.AddRange(new Control[]
            {
                lblFrom, dtpFrom, lblTo, dtpTo, lblStatus, cbStatus, lblCreator, cbCreator,
                btnFilter, btnReset, btnDetail, btnPrint, btnCancel, btnApprove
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
                await LoadCreatorsAsync();
                _isLoading = false;
                await LoadDataAsync();
            };
        }

        private async Task LoadCreatorsAsync()
        {
            try
            {
                using var context = new ComputerStoreContext();
                var users = await context.NguoiDungs
                    .OrderBy(u => u.HoTen)
                    .Select(u => new { u.MaNd, u.HoTen, u.VaiTro })
                    .ToListAsync();

                cbCreator.Items.Clear();
                cbCreator.Items.Add(new { Id = 0, Text = "-- Tất cả --" });
                foreach (var u in users)
                {
                    cbCreator.Items.Add(new { Id = u.MaNd, Text = $"{u.HoTen} ({u.VaiTro})" });
                }
                cbCreator.DisplayMember = "Text";
                cbCreator.ValueMember = "Id";
                cbCreator.SelectedIndex = 0;
            }
            catch
            {
                // Giữ tùy chọn mặc định nếu không tải được danh sách người đặt
            }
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

                int? creatorId = null;
                if (cbCreator.SelectedItem != null)
                {
                    dynamic cr = cbCreator.SelectedItem;
                    if (cr.Id > 0) creatorId = cr.Id;
                }

                using var context = new ComputerStoreContext();
                var orderService = new OrderService(context, new VoucherService(context));
                var orders = await orderService.GetOrdersAsync(creatorId, status, from, to, _currentAdminId, "Admin");

                dgvOrders.DataSource = orders.Select(o => new
                {
                    o.MaDh,
                    Mã_Đơn = "#DH" + o.MaDh.ToString("D5"),
                    Thời_Gian = o.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                    Khách_Hàng = o.KhachHang?.HoTen ?? "Khách lẻ",
                    Người_Đặt = o.NguoiDung?.HoTen ?? "-",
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

        public async Task ApproveSelectedOrderAsync()
        {
            var order = await GetSelectedOrderAsync();
            if (order == null) return;

            if (order.TrangThai != "ChoThanhToan")
            {
                MessageBox.Show($"Đơn hàng đang ở trạng thái '{AdminDialogs.FormatOrderStatus(order.TrangThai)}', không thể duyệt thanh toán.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var dlg = new Form
            {
                Text = $"Duyệt & Thu tiền đơn hàng #DH{order.MaDh:D5}",
                Size = new Size(450, 345),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.White
            };

            var lblTotal = new Label
            {
                Text = $"Tổng phải thu: {order.TongTien:N0} đ",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 53, 69),
                Location = new Point(20, 18),
                AutoSize = true
            };

            var lblMethod = new Label { Text = "Phương thức thanh toán:", Location = new Point(20, 55), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var cbMethod = new ComboBox
            {
                Location = new Point(20, 77),
                Size = new Size(390, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            cbMethod.Items.Add(new { Value = "TienMat", Text = "Tiền mặt / COD" });
            cbMethod.Items.Add(new { Value = "ChuyenKhoan", Text = "Chuyển khoản ngân hàng" });
            cbMethod.Items.Add(new { Value = "The", Text = "Thẻ thanh toán (POS)" });
            cbMethod.DisplayMember = "Text";
            cbMethod.ValueMember = "Value";
            cbMethod.SelectedIndex = order.PhuongThucThanhToan == "ChuyenKhoan" ? 1 : order.PhuongThucThanhToan == "The" ? 2 : 0;

            var lblAmount = new Label { Text = "Số tiền thực thu (VNĐ):", Location = new Point(20, 115), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtAmount = new TextBox
            {
                Location = new Point(20, 137),
                Size = new Size(190, 28),
                Font = new Font("Segoe UI", 9.5f),
                Text = order.TongTien.ToString("0")
            };

            var lblTrace = new Label { Text = "Mã giao dịch / Tham chiếu:", Location = new Point(225, 115), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtTrace = new TextBox
            {
                Location = new Point(225, 137),
                Size = new Size(185, 28),
                Font = new Font("Segoe UI", 9.5f)
            };

            var chkPending = new CheckBox
            {
                Text = "Ghi nhận Chờ đối soát (chưa trừ kho – Chuyển khoản / Thẻ)",
                Location = new Point(20, 180),
                AutoSize = true,
                Font = new Font("Segoe UI", 9)
            };

            void SyncPendingToggle()
            {
                bool allowPending = cbMethod.SelectedIndex == 1 || cbMethod.SelectedIndex == 2;
                chkPending.Enabled = allowPending;
                if (!allowPending) chkPending.Checked = false;
            }
            cbMethod.SelectedIndexChanged += (s, e) => SyncPendingToggle();
            SyncPendingToggle();

            var btnOk = new Button
            {
                Text = "XÁC NHẬN DUYỆT",
                Location = new Point(20, 225),
                Size = new Size(185, 38),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.OK
            };
            var btnClose = new Button
            {
                Text = "Hủy",
                Location = new Point(220, 225),
                Size = new Size(100, 38),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                Cursor = Cursors.Hand,
                DialogResult = DialogResult.Cancel
            };

            dlg.Controls.AddRange(new Control[] { lblTotal, lblMethod, cbMethod, lblAmount, txtAmount, lblTrace, txtTrace, chkPending, btnOk, btnClose });
            dlg.AcceptButton = btnOk;
            dlg.CancelButton = btnClose;

            if (dlg.ShowDialog(this) != DialogResult.OK) return;

            if (!decimal.TryParse(txtAmount.Text.Trim().Replace(",", "").Replace(".", ""), out decimal receivedAmount) || receivedAmount < 0)
            {
                MessageBox.Show("Số tiền thực thu không hợp lệ.", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            dynamic selectedItem = cbMethod.SelectedItem!;
            string method = selectedItem.Value;

            using var context = new ComputerStoreContext();
            var service = new OrderService(context, new VoucherService(context));
            var result = await service.ProcessPaymentAsync(
                order.MaDh,
                method,
                receivedAmount,
                txtTrace.Text,
                markForReconciliation: chkPending.Checked,
                adminId: _currentAdminId);

            MessageBox.Show(result.Message, "Kết quả thanh toán", MessageBoxButtons.OK, result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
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
