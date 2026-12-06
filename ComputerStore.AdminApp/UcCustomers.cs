using ComputerStore.Core;
using ComputerStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.AdminApp;

public class UcCustomers : UserControl
{
    readonly NguoiDung user;
    readonly Func<Task> onDataChanged;
    readonly DataGridView grid = Ui.MakeGrid();
    readonly TextBox txtSearch = new() { Width = 220, PlaceholderText = "Tìm tên, SĐT, email...", Margin = new Padding(3, 6, 4, 4) };

    List<(KhachHang Customer, int OrderCount)> allCustomers = [];

    public UcCustomers(NguoiDung user, Func<Task> onDataChanged)
    {
        this.user = user;
        this.onDataChanged = onDataChanged;
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(12);

        var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 44, WrapContents = false, AutoScroll = true };
        bar.Controls.Add(txtSearch);
        bar.Controls.Add(Ui.MakeBtn("Tìm", BtnKind.Primary, (_, _) => ApplyFilter()));
        bar.Controls.Add(Ui.MakeBtn("+ Thêm", BtnKind.Success, async (_, _) => await Ui.RunSafe(() => EditAsync(true), onDataChanged)));
        bar.Controls.Add(Ui.MakeBtn("Sửa", BtnKind.Warning, async (_, _) => await Ui.RunSafe(() => EditAsync(false), onDataChanged)));
        bar.Controls.Add(Ui.MakeBtn("Xóa", BtnKind.Danger, async (_, _) => await Ui.RunSafe(DeleteAsync, onDataChanged)));
        bar.Controls.Add(Ui.MakeBtn("Xem Lịch Sử", BtnKind.Secondary, async (_, _) => await Ui.RunSafe(ShowHistoryAsync)));

