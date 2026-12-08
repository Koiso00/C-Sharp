using ComputerStore.Core.Entities;
using ComputerStore.Services;
using ComputerStore.WebApp.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ComputerStore.WebApp.Pages;

public class IndexModel(ProductService _productService, VoucherService _voucherService) : PageModel
{
    public List<SanPham> Products { get; set; } = [];
    public List<LoaiSanPham> Categories { get; set; } = [];
    public List<ThuongHieu> Brands { get; set; } = [];
    public List<KhuyenMai> Promotions { get; set; } = [];

    public async Task OnGetAsync(string? keyword, int? categoryId, int? brandId, decimal? minPrice, decimal? maxPrice)
    {
        Products = await _productService.GetProductsAsync(keyword, categoryId, brandId, true, minPrice, maxPrice);
        Categories = await _productService.GetCategoriesAsync();
        Brands = await _productService.GetBrandsAsync();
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
        {
            TempData["CartError"] = product == null || !product.TrangThai
                ? "Sản phẩm hiện không khả dụng."
                : $"Sản phẩm '{product.TenSp}' chỉ còn {product.SoLuongTon} cái khả dụng trong kho.";
            return RedirectToPage();
        }
        cart[id] = (int)count;
        CartSessionHelper.SaveCart(HttpContext.Session, cart);
        TempData["CartMessage"] = $"Đã thêm '{product.TenSp}' vào giỏ hàng.";
        return RedirectToPage();
    }
}
