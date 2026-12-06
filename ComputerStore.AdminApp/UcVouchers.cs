using ComputerStore.Core;
using ComputerStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.AdminApp;

public class UcVouchers : UserControl
{
    readonly NguoiDung user;
    readonly Func<Task> onDataChanged;
    readonly DataGridView grid = Ui.MakeGrid();

    List<KhuyenMai> allVouchers = [];

    public UcVouchers(NguoiDung user, Func<Task> onDataChanged)
    {
        this.user = user;
        this.onDataChanged = onDataChanged;
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(12);

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false, AutoScroll = true };
        bar.Controls.Add(Ui.MakeBtn("+ Tạo mã giảm giá", BtnKind.Success, async (_, _) => await Ui.RunSafe(() => OpenDialogAsync(true), onDataChanged)));
        bar.Controls.Add(Ui.MakeBtn("Xem chi tiết", BtnKind.Info, async (_, _) => await Ui.RunSafe(() => OpenDialogAsync(false), onDataChanged)));
        bar.Controls.Add(Ui.MakeBtn("Vô hiệu hóa mã", BtnKind.Danger, async (_, _) => await Ui.RunSafe(ToggleStatusAsync, onDataChanged)));

        Controls.Add(grid);
        Controls.Add(bar);
    }

    public async Task LoadDataAsync()
    {
        await using var db = Program.Db();
        allVouchers = await db.KhuyenMais.OrderByDescending(x => x.MaKm).ToListAsync();

        grid.DataSource = allVouchers.Select(x => new
        {
            x.MaKm,
            Mã_Voucher = x.MaCode,
            Tên_Chương_Trình = x.TenKm,
            Giảm = $"{x.TyLeGiam:0.00}%",
            Giảm_Tối_Đa = x.GiamToiDa.HasValue ? $"{x.GiamToiDa.Value:N0} đ" : "Không giới hạn",
            Đơn_Tối_Thiểu = $"{x.DonHangToiThieu:N0} đ",
            Hiệu_Lực_Từ = x.NgayBatDau.ToString("dd/MM/yyyy"),
            Hiệu_Lực_Đến = x.NgayKetThuc.ToString("dd/MM/yyyy"),
            Đã_Dùng = $"{x.DaSuDung} / {x.SoLuong}",
            Trạng_Thái = x.TrangThai ? "Hoạt động" : "Vô hiệu hóa"
        }).ToList();
    }

    async Task OpenDialogAsync(bool add)
    {
        var v = add
            ? new KhuyenMai { NgayBatDau = DateTime.Today, NgayKetThuc = DateTime.Today.AddMonths(1), SoLuong = 50 }
            : allVouchers.Single(x => x.MaKm == Ui.SelectedId(grid));

        using var f = new Form
        {
            Text = add ? "Tạo mã giảm giá mới" : $"Chi tiết mã giảm giá - {v.MaCode}",
            Width = 500,
            Height = 460,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5f)
        };

        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(14) };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 165));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var txtCode = new TextBox { Text = v.MaCode, Dock = DockStyle.Fill };
        var txtName = new TextBox { Text = v.TenKm, Dock = DockStyle.Fill };
        var txtPercent = new TextBox { Text = v.TyLeGiam.ToString("0.##"), Dock = DockStyle.Fill };
        var txtMax = new TextBox { Text = v.GiamToiDa?.ToString("0.##") ?? "", PlaceholderText = "Để trống = không giới hạn", Dock = DockStyle.Fill };
        var txtMinOrder = new TextBox { Text = v.DonHangToiThieu.ToString("0.##"), Dock = DockStyle.Fill };
        var dtStart = new DateTimePicker { Value = v.NgayBatDau, Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill };
        var dtEnd = new DateTimePicker { Value = v.NgayKetThuc, Format = DateTimePickerFormat.Short, Dock = DockStyle.Fill };
        var txtLimit = new TextBox { Text = v.SoLuong.ToString(), Dock = DockStyle.Fill };

        void AddRow(string label, Control c)
        {
            var r = panel.RowCount++;
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, r);
            panel.Controls.Add(c, 1, r);
        }

        AddRow("Mã Voucher:", txtCode);
        AddRow("Tên chương trình:", txtName);
        AddRow("Tỷ lệ giảm (%):", txtPercent);
        AddRow("Giảm tối đa (VNĐ):", txtMax);
        AddRow("Đơn tối thiểu (VNĐ):", txtMinOrder);
        AddRow("Hiệu lực từ:", dtStart);
        AddRow("Hiệu lực đến:", dtEnd);
        AddRow("Số lượng lượt dùng:", txtLimit);

        if (!add)
        {
            var r = panel.RowCount++;
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
            panel.Controls.Add(new Label { Text = "Đã sử dụng:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, r);
            panel.Controls.Add(new Label { Text = $"{v.DaSuDung} / {v.SoLuong} ({(v.TrangThai ? "Hoạt động" : "Vô hiệu hóa")})", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 1, r);
        }

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 6, 10, 6) };
        var btnSave = Ui.MakeBtn(add ? "Tạo mã" : "Lưu cập nhật", BtnKind.Success, (_, _) => { f.DialogResult = DialogResult.OK; f.Close(); });
        var btnCancel = Ui.MakeBtn("Đóng", BtnKind.Secondary, (_, _) => { f.DialogResult = DialogResult.Cancel; f.Close(); });
        bottom.Controls.Add(btnCancel);
        bottom.Controls.Add(btnSave);

        f.Controls.Add(panel);
        f.Controls.Add(bottom);
        f.AcceptButton = btnSave;

        if (f.ShowDialog(this) != DialogResult.OK) return;

        v.MaCode = txtCode.Text.Trim();
        v.TenKm = txtName.Text.Trim();
        v.TyLeGiam = decimal.Parse(txtPercent.Text.Trim());
        v.GiamToiDa = string.IsNullOrWhiteSpace(txtMax.Text) ? null : decimal.Parse(txtMax.Text.Trim());
        v.DonHangToiThieu = decimal.Parse(txtMinOrder.Text.Trim());
        v.NgayBatDau = dtStart.Value.Date;
        v.NgayKetThuc = dtEnd.Value.Date.AddDays(1).AddTicks(-1);
        v.SoLuong = int.Parse(txtLimit.Text.Trim());

        await using var db = Program.Db();
        await new VoucherService(db).SaveAsync(user.MaNd, v);
    }

    async Task ToggleStatusAsync()
    {
        var v = allVouchers.Single(x => x.MaKm == Ui.SelectedId(grid));
        var actionText = v.TrangThai ? "vô hiệu hóa" : "kích hoạt lại";
        if (MessageBox.Show($"Bạn có chắc muốn {actionText} mã {v.MaCode}?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        v.TrangThai = !v.TrangThai;
        await using var db = Program.Db();
        await new VoucherService(db).SaveAsync(user.MaNd, v);
    }
}
