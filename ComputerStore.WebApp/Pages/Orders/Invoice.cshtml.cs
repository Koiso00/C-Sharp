using ComputerStore.Core.Entities;
using ComputerStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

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
            Order = await _orderService.GetOrderByIdAsync(id);
            if (Order == null || Order.TrangThai != "HoanTat")
            {
                return NotFound("Hóa đơn không tồn tại hoặc đơn hàng chưa hoàn tất thanh toán.");
            }

            return Page();
        }
    }
}
