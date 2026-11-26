using ComputerStore.Core.Entities;
using ComputerStore.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace ComputerStore.WebApp.Pages.Customers
{
    public class IndexModel : PageModel
    {
        private readonly CustomerService _customerService;

        public IndexModel(CustomerService customerService)
        {
            _customerService = customerService;
        }

        public List<KhachHang> Customers { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public string? Keyword { get; set; }

        public async Task OnGetAsync()
        {
            Customers = await _customerService.GetCustomersAsync(Keyword);
        }

        public async Task<IActionResult> OnPostAddAsync(string hoTen, string sdt, string? email, string? diaChi, string? ghiChu)
        {
            var customer = new KhachHang
            {
                HoTen = hoTen,
                Sdt = sdt,
                Email = email,
                DiaChi = diaChi,
                GhiChu = ghiChu
            };
            var (succ, msg, _) = await _customerService.AddCustomerAsync(customer);
            TempData["IsSuccess"] = succ;
            TempData["Message"] = msg;
            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostEditAsync(int maKh, string hoTen, string sdt, string? email, string? diaChi, string? ghiChu)
        {
            var customer = new KhachHang
            {
                MaKh = maKh,
                HoTen = hoTen,
                Sdt = sdt,
                Email = email,
                DiaChi = diaChi,
                GhiChu = ghiChu
            };
            var (succ, msg) = await _customerService.UpdateCustomerAsync(customer);
            TempData["IsSuccess"] = succ;
            TempData["Message"] = msg;
            return RedirectToPage();
        }

        // UC05.02: Nhân viên chỉ xem lịch sử mua trong phạm vi đơn do chính mình lập
        public async Task<IActionResult> OnGetHistoryAsync(int id)
        {
            int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int staffId);
            string role = User.FindFirstValue(ClaimTypes.Role) ?? "NhanVien";
            int? scopeStaffId = role == "Admin" ? null : staffId;

            var orders = await _customerService.GetCustomerOrdersAsync(id, scopeStaffId);
            return new JsonResult(new
            {
                success = true,
                orders = orders.Select(o => new
                {
                    maDh = o.MaDh,
                    maDonText = "#DH" + o.MaDh.ToString("D5"),
                    ngayDat = o.NgayDat.ToString("dd/MM/yyyy HH:mm"),
                    trangThai = o.TrangThai,
                    trangThaiText = o.TrangThai switch
                    {
                        "HoanTat" => "Hoàn tất",
                        "ChoThanhToan" => "Chờ thanh toán",
                        "DaHuy" => "Đã hủy",
                        _ => o.TrangThai
                    },
                    phuongThuc = o.PhuongThucThanhToan,
                    tienGiamGia = o.TienGiamGia,
                    tongTien = o.TongTien,
                    items = o.ChiTietDonHangs.Select(ct => new
                    {
                        tenSp = ct.SanPham?.TenSp ?? $"SP #{ct.MaSp}",
                        soLuong = ct.SoLuong,
                        donGia = ct.DonGia,
                        thanhTien = ct.ThanhTien
                    })
                })
            });
        }
    }
}
