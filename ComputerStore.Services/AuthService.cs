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

        public async Task<(bool Success, string Message)> UpdateProfileAsync(int userId, string hoTen, string? email, string sdt)
        {
            if (string.IsNullOrWhiteSpace(hoTen))
                return (false, "Họ tên không được để trống.");

            string normalizedPhone = ValidationHelper.NormalizePhone(sdt);
            if (!ValidationHelper.IsValidPhone(normalizedPhone))
                return (false, "Số điện thoại không đúng định dạng (9-11 chữ số, bắt đầu bằng 0).");

            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Người dùng không tồn tại.");

            if (email != null)
            {
                string normalizedEmail = email.Trim().ToLower();
                if (!ValidationHelper.IsValidEmail(normalizedEmail))
                    return (false, "Email không đúng định dạng.");

                bool emailExisted = await _context.NguoiDungs.AnyAsync(u => u.Email.ToLower() == normalizedEmail && u.MaNd != userId);
                if (emailExisted) return (false, "Email đã được tài khoản khác sử dụng.");

                user.Email = normalizedEmail;
            }

            bool phoneExisted = await _context.NguoiDungs.AnyAsync(u => u.Sdt == normalizedPhone && u.MaNd != userId);
            if (phoneExisted) return (false, "Số điện thoại đã được tài khoản khác sử dụng.");

            user.HoTen = hoTen.Trim();
            user.Sdt = normalizedPhone;

            await _context.SaveChangesAsync();
            return (true, "Cập nhật thông tin cá nhân thành công.");
        }
    }
}
