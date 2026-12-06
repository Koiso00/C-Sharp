using ComputerStore.Core;
using ComputerStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.AdminApp;

public class UcInventory : UserControl
{
    readonly NguoiDung user;
    readonly Func<Task> onDataChanged;
    readonly DataGridView stockGrid = Ui.MakeGrid();
    readonly DataGridView historyGrid = Ui.MakeGrid();
    readonly TextBox txtSearch = new() { Width = 210, PlaceholderText = "Tìm mã, tên máy tính...", Margin = new Padding(3, 6, 4, 4) };
    readonly CheckBox chkLowStock = new()
    {
        Text = "Chỉ xem SP chạm ngưỡng",
        AutoSize = true,
        ForeColor = Color.FromArgb(200, 30, 45),
        Font = new Font("Segoe UI", 9, FontStyle.Bold),
        Margin = new Padding(8, 9, 10, 4)
    };

    List<SanPham> allProducts = [];
    List<PhieuNhap> allReceipts = [];
    List<NhaCungCap> suppliers = [];
    bool openingReceipt;

    public UcInventory(NguoiDung user, Func<Task> onDataChanged)
    {
        this.user = user;
        this.onDataChanged = onDataChanged;
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(12);

        var innerTabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5f) };

        // Tab 1: Tồn kho & Ngưỡng cảnh báo
        var tabStock = new TabPage("Tồn kho & Ngưỡng cảnh báo") { BackColor = Color.White, Padding = new Padding(8) };
        var stockBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, WrapContents = false, AutoScroll = true };
        chkLowStock.CheckedChanged += (_, _) => ApplyStockFilter();
        stockBar.Controls.Add(txtSearch);
        stockBar.Controls.Add(Ui.MakeBtn("Tìm", BtnKind.Primary, (_, _) => ApplyStockFilter()));
        stockBar.Controls.Add(chkLowStock);
        var createReceiptButton = Ui.MakeBtn("+ Lập phiếu nhập", BtnKind.Success, async (sender, _) =>
        {
            if (openingReceipt) return;
            openingReceipt = true;
            var button = (Button)sender!;
            button.Enabled = false;
            try { await Ui.RunSafe(CreateReceiptAsync, onDataChanged); }
            finally { button.Enabled = true; openingReceipt = false; }
        });
        stockBar.Controls.Add(createReceiptButton);
        stockBar.Controls.Add(Ui.MakeBtn("Thiết lập", BtnKind.Primary, async (_, _) => await Ui.RunSafe(SetThresholdAsync, onDataChanged)));
        tabStock.Controls.Add(stockGrid);
        tabStock.Controls.Add(stockBar);

        // Tab 2: Lịch sử Phiếu nhập kho
        var tabHistory = new TabPage("Lịch sử Phiếu nhập kho") { BackColor = Color.White, Padding = new Padding(8) };
        var historyBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, WrapContents = false, AutoScroll = true };
        historyBar.Controls.Add(Ui.MakeBtn("Xem chi tiết", BtnKind.Info, async (_, _) => await Ui.RunSafe(ShowReceiptDetailAsync)));
        historyBar.Controls.Add(Ui.MakeBtn("Làm mới", BtnKind.Secondary, async (_, _) => await LoadDataAsync()));
        tabHistory.Controls.Add(historyGrid);
        tabHistory.Controls.Add(historyBar);

        innerTabs.TabPages.Add(tabStock);
        innerTabs.TabPages.Add(tabHistory);
        Controls.Add(innerTabs);
    }

    public async Task LoadDataAsync()
    {
        await using var db = Program.Db();
        allProducts = await db.SanPhams
            .Include(x => x.LoaiSanPham)
            .Include(x => x.ThuongHieu)
            .OrderByDescending(x => x.MaSp)
            .ToListAsync();
        allReceipts = await db.PhieuNhaps
            .Include(x => x.NhaCungCap)
            .Include(x => x.NguoiDung)
            .OrderByDescending(x => x.MaPn)
            .ToListAsync();
        suppliers = await db.NhaCungCaps.OrderBy(x => x.MaNcc).ToListAsync();

        ApplyStockFilter();

        historyGrid.DataSource = allReceipts.Select(x => new
        {
            x.MaPn,
            Mã_Phiếu = $"#PN{x.MaPn:D5}",
            Ngày_Nhập = x.NgayNhap.ToString("dd/MM/yyyy HH:mm"),
            Nhà_Cung_Cấp = x.NhaCungCap?.TenNcc ?? "-",
            Người_Lập = x.NguoiDung?.HoTen ?? "-",
            Tổng_Tiền = $"{x.TongTien:N0} đ",
            Trạng_Thái = x.TrangThai == "HoanTat" ? "Hoàn tất" : x.TrangThai
        }).ToList();
    }

    void ApplyStockFilter()
    {
        var term = txtSearch.Text.Trim();
        var q = allProducts.AsEnumerable();
        if (term.Length > 0)
        {
            q = q.Where(x =>
                $"#SP{x.MaSp:D4}".Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.TenSp.Contains(term, StringComparison.CurrentCultureIgnoreCase));
        }
        if (chkLowStock.Checked)
            q = q.Where(x => x.SoLuongTon <= x.NguongCanhBao);

        stockGrid.DataSource = q.Select(x => new
        {
            x.MaSp,
            Mã_SP = $"#SP{x.MaSp:D4}",
            Tên_Máy_Tính = x.TenSp,
            Loại = x.LoaiSanPham?.TenLoai ?? "",
            Hãng = x.ThuongHieu?.TenTh ?? "",
            Giá_Vốn = $"{x.GiaVon:N0} đ",
            Tồn_Kho = x.SoLuongTon,
            Ngưỡng_Báo = x.NguongCanhBao,
            Tình_Trạng = x.SoLuongTon <= x.NguongCanhBao ? "CẦN NHẬP THÊM" : "Đủ hàng"
        }).ToList();
    }

    async Task SetThresholdAsync()
    {
        var id = Ui.SelectedId(stockGrid);
        var p = allProducts.Single(x => x.MaSp == id);

        using var f = new Form
        {
            Text = $"Thiết lập ngưỡng cảnh báo - #SP{p.MaSp:D4}",
            Width = 400,
            Height = 180,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5f)
        };

        var lbl = new Label { Text = $"Sản phẩm: {p.TenSp}\nNgưỡng cảnh báo tồn kho tối thiểu:", Dock = DockStyle.Top, Height = 48, Padding = new Padding(12, 10, 12, 0) };
        var num = new NumericUpDown { Minimum = 0, Maximum = 100000, Value = p.NguongCanhBao, Dock = DockStyle.Top, Margin = new Padding(12) };
        var wrap = new Panel { Dock = DockStyle.Top, Height = 36, Padding = new Padding(12, 4, 12, 4) };
        wrap.Controls.Add(num);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 6, 10, 6) };
        var ok = Ui.MakeBtn("Lưu", BtnKind.Primary, (_, _) => { f.DialogResult = DialogResult.OK; f.Close(); });
        var cancel = Ui.MakeBtn("Hủy", BtnKind.Secondary, (_, _) => { f.DialogResult = DialogResult.Cancel; f.Close(); });
        bottom.Controls.Add(cancel);
        bottom.Controls.Add(ok);

        f.Controls.Add(wrap);
        f.Controls.Add(lbl);
        f.Controls.Add(bottom);
        f.AcceptButton = ok;

        if (f.ShowDialog(this) != DialogResult.OK) return;

        p.NguongCanhBao = (int)num.Value;
        await using var db = Program.Db();
        await new ProductService(db).SaveAsync(user.MaNd, p);
    }

    async Task CreateReceiptAsync()
    {
        // Load the required data even if the initial background refresh is unfinished.
        List<NhaCungCap> receiptSuppliers;
        List<SanPham> receiptProducts;
        await using (var lookupDb = Program.Db())
        {
            receiptSuppliers = await lookupDb.NhaCungCaps.OrderBy(x => x.MaNcc).ToListAsync();
            receiptProducts = await lookupDb.SanPhams.OrderByDescending(x => x.MaSp).ToListAsync();
        }
        Rules.Require(receiptSuppliers.Count > 0, "Chưa có nhà cung cấp. Vui lòng thêm nhà cung cấp trước khi lập phiếu nhập.");
        Rules.Require(receiptProducts.Count > 0, "Chưa có sản phẩm. Vui lòng thêm sản phẩm trước khi lập phiếu nhập.");

        using var f = new Form
        {
            Text = "Lập phiếu nhập kho",
            Width = 720,
            Height = 520,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5f)
        };

        var cboSupplier = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
        cboSupplier.DataSource = receiptSuppliers.ToList();
        cboSupplier.DisplayMember = nameof(NhaCungCap.TenNcc);
        cboSupplier.ValueMember = nameof(NhaCungCap.MaNcc);

        var cboProduct = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 240 };
        var prodItems = receiptProducts.Select(x => new { x.MaSp, Display = $"#SP{x.MaSp:D4} - {x.TenSp}" }).ToList();
        cboProduct.DataSource = prodItems;
        cboProduct.DisplayMember = "Display";
        cboProduct.ValueMember = "MaSp";

        if (stockGrid.CurrentRow != null)
            cboProduct.SelectedValue = Convert.ToInt32(stockGrid.CurrentRow.Cells[0].Value);

        var numQty = new NumericUpDown { Minimum = 1, Maximum = 100000, Value = 1, Width = 75 };
        var txtCost = new TextBox { Width = 110, PlaceholderText = "Đơn giá nhập" };
        var lines = new List<(int MaSp, string TenSp, int SoLuong, decimal DonGia)>();
        var linesGrid = Ui.MakeGrid();
        var lblTotal = new Label { Text = "Tổng tiền phiếu nhập: 0 đ", AutoSize = true, Font = new Font("Segoe UI", 10, FontStyle.Bold), ForeColor = Color.FromArgb(13, 110, 253) };

        void RefreshLines()
        {
            linesGrid.DataSource = lines.Select(x => new
            {
                x.MaSp,
                Sản_Phẩm = x.TenSp,
                Số_Lượng = x.SoLuong,
                Đơn_Giá_Nhập = $"{x.DonGia:N0} đ",
                Thành_Tiền = $"{x.SoLuong * x.DonGia:N0} đ"
            }).ToList();
            lblTotal.Text = $"Tổng tiền phiếu nhập: {lines.Sum(x => x.SoLuong * x.DonGia):N0} đ";
        }

        var topBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 80, Padding = new Padding(8) };
        topBar.Controls.Add(new Label { Text = "Nhà cung cấp:", AutoSize = true, Margin = new Padding(3, 8, 4, 4) });
        topBar.Controls.Add(cboSupplier);
        topBar.Controls.Add(new Label { Text = "Sản phẩm:", AutoSize = true, Margin = new Padding(10, 8, 4, 4) });
        topBar.Controls.Add(cboProduct);
        topBar.Controls.Add(new Label { Text = "SL:", AutoSize = true, Margin = new Padding(3, 8, 4, 4) });
        topBar.Controls.Add(numQty);
        topBar.Controls.Add(new Label { Text = "Giá nhập:", AutoSize = true, Margin = new Padding(6, 8, 4, 4) });
        topBar.Controls.Add(txtCost);
        topBar.Controls.Add(Ui.MakeBtn("+ Thêm dòng", BtnKind.Primary, (_, _) =>
        {
            if (!decimal.TryParse(txtCost.Text.Trim(), out var cost) || cost < 0)
            {
                MessageBox.Show("Đơn giá nhập không hợp lệ.");
                return;
            }
            var pid = (int)cboProduct.SelectedValue!;
            if (lines.Any(x => x.MaSp == pid))
            {
                MessageBox.Show("Sản phẩm này đã có trong phiếu nhập.");
                return;
            }
            var prod = receiptProducts.Single(x => x.MaSp == pid);
            lines.Add((pid, prod.TenSp, (int)numQty.Value, cost));
            RefreshLines();
        }));

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(10, 8, 10, 8) };
        lblTotal.Dock = DockStyle.Left;
        var actions = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 220, FlowDirection = FlowDirection.RightToLeft };
        var btnSave = Ui.MakeBtn("Lưu phiếu nhập", BtnKind.Success, (_, _) => { f.DialogResult = DialogResult.OK; f.Close(); });
        var btnCancel = Ui.MakeBtn("Hủy", BtnKind.Secondary, (_, _) => { f.DialogResult = DialogResult.Cancel; f.Close(); });
        actions.Controls.Add(btnCancel);
        actions.Controls.Add(btnSave);
        bottom.Controls.Add(lblTotal);
        bottom.Controls.Add(actions);

        f.Controls.Add(linesGrid);
        f.Controls.Add(topBar);
        f.Controls.Add(bottom);

        if (f.ShowDialog(this) != DialogResult.OK) return;

        var supplierId = (int)cboSupplier.SelectedValue!;
        var importLines = lines.Select(x => new Line(x.MaSp, x.SoLuong, x.DonGia)).ToList();
        await using var db = Program.Db();
        await new InventoryService(db).ImportAsync(user.MaNd, supplierId, importLines);
    }

    async Task ShowReceiptDetailAsync()
    {
        var id = Ui.SelectedId(historyGrid);
        await using var db = Program.Db();
        var pn = await db.PhieuNhaps
            .Include(x => x.NhaCungCap)
            .Include(x => x.NguoiDung)
            .Include(x => x.ChiTiet).ThenInclude(x => x.SanPham)
            .SingleAsync(x => x.MaPn == id);

        using var f = new Form
        {
            Text = $"Chi tiết phiếu nhập #PN{pn.MaPn:D5}",
            Width = 650,
            Height = 450,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White
        };

        var info = new Label
        {
            Dock = DockStyle.Top,
            Height = 76,
            Padding = new Padding(12),
            Text = $"Mã phiếu: #PN{pn.MaPn:D5}   |   Ngày nhập: {pn.NgayNhap:dd/MM/yyyy HH:mm}\n" +
                   $"Nhà cung cấp: {pn.NhaCungCap?.TenNcc}   |   Người lập: {pn.NguoiDung?.HoTen}\n" +
                   $"Tổng tiền: {pn.TongTien:N0} đ"
        };

        var detailGrid = Ui.MakeGrid();
        detailGrid.DataSource = pn.ChiTiet.Select(c => new
        {
            Mã_SP = $"#SP{c.MaSp:D4}",
            Sản_Phẩm = c.SanPham?.TenSp ?? $"#{c.MaSp}",
            Số_Lượng = c.SoLuong,
            Đơn_Giá_Nhập = $"{c.DonGiaNhap:N0} đ",
            Thành_Tiền = $"{c.ThanhTien:N0} đ"
        }).ToList();

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8) };
        var close = Ui.MakeBtn("Đóng", BtnKind.Secondary, (_, _) => f.Close());
        close.Dock = DockStyle.Right;
        bottom.Controls.Add(close);

        f.Controls.Add(detailGrid);
        f.Controls.Add(info);
        f.Controls.Add(bottom);
        f.ShowDialog(this);
    }
}