        Controls.Add(grid);
        Controls.Add(bar);
    }

    public async Task LoadDataAsync()
    {
        await using var db = Program.Db();
        var list = await db.KhachHangs.OrderByDescending(x => x.MaKh).ToListAsync();
        var counts = await db.DonHangs
            .Where(x => x.MaKh.HasValue)
            .GroupBy(x => x.MaKh!.Value)
            .Select(g => new { MaKh = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.MaKh, x => x.Count);

        allCustomers = list.Select(k => (k, counts.GetValueOrDefault(k.MaKh, 0))).ToList();
        ApplyFilter();
    }

    void ApplyFilter()
    {
        var term = txtSearch.Text.Trim();
        var q = allCustomers.AsEnumerable();
        if (term.Length > 0)
        {
            q = q.Where(x =>
                $"#KH{x.Customer.MaKh:D4}".Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.Customer.HoTen.Contains(term, StringComparison.CurrentCultureIgnoreCase) ||
                x.Customer.Sdt.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                (x.Customer.Email?.Contains(term, StringComparison.OrdinalIgnoreCase) ?? false));
        }

        grid.DataSource = q.Select(x => new
        {
            x.Customer.MaKh,
            Mã_KH = $"#KH{x.Customer.MaKh:D4}",
            Họ_Và_Tên = x.Customer.HoTen,
            Số_Điện_Thoại = x.Customer.Sdt,
            Email = x.Customer.Email ?? "",
            Địa_Chỉ = x.Customer.DiaChi ?? "",
            Số_Đơn_Đã_Mua = x.OrderCount,
            Ghi_Chú = string.IsNullOrWhiteSpace(x.Customer.GhiChu) ? "-" : x.Customer.GhiChu
        }).ToList();
    }

    async Task EditAsync(bool add)
    {
        var k = add ? new KhachHang() : allCustomers.Single(x => x.Customer.MaKh == Ui.SelectedId(grid)).Customer;

        using var f = new Form
        {
            Text = add ? "Thêm khách hàng mới" : $"Cập nhật khách hàng #KH{k.MaKh:D4}",
            Width = 480,
            Height = 380,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5f)
        };

        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(14) };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var txtName = new TextBox { Text = k.HoTen, Dock = DockStyle.Fill };
        var txtPhone = new TextBox { Text = k.Sdt, Dock = DockStyle.Fill };
        var txtEmail = new TextBox { Text = k.Email ?? "", Dock = DockStyle.Fill };
        var txtAddr = new TextBox { Text = k.DiaChi ?? "", Dock = DockStyle.Fill };
        var txtNote = new TextBox { Text = k.GhiChu ?? "", Multiline = true, Height = 64, Dock = DockStyle.Fill };

        void AddRow(string label, Control c, int h = 34)
        {
            var r = panel.RowCount++;
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, h));
            panel.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9, FontStyle.Bold) }, 0, r);
            panel.Controls.Add(c, 1, r);
        }

        AddRow("Họ và tên:", txtName);
        AddRow("Số điện thoại:", txtPhone);
        AddRow("Email:", txtEmail);
        AddRow("Địa chỉ:", txtAddr);
        AddRow("Ghi chú:", txtNote, 72);

        var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(10, 6, 10, 6) };
        var btnSave = Ui.MakeBtn("Lưu", BtnKind.Success, (_, _) => { f.DialogResult = DialogResult.OK; f.Close(); });
        var btnCancel = Ui.MakeBtn("Hủy", BtnKind.Secondary, (_, _) => { f.DialogResult = DialogResult.Cancel; f.Close(); });
        bottom.Controls.Add(btnCancel);
        bottom.Controls.Add(btnSave);

        f.Controls.Add(panel);
        f.Controls.Add(bottom);
        f.AcceptButton = btnSave;

        if (f.ShowDialog(this) != DialogResult.OK) return;

        var name = txtName.Text.Trim();
        var phone = txtPhone.Text.Trim();
        var email = string.IsNullOrWhiteSpace(txtEmail.Text) ? null : txtEmail.Text.Trim();
        var addr = string.IsNullOrWhiteSpace(txtAddr.Text) ? null : txtAddr.Text.Trim();
        var note = string.IsNullOrWhiteSpace(txtNote.Text) ? null : txtNote.Text.Trim();

        Rules.Require(!string.IsNullOrWhiteSpace(name) && !string.IsNullOrWhiteSpace(phone), "Họ tên và số điện thoại không được để trống.");

        await using var db = Program.Db();
        if (add)
        {
            Rules.Require(!await db.KhachHangs.AnyAsync(x => x.Sdt == phone), "Số điện thoại đã tồn tại.");
            db.KhachHangs.Add(new KhachHang { HoTen = name, Sdt = phone, Email = email, DiaChi = addr, GhiChu = note });
            await db.SaveChangesAsync();
        }
        else if (k.MaNd.HasValue)
        {
            Rules.Require(!string.IsNullOrWhiteSpace(email), "Tài khoản có liên kết cần Email hợp lệ.");
            await new AuthService(db).UpdateProfileAsync(k.MaNd.Value, name, email!, phone, addr);
            var row = await db.KhachHangs.FindAsync(k.MaKh);
            if (row != null)
            {
                row.GhiChu = note;
                await db.SaveChangesAsync();
            }
        }
        else
        {
            Rules.Require(!await db.KhachHangs.AnyAsync(x => x.Sdt == phone && x.MaKh != k.MaKh), "Số điện thoại đã tồn tại.");
            var row = await db.KhachHangs.FindAsync(k.MaKh) ?? throw new InvalidOperationException("Không tìm thấy khách hàng.");
            row.HoTen = name;
            row.Sdt = phone;
            row.Email = email;
            row.DiaChi = addr;
            row.GhiChu = note;
            await db.SaveChangesAsync();
        }
    }

    async Task DeleteAsync()
    {
        var id = Ui.SelectedId(grid);
        if (MessageBox.Show($"Xác nhận xóa khách hàng #KH{id:D4}?", "Xóa khách hàng", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;
        await using var db = Program.Db();
        await new CustomerService(db).DeleteAsync(user.MaNd, id);
    }

    async Task ShowHistoryAsync()
    {
        var id = Ui.SelectedId(grid);
        var cust = allCustomers.Single(x => x.Customer.MaKh == id).Customer;
        await using var db = Program.Db();
        var orders = await db.DonHangs
            .Include(x => x.ThanhToans)
            .Where(x => x.MaKh == id)
            .OrderByDescending(x => x.MaDh)
            .ToListAsync();

        using var f = new Form
        {
            Text = $"Lịch sử mua hàng - {cust.HoTen} (#KH{id:D4})",
            Width = 700,
            Height = 420,
            StartPosition = FormStartPosition.CenterParent,
            BackColor = Color.White
        };

        var historyGrid = Ui.MakeGrid();
        historyGrid.DataSource = orders.Select(o => new
        {
            Mã_Đơn = $"#DH{o.MaDh:D5}",
            Ngày_Đặt = o.NgayDat.ToString("dd/MM/yyyy HH:mm"),
            Tiền_Hàng = $"{o.TongTienHang:N0} đ",
            Giảm_Giá = $"{o.TienGiamGia:N0} đ",
            Tổng_Tiền = $"{o.TongTien:N0} đ",
            Phương_Thức = Ui.PaymentMethodText(o.PhuongThucThanhToan),
            Trạng_Thái = Ui.OrderStatusText(o)
        }).ToList();

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(8) };
        var close = Ui.MakeBtn("Đóng", BtnKind.Secondary, (_, _) => f.Close());
        close.Dock = DockStyle.Right;
        bottom.Controls.Add(close);

        f.Controls.Add(historyGrid);
        f.Controls.Add(bottom);
        f.ShowDialog(this);
    }
}
