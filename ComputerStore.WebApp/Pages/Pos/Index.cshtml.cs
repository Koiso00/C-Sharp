using ComputerStore.Core.Entities;
using ComputerStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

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
        public List<ThuongHieu> Brands { get; set; } = new();
        public List<KhachHang> Customers { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Keyword { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? CategoryId { get; set; }

        [BindProperty(SupportsGet = true)]
        public int? BrandId { get; set; }

        [BindProperty(SupportsGet = true)]
        public decimal? MinPrice { get; set; }

        [BindProperty(SupportsGet = true)]
        public decimal? MaxPrice { get; set; }

        public string? FilterError { get; set; }

        public async Task OnGetAsync()
        {
            Categories = await _productService.GetCategoriesAsync();
            Brands = await _productService.GetBrandsAsync();
            Customers = await _customerService.GetCustomersAsync();

            if (!ProductService.IsValidPriceRange(MinPrice, MaxPrice))
            {
                FilterError = "Mức giá lọc không hợp lệ (không được âm và giá từ phải <= giá đến).";
                Products = new List<SanPham>();
                return;
            }

            Products = await _productService.GetProductsAsync(
                Keyword, CategoryId, BrandId, activeOnly: true, minPrice: MinPrice, maxPrice: MaxPrice);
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

        // UC05.03: Thêm khách hàng nhanh trong lúc lập đơn POS
        public async Task<IActionResult> OnPostQuickAddCustomerAsync([FromBody] QuickCustomerRequest request)
        {
            var customer = new KhachHang
            {
                HoTen = request.HoTen,
                Sdt = request.Sdt,
                Email = request.Email,
                DiaChi = request.DiaChi
            };

            var (succ, msg, created) = await _customerService.AddCustomerAsync(customer);
            if (!succ || created == null)
            {
                return new JsonResult(new { success = false, message = msg });
            }

            return new JsonResult(new
            {
                success = true,
                message = msg,
                customer = new { id = created.MaKh, text = $"{created.HoTen} - {created.Sdt}" }
            });
        }

        // UC03.01: Tạo đơn hàng ở trạng thái Chờ thanh toán (chưa trừ tồn kho)
        public async Task<IActionResult> OnPostCreateOrderAsync([FromBody] CheckoutRequest request)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int staffId))
            {
                return new JsonResult(new { success = false, message = "Phiên làm việc hết hạn." });
            }

            if (request.Items == null || !request.Items.Any())
            {
                return new JsonResult(new { success = false, message = "Giỏ hàng rỗng." });
            }

            var itemsList = request.Items.Select(i => (i.ProductId, i.Quantity)).ToList();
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

            return new JsonResult(new
            {
                success = true,
                message = orderMsg,
                orderId = order.MaDh,
                orderCode = $"#DH{order.MaDh:D5}"
            });
        }

        // UC03.01 + UC06.01: Lập đơn & Thanh toán tại quầy
        public async Task<IActionResult> OnPostCheckoutAsync([FromBody] CheckoutRequest request)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int staffId))
            {
                return new JsonResult(new { success = false, message = "Phiên làm việc hết hạn." });
            }

            if (request.Items == null || !request.Items.Any())
            {
                return new JsonResult(new { success = false, message = "Giỏ hàng rỗng." });
            }

            if (request.PaymentMethod == "TienMat" && request.ReceivedAmount <= 0)
            {
                return new JsonResult(new { success = false, message = "Vui lòng nhập số tiền khách đưa hợp lệ." });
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

            // 2. Thực hiện thanh toán
            decimal receivedAmount = request.PaymentMethod == "TienMat"
                ? request.ReceivedAmount
                : (request.ReceivedAmount > 0 ? request.ReceivedAmount : order.TongTien);

            var (paySuccess, payMsg, payment) = await _orderService.ProcessPaymentAsync(
                orderId: order.MaDh,
                paymentMethod: request.PaymentMethod,
                receivedAmount: receivedAmount,
                transactionTrace: request.TransactionTrace,
                markForReconciliation: request.MarkForReconciliation
            );

            if (!paySuccess)
            {
                return new JsonResult(new
                {
                    success = false,
                    message = $"{payMsg} (Đơn #DH{order.MaDh:D5} đang ở trạng thái Chờ thanh toán tại mục Quản lý đơn hàng)"
                });
            }

            if (payment?.TrangThai == "ChoDoiSoat")
            {
                return new JsonResult(new
                {
                    success = true,
                    isPendingReconciliation = true,
                    message = payMsg,
                    orderId = order.MaDh,
                    orderCode = $"#DH{order.MaDh:D5}"
                });
            }

            return new JsonResult(new
            {
                success = true,
                isPendingReconciliation = false,
                message = "Thanh toán thành công!",
                orderId = order.MaDh,
                orderCode = $"#DH{order.MaDh:D5}",
                invoiceUrl = $"/Orders/Invoice?id={order.MaDh}"
            });
        }
    }

    public class QuickCustomerRequest
    {
        public string HoTen { get; set; } = string.Empty;
        public string Sdt { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? DiaChi { get; set; }
    }

    public class CheckoutRequest
    {
        public int? CustomerId { get; set; }
        public string PaymentMethod { get; set; } = "TienMat";
        public decimal ReceivedAmount { get; set; }
        public string? TransactionTrace { get; set; }
        public bool MarkForReconciliation { get; set; }
        public string? Notes { get; set; }
        public List<CartItemDto> Items { get; set; } = new();
    }

    public class CartItemDto
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
}
