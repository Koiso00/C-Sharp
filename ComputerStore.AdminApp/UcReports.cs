using ComputerStore.Data;
using ComputerStore.Services;
using System.Drawing;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    public class UcReports : UserControl
    {
        private DateTimePicker dtpFrom = null!;
        private DateTimePicker dtpTo = null!;
        private ComboBox cbReportType = null!;
        private Label lblGrouping = null!;
        private ComboBox cbGrouping = null!;
        private Label lblPayMethod = null!;
        private ComboBox cbPayMethod = null!;
        private Label lblPayStatus = null!;
        private ComboBox cbPayStatus = null!;
        private Button btnViewOrder = null!;
        private Button btnView = null!;
        private DataGridView dgvReport = null!;
        private Panel pnlChart = null!;
        private Label lblSummary = null!;

        private string _chartTitle = "Biểu đồ thống kê";
        private List<(string Label, double Value, Color BarColor)> _chartBars = new();

        public UcReports()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(15);

            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 92 };

            var lblType = new Label { Text = "Loại báo cáo:", Location = new Point(0, 14), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            cbReportType = new ComboBox
            {
                Location = new Point(95, 10),
                Size = new Size(215, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            cbReportType.Items.AddRange(new object[]
            {
                "Báo cáo Doanh thu",
                "Báo cáo Nhập - Bán - Tồn",
                "Top sản phẩm bán chạy",
                "Đối soát thanh toán"
            });
            cbReportType.SelectedIndex = 0;
            cbReportType.SelectedIndexChanged += (s, e) => UpdateFilterVisibility();

            var now = DateTime.Now;
            var lblFrom = new Label { Text = "Từ:", Location = new Point(320, 14), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            dtpFrom = new DateTimePicker
            {
                Location = new Point(350, 10),
                Size = new Size(135, 28),
                Format = DateTimePickerFormat.Short,
                Font = new Font("Segoe UI", 9.5f),
                Value = new DateTime(now.Year, now.Month, 1)
            };

            var lblTo = new Label { Text = "Đến:", Location = new Point(495, 14), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            dtpTo = new DateTimePicker
            {
                Location = new Point(532, 10),
                Size = new Size(135, 28),
                Format = DateTimePickerFormat.Short,
                Font = new Font("Segoe UI", 9.5f),
                Value = now
            };

            btnView = new Button
            {
                Text = "Xem Báo Cáo",
                Location = new Point(680, 9),
                Size = new Size(130, 30),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnView.Click += async (s, e) => await LoadReportAsync(showEmptyAlert: true);

            // Hàng 2: Bộ lọc theo ngữ cảnh báo cáo
            lblGrouping = new Label { Text = "Tổng hợp theo:", Location = new Point(0, 52), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            cbGrouping = new ComboBox
            {
                Location = new Point(105, 48),
                Size = new Size(140, 28),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cbGrouping.Items.AddRange(new object[] { "Theo Ngày", "Theo Tháng", "Theo Năm" });
            cbGrouping.SelectedIndex = 0;

            lblPayMethod = new Label { Text = "Phương thức:", Location = new Point(0, 52), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            cbPayMethod = new ComboBox { Location = new Point(95, 48), Size = new Size(150, 28), DropDownStyle = ComboBoxStyle.DropDownList };
            cbPayMethod.Items.Add(new { Value = "", Text = "-- Tất cả --" });
            cbPayMethod.Items.Add(new { Value = "TienMat", Text = "Tiền mặt" });
            cbPayMethod.Items.Add(new { Value = "COD", Text = "COD" });
            cbPayMethod.Items.Add(new { Value = "ChuyenKhoan", Text = "Chuyển khoản" });
            cbPayMethod.Items.Add(new { Value = "The", Text = "Thẻ POS" });
            cbPayMethod.DisplayMember = "Text";
            cbPayMethod.ValueMember = "Value";
            cbPayMethod.SelectedIndex = 0;

            lblPayStatus = new Label { Text = "Trạng thái TT:", Location = new Point(260, 52), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            cbPayStatus = new ComboBox { Location = new Point(358, 48), Size = new Size(155, 28), DropDownStyle = ComboBoxStyle.DropDownList };
            cbPayStatus.Items.Add(new { Value = "", Text = "-- Tất cả --" });
            cbPayStatus.Items.Add(new { Value = "ThanhCong", Text = "Thành công" });
            cbPayStatus.Items.Add(new { Value = "ChoDoiSoat", Text = "Chờ đối soát" });
            cbPayStatus.Items.Add(new { Value = "DaHuy", Text = "Đã hủy" });
            cbPayStatus.Items.Add(new { Value = "DaDoiSoat", Text = "Đã đối soát" });
            cbPayStatus.Items.Add(new { Value = "ThatBai", Text = "Thất bại" });
            cbPayStatus.DisplayMember = "Text";
            cbPayStatus.ValueMember = "Value";
            cbPayStatus.SelectedIndex = 0;

            btnViewOrder = new Button
            {
                Text = "Xem đơn liên quan",
                Location = new Point(525, 47),
                Size = new Size(150, 30),
                BackColor = Color.FromArgb(13, 202, 240),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnViewOrder.Click += async (s, e) => await OpenSelectedPaymentOrderAsync();

            pnlTop.Controls.AddRange(new Control[]
            {
                lblType, cbReportType, lblFrom, dtpFrom, lblTo, dtpTo, btnView,
                lblGrouping, cbGrouping, lblPayMethod, cbPayMethod, lblPayStatus, cbPayStatus, btnViewOrder
            });

            lblSummary = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 36,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(13, 110, 253),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Tổng cộng: 0 đ"
            };

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 300
            };

            dgvReport = new DataGridView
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
            dgvReport.DataBindingComplete += (s, e) =>
            {
                if (!dgvReport.Columns.Contains("Cảnh_Báo")) return;
                foreach (DataGridViewRow row in dgvReport.Rows)
                {
                    if (row.Cells["Cảnh_Báo"].Value?.ToString() == "SẮP HẾT HÀNG")
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(153, 27, 27);
                    }
                }
            };

            pnlChart = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(248, 250, 252),
                BorderStyle = BorderStyle.FixedSingle
            };
            pnlChart.Paint += PnlChart_Paint;
            pnlChart.Resize += (s, e) => pnlChart.Invalidate();

            split.Panel1.Controls.Add(dgvReport);
            split.Panel2.Controls.Add(pnlChart);

            this.Controls.Add(split);
            this.Controls.Add(lblSummary);
            this.Controls.Add(pnlTop);

            UpdateFilterVisibility();
            this.Load += async (s, e) => await LoadReportAsync(showEmptyAlert: false);
        }

        private void UpdateFilterVisibility()
        {
            int type = cbReportType.SelectedIndex;
            bool isRevenue = type == 0;
            bool isReconciliation = type == 3;

            lblGrouping.Visible = isRevenue;
            cbGrouping.Visible = isRevenue;

            lblPayMethod.Visible = isReconciliation;
            cbPayMethod.Visible = isReconciliation;
            lblPayStatus.Visible = isReconciliation;
            cbPayStatus.Visible = isReconciliation;
            btnViewOrder.Visible = isReconciliation;
        }

        private async Task LoadReportAsync(bool showEmptyAlert = true)
        {
            var from = dtpFrom.Value.Date;
            var to = dtpTo.Value.Date.AddDays(1).AddSeconds(-1);
            if (!ReportService.IsValidDateRange(from, to))
            {
                MessageBox.Show("Khoảng thời gian không hợp lệ: Từ ngày không được lớn hơn Đến ngày.", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int type = cbReportType.SelectedIndex;
                using var context = new ComputerStoreContext();
                var reportService = new ReportService(context);

                if (type == 0) // Báo cáo Doanh thu
                {
                    var grouping = cbGrouping.SelectedIndex switch
                    {
                        1 => RevenueGrouping.Month,
                        2 => RevenueGrouping.Year,
                        _ => RevenueGrouping.Day
                    };

                    var list = await reportService.GetRevenueReportAsync(from, to, grouping);
                    if (!list.Any())
                    {
                        ShowEmptyReport("Biểu đồ Doanh thu (VNĐ)", showEmptyAlert);
                        return;
                    }

                    dgvReport.DataSource = list.Select(r => new
                    {
                        Kỳ_Thống_Kê = r.PeriodLabel,
                        Số_Đơn_Hoàn_Tất = r.OrderCount,
                        Doanh_Thu = r.TotalRevenue.ToString("N0") + " đ"
                    }).ToList();

                    decimal total = list.Sum(r => r.TotalRevenue);
                    lblSummary.Text = $"Kỳ {from:dd/MM/yyyy} - {to:dd/MM/yyyy} | Tổng Doanh Thu: {total:N0} VNĐ ({list.Sum(x => x.OrderCount)} đơn hoàn tất)";

                    _chartTitle = $"Biểu đồ Doanh thu ({cbGrouping.SelectedItem})";
                    _chartBars = list.TakeLast(15).Select(r => (r.PeriodLabel, (double)r.TotalRevenue, Color.FromArgb(37, 99, 235))).ToList();
                    pnlChart.Invalidate();
                }
                else if (type == 1) // Nhập - Bán - Tồn
                {
                    var list = await reportService.GetStockMovementReportAsync(from, to);
                    if (!list.Any())
                    {
                        ShowEmptyReport("Biểu đồ Tồn kho sản phẩm", showEmptyAlert);
                        return;
                    }

                    dgvReport.DataSource = list.Select(r => new
                    {
                        Mã_SP = "#SP" + r.ProductId.ToString("D4"),
                        Tên_Máy_Tính = r.ProductName,
                        Loại = r.CategoryName,
                        Lượng_Nhập = r.ImportedQuantity,
                        Lượng_Bán = r.SoldQuantity,
                        Tồn_Hiện_Tại = r.CurrentStock,
                        Ngưỡng_Cảnh_Báo = r.WarningThreshold,
                        Cảnh_Báo = r.IsLowStock ? "SẮP HẾT HÀNG" : "Đủ"
                    }).ToList();

                    lblSummary.Text = $"Kỳ {from:dd/MM/yyyy} - {to:dd/MM/yyyy} | Theo dõi: {list.Count} SP ({list.Count(x => x.IsLowStock)} SP chạm ngưỡng cảnh báo)";

                    _chartTitle = "Biểu đồ Tồn kho thực tế theo sản phẩm (Đỏ: chạm ngưỡng)";
                    _chartBars = list.Take(12).Select(r => (
                        r.ProductName.Length > 14 ? r.ProductName[..12] + ".." : r.ProductName,
                        (double)r.CurrentStock,
                        r.IsLowStock ? Color.FromArgb(220, 53, 69) : Color.FromArgb(25, 135, 84)
                    )).ToList();
                    pnlChart.Invalidate();
                }
                else if (type == 2) // Top sản phẩm bán chạy
                {
                    var list = await reportService.GetTopSellingProductsAsync(from, to);
                    if (!list.Any())
                    {
                        ShowEmptyReport("Biểu đồ Top sản phẩm bán chạy", showEmptyAlert);
                        return;
                    }

                    dgvReport.DataSource = list.Select((r, idx) => new
                    {
                        Hạng = idx + 1,
                        Mã_SP = "#SP" + r.ProductId.ToString("D4"),
                        Tên_Sản_Phẩm = r.ProductName,
                        Số_Lượng_Bán = r.QuantitySold,
                        Tổng_Doanh_Thu = r.Revenue.ToString("N0") + " đ"
                    }).ToList();

                    lblSummary.Text = $"Kỳ {from:dd/MM/yyyy} - {to:dd/MM/yyyy} | Top {list.Count} sản phẩm bán chạy nhất";

                    _chartTitle = "Biểu đồ Số lượng bán Top sản phẩm";
                    _chartBars = list.Select(r => (
                        r.ProductName.Length > 14 ? r.ProductName[..12] + ".." : r.ProductName,
                        (double)r.QuantitySold,
                        Color.FromArgb(245, 158, 11)
                    )).ToList();
                    pnlChart.Invalidate();
                }
                else // Đối soát thanh toán
                {
                    string? method = null;
                    if (cbPayMethod.SelectedItem != null)
                    {
                        dynamic m = cbPayMethod.SelectedItem;
                        if (!string.IsNullOrEmpty(m.Value)) method = m.Value;
                    }

                    string? status = null;
                    if (cbPayStatus.SelectedItem != null)
                    {
                        dynamic st = cbPayStatus.SelectedItem;
                        if (!string.IsNullOrEmpty(st.Value)) status = st.Value;
                    }

                    var report = await reportService.GetPaymentReconciliationAsync(from, to, method, status);
                    if (!report.Payments.Any())
                    {
                        ShowEmptyReport("Biểu đồ Đối soát thanh toán theo phương thức", showEmptyAlert);
                        lblSummary.Text = $"Tổng Tiền Mặt: 0đ | Chuyển Khoản: 0đ | Thẻ POS: 0đ | Tổng Thu: 0 VNĐ";
                        return;
                    }

                    dgvReport.DataSource = report.Payments.Select(p => new
                    {
                        Mã_TT = p.MaTt,
                        p.MaDh,
                        Mã_Đơn = "#DH" + p.MaDh.ToString("D5"),
                        Thời_Điểm = p.ThoiDiemThanhToan.ToString("dd/MM/yyyy HH:mm"),
                        Phương_Thức = AdminDialogs.FormatPaymentMethod(p.PhuongThuc),
                        Số_Tiền = p.SoTien.ToString("N0") + " đ",
                        Trạng_Thái = AdminDialogs.FormatPaymentStatus(p.TrangThai),
                        Mã_Đối_Soát = p.MaGiaoDich ?? "-"
                    }).ToList();

                    lblSummary.Text = $"Tiền mặt/COD: {report.TotalCash:N0}đ | CK: {report.TotalBankTransfer:N0}đ | Thẻ: {report.TotalCard:N0}đ => Tổng Thành Công: {report.GrandTotal:N0}đ (Chờ đối soát: {report.PendingReconciliationCount} GD)";

                    _chartTitle = "Tổng thu thành công theo phương thức thanh toán";
                    _chartBars = new List<(string, double, Color)>
                    {
                        ("Tiền mặt/COD", (double)report.TotalCash, Color.FromArgb(25, 135, 84)),
                        ("Chuyển khoản", (double)report.TotalBankTransfer, Color.FromArgb(13, 110, 253)),
                        ("Thẻ POS", (double)report.TotalCard, Color.FromArgb(111, 66, 193))
                    };
                    pnlChart.Invalidate();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải báo cáo: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ShowEmptyReport(string chartTitle, bool showAlert)
        {
            dgvReport.DataSource = null;
            _chartTitle = chartTitle;
            _chartBars.Clear();
            pnlChart.Invalidate();
            lblSummary.Text = "Không có dữ liệu thống kê trong khoảng thời gian này.";
            if (showAlert)
            {
                MessageBox.Show("Không có dữ liệu thống kê trong khoảng thời gian này.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private async Task OpenSelectedPaymentOrderAsync()
        {
            if (dgvReport.SelectedRows.Count == 0 || !dgvReport.Columns.Contains("MaDh"))
            {
                MessageBox.Show("Vui lòng chọn một giao dịch thanh toán để xem đơn liên quan.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int maDh = (int)dgvReport.SelectedRows[0].Cells["MaDh"].Value;
            using var context = new ComputerStoreContext();
            var orderService = new OrderService(context, new VoucherService(context));
            var order = await orderService.GetOrderByIdAsync(maDh, currentUserRole: "Admin");
            if (order == null)
            {
                MessageBox.Show("Không tìm thấy đơn hàng liên quan.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            AdminDialogs.ShowOrderDetailDialog(this, order);
        }

        private void PnlChart_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            using var titleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            using var labelFont = new Font("Segoe UI", 8);
            g.DrawString(_chartTitle, titleFont, Brushes.Black, 12, 8);

            if (_chartBars.Count == 0)
            {
                g.DrawString("Không có dữ liệu để vẽ biểu đồ.", labelFont, Brushes.Gray, 12, 36);
                return;
            }

            int left = 45;
            int top = 36;
            int right = pnlChart.ClientSize.Width - 20;
            int bottom = pnlChart.ClientSize.Height - 34;
            int plotWidth = Math.Max(100, right - left);
            int plotHeight = Math.Max(60, bottom - top);

            using var axisPen = new Pen(Color.Gray, 1);
            g.DrawLine(axisPen, left, top, left, bottom);
            g.DrawLine(axisPen, left, bottom, right, bottom);

            double maxVal = _chartBars.Max(b => b.Value);
            if (maxVal <= 0) maxVal = 1;

            int count = _chartBars.Count;
            int slotWidth = Math.Max(20, plotWidth / count);
            int barWidth = Math.Max(12, Math.Min(48, slotWidth - 12));

            for (int i = 0; i < count; i++)
            {
                var item = _chartBars[i];
                int barHeight = (int)Math.Round((item.Value / maxVal) * (plotHeight - 18));
                int x = left + i * slotWidth + (slotWidth - barWidth) / 2;
                int y = bottom - barHeight;

                using var brush = new SolidBrush(item.BarColor);
                g.FillRectangle(brush, x, y, barWidth, Math.Max(1, barHeight));

                string valText = item.Value >= 1000 ? $"{item.Value:N0}" : item.Value.ToString("0");
                var valSize = g.MeasureString(valText, labelFont);
                g.DrawString(valText, labelFont, Brushes.Black, x + (barWidth - valSize.Width) / 2, Math.Max(top - 4, y - 16));

                var lblSize = g.MeasureString(item.Label, labelFont);
                g.DrawString(item.Label, labelFont, Brushes.DimGray, x + (barWidth - lblSize.Width) / 2, bottom + 4);
            }
        }
    }
}
