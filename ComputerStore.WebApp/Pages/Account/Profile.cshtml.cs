using ComputerStore.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace ComputerStore.WebApp.Pages.Account
{
    public class ProfileModel : PageModel
    {
        private readonly AuthService _authService;

        public ProfileModel(AuthService authService)
        {
            _authService = authService;
        }

        [BindProperty]
        public string HoTen { get; set; } = string.Empty;

        [BindProperty]
        public string Email { get; set; } = string.Empty;

        [BindProperty]
        public string Sdt { get; set; } = string.Empty;

        [BindProperty]
        public string DiaChi { get; set; } = string.Empty;

        public string VaiTro { get; set; } = "NhanVien";

        [BindProperty]
        public string OldPassword { get; set; } = string.Empty;

        [BindProperty]
        public string NewPassword { get; set; } = string.Empty;

        [BindProperty]
        public string ConfirmPassword { get; set; } = string.Empty;

        public string? ProfileMessage { get; set; }
        public bool ProfileSuccess { get; set; }

        public string? PasswordMessage { get; set; }
        public bool PasswordSuccess { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            if (!TryGetCurrentUserId(out int userId))
            {
                return RedirectToPage("/Login");
            }

            await LoadUserAsync(userId);
            return Page();
        }

        public async Task<IActionResult> OnPostUpdateProfileAsync()
        {
            if (!TryGetCurrentUserId(out int userId))
            {
                return RedirectToPage("/Login");
            }

            var (succ, msg) = await _authService.UpdateProfileAsync(userId, HoTen, Email, Sdt, DiaChi);
            ProfileSuccess = succ;
            ProfileMessage = msg;

            var user = await _authService.GetUserByIdAsync(userId);
            if (user != null)
            {
                VaiTro = user.VaiTro;
                if (succ)
                {
                    HoTen = user.HoTen;
                    Email = user.Email;
                    Sdt = user.Sdt;

                    var claims = new List<Claim>
                    {
                        new Claim(ClaimTypes.NameIdentifier, user.MaNd.ToString()),
                        new Claim(ClaimTypes.Name, user.HoTen),
                        new Claim(ClaimTypes.Email, user.Email),
                        new Claim(ClaimTypes.Role, user.VaiTro)
                    };
                    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
                }
            }

            return Page();
        }

        public async Task<IActionResult> OnPostChangePasswordAsync()
        {
            if (!TryGetCurrentUserId(out int userId))
            {
                return RedirectToPage("/Login");
            }

            await LoadUserAsync(userId);

            if (NewPassword != ConfirmPassword)
            {
                PasswordSuccess = false;
                PasswordMessage = "Mật khẩu mới và xác nhận mật khẩu không khớp.";
                return Page();
            }

            var (succ, msg) = await _authService.ChangePasswordAsync(userId, OldPassword, NewPassword);
            PasswordSuccess = succ;
            PasswordMessage = msg;
            return Page();
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
        }

        private async Task LoadUserAsync(int userId)
        {
            var user = await _authService.GetUserByIdAsync(userId);
            if (user != null)
            {
                HoTen = user.HoTen;
                Email = user.Email;
                Sdt = user.Sdt;
                DiaChi = await _authService.GetCustomerAddressAsync(userId) ?? "";
                VaiTro = user.VaiTro;
            }
        }
    }
}
