using ComputerStore.Core.Entities;
using ComputerStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace ComputerStore.WebApp.Pages.Orders
{
    public class InvoiceModel : PageModel
    {
        private readonly OrderService _orderService;

        public InvoiceModel(OrderService orderService)
        {
            _orderService = orderService;
        }

        public DonHang? Order { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            string role = User.FindFirstValue(ClaimTypes.Role) ?? "KhachHang";
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int uid);

            Order = await _orderService.GetOrderByIdAsync(id, uid, role);
            if (Order == null || Order.TrangThai != "HoanTat")
            {
                return NotFound("Hóa đơn không tồn tại, đơn hàng chưa hoàn tất thanh toán hoặc bạn không có quyền xem.");
            }

            return Page();
        }
    }
}
