using ComputerStore.Core;
using ComputerStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.AdminApp;

public class UcProducts : UserControl
{
    readonly NguoiDung user;
    readonly Func<Task> onDataChanged;
    readonly DataGridView grid = Ui.MakeGrid();
    readonly TextBox txtSearch = new() { Width = 185, PlaceholderText = "Tìm mã, tên sản phẩm...", Margin = new Padding(3, 6, 4, 4) };
    readonly ComboBox cboCategory = new() { Width = 145, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 6, 4, 4) };
    readonly ComboBox cboBrand = new() { Width = 130, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 6, 4, 4) };
    readonly ComboBox cboStatus = new() { Width = 140, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(3, 6, 4, 4) };
    readonly TextBox txtMin = new() { Width = 95, PlaceholderText = "Từ giá", Margin = new Padding(3, 6, 3, 4) };
    readonly TextBox txtMax = new() { Width = 95, PlaceholderText = "Đến giá", Margin = new Padding(3, 6, 8, 4) };

    List<SanPham> allProducts = [];
    List<LoaiSanPham> categories = [];
    List<ThuongHieu> brands = [];

    public UcProducts(NguoiDung user, Func<Task> onDataChanged)
    {
        this.user = user;
        this.onDataChanged = onDataChanged;
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(12);

        cboStatus.Items.AddRange(["-- Tất cả trạng thái --", "Đang bán", "Đã ẩn"]);
        cboStatus.SelectedIndex = 0;

        var topPanel = new Panel { Dock = DockStyle.Top, Height = 82, BackColor = Color.White };

        var row1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, WrapContents = false, AutoScroll = true };
        row1.Controls.Add(txtSearch);
        row1.Controls.Add(cboCategory);
        row1.Controls.Add(cboBrand);
        row1.Controls.Add(cboStatus);
        row1.Controls.Add(Ui.MakeBtn("Tìm / Lọc", BtnKind.Primary, (_, _) => ApplyFilter()));
        row1.Controls.Add(Ui.MakeBtn("Đặt lại", BtnKind.Secondary, (_, _) => ResetFilter()));

        var row2 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 40, WrapContents = false, AutoScroll = true };
        row2.Controls.Add(new Label { Text = "Giá bán:", AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold), Margin = new Padding(3, 9, 2, 4) });
        row2.Controls.Add(txtMin);
        row2.Controls.Add(new Label { Text = "-", AutoSize = true, Margin = new Padding(0, 9, 2, 4) });
        row2.Controls.Add(txtMax);
        row2.Controls.Add(Ui.MakeBtn("Chi tiết", BtnKind.Info, async (_, _) => await Ui.RunSafe(ShowDetailAsync)));
        row2.Controls.Add(Ui.MakeBtn("+ Thêm", BtnKind.Success, async (_, _) => await Ui.RunSafe(() => EditAsync(true), NotifyChangedAsync)));
        row2.Controls.Add(Ui.MakeBtn("Sửa", BtnKind.Warning, async (_, _) => await Ui.RunSafe(() => EditAsync(false), NotifyChangedAsync)));
        row2.Controls.Add(Ui.MakeBtn("Ẩn / Mở", BtnKind.Danger, async (_, _) => await Ui.RunSafe(ToggleStatusAsync, NotifyChangedAsync)));

        topPanel.Controls.Add(row2);
        topPanel.Controls.Add(row1);

        Controls.Add(grid);
        Controls.Add(topPanel);
    }

    Task NotifyChangedAsync() => onDataChanged();

    public async Task LoadDataAsync()
    {
        await using var db = Program.Db();
        categories = await db.LoaiSanPhams.OrderBy(x => x.MaLoai).ToListAsync();
        brands = await db.ThuongHieus.OrderBy(x => x.MaTh).ToListAsync();
        allProducts = await db.SanPhams
            .Include(x => x.LoaiSanPham)
            .Include(x => x.ThuongHieu)
            .OrderByDescending(x => x.MaSp)
            .ToListAsync();

        var selCat = cboCategory.SelectedIndex > 0 ? cboCategory.SelectedItem?.ToString() : null;
        cboCategory.Items.Clear();
        cboCategory.Items.Add("-- Tất cả danh mục --");
        foreach (var c in categories) cboCategory.Items.Add(c.TenLoai);
        cboCategory.SelectedIndex = selCat != null ? Math.Max(0, cboCategory.Items.IndexOf(selCat)) : 0;

        var selBrand = cboBrand.SelectedIndex > 0 ? cboBrand.SelectedItem?.ToString() : null;
        cboBrand.Items.Clear();
        cboBrand.Items.Add("-- Tất cả hãng --");
        foreach (var b in brands) cboBrand.Items.Add(b.TenTh);
        cboBrand.SelectedIndex = selBrand != null ? Math.Max(0, cboBrand.Items.IndexOf(selBrand)) : 0;

        ApplyFilter();
    }

    void ResetFilter()
    {
        txtSearch.Clear();
        cboCategory.SelectedIndex = 0;
        cboBrand.SelectedIndex = 0;
        cboStatus.SelectedIndex = 0;
        txtMin.Clear();
        txtMax.Clear();
        ApplyFilter();
    }

    void ApplyFilter()
    {
        var q = allProducts.AsEnumerable();
        var term = txtSearch.Text.Trim();
        if (term.Length > 0)
        {
            q = q.Where(x =>
                $"#SP{x.MaSp:D4}".Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.TenSp.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                (x.ThongSoKyThuat?.Contains(term, StringComparison.CurrentCultureIgnoreCase) ?? false));
        }

        if (cboCategory.SelectedIndex > 0)
        {
            var cat = cboCategory.SelectedItem?.ToString();
            q = q.Where(x => x.LoaiSanPham?.TenLoai == cat);
        }

        if (cboBrand.SelectedIndex > 0)
        {
            var brand = cboBrand.SelectedItem?.ToString();
            q = q.Where(x => x.ThuongHieu?.TenTh == brand);
        }

        if (cboStatus.SelectedIndex == 1) q = q.Where(x => x.TrangThai);
        else if (cboStatus.SelectedIndex == 2) q = q.Where(x => !x.TrangThai);

        if (decimal.TryParse(txtMin.Text.Trim(), out var minP)) q = q.Where(x => x.GiaBan >= minP);
        if (decimal.TryParse(txtMax.Text.Trim(), out var maxP)) q = q.Where(x => x.GiaBan <= maxP);

        grid.DataSource = q.Select(x => new
        {
            x.MaSp,
            Mã = $"#SP{x.MaSp:D4}",
            Tên_Sản_Phẩm = x.TenSp,
            Loại = x.LoaiSanPham?.TenLoai ?? "",
            Hãng = x.ThuongHieu?.TenTh ?? "",
            Giá_Vốn = $"{x.GiaVon:N0} đ",
            Giá_Bán = $"{x.GiaBan:N0} đ",
            Tồn_Kho = x.SoLuongTon,
            Ngưỡng_Báo = x.NguongCanhBao,
            Trạng_Thái = x.TrangThai ? "Đang bán" : "Đã ẩn"
        }).ToList();
    }

    Task ShowDetailAsync()
    {
        var id = Ui.SelectedId(grid);
        var p = allProducts.Single(x => x.MaSp == id);

        using var f = new Form
        {
            Text = $"Chi tiết sản phẩm #SP{p.MaSp:D4}",
            Width = 560,
            Height = 520,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5f)
        };

        var box = new TextBox
        {
            Multiline = true,
            ReadOnly = true,
            Dock = DockStyle.Fill,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.White,
            BorderStyle = BorderStyle.None,
            Padding = new Padding(12),
            Text =
                $"Mã sản phẩm: #SP{p.MaSp:D4} (ID: {p.MaSp})\r\n" +
                $"Tên sản phẩm: {p.TenSp}\r\n" +
                $"Loại: {p.LoaiSanPham?.TenLoai}\r\n" +
                $"Thương hiệu: {p.ThuongHieu?.TenTh}\r\n" +
                $"Đơn vị tính: {p.DonViTinh}\r\n" +
                $"Giá vốn: {p.GiaVon:N0} đ\r\n" +
                $"Tỷ lệ lợi nhuận: {p.TyLeLoiNhuan:P0}\r\n" +
                $"Giá bán: {p.GiaBan:N0} đ\r\n" +
                $"Tồn kho: {p.SoLuongTon} | Ngưỡng cảnh báo: {p.NguongCanhBao}\r\n" +
                $"Trạng thái: {(p.TrangThai ? "Đang bán" : "Đã ẩn")}\r\n" +
                $"URL hình ảnh: {p.HinhAnh ?? "(Không có)"}\r\n\r\n" +
                $"--- Thông số kỹ thuật ---\r\n{p.ThongSoKyThuat ?? "(Chưa cập nhật)"}\r\n\r\n" +
                $"--- Mô tả ---\r\n{p.MoTa ?? "(Chưa cập nhật)"}"
        };

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8) };
        var close = Ui.MakeBtn("Đóng", BtnKind.Secondary, (_, _) => f.Close());
        close.Dock = DockStyle.Right;
        bottom.Controls.Add(close);

        var wrap = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14) };
        wrap.Controls.Add(box);
        f.Controls.Add(wrap);
        f.Controls.Add(bottom);
        f.ShowDialog(this);
        return Task.CompletedTask;
    }

    async Task EditAsync(bool add)
    {
        var p = add ? new SanPham() : allProducts.Single(x => x.MaSp == Ui.SelectedId(grid));

        using var f = new Form
        {
            Text = add ? "Thêm sản phẩm mới" : $"Cập nhật sản phẩm #SP{p.MaSp:D4}",
            Width = 540,
            Height = 620,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5f)
        };

        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            Padding = new Padding(14),
            AutoScroll = true
        };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var txtName = new TextBox { Text = p.TenSp, Dock = DockStyle.Fill };
        var cboCat = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        cboCat.DataSource = categories.ToList();
        cboCat.DisplayMember = nameof(LoaiSanPham.TenLoai);
        cboCat.ValueMember = nameof(LoaiSanPham.MaLoai);
        if (!add && categories.Any(x => x.MaLoai == p.MaLoai)) cboCat.SelectedValue = p.MaLoai;

        var cboBr = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Dock = DockStyle.Fill };
        cboBr.DataSource = brands.ToList();
        cboBr.DisplayMember = nameof(ThuongHieu.TenTh);
        cboBr.ValueMember = nameof(ThuongHieu.MaTh);
        if (!add && brands.Any(x => x.MaTh == p.MaTh)) cboBr.SelectedValue = p.MaTh;

        var txtPrice = new TextBox { Text = p.GiaBan.ToString("0.##"), Dock = DockStyle.Fill };
        var txtMargin = new TextBox { Text = p.TyLeLoiNhuan.ToString("0.##"), Dock = DockStyle.Fill };
        var txtThreshold = new TextBox { Text = p.NguongCanhBao.ToString(), Dock = DockStyle.Fill };
        var txtImg = new TextBox { Text = p.HinhAnh ?? "", Dock = DockStyle.Fill };
        var txtSpecs = new TextBox { Text = p.ThongSoKyThuat ?? "", Multiline = true, Height = 90, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
        var txtDesc = new TextBox { Text = p.MoTa ?? "", Multiline = true, Height = 80, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };

        void AddRow(string label, Control ctrl, int height = 34)
        {
            var r = panel.RowCount++;
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, r);
            panel.Controls.Add(ctrl, 1, r);
        }

        AddRow("Tên sản phẩm:", txtName);
        AddRow("Loại sản phẩm:", cboCat);
        AddRow("Thương hiệu:", cboBr);
        AddRow("Giá bán (VNĐ):", txtPrice);
        AddRow("Tỷ lệ lợi nhuận:", txtMargin);
        AddRow("Ngưỡng cảnh báo:", txtThreshold);
        AddRow("URL hình ảnh:", txtImg);
        AddRow("Thông số kỹ thuật:", txtSpecs, 98);
        AddRow("Mô tả:", txtDesc, 88);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 6, 10, 6) };
        var btnSave = Ui.MakeBtn("Lưu sản phẩm", BtnKind.Success, (_, _) => { f.DialogResult = DialogResult.OK; f.Close(); });
        var btnCancel = Ui.MakeBtn("Hủy", BtnKind.Secondary, (_, _) => { f.DialogResult = DialogResult.Cancel; f.Close(); });
        bottom.Controls.Add(btnCancel);
        bottom.Controls.Add(btnSave);

        f.Controls.Add(panel);
        f.Controls.Add(bottom);
        f.AcceptButton = btnSave;

        if (f.ShowDialog(this) != DialogResult.OK) return;

        p.TenSp = txtName.Text.Trim();
        p.MaLoai = (int)(cboCat.SelectedValue ?? 1);
        p.MaTh = (int)(cboBr.SelectedValue ?? 1);
        p.GiaBan = decimal.Parse(txtPrice.Text.Trim());
        p.TyLeLoiNhuan = decimal.Parse(txtMargin.Text.Trim());
        p.NguongCanhBao = int.Parse(txtThreshold.Text.Trim());
        p.HinhAnh = string.IsNullOrWhiteSpace(txtImg.Text) ? null : txtImg.Text.Trim();
        p.ThongSoKyThuat = string.IsNullOrWhiteSpace(txtSpecs.Text) ? null : txtSpecs.Text.Trim();
        p.MoTa = string.IsNullOrWhiteSpace(txtDesc.Text) ? null : txtDesc.Text.Trim();

        await using var db = Program.Db();
        await new ProductService(db).SaveAsync(user.MaNd, p);
    }

    async Task ToggleStatusAsync()
    {
        var id = Ui.SelectedId(grid);
        var p = allProducts.Single(x => x.MaSp == id);
        p.TrangThai = !p.TrangThai;
        await using var db = Program.Db();
        await new ProductService(db).SaveAsync(user.MaNd, p);
    }
}
