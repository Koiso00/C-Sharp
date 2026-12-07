using ComputerStore.Core.Entities;
using ComputerStore.Services;
using ComputerStore.WebApp.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace ComputerStore.WebApp.Pages.Shop;

public class CartModel(ProductService _product, VoucherService _voucher, AuthService _auth, OrderService _order) : PageModel
{
    public List<(SanPham Product, int Quantity)> Items { get; set; } = [];
    public decimal Total { get; set; }
    public decimal Discount { get; set; }
    public KhuyenMai? BestVoucher { get; set; }
    public string? Error { get; set; }
    public string RecipientDisplay { get; set; } = "";
    [BindProperty] public string Address { get; set; } = "";
    [BindProperty] public string Method { get; set; } = "COD";
    [BindProperty] public string? Notes { get; set; }

    private Dictionary<int, int> ReadCart() => CartSessionHelper.GetCart(HttpContext.Session);
    private void SaveCart(Dictionary<int, int> cart) => CartSessionHelper.SaveCart(HttpContext.Session, cart);

    private async Task LoadItemsAsync()
    {
        Items = [];
        foreach (var item in ReadCart())
        {
            var product = await _product.GetProductByIdAsync(item.Key);
            if (product != null && product.TrangThai) Items.Add((product, item.Value));
        }
        Total = Items.Sum(i => i.Product.GiaBan * i.Quantity);
        (BestVoucher, Discount) = await _voucher.EvaluateBestVoucherAsync(Total);

        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) && User.IsInRole("KhachHang"))
        {
            var customer = await _auth.GetOrEnsureCustomerProfileAsync(userId);
            if (customer != null)
            {
                RecipientDisplay = $"{customer.HoTen} - {customer.Sdt}";
                if (string.IsNullOrWhiteSpace(Address)) Address = customer.DiaChi ?? "";
            }
        }
    }

    public async Task OnGetAsync()
    {
        await LoadItemsAsync();
    }

    public async Task<IActionResult> OnPostUpdateQtyAsync(int id, int change)
    {
        if (change != -1 && change != 1) return BadRequest();
        var cart = ReadCart();
        if (!cart.TryGetValue(id, out var currentQty)) return NotFound();
        int quantity = currentQty + change;
        if (quantity <= 0) cart.Remove(id);
        else
        {
            var product = await _product.GetProductByIdAsync(id);
            if (product == null || !product.TrangThai || quantity > product.SoLuongTon) return BadRequest("Số lượng vượt tồn kho.");
            cart[id] = quantity;
        }
        SaveCart(cart);
        return RedirectToPage();
    }

    public IActionResult OnPostRemoveAsync(int id) { var cart = ReadCart(); cart.Remove(id); SaveCart(cart); return RedirectToPage(); }
    public IActionResult OnPostClearAsync() { CartSessionHelper.ClearCart(HttpContext.Session); return RedirectToPage(); }

    public async Task<IActionResult> OnPostCheckoutAsync()
    {
        if (!User.IsInRole("KhachHang")) return Challenge();
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        var customer = await _auth.GetOrEnsureCustomerProfileAsync(userId);
        if (customer == null) return Challenge();
        var result = await _order.CreateCustomerOrderAsync(userId, customer.MaKh, ReadCart().Select(x => (x.Key, x.Value)).ToList(), Method, Address, Notes);
        if (!result.Success) { Error = result.Message; await LoadItemsAsync(); return Page(); }
        CartSessionHelper.ClearCart(HttpContext.Session);
        return RedirectToPage("/Shop/MyOrders");
    }
}
