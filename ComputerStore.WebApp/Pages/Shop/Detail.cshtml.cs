using ComputerStore.Core.Entities;
using ComputerStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace ComputerStore.WebApp.Pages.Shop;
public class DetailModel(ProductService products) : PageModel
{
    public SanPham Product { get; set; } = null!;
    public List<SanPham> Related { get; set; } = [];
    public async Task<IActionResult> OnGetAsync(int id) { var p = await products.GetProductByIdAsync(id); if (p == null || !p.TrangThai) return NotFound(); Product = p; Related = (await products.GetProductsAsync(categoryId: p.MaLoai, activeOnly: true)).Where(x => x.MaSp != id).Take(4).ToList(); return Page(); }
}
