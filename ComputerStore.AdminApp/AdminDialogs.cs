using ComputerStore.Core.Entities;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    internal static class AdminDialogs
    {
        public static string FormatOrderStatus(string status) => status switch
        {
            "ChoThanhToan" => "Chờ thanh toán",
            "HoanTat" => "Hoàn tất",
            "DaHuy" => "Đã hủy",
            _ => status
        };

        public static string FormatPaymentMethod(string method) => method switch
        {
            "TienMat" => "Tiền mặt",
            "COD" => "COD (thu khi nhận hàng)",
            "ChuyenKhoan" => "Chuyển khoản",
            "The" => "Thẻ POS",
            _ => method
        };

        public static string FormatPaymentStatus(string status) => status switch
        {
            "ThanhCong" => "Thành công",
            "ChoDoiSoat" => "Chờ đối soát",
            "DaHuy" => "Đã hủy",
            "DaDoiSoat" => "Đã đối soát",
            "ThatBai" => "Thất bại",
            _ => status
        };

        public static void ShowOrderDetailDialog(IWin32Window owner, DonHang order)
        {
            var dlg = new Form
            {
                Text = $"Chi tiết đơn hàng #DH{order.MaDh:D5}",
                Size = new Size(760, 560),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.White
            };

            var pnlInfo = new Panel
            {
                Dock = DockStyle.Top,
                Height = 190,
                Padding = new Padding(15),
                BackColor = Color.FromArgb(248, 250, 252)
            };

            string customerText = order.KhachHang != null
                ? $"{order.KhachHang.HoTen} ({order.KhachHang.Sdt})"
                : "Khách lẻ";

            var lblHeader = new Label
            {
                Text = $"Đơn hàng #DH{order.MaDh:D5}  |  Trạng thái: {FormatOrderStatus(order.TrangThai)}",
                Font = new Font("Segoe UI", 11, FontStyle.Bold),
                ForeColor = Color.FromArgb(15, 23, 42),
                Location = new Point(15, 10),
                AutoSize = true
            };

            var lblMeta1 = new Label
            {
                Text = $"Ngày lập: {order.NgayDat:dd/MM/yyyy HH:mm:ss}   |   Người đặt: {order.NguoiDung?.HoTen ?? "-"}",
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(15, 42),
                AutoSize = true
            };

            var lblMeta2 = new Label
            {
                Text = $"Khách hàng: {customerText}   |   Phương thức: {FormatPaymentMethod(order.PhuongThucThanhToan)}",
                Font = new Font("Segoe UI", 9.5f),
                Location = new Point(15, 68),
                AutoSize = true
            };

            string voucherInfo = order.KhuyenMai != null
                ? $"{order.KhuyenMai.MaCode} (-{order.TienGiamGia:N0} đ)"
                : "Không áp dụng";

            var lblMoney = new Label
            {
                Text = $"Tiền hàng: {order.TongTienHang:N0} đ   |   Khuyến mãi: {voucherInfo}   |   Tổng thanh toán: {order.TongTien:N0} đ",
                Font = new Font("Segoe UI", 9.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 53, 69),
                Location = new Point(15, 96),
                AutoSize = true
            };

            var lblDelivery = new Label
            {
                Text = $"Người nhận: {order.TenNguoiNhan ?? "-"} | SĐT: {order.SdtNguoiNhan ?? "-"} | Địa chỉ: {order.DiaChiGiaoHang ?? "-"}",
                Font = new Font("Segoe UI", 9), Location = new Point(15, 124), AutoSize = false, Size = new Size(710, 23)
            };
            var lblNotes = new Label
            {
                Text = $"Ghi chú: {order.GhiChu ?? "Không có"}",
                Font = new Font("Segoe UI", 9), Location = new Point(15, 150), AutoSize = false, Size = new Size(710, 30)
            };
            pnlInfo.Controls.AddRange(new Control[] { lblHeader, lblMeta1, lblMeta2, lblMoney, lblDelivery, lblNotes });

            var tabs = new TabControl { Dock = DockStyle.Fill };

            var tabItems = new TabPage("Sản phẩm trong đơn");
            var dgvItems = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                DataSource = order.ChiTietDonHangs.Select(ct => new
                {
                    Mã_SP = "#SP" + ct.MaSp.ToString("D4"),
                    Tên_Sản_Phẩm = ct.SanPham?.TenSp ?? $"SP #{ct.MaSp}",
                    Số_Lượng = ct.SoLuong,
                    Đơn_Giá = ct.DonGia.ToString("N0") + " đ",
                    Thành_Tiền = ct.ThanhTien.ToString("N0") + " đ"
                }).ToList()
            };
            tabItems.Controls.Add(dgvItems);

            var tabPayments = new TabPage("Giao dịch thanh toán");
            var dgvPayments = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                DataSource = order.ThanhToans.Select(t => new
                {
                    Mã_TT = t.MaTt,
                    Thời_Điểm = t.ThoiDiemThanhToan.ToString("dd/MM/yyyy HH:mm:ss"),
                    Phương_Thức = FormatPaymentMethod(t.PhuongThuc),
                    Số_Tiền = t.SoTien.ToString("N0") + " đ",
                    Trạng_Thái = FormatPaymentStatus(t.TrangThai),
                    Mã_Giao_Dịch = t.MaGiaoDich ?? "-"
                }).ToList()
            };
            tabPayments.Controls.Add(dgvPayments);

            tabs.TabPages.Add(tabItems);
            tabs.TabPages.Add(tabPayments);

            var pnlBottom = new Panel { Dock = DockStyle.Bottom, Height = 52, Padding = new Padding(10) };
            var btnClose = new Button
            {
                Text = "Đóng",
                Size = new Size(100, 32),
                Location = new Point(630, 10),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnClose.Click += (s, e) => dlg.Close();
            pnlBottom.Controls.Add(btnClose);

            if (order.TrangThai == "HoanTat")
            {
                var btnPrint = new Button
                {
                    Text = "Xem & In Hóa Đơn",
                    Size = new Size(150, 32),
                    Location = new Point(470, 10),
                    BackColor = Color.FromArgb(13, 110, 253),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 9, FontStyle.Bold)
                };
                btnPrint.Click += (s, e) => ShowInvoicePreview(dlg, order);
                pnlBottom.Controls.Add(btnPrint);
            }

            dlg.Controls.Add(tabs);
            dlg.Controls.Add(pnlBottom);
            dlg.Controls.Add(pnlInfo);
            dlg.ShowDialog(owner);
        }

        public static void ShowInvoicePreview(IWin32Window owner, DonHang order)
        {
            if (order.TrangThai != "HoanTat")
            {
                MessageBox.Show("Chỉ được in hóa đơn cho đơn hàng đã Hoàn tất thanh toán.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var doc = new PrintDocument();
            doc.DocumentName = $"HoaDon_DH{order.MaDh:D5}";
            doc.PrintPage += (sender, e) =>
            {
                if (e.Graphics == null) return;
                float y = 30;
                float left = 40;
                using var titleFont = new Font("Segoe UI", 14, FontStyle.Bold);
                using var boldFont = new Font("Segoe UI", 10, FontStyle.Bold);
                using var regularFont = new Font("Segoe UI", 10);

                e.Graphics.DrawString("CỬA HÀNG MÁY TÍNH COMPUTER STORE (SGU)", titleFont, Brushes.Black, left, y);
                y += 30;
                e.Graphics.DrawString($"HÓA ĐƠN BÁN HÀNG #DH{order.MaDh:D5}", boldFont, Brushes.Black, left, y);
                y += 24;
                e.Graphics.DrawString($"Ngày lập: {order.NgayDat:dd/MM/yyyy HH:mm:ss}", regularFont, Brushes.Black, left, y);
                y += 22;
                e.Graphics.DrawString($"Người xử lý: {order.AdminXuLy?.HoTen ?? "-"}", regularFont, Brushes.Black, left, y);
                y += 22;
                e.Graphics.DrawString($"Khách hàng: {(order.KhachHang != null ? $"{order.KhachHang.HoTen} - {order.KhachHang.Sdt}" : "Khách lẻ")}", regularFont, Brushes.Black, left, y);
                y += 28;

                e.Graphics.DrawLine(Pens.Black, left, y, 750, y);
                y += 8;
                e.Graphics.DrawString("Sản phẩm", boldFont, Brushes.Black, left, y);
                e.Graphics.DrawString("SL", boldFont, Brushes.Black, 430, y);
                e.Graphics.DrawString("Đơn giá", boldFont, Brushes.Black, 500, y);
                e.Graphics.DrawString("Thành tiền", boldFont, Brushes.Black, 630, y);
                y += 24;
                e.Graphics.DrawLine(Pens.Black, left, y, 750, y);
                y += 8;

                foreach (var item in order.ChiTietDonHangs)
                {
                    string name = item.SanPham?.TenSp ?? $"SP #{item.MaSp}";
                    if (name.Length > 42) name = name[..39] + "...";
                    e.Graphics.DrawString(name, regularFont, Brushes.Black, left, y);
                    e.Graphics.DrawString(item.SoLuong.ToString(), regularFont, Brushes.Black, 435, y);
                    e.Graphics.DrawString($"{item.DonGia:N0}", regularFont, Brushes.Black, 500, y);
                    e.Graphics.DrawString($"{item.ThanhTien:N0}", regularFont, Brushes.Black, 630, y);
                    y += 22;
                }

                y += 10;
                e.Graphics.DrawLine(Pens.Black, left, y, 750, y);
                y += 12;
                e.Graphics.DrawString($"Tổng tiền hàng: {order.TongTienHang:N0} đ", regularFont, Brushes.Black, 480, y);
                y += 22;
                if (order.TienGiamGia > 0)
                {
                    e.Graphics.DrawString($"Giảm giá ({order.KhuyenMai?.MaCode ?? "KM"}): -{order.TienGiamGia:N0} đ", regularFont, Brushes.Black, 480, y);
                    y += 22;
                }
                e.Graphics.DrawString($"TỔNG THANH TOÁN: {order.TongTien:N0} đ", boldFont, Brushes.Black, 480, y);
                y += 24;
                e.Graphics.DrawString($"Phương thức thanh toán: {FormatPaymentMethod(order.PhuongThucThanhToan)}", regularFont, Brushes.Black, 480, y);
            };

            try
            {
                using var preview = new PrintPreviewDialog
                {
                    Document = doc,
                    Width = 850,
                    Height = 650,
                    StartPosition = FormStartPosition.CenterParent
                };
                preview.ShowDialog(owner);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể mở cửa sổ xem/in hóa đơn: " + ex.Message, "Lỗi in ấn", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
