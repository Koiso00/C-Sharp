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
        private Button btnView = null!;
        private DataGridView dgvReport = null!;
        private Label lblSummary = null!;

        public UcReports()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(15);

            // Panel Top
            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 60 };

            var lblType = new Label 
            { 
                Text = "Loại báo cáo:", 
                Location = new Point(0, 18), 
                AutoSize = true, 
                Font = new Font("Segoe UI", 9, FontStyle.Bold) 
            };

            cbReportType = new ComboBox
            {
                Location = new Point(95, 14),
                Size = new Size(210, 30),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            cbReportType.Items.AddRange(new string[] { "Báo cáo Doanh thu", "Báo cáo Nhập - Bán - Tồn", "Top sản phẩm bán chạy", "Đối soát thanh toán" });
            cbReportType.SelectedIndex = 0;

            var lblFrom = new Label 
            { 
                Text = "Từ:", 
                Location = new Point(315, 18), 
                AutoSize = true, 
                Font = new Font("Segoe UI", 9, FontStyle.Bold) 
            };

            dtpFrom = new DateTimePicker 
            { 
                Location = new Point(345, 14), 
                Size = new Size(140, 30), 
                Format = DateTimePickerFormat.Short, 
                Font = new Font("Segoe UI", 9.5f),
                Value = DateTime.Now.AddDays(-30) 
            };

            var lblTo = new Label 
            { 
                Text = "Đến:", 
                Location = new Point(495, 18), 
                AutoSize = true, 
                Font = new Font("Segoe UI", 9, FontStyle.Bold) 
            };

            dtpTo = new DateTimePicker 
            { 
                Location = new Point(530, 14), 
                Size = new Size(140, 30), 
                Format = DateTimePickerFormat.Short, 
                Font = new Font("Segoe UI", 9.5f),
                Value = DateTime.Now 
            };

            btnView = new Button
            {
                Text = "Xem Báo Cáo",
                Location = new Point(685, 13),
                Size = new Size(130, 32),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnView.Click += async (s, e) => await LoadReportAsync();

            pnlTop.Controls.AddRange(new Control[] { lblType, cbReportType, lblFrom, dtpFrom, lblTo, dtpTo, btnView });

            lblSummary = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 35,
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.FromArgb(13, 110, 253),
                TextAlign = ContentAlignment.MiddleLeft,
                Text = "Tổng cộng: 0 đ"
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

            this.Controls.Add(dgvReport);
            this.Controls.Add(lblSummary);
            this.Controls.Add(pnlTop);

            this.Load += async (s, e) => await LoadReportAsync();
        }

        private async Task LoadReportAsync()
        {
            try
            {
                var from = dtpFrom.Value.Date;
                var to = dtpTo.Value.Date.AddDays(1).AddSeconds(-1);

                int type = cbReportType.SelectedIndex;

                using var context = new ComputerStoreContext();
                var reportService = new ReportService(context);

                if (type == 0) // Báo cáo Doanh thu
                {
                    var list = await reportService.GetRevenueReportAsync(from, to);
                    dgvReport.DataSource = list.Select(r => new
                    {
                        Ngày = r.Date.ToString("dd/MM/yyyy"),
                        Số_Đơn_Hoàn_Tất = r.OrderCount,
                        Doanh_Thu = r.TotalRevenue.ToString("N0") + " đ"
                    }).ToList();

                    decimal total = list.Sum(r => r.TotalRevenue);
                    lblSummary.Text = $"Tổng Doanh Thu Trong Kỳ: {total:N0} VNĐ ({list.Sum(x => x.OrderCount)} đơn hàng hoàn tất)";
                }
                else if (type == 1) // Nhập - Bán - Tồn
                {
                    var list = await reportService.GetStockMovementReportAsync(from, to);
                    dgvReport.DataSource = list.Select(r => new
                    {
                        Mã_SP = r.ProductId,
                        Tên_Máy_Tính = r.ProductName,
                        Loại = r.CategoryName,
                        Lượng_Nhập = r.ImportedQuantity,
                        Lượng_Bán = r.SoldQuantity,
                        Tồn_Hiện_Tại = r.CurrentStock,
                        Ngưỡng_Cảnh_Báo = r.WarningThreshold,
                        Cảnh_Báo = r.IsLowStock ? "SẮP HẾT HÀNG" : "Đủ"
                    }).ToList();

                    lblSummary.Text = $"Tổng số sản phẩm theo dõi: {list.Count} sản phẩm (Có {list.Count(x => x.IsLowStock)} sản phẩm chạm ngưỡng)";
                }
                else if (type == 2) // Top sản phẩm bán chạy
                {
                    var list = await reportService.GetTopSellingProductsAsync(from, to);
                    dgvReport.DataSource = list.Select((r, idx) => new
                    {
                        Hạng = idx + 1,
                        Mã_SP = r.ProductId,
                        Tên_Sản_Phẩm = r.ProductName,
                        Số_Lượng_Bán = r.QuantitySold,
                        Tổng_Doanh_Thu = r.Revenue.ToString("N0") + " đ"
                    }).ToList();

                    lblSummary.Text = $"Top {list.Count} sản phẩm máy tính bán chạy nhất trong kỳ";
                }
                else // Đối soát thanh toán
                {
                    var report = await reportService.GetPaymentReconciliationAsync(from, to);
                    dgvReport.DataSource = report.Payments.Select(p => new
                    {
                        Mã_TT = p.MaTt,
                        Mã_Đơn = "#DH" + p.MaDh.ToString("D5"),
                        Thời_Điểm = p.ThoiDiemThanhToan.ToString("dd/MM/yyyy HH:mm"),
                        Phương_Thức = p.PhuongThuc,
                        Số_Tiền = p.SoTien.ToString("N0") + " đ",
                        Trạng_Thái = p.TrangThai,
                        Mã_Đối_Soát = p.MaGiaoDich ?? "-"
                    }).ToList();

                    lblSummary.Text = $"Tổng Tiền Mặt: {report.TotalCash:N0}đ | Chuyển Khoản: {report.TotalBankTransfer:N0}đ | Thẻ POS: {report.TotalCard:N0}đ ==> Tổng Thu: {report.GrandTotal:N0} VNĐ";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải báo cáo: " + ex.Message);
            }
        }
    }
}
