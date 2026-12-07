using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using ComputerStore.WebApp.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.WebApp.Pages;

public class IndexModel(ProductService _productService, VoucherService _voucherService, ComputerStoreContext db) : PageModel
{
    public List<SanPham> Products { get; set; } = [];
    public List<LoaiSanPham> Categories { get; set; } = [];
    public List<ThuongHieu> Brands { get; set; } = [];
    public List<KhuyenMai> Promotions { get; set; } = [];

    public async Task OnGetAsync(string? keyword, int? categoryId, int? brandId, decimal? minPrice, decimal? maxPrice)
    {
        Products = await _productService.GetProductsAsync(keyword, categoryId, brandId, true, minPrice, maxPrice);
        Categories = await db.LoaiSanPhams.ToListAsync();
        Brands = await db.ThuongHieus.ToListAsync();
        var now = DateTime.Now;
        Promotions = (await _voucherService.GetVouchersAsync())
            .Where(x => x.TrangThai && x.NgayBatDau <= now && x.NgayKetThuc >= now && x.DaSuDung < x.SoLuong)
            .ToList();
    }

    public async Task<IActionResult> OnPostAddToCartAsync(int id, int quantity = 1)
    {
        var product = await _productService.GetProductByIdAsync(id);
        var cart = CartSessionHelper.GetCart(HttpContext.Session);
        var count = (long)cart.GetValueOrDefault(id) + quantity;
        if (product == null || !product.TrangThai || quantity < 1 || count > product.SoLuongTon)
            return RedirectToPage();
        cart[id] = (int)count;
        CartSessionHelper.SaveCart(HttpContext.Session, cart);
        return RedirectToPage();
    }
}
