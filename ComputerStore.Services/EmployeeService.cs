using ComputerStore.Core.Entities;
using ComputerStore.Core.Helpers;
using ComputerStore.Data;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.Services
{
    public class EmployeeService
    {
        private readonly ComputerStoreContext _context;

        public EmployeeService(ComputerStoreContext context)
        {
            _context = context;
        }

        // UC04.01 - Xem danh sách nhân viên
        public async Task<List<NguoiDung>> GetEmployeesAsync(string? keyword = null)
        {
            var query = _context.NguoiDungs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim().ToLower();
                query = query.Where(u => u.HoTen.ToLower().Contains(kw) || 
                                         u.Email.ToLower().Contains(kw) || 
                                         u.Sdt.Contains(kw));
            }

            return await query.OrderBy(u => u.MaNd).ToListAsync();
        }

        // UC04.02 - Tạo tài khoản nhân viên mới
        public async Task<(bool Success, string Message, NguoiDung? User)> CreateEmployeeAsync(
            string hoTen, string email, string sdt, string password, string role = "NhanVien")
        {
            if (string.IsNullOrWhiteSpace(hoTen)) return (false, "Họ tên không được để trống.", null);
            if (string.IsNullOrWhiteSpace(email)) return (false, "Email không được để trống.", null);
            if (string.IsNullOrWhiteSpace(sdt)) return (false, "Số điện thoại không được để trống.", null);
            if (string.IsNullOrWhiteSpace(password)) return (false, "Mật khẩu không được để trống.", null);

            email = email.Trim().ToLower();
            sdt = sdt.Trim();

            bool emailExisted = await _context.NguoiDungs.AnyAsync(u => u.Email == email);
            if (emailExisted) return (false, "Email đã được sử dụng.", null);

            bool phoneExisted = await _context.NguoiDungs.AnyAsync(u => u.Sdt == sdt);
            if (phoneExisted) return (false, "Số điện thoại đã được sử dụng.", null);

            var salt = PasswordHelper.GenerateSalt();
            var hash = PasswordHelper.HashPassword(password, salt);

            var user = new NguoiDung
            {
                HoTen = hoTen.Trim(),
                Email = email,
                Sdt = sdt,
                MatKhauSalt = salt,
                MatKhauHash = hash,
                VaiTro = role,
                TrangThai = true
            };

            _context.NguoiDungs.Add(user);
            await _context.SaveChangesAsync();

            return (true, "Tạo tài khoản nhân viên thành công.", user);
        }

        // UC04.03 - Cập nhật thông tin nhân viên
        public async Task<(bool Success, string Message)> UpdateEmployeeAsync(
            int userId, string hoTen, string email, string sdt, string role)
        {
            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Tài khoản nhân viên không tồn tại.");

            email = email.Trim().ToLower();
            sdt = sdt.Trim();

            bool emailExisted = await _context.NguoiDungs.AnyAsync(u => u.Email == email && u.MaNd != userId);
            if (emailExisted) return (false, "Email đã thuộc về tài khoản khác.");

            bool phoneExisted = await _context.NguoiDungs.AnyAsync(u => u.Sdt == sdt && u.MaNd != userId);
            if (phoneExisted) return (false, "Số điện thoại đã thuộc về tài khoản khác.");

            user.HoTen = hoTen.Trim();
            user.Email = email;
            user.Sdt = sdt;
            user.VaiTro = role;

            await _context.SaveChangesAsync();
            return (true, "Cập nhật thông tin nhân viên thành công.");
        }

        // UC04.04 & UC04.05 - Khóa / Mở khóa tài khoản nhân viên
        public async Task<(bool Success, string Message)> ToggleLockEmployeeAsync(int userId)
        {
            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Tài khoản nhân viên không tồn tại.");

            user.TrangThai = !user.TrangThai;
            await _context.SaveChangesAsync();

            return (true, user.TrangThai ? "Đã mở khóa tài khoản nhân viên." : "Đã khóa tài khoản nhân viên.");
        }

        // UC04.06 - Đặt lại mật khẩu nhân viên
        public async Task<(bool Success, string Message)> ResetPasswordAsync(int userId, string newPassword)
        {
            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Tài khoản nhân viên không tồn tại.");

            var salt = PasswordHelper.GenerateSalt();
            var hash = PasswordHelper.HashPassword(newPassword, salt);

            user.MatKhauSalt = salt;
            user.MatKhauHash = hash;

            await _context.SaveChangesAsync();
            return (true, "Đặt lại mật khẩu thành công.");
        }
    }
}
