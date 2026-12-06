using ComputerStore.Core;
using ComputerStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.AdminApp;

public class UcOrders : UserControl
{
    readonly NguoiDung user;
    readonly Func<Task> onDataChanged;
    readonly DataGridView grid = Ui.MakeGrid();
    readonly DateTimePicker dtFrom = new() { Value = DateTime.Today.AddMonths(-1), Width = 125, Format = DateTimePickerFormat.Short, Margin = new Padding(3, 6, 8, 4) };
    readonly DateTimePicker dtTo = new() { Value = DateTime.Today, Width = 125, Format = DateTimePickerFormat.Short, Margin = new Padding(3, 6, 8, 4) };
    readonly ComboBox cboStatus = new() { Width = 160, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 6, 4, 4) };

    List<DonHang> allOrders = [];

    public UcOrders(NguoiDung user, Func<Task> onDataChanged)
    {
        this.user = user;
        this.onDataChanged = onDataChanged;
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(12);

        cboStatus.Items.AddRange(["-- Tất cả --", "Chờ thanh toán", "Chờ đối soát", "Hoàn tất", "Đã hủy"]);
        cboStatus.SelectedIndex = 0;

        var topPanel = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Color.White };

        var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 38, WrapContents = false, AutoScroll = true };
        row1.Controls.Add(new Label { Text = "Từ:", AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(3, 9, 2, 4) });
        row1.Controls.Add(dtFrom);
        row1.Controls.Add(new Label { Text = "Đến:", AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(3, 9, 2, 4) });
        row1.Controls.Add(dtTo);
        row1.Controls.Add(new Label { Text = "Trạng thái:", AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(3, 9, 2, 4) });
        row1.Controls.Add(cboStatus);

        var row2 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, WrapContents = false, AutoScroll = true };
        row2.Controls.Add(Ui.MakeBtn("Lọc", BtnKind.Primary, (_, _) => ApplyFilter()));
        row2.Controls.Add(Ui.MakeBtn("Đặt lại", BtnKind.Secondary, (_, _) => ResetFilter()));
        row2.Controls.Add(Ui.MakeBtn("Xem chi tiết", BtnKind.Info, async (_, _) => await Ui.RunSafe(ShowDetailAsync)));
        row2.Controls.Add(Ui.MakeBtn("In hóa đơn", BtnKind.Success, async (_, _) => await Ui.RunSafe(PrintInvoiceAsync)));
        row2.Controls.Add(Ui.MakeBtn("Hủy đơn chờ", BtnKind.Danger, async (_, _) => await Ui.RunSafe(CancelOrderAsync, onDataChanged)));
        row2.Controls.Add(Ui.MakeBtn("Duyệt / Thu", BtnKind.Warning, async (_, _) => await Ui.RunSafe(ApproveOrCollectAsync, onDataChanged)));

        topPanel.Controls.Add(row2);
        topPanel.Controls.Add(row1);

        Controls.Add(grid);
        Controls.Add(topPanel);
    }

    public async Task LoadDataAsync()
    {
        await using var db = Program.Db();
        allOrders = await db.DonHangs
            .Include(x => x.KhachHang)
            .Include(x => x.NguoiDung)
            .Include(x => x.ThanhToans)
            .OrderByDescending(x => x.MaDh)
            .ToListAsync();
        ApplyFilter();
    }

    void ResetFilter()
    {
        dtFrom.Value = DateTime.Today.AddMonths(-1);
        dtTo.Value = DateTime.Today;
        cboStatus.SelectedIndex = 0;
        ApplyFilter();
    }

    void ApplyFilter()
    {
        var start = dtFrom.Value.Date;
        var end = dtTo.Value.Date.AddDays(1);
        var q = allOrders.Where(x => x.NgayDat >= start && x.NgayDat < end);

        var selectedStatus = cboStatus.SelectedItem?.ToString();
        if (cboStatus.SelectedIndex > 0 && selectedStatus != null)
            q = q.Where(x => Ui.OrderStatusText(x) == selectedStatus);

        grid.DataSource = q.Select(x => new
        {
            x.MaDh,
            Mã_Đơn = $"#DH{x.MaDh:D5}",
            Thời_Gian = x.NgayDat.ToString("dd/MM/yyyy HH:mm"),
            Khách_Hàng = x.KhachHang?.HoTen ?? "-",
            Người_Đặt = x.NguoiDung?.HoTen ?? "-",
            Tiền_Hàng = $"{x.TongTienHang:N0} đ",
            Giảm_Giá = $"{x.TienGiamGia:N0} đ",
            Tổng_Tiền = $"{x.TongTien:N0} đ",
            Phương_Thức = Ui.PaymentMethodText(x.PhuongThucThanhToan),
            Trạng_Thái = Ui.OrderStatusText(x)
        }).ToList();
    }

    async Task ShowDetailAsync()
    {
        var id = Ui.SelectedId(grid);
        await using var db = Program.Db();
        var o = await db.DonHangs
            .Include(x => x.KhachHang)
            .Include(x => x.NguoiDung)
            .Include(x => x.KhuyenMai)
            .Include(x => x.ChiTiet).ThenInclude(x => x.SanPham)
            .Include(x => x.ThanhToans)
            .SingleAsync(x => x.MaDh == id);

        using var f = new Form
        {
            Text = $"Chi tiết đơn hàng #DH{o.MaDh:D5}",
            Width = 720,
            Height = 560,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5f)
        };

        var info = new Label
        {
            Dock = DockStyle.Top,
            Height = 145,
            Padding = new Padding(12),
            Text =
                $"Mã đơn: #DH{o.MaDh:D5}   |   Ngày đặt: {o.NgayDat:dd/MM/yyyy HH:mm}   |   Trạng thái: {Ui.OrderStatusText(o)}\n" +
                $"Khách hàng: {o.KhachHang?.HoTen ?? "-"}   |   Người đặt: {o.NguoiDung?.HoTen ?? "-"}\n" +
                $"Địa chỉ giao hàng: {o.DiaChiGiaoHang}\n" +
                $"Phương thức: {Ui.PaymentMethodText(o.PhuongThucThanhToan)}   |   Mã KM: {o.KhuyenMai?.MaCode ?? "(Không)"}\n" +
                $"Tiền hàng: {o.TongTienHang:N0} đ   |   Giảm giá: {o.TienGiamGia:N0} đ   |   Tổng thanh toán: {o.TongTien:N0} đ\n" +
                $"Ghi chú: {o.GhiChu ?? "(Không có)"}"
        };

        var itemsGrid = Ui.MakeGrid();
        itemsGrid.DataSource = o.ChiTiet.Select(c => new
        {
            Mã_SP = $"#SP{c.MaSp:D4}",
            Sản_Phẩm = c.SanPham?.TenSp ?? $"#{c.MaSp}",
            Số_Lượng = c.SoLuong,
            Đơn_Giá = $"{c.DonGia:N0} đ",
            Thành_Tiền = $"{c.ThanhTien:N0} đ"
        }).ToList();

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8) };
        var close = Ui.MakeBtn("Đóng", BtnKind.Secondary, (_, _) => f.Close());
        close.Dock = DockStyle.Right;
        bottom.Controls.Add(close);

        f.Controls.Add(itemsGrid);
        f.Controls.Add(info);
        f.Controls.Add(bottom);
        f.ShowDialog(this);
    }

    async Task PrintInvoiceAsync()
    {
        var id = Ui.SelectedId(grid);
        await using var db = Program.Db();
        var o = await db.DonHangs
            .Include(x => x.KhachHang)
            .Include(x => x.ChiTiet).ThenInclude(x => x.SanPham)
            .SingleAsync(x => x.MaDh == id);

        Rules.Require(o.TrangThai == "HoanTat", "Chỉ in hóa đơn cho đơn hàng đã hoàn tất.");

        var text =
            $"HÓA ĐƠN BÁN HÀNG #DH{o.MaDh:D5}\n" +
            $"Ngày: {o.NgayDat:dd/MM/yyyy HH:mm}\n" +
            $"Khách hàng: {o.KhachHang?.HoTen ?? "-"}\n" +
            $"Địa chỉ: {o.DiaChiGiaoHang}\n" +
            new string('-', 55) + "\n" +
            string.Join("\n", o.ChiTiet.Select(x => $"{x.SanPham?.TenSp} - SL: {x.SoLuong} x {x.DonGia:N0} = {x.ThanhTien:N0} đ")) +
            "\n" + new string('-', 55) +
            $"\nTiền hàng: {o.TongTienHang:N0} đ\nGiảm giá: {o.TienGiamGia:N0} đ\nTổng thanh toán: {o.TongTien:N0} đ";

        using var doc = new System.Drawing.Printing.PrintDocument();
        using var font = new Font("Arial", 11);
        var offset = 0;
        doc.BeginPrint += (_, _) => offset = 0;
        doc.PrintPage += (sender, e) =>
        {
            var area = e.MarginBounds;
            var remaining = text[offset..];
            e.Graphics!.MeasureString(remaining, font, area.Size, StringFormat.GenericTypographic, out var characters, out _);
            if (characters <= 0) throw new InvalidOperationException("Không đủ vùng in để hiển thị hóa đơn.");
            e.Graphics!.DrawString(remaining[..characters], font, Brushes.Black, area, StringFormat.GenericTypographic);
            offset += characters;
            e.HasMorePages = offset < text.Length;
        };
        using var preview = new PrintPreviewDialog { Document = doc, Width = 800, Height = 700 };
        preview.ShowDialog(this);
    }

    async Task CancelOrderAsync()
    {
        var id = Ui.SelectedId(grid);
        if (MessageBox.Show($"Bạn có chắc muốn hủy đơn #DH{id:D5}?", "Xác nhận hủy đơn", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;

        await using var db = Program.Db();
        await new OrderService(db, new VoucherService(db)).CancelAsync(user.MaNd, id);
    }

    async Task ApproveOrCollectAsync()
    {
        var id = Ui.SelectedId(grid);
        var o = allOrders.Single(x => x.MaDh == id);
        Rules.Require(o.TrangThai == "ChoThanhToan", "Đơn hàng không ở trạng thái chờ thanh toán.");

        bool pending = false;
        if ((o.PhuongThucThanhToan == "ChuyenKhoan" || o.PhuongThucThanhToan == "The") && !o.ThanhToans.Any(x => x.TrangThai == "ChoDoiSoat"))
        {
            var choice = MessageBox.Show(
                $"Đơn #DH{id:D5} thanh toán {Ui.PaymentMethodText(o.PhuongThucThanhToan)}.\n\n- Chọn YES: Xác nhận đã thu tiền & Hoàn tất đơn.\n- Chọn NO: Đánh dấu Chờ đối soát.\n- Chọn CANCEL: Đóng.",
                "Duyệt / Thu tiền",
                MessageBoxButtons.YesNoCancel,
                MessageBoxIcon.Question);
            if (choice == DialogResult.Cancel) return;
            pending = choice == DialogResult.No;
        }
        else
        {
            if (MessageBox.Show($"Xác nhận đã thu tiền & hoàn tất đơn #DH{id:D5}?", "Xác nhận thu tiền", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
        }

        await using var db = Program.Db();
        await new OrderService(db, new VoucherService(db)).ProcessPaymentAsync(user.MaNd, id, pending);
    }
}
