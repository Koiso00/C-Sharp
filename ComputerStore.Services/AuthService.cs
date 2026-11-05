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
            var user = await _context.NguoiDungs
                .FirstOrDefaultAsync(u => u.Email == emailOrPhone || u.Sdt == emailOrPhone);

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

        public async Task<(bool Success, string Message)> ChangePasswordAsync(int userId, string oldPassword, string newPassword)
        {
            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Người dùng không tồn tại.");

            if (!PasswordHelper.VerifyPassword(oldPassword, user.MatKhauHash, user.MatKhauSalt))
            {
                return (false, "Mật khẩu cũ không chính xác.");
            }

            var newSalt = PasswordHelper.GenerateSalt();
            var newHash = PasswordHelper.HashPassword(newPassword, newSalt);

            user.MatKhauSalt = newSalt;
            user.MatKhauHash = newHash;

            await _context.SaveChangesAsync();
            return (true, "Đổi mật khẩu thành công.");
        }

        public async Task<(bool Success, string Message)> UpdateProfileAsync(int userId, string hoTen, string sdt)
        {
            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Người dùng không tồn tại.");

            bool phoneExisted = await _context.NguoiDungs.AnyAsync(u => u.Sdt == sdt && u.MaNd != userId);
            if (phoneExisted) return (false, "Số điện thoại đã được tài khoản khác sử dụng.");

            user.HoTen = hoTen;
            user.Sdt = sdt;

            await _context.SaveChangesAsync();
            return (true, "Cập nhật thông tin thành công.");
        }
    }
}
