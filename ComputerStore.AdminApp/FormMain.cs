using ComputerStore.Core.Entities;
using System.Drawing;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    public class FormMain : Form
    {
        private readonly NguoiDung _currentUser;
        private Panel pnlContent = null!;
        private Label lblHeaderTitle = null!;

        public FormMain(NguoiDung currentUser)
        {
            _currentUser = currentUser;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "HỆ THỐNG QUẢN TRỊ CỬA HÀNG MÁY TÍNH - SGU";
            this.Size = new Size(1200, 750);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(1000, 650);

            // 1. Sidebar Trái
            var pnlSidebar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 240,
                BackColor = Color.FromArgb(30, 41, 59)
            };

            var pnlLogo = new Panel
            {
                Dock = DockStyle.Top,
                Height = 80,
                BackColor = Color.FromArgb(15, 23, 42)
            };
            var lblLogo = new Label
            {
                Text = "COMPUTER STORE\nADMIN PORTAL",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
            pnlLogo.Controls.Add(lblLogo);

            var pnlUser = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 70,
                BackColor = Color.FromArgb(15, 23, 42)
            };
            var lblUserInfo = new Label
            {
                Text = $"Admin: {_currentUser.HoTen}\n{_currentUser.Email}",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 9),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
            pnlUser.Controls.Add(lblUserInfo);

            var btnNavProduct = CreateNavButton("Quản lý Sản Phẩm", 0);
            var btnNavInventory = CreateNavButton("Kho Nhập Hàng", 1);
            var btnNavEmployee = CreateNavButton("Quản lý Nhân Sự", 2);
            var btnNavCustomer = CreateNavButton("Quản lý Khách Hàng", 3);
            var btnNavVoucher = CreateNavButton("Mã Giảm Giá", 4);
            var btnNavReport = CreateNavButton("Báo Cáo Thống Kê", 5);

            btnNavProduct.Click += (s, e) => ShowScreen("QUẢN LÝ DANH MỤC MÁY TÍNH", new UcProducts());
            btnNavInventory.Click += (s, e) => ShowScreen("QUẢN LÝ KHO & PHIẾU NHẬP", new UcInventory(_currentUser.MaNd));
            btnNavEmployee.Click += (s, e) => ShowScreen("QUẢN LÝ NHÂN VIÊN & TÀI KHOẢN", new UcEmployees());
            btnNavCustomer.Click += (s, e) => ShowScreen("QUẢN LÝ KHÁCH HÀNG & LỊCH SỬ MUA", new UcCustomers());
            btnNavVoucher.Click += (s, e) => ShowScreen("QUẢN LÝ MÃ GIẢM GIÁ & KHUYẾN MÃI", new UcVouchers());
            btnNavReport.Click += (s, e) => ShowScreen("BÁO CÁO DOANH THU & ĐỐI SOÁT", new UcReports());

            var pnlButtons = new Panel { Dock = DockStyle.Fill };
            pnlButtons.Controls.AddRange(new Control[] { btnNavReport, btnNavVoucher, btnNavCustomer, btnNavEmployee, btnNavInventory, btnNavProduct });

            pnlSidebar.Controls.Add(pnlButtons);
            pnlSidebar.Controls.Add(pnlUser);
            pnlSidebar.Controls.Add(pnlLogo);

            // 2. Header Trên
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 60,
                BackColor = Color.FromArgb(248, 250, 252)
            };
            lblHeaderTitle = new Label
            {
                Text = "QUẢN LÝ DANH MỤC MÁY TÍNH",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(20, 18),
                AutoSize = true
            };
            pnlHeader.Controls.Add(lblHeaderTitle);
            pnlHeader.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(226, 232, 240), 1);
                e.Graphics.DrawLine(pen, 0, pnlHeader.Height - 1, pnlHeader.Width, pnlHeader.Height - 1);
            };

            // 3. Vùng nội dung chính
            pnlContent = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White
            };

            this.Controls.Add(pnlContent);
            this.Controls.Add(pnlHeader);
            this.Controls.Add(pnlSidebar);

            // Load màn hình mặc định
            ShowScreen("QUẢN LÝ DANH MỤC MÁY TÍNH", new UcProducts());
        }

        private Button CreateNavButton(string text, int order)
        {
            var btn = new Button
            {
                Text = "   " + text,
                Dock = DockStyle.Top,
                Height = 50,
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.FromArgb(226, 232, 240),
                BackColor = Color.FromArgb(30, 41, 59),
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleLeft,
                Cursor = Cursors.Hand
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(51, 65, 85);
            return btn;
        }

        private void ShowScreen(string title, UserControl screen)
        {
            lblHeaderTitle.Text = title;
            pnlContent.Controls.Clear();
            screen.Dock = DockStyle.Fill;
            pnlContent.Controls.Add(screen);
        }
    }
}
