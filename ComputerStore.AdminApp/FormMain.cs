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
        private Label lblUserInfo = null!;
        private Button? _activeNavButton;

        public bool IsLoggedOut { get; private set; }

        public FormMain(NguoiDung currentUser)
        {
            _currentUser = currentUser;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "HỆ THỐNG QUẢN TRỊ CỬA HÀNG MÁY TÍNH - SGU";
            this.Size = new Size(1280, 780);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.MinimumSize = new Size(1060, 680);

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
                Height = 76,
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
                Height = 105,
                BackColor = Color.FromArgb(15, 23, 42),
                Padding = new Padding(10, 8, 10, 10)
            };
            lblUserInfo = new Label
            {
                Text = $"Admin: {_currentUser.HoTen}\n{_currentUser.Email}",
                ForeColor = Color.FromArgb(148, 163, 184),
                Font = new Font("Segoe UI", 8.5f),
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Top,
                Height = 48
            };
            var btnLogout = new Button
            {
                Text = "Đăng xuất",
                Dock = DockStyle.Bottom,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnLogout.FlatAppearance.BorderSize = 0;
            btnLogout.Click += (s, e) => DoLogout();
            pnlUser.Controls.Add(lblUserInfo);
            pnlUser.Controls.Add(btnLogout);

            var btnNavProduct = CreateNavButton("Quản lý Sản Phẩm");
            var btnNavOrder = CreateNavButton("Quản lý Đơn Hàng");
            var btnNavInventory = CreateNavButton("Kho & Nhập Hàng");
            var btnNavEmployee = CreateNavButton("Quản lý Nhân Sự");
            var btnNavCustomer = CreateNavButton("Quản lý Khách Hàng");
            var btnNavVoucher = CreateNavButton("Mã Giảm Giá");
            var btnNavReport = CreateNavButton("Báo Cáo & Đối Soát");
            var btnNavProfile = CreateNavButton("Thông Tin Cá Nhân");

            btnNavProduct.Click += (s, e) => ShowScreen("QUẢN LÝ DANH MỤC MÁY TÍNH", new UcProducts(), btnNavProduct);
            btnNavOrder.Click += (s, e) => ShowScreen("QUẢN LÝ & TRA CỨU ĐƠN HÀNG", new UcOrders(_currentUser.MaNd), btnNavOrder);
            btnNavInventory.Click += (s, e) => ShowScreen("QUẢN LÝ KHO & PHIẾU NHẬP", new UcInventory(_currentUser.MaNd), btnNavInventory);
            btnNavEmployee.Click += (s, e) => ShowScreen("QUẢN LÝ NHÂN VIÊN & TÀI KHOẢN", new UcEmployees(_currentUser.MaNd), btnNavEmployee);
            btnNavCustomer.Click += (s, e) => ShowScreen("QUẢN LÝ KHÁCH HÀNG & LỊCH SỬ MUA", new UcCustomers(), btnNavCustomer);
            btnNavVoucher.Click += (s, e) => ShowScreen("QUẢN LÝ MÃ GIẢM GIÁ & KHUYẾN MÃI", new UcVouchers(), btnNavVoucher);
            btnNavReport.Click += (s, e) => ShowScreen("BÁO CÁO THỐNG KÊ & ĐỐI SOÁT", new UcReports(), btnNavReport);
            btnNavProfile.Click += (s, e) => ShowScreen("THÔNG TIN CÁ NHÂN & ĐỔI MẬT KHẨU", new UcProfile(_currentUser, RefreshUserInfo), btnNavProfile);

            var pnlButtons = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
            // Dock=Top xếp ngược từ phần tử cuối lên đầu
            pnlButtons.Controls.AddRange(new Control[]
            {
                btnNavProfile, btnNavReport, btnNavVoucher, btnNavCustomer,
                btnNavEmployee, btnNavInventory, btnNavOrder, btnNavProduct
            });

            pnlSidebar.Controls.Add(pnlButtons);
            pnlSidebar.Controls.Add(pnlUser);
            pnlSidebar.Controls.Add(pnlLogo);

            // 2. Header Trên
            var pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = 58,
                BackColor = Color.FromArgb(248, 250, 252)
            };
            lblHeaderTitle = new Label
            {
                Text = "QUẢN LÝ DANH MỤC MÁY TÍNH",
                Font = new Font("Segoe UI", 13, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(20, 16),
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
            ShowScreen("QUẢN LÝ DANH MỤC MÁY TÍNH", new UcProducts(), btnNavProduct);
        }

        private Button CreateNavButton(string text)
        {
            var btn = new Button
            {
                Text = "   " + text,
                Dock = DockStyle.Top,
                Height = 48,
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

        private void ShowScreen(string title, UserControl screen, Button navButton)
        {
            if (_activeNavButton != null)
            {
                _activeNavButton.BackColor = Color.FromArgb(30, 41, 59);
            }
            _activeNavButton = navButton;
            _activeNavButton.BackColor = Color.FromArgb(37, 99, 235);

            lblHeaderTitle.Text = title;
            pnlContent.Controls.Clear();
            screen.Dock = DockStyle.Fill;
            pnlContent.Controls.Add(screen);
        }

        private void RefreshUserInfo(NguoiDung updatedUser)
        {
            lblUserInfo.Text = $"Admin: {updatedUser.HoTen}\n{updatedUser.Email}";
        }

        private void DoLogout()
        {
            var confirm = MessageBox.Show("Bạn có chắc chắn muốn đăng xuất khỏi hệ thống?", "Xác nhận đăng xuất", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm == DialogResult.Yes)
            {
                IsLoggedOut = true;
                this.Close();
            }
        }
    }
}
