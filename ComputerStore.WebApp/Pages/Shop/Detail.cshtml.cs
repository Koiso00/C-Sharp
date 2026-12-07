using ComputerStore.Core.Entities;
using ComputerStore.Services;
using ComputerStore.WebApp.Helpers;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ComputerStore.WebApp.Pages.Shop;

public class DetailModel(ProductService _productService) : PageModel
{
    public SanPham Product { get; set; } = null!;
    public List<SanPham> Related { get; set; } = [];

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var p = await _productService.GetProductByIdAsync(id);
        if (p == null || !p.TrangThai) return RedirectToPage("/Index");
        Product = p;
        Related = (await _productService.GetProductsAsync(categoryId: p.MaLoai, activeOnly: true))
            .Where(x => x.MaSp != id).Take(4).ToList();
        return Page();
    }

    public async Task<IActionResult> OnPostAddToCartAsync(int id, int quantity = 1, bool buyNow = false)
    {
        var product = await _productService.GetProductByIdAsync(id);
        if (product == null || !product.TrangThai) return RedirectToPage("/Index");
        var cart = CartSessionHelper.GetCart(HttpContext.Session);
        var count = (long)cart.GetValueOrDefault(id) + quantity;
        if (quantity >= 1 && count <= product.SoLuongTon)
        {
            cart[id] = (int)count;
            CartSessionHelper.SaveCart(HttpContext.Session, cart);
        }
        return buyNow ? RedirectToPage("/Shop/Cart") : RedirectToPage(new { id });
    }
}
