using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace ComputerStore.WebApp.Pages.Shop;

public class CartModel(ProductService products, VoucherService vouchers, OrderService orders, ComputerStoreContext db) : PageModel
{
    private const string Key = "cart";
    public List<(SanPham Product, int Quantity)> Items { get; set; } = [];
    public decimal Total { get; set; }
    public decimal Discount { get; set; }
    public KhuyenMai? BestVoucher { get; set; }
    public string? Error { get; set; }
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string Phone { get; set; } = "";
    [BindProperty] public string Address { get; set; } = "";
    [BindProperty] public string Method { get; set; } = "COD";
    [BindProperty] public string? Notes { get; set; }

    private Dictionary<int, int> ReadCart() => JsonSerializer.Deserialize<Dictionary<int, int>>(HttpContext.Session.GetString(Key) ?? "{}") ?? new();
    private void SaveCart(Dictionary<int, int> cart) => HttpContext.Session.SetString(Key, JsonSerializer.Serialize(cart));

    private async Task LoadItemsAsync()
    {
        Items = [];
        foreach (var item in ReadCart())
        {
            var product = await products.GetProductByIdAsync(item.Key);
            if (product != null && product.TrangThai) Items.Add((product, item.Value));
        }
        Total = Items.Sum(i => i.Product.GiaBan * i.Quantity);
        (BestVoucher, Discount) = await vouchers.EvaluateBestVoucherAsync(Total);
    }

    public async Task OnGetAsync()
    {
        await LoadItemsAsync();
        if (int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) && User.IsInRole("KhachHang"))
        {
            var customer = await db.KhachHangs.AsNoTracking().FirstOrDefaultAsync(c => c.MaNd == userId);
            if (customer != null) { Name = customer.HoTen; Phone = customer.Sdt; Address = customer.DiaChi ?? ""; }
        }
    }

    public async Task<IActionResult> OnPostAddAsync(int id, int quantity)
    {
        var product = await products.GetProductByIdAsync(id);
        var cart = ReadCart();
        var count = (long)cart.GetValueOrDefault(id) + quantity;
        if (product == null || !product.TrangThai || quantity < 1 || count > product.SoLuongTon) return BadRequest("Số lượng không hợp lệ hoặc vượt tồn kho.");
        cart[id] = (int)count; SaveCart(cart); return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateAsync(int id, int quantity)
    {
        var cart = ReadCart();
        if (!cart.ContainsKey(id)) return NotFound();
        if (quantity <= 0) cart.Remove(id);
        else
        {
            var product = await products.GetProductByIdAsync(id);
            if (product == null || !product.TrangThai || quantity > product.SoLuongTon) return BadRequest("Số lượng vượt tồn kho.");
            cart[id] = quantity;
        }
        SaveCart(cart); return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAdjustAsync(int id, int change)
    {
        if (change != -1 && change != 1) return BadRequest();
        var cart = ReadCart();
        if (!cart.TryGetValue(id, out var quantity)) return NotFound();
        if (change == 1 && quantity == int.MaxValue) return BadRequest();
        return await OnPostUpdateAsync(id, quantity + change);
    }

    public IActionResult OnPostRemoveAsync(int id) { var cart = ReadCart(); cart.Remove(id); SaveCart(cart); return RedirectToPage(); }
    public IActionResult OnPostClearAsync() { HttpContext.Session.Remove(Key); return RedirectToPage(); }

    public async Task<IActionResult> OnPostCheckoutAsync()
    {
        if (!User.IsInRole("KhachHang")) return Challenge();
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return Challenge();
        var result = await orders.CreateCustomerOrderAsync(userId, ReadCart().Select(x => (x.Key, x.Value)).ToList(), Method, Name, Phone, Address, Notes);
        if (!result.Success) { Error = result.Message; await LoadItemsAsync(); return Page(); }
        HttpContext.Session.Remove(Key); return RedirectToPage("/Shop/MyOrders");
    }
}
