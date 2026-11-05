using ComputerStore.Core.Entities;
using ComputerStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using System.Text.Json;

namespace ComputerStore.WebApp.Pages.Pos
{
    [IgnoreAntiforgeryToken]
    public class IndexModel : PageModel
    {
        private readonly ProductService _productService;
        private readonly CustomerService _customerService;
        private readonly OrderService _orderService;
        private readonly VoucherService _voucherService;

        public IndexModel(
            ProductService productService,
            CustomerService customerService,
            OrderService orderService,
            VoucherService voucherService)
        {
            _productService = productService;
            _customerService = customerService;
            _orderService = orderService;
            _voucherService = voucherService;
        }

        public List<SanPham> Products { get; set; } = new();
        public List<LoaiSanPham> Categories { get; set; } = new();
        public List<KhachHang> Customers { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Keyword { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? CategoryId { get; set; }

        public async Task OnGetAsync()
        {
            Categories = await _productService.GetCategoriesAsync();
            Products = await _productService.GetProductsAsync(Keyword, CategoryId, activeOnly: true);
            Customers = await _customerService.GetCustomersAsync();
        }

        // Action AJAX kiểm tra Voucher & tính tạm tổng đơn
        public async Task<IActionResult> OnGetEvaluateVoucherAsync(decimal total)
        {
            var (bestVoucher, discountAmount) = await _voucherService.EvaluateBestVoucherAsync(total);
            return new JsonResult(new
            {
                hasVoucher = bestVoucher != null,
                voucherCode = bestVoucher?.MaCode,
                voucherName = bestVoucher?.TenKm,
                discount = discountAmount,
                finalTotal = total - discountAmount
            });
        }

        // Action AJAX thanh toán trực tiếp tại quầy
        public async Task<IActionResult> OnPostCheckoutAsync([FromBody] CheckoutRequest request)
        {
            var staffIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(staffIdStr, out int staffId))
            {
                return new JsonResult(new { success = false, message = "Phiên làm việc hết hạn." });
            }

            if (request.Items == null || !request.Items.Any())
            {
                return new JsonResult(new { success = false, message = "Giỏ hàng rỗng." });
            }

            var itemsList = request.Items.Select(i => (i.ProductId, i.Quantity)).ToList();

            // 1. Tạo đơn hàng (Chờ thanh toán)
            var (orderSuccess, orderMsg, order) = await _orderService.CreateOrderAsync(
                staffId: staffId,
                customerId: request.CustomerId > 0 ? request.CustomerId : null,
                items: itemsList,
                paymentMethod: request.PaymentMethod,
                notes: request.Notes
            );

            if (!orderSuccess || order == null)
            {
                return new JsonResult(new { success = false, message = orderMsg });
            }

            // 2. Thực hiện thanh toán ngay
            var (paySuccess, payMsg, payment) = await _orderService.ProcessPaymentAsync(
                orderId: order.MaDh,
                paymentMethod: request.PaymentMethod,
                receivedAmount: request.ReceivedAmount > 0 ? request.ReceivedAmount : order.TongTien,
                transactionTrace: request.TransactionTrace
            );

            if (!paySuccess)
            {
                return new JsonResult(new { success = false, message = payMsg });
            }

            return new JsonResult(new 
            { 
                success = true, 
                message = "Thanh toán thành công!", 
                orderId = order.MaDh,
                invoiceUrl = $"/Orders/Invoice?id={order.MaDh}"
            });
        }
    }

    public class CheckoutRequest
    {
        public int? CustomerId { get; set; }
        public string PaymentMethod { get; set; } = "TienMat";
        public decimal ReceivedAmount { get; set; }
        public string? TransactionTrace { get; set; }
        public string? Notes { get; set; }
        public List<CartItemDto> Items { get; set; } = new();
    }

    public class CartItemDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}
