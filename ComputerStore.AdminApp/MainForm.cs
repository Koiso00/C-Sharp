using ComputerStore.Core;

namespace ComputerStore.AdminApp;

public class MainForm : Form
{
    readonly NguoiDung user;
    readonly List<Button> navButtons = [];
    readonly List<Control> pages = [];
    readonly Panel contentHost = new() { Dock = DockStyle.Fill, BackColor = Color.White };
    readonly Label title = new()
    {
        Dock = DockStyle.Top,
        Height = 52,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(18, 0, 0, 0),
        Font = new Font("Segoe UI", 13, FontStyle.Bold),
        BackColor = Color.FromArgb(248, 250, 253),
        ForeColor = Color.FromArgb(17, 31, 54)
    };
    readonly Label adminInfoLabel;

    readonly string[] headings =
    [
        "QUẢN LÝ DANH MỤC MÁY TÍNH",
        "QUẢN LÝ TRA CỨU ĐƠN HÀNG",
        "QUẢN LÝ KHO  PHIẾU NHẬP",
        "QUẢN LÝ KHÁCH HÀNG  LỊCH SỬ MUA",
        "QUẢN LÝ MÃ GIẢM GIÁ  KHUYẾN MÃI",
        "BÁO CÁO THỐNG KÊ  ĐỐI SOÁT",
        "THÔNG TIN CÁ NHÂN  ĐỔI MẬT KHẨU"
    ];

    readonly UcProducts ucProducts;
    readonly UcOrders ucOrders;
    readonly UcInventory ucInventory;
    readonly UcCustomers ucCustomers;
    readonly UcVouchers ucVouchers;
    readonly UcReports ucReports;
    readonly UcProfile ucProfile;

    public MainForm(NguoiDung user)
    {
        this.user = user;
        Text = "HỆ THỐNG QUẢN TRỊ CỬA HÀNG MÁY TÍNH - SGU";
        StartPosition = FormStartPosition.CenterScreen;
        Width = 1280;
        Height = 800;
        MinimumSize = new Size(960, 620);
        Font = new Font("Segoe UI", 9);
        BackColor = Color.White;

        var sidebar = new Panel { Dock = DockStyle.Left, Width = 215, BackColor = Color.FromArgb(27, 40, 61) };
        var brand = new Label
        {
            Dock = DockStyle.Top,
            Height = 72,
            Text = "COMPUTER STORE\nADMIN PORTAL",
            TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(13, 26, 47),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10, FontStyle.Bold)
        };

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 88, BackColor = Color.FromArgb(13, 26, 47), Padding = new Padding(8) };
        var logout = new Button
        {
            Dock = DockStyle.Bottom,
            Text = "Đăng xuất",
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(220, 50, 67),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Cursor = Cursors.Hand
        };
        logout.FlatAppearance.BorderSize = 0;
        logout.Click += (_, _) => Close();

        adminInfoLabel = new Label
        {
            Text = $"Admin: {user.HoTen}\n{user.Email}",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.FromArgb(155, 170, 190),
            Font = new Font("Segoe UI", 8)
        };
        bottom.Controls.Add(adminInfoLabel);
        bottom.Controls.Add(logout);

        var menu = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = Padding.Empty };
        string[] labels = ["Quản lý Sản Phẩm", "Quản lý Đơn Hàng", "Kho  Nhập Hàng", "Quản lý Khách Hàng", "Mã Giảm Giá", "Báo Cáo  Đối Soát", "Thông Tin Cá Nhân"];
        for (int i = 0; i < labels.Length; i++)
        {
            int index = i;
            var b = new Button
            {
                Text = "  " + labels[i],
                Width = 215,
                Height = 43,
                Margin = Padding.Empty,
                TextAlign = ContentAlignment.MiddleLeft,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(27, 40, 61),
                ForeColor = Color.FromArgb(226, 233, 242),
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (_, _) => SelectPage(index);
            navButtons.Add(b);
            menu.Controls.Add(b);
        }

        sidebar.Controls.Add(menu);
        sidebar.Controls.Add(bottom);
        sidebar.Controls.Add(brand);

        ucProducts = new UcProducts(user, RefreshAllAsync);
        ucOrders = new UcOrders(user, RefreshAllAsync);
        ucInventory = new UcInventory(user, RefreshAllAsync);
        ucCustomers = new UcCustomers(user, RefreshAllAsync);
        ucVouchers = new UcVouchers(user, RefreshAllAsync);
        ucReports = new UcReports();
        ucProfile = new UcProfile(user, () => adminInfoLabel.Text = $"Admin: {user.HoTen}\n{user.Email}");

        pages.AddRange([ucProducts, ucOrders, ucInventory, ucCustomers, ucVouchers, ucReports, ucProfile]);
        foreach (var p in pages)
        {
            p.Visible = false;
            contentHost.Controls.Add(p);
        }

        var content = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        content.Controls.Add(contentHost);
        content.Controls.Add(title);

        Controls.Add(content);
        Controls.Add(sidebar);

        SelectPage(0);
        Shown += async (_, _) => await Ui.RunSafe(RefreshAllAsync);
    }

    void SelectPage(int index)
    {
        if (index < 0 || index >= pages.Count) return;
        title.Text = headings[index];
        for (int i = 0; i < pages.Count; i++)
        {
            pages[i].Visible = i == index;
            navButtons[i].BackColor = i == index ? Color.FromArgb(35, 99, 231) : Color.FromArgb(27, 40, 61);
        }
        pages[index].BringToFront();
    }

    async Task RefreshAllAsync()
    {
        await ucProducts.LoadDataAsync();
        await ucOrders.LoadDataAsync();
        await ucInventory.LoadDataAsync();
        await ucCustomers.LoadDataAsync();
        await ucVouchers.LoadDataAsync();
        await ucReports.LoadDataAsync();
    }
}
