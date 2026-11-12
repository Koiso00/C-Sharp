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

        public string UserRole { get; set; } = "NhanVien";
        public int CurrentUserId { get; set; }

        public async Task OnGetAsync()
        {
            UserRole = User.FindFirstValue(ClaimTypes.Role) ?? "NhanVien";
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int uid);
            CurrentUserId = uid;

            // Phân hệ Web POS chỉ hiển thị đơn hàng do chính nhân viên đang đăng nhập lập
            Orders = await _orderService.GetOrdersAsync(staffId: CurrentUserId, status: Status);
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
