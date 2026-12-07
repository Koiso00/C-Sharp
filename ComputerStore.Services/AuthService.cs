using ComputerStore.Core.Entities;
using ComputerStore.Core.Helpers;
using ComputerStore.Data;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.Services
{
    public class AuthService
    {
        private readonly ComputerStoreContext _context;

        public AuthService(ComputerStoreContext context)
        {
            _context = context;
        }

        public async Task<(bool Success, string Message, NguoiDung? User)> LoginAsync(string emailOrPhone, string password)
        {
            if (string.IsNullOrWhiteSpace(emailOrPhone) || string.IsNullOrWhiteSpace(password))
            {
                return (false, "Vui lòng nhập đầy đủ tên đăng nhập và mật khẩu.", null);
            }

            string trimmed = emailOrPhone.Trim();
            string lower = trimmed.ToLower();
            string phone = ValidationHelper.NormalizePhone(trimmed);

            var user = await _context.NguoiDungs
                .FirstOrDefaultAsync(u => u.Email.ToLower() == lower || u.Sdt == phone || u.Sdt == trimmed);

            if (user == null)
            {
                return (false, "Tên đăng nhập hoặc mật khẩu không chính xác.", null);
            }

            if (!user.TrangThai)
            {
                return (false, "Tài khoản của bạn đã bị khóa. Vui lòng liên hệ Quản trị viên.", null);
            }

            bool isValid = PasswordHelper.VerifyPassword(password, user.MatKhauHash, user.MatKhauSalt);
            if (!isValid)
            {
                return (false, "Tên đăng nhập hoặc mật khẩu không chính xác.", null);
            }

            return (true, "Đăng nhập thành công.", user);
        }

        public async Task<NguoiDung?> GetUserByIdAsync(int userId)
        {
            return await _context.NguoiDungs.FindAsync(userId);
        }

        public async Task<(bool Success, string Message)> RegisterCustomerAsync(string name, string email, string phone, string password, string? address = null)
        {
            email = (email ?? "").Trim().ToLowerInvariant();
            phone = ValidationHelper.NormalizePhone(phone);
            string? trimmedAddress = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
            if (string.IsNullOrWhiteSpace(name) || (trimmedAddress != null && trimmedAddress.Length > 255) || !ValidationHelper.IsValidEmail(email) || !ValidationHelper.IsValidPhone(phone) || string.IsNullOrWhiteSpace(password) || password.Length < ValidationHelper.MinPasswordLength)
                return (false, "Vui lòng kiểm tra họ tên, email, số điện thoại và mật khẩu (ít nhất 5 ký tự).");
            if (await _context.NguoiDungs.AnyAsync(u => u.Email == email || u.Sdt == phone) || await _context.KhachHangs.AnyAsync(k => k.Sdt == phone))
                return (false, "Email hoặc số điện thoại đã được sử dụng.");
            var user = new NguoiDung { HoTen = name.Trim(), Email = email, Sdt = phone, VaiTro = "KhachHang", TrangThai = true };
            user.DoiMatKhau(password);
            _context.KhachHangs.Add(new KhachHang { HoTen = user.HoTen, Email = email, Sdt = phone, DiaChi = trimmedAddress, TaiKhoan = user });
            await _context.SaveChangesAsync();
            return (true, "Đăng ký tài khoản khách hàng thành công.");
        }

        public async Task<(bool Success, string Message)> ChangePasswordAsync(int userId, string oldPassword, string newPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword))
                return (false, "Vui lòng nhập mật khẩu cũ.");

            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Trim().Length < ValidationHelper.MinPasswordLength)
                return (false, $"Mật khẩu mới phải có ít nhất {ValidationHelper.MinPasswordLength} ký tự.");

            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Người dùng không tồn tại.");

            if (!PasswordHelper.VerifyPassword(oldPassword, user.MatKhauHash, user.MatKhauSalt))
            {
                return (false, "Mật khẩu cũ không chính xác.");
            }

            user.DoiMatKhau(newPassword);

            await _context.SaveChangesAsync();
            return (true, "Đổi mật khẩu thành công.");
        }

        public Task<(bool Success, string Message)> UpdateProfileAsync(int userId, string hoTen, string sdt)
        {
            return UpdateProfileAsync(userId, hoTen, null, sdt);
        }

        public async Task<(bool Success, string Message)> UpdateProfileAsync(int userId, string hoTen, string? email, string sdt, string? diaChi = null)
        {
            if (string.IsNullOrWhiteSpace(hoTen))
                return (false, "Họ tên không được để trống.");

            string normalizedPhone = ValidationHelper.NormalizePhone(sdt);
            if (!ValidationHelper.IsValidPhone(normalizedPhone))
                return (false, "Số điện thoại không đúng định dạng (9-11 chữ số, bắt đầu bằng 0).");

            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Người dùng không tồn tại.");

            string? normalizedEmail = null;
            if (email != null)
            {
                normalizedEmail = email.Trim().ToLower();
                if (!ValidationHelper.IsValidEmail(normalizedEmail))
                    return (false, "Email không đúng định dạng.");

                bool emailExisted = await _context.NguoiDungs.AnyAsync(u => u.Email.ToLower() == normalizedEmail && u.MaNd != userId);
                if (emailExisted) return (false, "Email đã được tài khoản khác sử dụng.");

            }

            bool phoneExisted = await _context.NguoiDungs.AnyAsync(u => u.Sdt == normalizedPhone && u.MaNd != userId);
            if (phoneExisted) return (false, "Số điện thoại đã được tài khoản khác sử dụng.");

            var customer = await _context.KhachHangs.FirstOrDefaultAsync(k => k.MaNd == userId);
            if (customer != null)
            {
                if (await _context.KhachHangs.AnyAsync(k => k.MaKh != customer.MaKh && k.Sdt == normalizedPhone)) return (false, "Số điện thoại đã được khách hàng khác sử dụng.");
                if (diaChi != null && (string.IsNullOrWhiteSpace(diaChi) || diaChi.Trim().Length > 255)) return (false, "Địa chỉ phải có từ 1 đến 255 ký tự.");
            }

            if (normalizedEmail != null) user.Email = normalizedEmail;
            user.HoTen = hoTen.Trim();
            user.Sdt = normalizedPhone;
            if (customer != null)
            {
                customer.HoTen = user.HoTen; customer.Sdt = user.Sdt; customer.Email = user.Email;
                if (diaChi != null) customer.DiaChi = diaChi.Trim();
            }

            await _context.SaveChangesAsync();
            return (true, "Cập nhật thông tin cá nhân thành công.");
        }

        public async Task<string?> GetCustomerAddressAsync(int userId) =>
            await _context.KhachHangs.Where(k => k.MaNd == userId).Select(k => k.DiaChi).FirstOrDefaultAsync();

        public async Task<KhachHang?> GetOrEnsureCustomerProfileAsync(int userId)
        {
            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null || !user.TrangThai || user.VaiTro != "KhachHang")
                return null;

            var customer = await _context.KhachHangs.FirstOrDefaultAsync(k => k.MaNd == userId);
            if (customer != null) return customer;

            customer = await _context.KhachHangs.FirstOrDefaultAsync(k => k.Sdt == user.Sdt);
            if (customer != null)
            {
                customer.MaNd = user.MaNd;
                await _context.SaveChangesAsync();
                return customer;
            }

            customer = new KhachHang
            {
                MaNd = user.MaNd,
                HoTen = user.HoTen,
                Sdt = user.Sdt,
                Email = user.Email
            };
            _context.KhachHangs.Add(customer);
            await _context.SaveChangesAsync();
            return customer;
        }
    }
}
