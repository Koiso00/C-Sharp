using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace ComputerStore.WebApp.Pages;
public class IndexModel(ProductService products, ComputerStoreContext db) : PageModel
{
    public List<SanPham> Products { get; set; } = [];
    public List<LoaiSanPham> Categories { get; set; } = [];
    public List<ThuongHieu> Brands { get; set; } = [];
    public List<KhuyenMai> Promotions { get; set; } = [];
    public async Task OnGetAsync(string? keyword, int? categoryId, int? brandId, decimal? minPrice, decimal? maxPrice) { Products = await products.GetProductsAsync(keyword, categoryId, brandId, true, minPrice, maxPrice); Categories = await db.LoaiSanPhams.ToListAsync(); Brands = await db.ThuongHieus.ToListAsync(); var now = DateTime.Now; Promotions = await db.KhuyenMais.Where(x => x.TrangThai && x.NgayBatDau <= now && x.NgayKetThuc >= now && x.DaSuDung < x.SoLuong).ToListAsync(); }
}
