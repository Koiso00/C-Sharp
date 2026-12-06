using System.ComponentModel;
using ComputerStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.AdminApp;

public class UcReports : UserControl
{
    readonly ComboBox cboReportType = new() { Width = 200, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 6, 10, 4) };
    readonly ComboBox cboGroupBy = new() { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 6, 10, 4) };
    readonly DateTimePicker dtFrom = new() { Value = DateTime.Today.AddMonths(-1), Width = 130, Format = DateTimePickerFormat.Short, Margin = new Padding(3, 6, 10, 4) };
    readonly DateTimePicker dtTo = new() { Value = DateTime.Today, Width = 130, Format = DateTimePickerFormat.Short, Margin = new Padding(3, 6, 10, 4) };
    readonly DataGridView grid = Ui.MakeGrid();
    readonly GroupBox chartGroup = new() { Text = "Biểu đồ Doanh thu (VNĐ)", Dock = DockStyle.Bottom, Height = 190, Padding = new Padding(10), Font = new Font("Segoe UI", 9, FontStyle.Bold) };
    readonly ChartPanel chart = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    readonly Label lblStatus = new() { Dock = DockStyle.Bottom, Height = 28, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Color.FromArgb(13, 110, 253), Font = new Font("Segoe UI", 9, FontStyle.Bold), Text = "" };

    public UcReports()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(12);

        cboReportType.Items.AddRange(["Báo cáo Doanh thu", "Nhập – Bán – Tồn", "Top 10 bán chạy", "Đối soát thanh toán"]);
        cboReportType.SelectedIndex = 0;
        cboGroupBy.Items.AddRange(["Theo Ngày", "Theo Tháng", "Theo Năm"]);
        cboGroupBy.SelectedIndex = 0;

        cboReportType.SelectedIndexChanged += async (_, _) =>
        {
            cboGroupBy.Enabled = cboReportType.SelectedIndex == 0;
            await LoadDataAsync();
        };
        cboGroupBy.SelectedIndexChanged += async (_, _) => await LoadDataAsync();

        var topPanel = new Panel { Dock = DockStyle.Top, Height = 80, BackColor = Color.White };

        var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38, WrapContents = false, AutoScroll = true };
        row1.Controls.Add(new Label { Text = "Loại báo cáo:", AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(3, 9, 2, 4) });
        row1.Controls.Add(cboReportType);
        row1.Controls.Add(new Label { Text = "Từ:", AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(3, 9, 2, 4) });
        row1.Controls.Add(dtFrom);
        row1.Controls.Add(new Label { Text = "Đến:", AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(3, 9, 2, 4) });
        row1.Controls.Add(dtTo);
        row1.Controls.Add(Ui.MakeBtn("Xem Báo Cáo", BtnKind.Primary, async (_, _) => await LoadDataAsync()));

        var row2 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38, WrapContents = false, AutoScroll = true };
        row2.Controls.Add(new Label { Text = "Tổng hợp theo:", AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(3, 9, 2, 4) });
        row2.Controls.Add(cboGroupBy);

        topPanel.Controls.Add(row2);
        topPanel.Controls.Add(row1);

        chartGroup.Controls.Add(chart);

        Controls.Add(grid);
        Controls.Add(chartGroup);
        Controls.Add(lblStatus);
        Controls.Add(topPanel);
    }

    public async Task LoadDataAsync()
    {
        try
        {
            Rules.Require(dtFrom.Value.Date <= dtTo.Value.Date, "Từ ngày phải trước hoặc bằng đến ngày.");
            await using var d = Program.Db();
            var start = dtFrom.Value.Date;
            var end = dtTo.Value.Date.AddDays(1);
            var completed = await d.DonHangs
                .Include(x => x.ChiTiet).ThenInclude(x => x.SanPham)
                .Include(x => x.ThanhToans)
                .Where(x => x.TrangThai == "HoanTat" && x.ThanhToans.Any(t => t.TrangThai == "ThanhCong" && t.ThoiDiemThanhToan >= start && t.ThoiDiemThanhToan < end))
                .ToListAsync();

            List<ReportRow> rows = [];
            object source;

            if (cboReportType.SelectedIndex == 0)
            {
                chartGroup.Text = "Biểu đồ Doanh thu (VNĐ)";
                var gIdx = cboGroupBy.SelectedIndex;
                var grouped = completed
                    .GroupBy(x => { var date = x.ThanhToans.Where(t => t.TrangThai == "ThanhCong").Min(t => t.ThoiDiemThanhToan); return gIdx == 0 ? date.Date : gIdx == 1 ? new DateTime(date.Year, date.Month, 1) : new DateTime(date.Year, 1, 1); })
                    .OrderBy(x => x.Key)
                    .Select(x => new
                    {
                        Kỳ_Thống_Kê = x.Key.ToString(gIdx == 0 ? "dd/MM/yyyy" : gIdx == 1 ? "MM/yyyy" : "yyyy"),
                        Số_Đơn = x.Count(),
                        Doanh_Thu = x.Sum(o => o.TongTien),
                        Loi_Nhuan = x.Sum(o => o.TongTien - o.ChiTiet.Sum(d => d.GiaVon * d.SoLuong)),
                        Doanh_Thu_Hiển_Thị = $"{x.Sum(o => o.TongTien):N0} đ"
                    })
                    .ToList();
                rows = grouped.Select(x => new ReportRow(x.Kỳ_Thống_Kê, x.Doanh_Thu)).ToList();
                source = grouped.Select(x => new { x.Kỳ_Thống_Kê, x.Số_Đơn, Doanh_Thu = x.Doanh_Thu_Hiển_Thị, Lợi_Nhuận_Gộp = $"{x.Loi_Nhuan:N0} đ" }).ToList();
            }
            else if (cboReportType.SelectedIndex == 1)
            {
                chartGroup.Text = "Biểu đồ Tồn cuối kỳ";
                var products = await d.SanPhams.ToListAsync();
                var imports = await d.ChiTietPhieuNhaps
                    .Join(d.PhieuNhaps.Where(x => x.NgayNhap >= start && x.NgayNhap < end), x => x.MaPn, x => x.MaPn, (x, _) => x)
                    .ToListAsync();
                var sold = completed.SelectMany(x => x.ChiTiet).ToList();
                var laterImports = await d.ChiTietPhieuNhaps.Join(d.PhieuNhaps.Where(x => x.NgayNhap >= end), x => x.MaPn, x => x.MaPn, (x, _) => x).ToListAsync();
                var laterSales = await d.DonHangs.Where(x => x.TrangThai == "HoanTat" && x.ThanhToans.Any(t => t.TrangThai == "ThanhCong" && t.ThoiDiemThanhToan >= end)).SelectMany(x => x.ChiTiet).ToListAsync();
                var data = products.Select(p => new
                {
                    p.MaSp,
                    Tên_Sản_Phẩm = p.TenSp,
                    Đã_Nhập = imports.Where(x => x.MaSp == p.MaSp).Sum(x => x.SoLuong),
                    Đã_Bán = sold.Where(x => x.MaSp == p.MaSp).Sum(x => x.SoLuong),
                    Tồn_Cuối_Kỳ = p.SoLuongTon - laterImports.Where(x => x.MaSp == p.MaSp).Sum(x => x.SoLuong) + laterSales.Where(x => x.MaSp == p.MaSp).Sum(x => x.SoLuong),
                    Cảnh_Báo = p.SoLuongTon <= p.NguongCanhBao ? "Cần nhập thêm" : "Đủ hàng"
                }).ToList();
                rows = data.Select(x => new ReportRow(x.Tên_Sản_Phẩm, x.Tồn_Cuối_Kỳ, x.Cảnh_Báo == "Cần nhập thêm")).ToList();
                source = data;
            }
            else if (cboReportType.SelectedIndex == 2)
            {
                chartGroup.Text = "Biểu đồ Top 10 sản phẩm bán chạy (Số lượng)";
                var top = completed.SelectMany(x => x.ChiTiet)
                    .GroupBy(x => new { x.MaSp, Ten = x.SanPham?.TenSp ?? $"#{x.MaSp}" })
                    .Select(x => new { Mã_SP = x.Key.MaSp, Sản_Phẩm = x.Key.Ten, Số_Lượng_Bán = x.Sum(z => z.SoLuong), Doanh_Thu = $"{x.Sum(z => z.ThanhTien):N0} đ" })
                    .OrderByDescending(x => x.Số_Lượng_Bán)
                    .Take(10)
                    .ToList();
                rows = top.Select(x => new ReportRow(x.Sản_Phẩm, x.Số_Lượng_Bán)).ToList();
                source = top;
            }
            else
            {
                chartGroup.Text = "Biểu đồ Đối soát thanh toán (VNĐ)";
                var payments = await d.ThanhToans.Where(x => x.ThoiDiemThanhToan >= start && x.ThoiDiemThanhToan < end).ToListAsync();
                var data = payments
                    .GroupBy(x => new { x.PhuongThuc, x.TrangThai })
                    .Select(x => new
                    {
                        Phương_Thức = Ui.PaymentMethodText(x.Key.PhuongThuc),
                        Trạng_Thái = x.Key.TrangThai == "ThanhCong" ? "Thành công" : x.Key.TrangThai == "ChoDoiSoat" ? "Chờ đối soát" : x.Key.TrangThai,
                        Số_Giao_Dịch = x.Count(),
                        Tổng_Tiền_Raw = x.Sum(z => z.SoTien),
                        Tổng_Tiền = $"{x.Sum(z => z.SoTien):N0} đ"
                    })
                    .ToList();
                rows = data.Select(x => new ReportRow($"{x.Phương_Thức} ({x.Trạng_Thái})", x.Tổng_Tiền_Raw)).ToList();
                source = data.Select(x => new { x.Phương_Thức, x.Trạng_Thái, x.Số_Giao_Dịch, x.Tổng_Tiền }).ToList();
            }

            grid.DataSource = source;
            chart.Rows = rows;
            chart.Invalidate();

            lblStatus.Text = rows.Count == 0
                ? "Không có dữ liệu thống kê trong khoảng thời gian này."
                : $"Đã tải {rows.Count} dòng thống kê ({start:dd/MM/yyyy} - {dtTo.Value.Date:dd/MM/yyyy}).";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.GetBaseException().Message, "Báo cáo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}

public record ReportRow(string Ten, decimal Value, bool Warning = false);

public class ChartPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public List<ReportRow> Rows { get; set; } = [];

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Rows.Count == 0)
        {
            using var gray = new SolidBrush(Color.Gray);
            e.Graphics.DrawString("Không có dữ liệu để vẽ biểu đồ.", new Font("Segoe UI", 9), gray, 8, 8);
            return;
        }

        var max = Math.Max(1, Rows.Max(x => x.Value));
        var w = Math.Max(1, ClientSize.Width / Rows.Count);
        for (int i = 0; i < Rows.Count; i++)
        {
            var h = (int)((ClientSize.Height - 40) * Rows[i].Value / max);
            using var brush = new SolidBrush(Rows[i].Warning ? Color.IndianRed : Color.SteelBlue);
            e.Graphics.FillRectangle(brush, i * w + 4, ClientSize.Height - 25 - h, Math.Max(1, w - 8), h);
            e.Graphics.DrawString(Rows[i].Ten, Font, Brushes.Black, new RectangleF(i * w, ClientSize.Height - 24, w, 24));
        }
    }
}
