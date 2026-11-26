using ComputerStore.Core.Entities;
using ComputerStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace ComputerStore.WebApp.Pages.Orders
{
    public class IndexModel : PageModel
    {
        private readonly OrderService _orderService;

        public IndexModel(OrderService orderService)
        {
            _orderService = orderService;
        }

        public List<DonHang> Orders { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Status { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? FromDate { get; set; }

        [BindProperty(SupportsGet = true)]
        public DateTime? ToDate { get; set; }

        public string? FilterError { get; set; }
        public string UserRole { get; set; } = "NhanVien";
        public int CurrentUserId { get; set; }

        public async Task OnGetAsync()
        {
            UserRole = User.FindFirstValue(ClaimTypes.Role) ?? "NhanVien";
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int uid);
            CurrentUserId = uid;

            if (FromDate.HasValue && ToDate.HasValue && FromDate.Value.Date > ToDate.Value.Date)
            {
                FilterError = "Khoảng thời gian không hợp lệ (Từ ngày phải nhỏ hơn hoặc bằng Đến ngày).";
                Orders = new List<DonHang>();
                return;
            }

            // Phân hệ Web POS chỉ hiển thị đơn hàng do chính nhân viên đang đăng nhập lập
            Orders = await _orderService.GetOrdersAsync(
                staffId: CurrentUserId,
                status: Status,
                fromDate: FromDate?.Date,
                toDate: ToDate?.Date.AddDays(1).AddSeconds(-1),
                currentUserId: CurrentUserId,
                currentUserRole: UserRole);
        }

        // UC03.02: Xem chi tiết đơn hàng trong phạm vi quyền
        public async Task<IActionResult> OnGetDetailAsync(int id)
        {
            string role = User.FindFirstValue(ClaimTypes.Role) ?? "NhanVien";
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int uid);

            var order = await _orderService.GetOrderByIdAsync(id, uid, role);
            if (order == null)
            {
                return new JsonResult(new { success = false, message = "Đơn hàng không tồn tại hoặc không thuộc quyền xem của bạn." });
            }

            return new JsonResult(new
            {
                success = true,
                order = new
                {
                    maDonText = "#DH" + order.MaDh.ToString("D5"),
                    ngayDat = order.NgayDat.ToString("dd/MM/yyyy HH:mm:ss"),
                    nhanVien = order.NguoiDung?.HoTen ?? "-",
                    khachHang = order.KhachHang != null ? $"{order.KhachHang.HoTen} ({order.KhachHang.Sdt})" : "Khách lẻ",
                    trangThaiText = order.TrangThai switch
                    {
                        "HoanTat" => "Hoàn tất",
                        "ChoThanhToan" => "Chờ thanh toán",
                        "DaHuy" => "Đã hủy",
                        _ => order.TrangThai
                    },
                    phuongThuc = order.PhuongThucThanhToan,
                    maVoucher = order.KhuyenMai?.MaCode,
                    tongTienHang = order.TongTienHang,
                    tienGiamGia = order.TienGiamGia,
                    tongTien = order.TongTien,
                    items = order.ChiTietDonHangs.Select(ct => new
                    {
                        tenSp = ct.SanPham?.TenSp ?? $"SP #{ct.MaSp}",
                        soLuong = ct.SoLuong,
                        donGia = ct.DonGia,
                        thanhTien = ct.ThanhTien
                    }),
                    payments = order.ThanhToans.Select(p => new
                    {
                        thoiDiem = p.ThoiDiemThanhToan.ToString("dd/MM/yyyy HH:mm"),
                        phuongThuc = p.PhuongThuc,
                        soTien = p.SoTien,
                        trangThai = p.TrangThai,
                        maGiaoDich = p.MaGiaoDich
                    })
                }
            });
        }

        // UC06.01: Thanh toán đơn hàng đang Chờ thanh toán
        public async Task<IActionResult> OnPostPayOrderAsync(
            int orderId,
            string paymentMethod,
            decimal receivedAmount,
            string? transactionTrace,
            bool markForReconciliation = false)
        {
            string role = User.FindFirstValue(ClaimTypes.Role) ?? "NhanVien";
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int uid);

            var order = await _orderService.GetOrderByIdAsync(orderId, uid, role);
            if (order == null)
            {
                TempData["IsSuccess"] = false;
                TempData["Message"] = "Đơn hàng không tồn tại hoặc bạn không có quyền thanh toán đơn này.";
                return RedirectToPage();
            }

            decimal effectiveAmount = paymentMethod == "TienMat"
                ? receivedAmount
                : (receivedAmount > 0 ? receivedAmount : order.TongTien);

            var (success, message, payment) = await _orderService.ProcessPaymentAsync(
                orderId, paymentMethod, effectiveAmount, transactionTrace, markForReconciliation);

            TempData["IsSuccess"] = success;
            TempData["Message"] = message;
            if (success && payment?.TrangThai == "ThanhCong")
            {
                TempData["PaidOrderId"] = orderId;
            }

            return RedirectToPage();
        }

        // UC03.03: Hủy đơn hàng ở trạng thái Chờ thanh toán
        public async Task<IActionResult> OnPostCancelOrderAsync(int orderId)
        {
            UserRole = User.FindFirstValue(ClaimTypes.Role) ?? "NhanVien";
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int uid);

            var (success, message) = await _orderService.CancelOrderAsync(orderId, uid, UserRole);
            TempData["Message"] = message;
            TempData["IsSuccess"] = success;

            return RedirectToPage();
        }
    }
}
