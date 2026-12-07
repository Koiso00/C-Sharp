using ComputerStore.Core.Entities;
using ComputerStore.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
namespace ComputerStore.WebApp.Pages.Shop;
[Authorize(Roles = "KhachHang")]
public class MyOrdersModel(OrderService orders) : PageModel
{
    public List<DonHang> Orders { get; set; } = [];
    private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public async Task OnGetAsync() => Orders = await orders.GetOrdersAsync(currentUserId: UserId, currentUserRole: "KhachHang");
    public async Task<IActionResult> OnPostCancelAsync(int id) { var result = await orders.CancelOrderAsync(id, UserId, "KhachHang"); TempData["Message"] = result.Message; return RedirectToPage(); }
}
