using System.Security.Claims;using ComputerStore.Core;using ComputerStore.Data;using Microsoft.AspNetCore.Authorization;using Microsoft.AspNetCore.Mvc;using Microsoft.AspNetCore.Mvc.RazorPages;using Microsoft.EntityFrameworkCore;
namespace ComputerStore.WebApp.Pages.Orders;
[Authorize(Roles="KhachHang")] public class InvoiceModel(ComputerStoreContext db):PageModel {public DonHang Order {get;set;}=null!;public async Task<IActionResult> OnGetAsync(int id){int uid=int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);var o=await db.DonHangs.Include(x=>x.KhachHang).Include(x=>x.NguoiDung).Include(x=>x.KhuyenMai).Include(x=>x.ChiTiet).ThenInclude(x=>x.SanPham).SingleOrDefaultAsync(x=>x.MaDh==id&&x.MaNd==uid&&x.TrangThai=="HoanTat");if(o==null)return NotFound();Order=o;return Page();} }

