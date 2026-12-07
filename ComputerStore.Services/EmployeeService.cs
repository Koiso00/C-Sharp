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
            var query = _context.NguoiDungs.Where(u => u.VaiTro != "KhachHang");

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
            if (string.IsNullOrWhiteSpace(password) || password.Trim().Length < ValidationHelper.MinPasswordLength)
                return (false, $"Mật khẩu phải có ít nhất {ValidationHelper.MinPasswordLength} ký tự.", null);

            email = email.Trim().ToLower();
            sdt = ValidationHelper.NormalizePhone(sdt);

            if (!ValidationHelper.IsValidEmail(email)) return (false, "Email không đúng định dạng.", null);
            if (!ValidationHelper.IsValidPhone(sdt)) return (false, "Số điện thoại không đúng định dạng (9-11 chữ số, bắt đầu bằng 0).", null);
            if (!ValidationHelper.IsValidRole(role)) return (false, "Vai trò không hợp lệ (chỉ chấp nhận Admin hoặc NhanVien).", null);

            bool emailExisted = await _context.NguoiDungs.AnyAsync(u => u.Email.ToLower() == email);
            if (emailExisted) return (false, "Email đã được sử dụng.", null);

            bool phoneExisted = await _context.NguoiDungs.AnyAsync(u => u.Sdt == sdt);
            if (phoneExisted) return (false, "Số điện thoại đã được sử dụng.", null);

            var user = new NguoiDung
            {
                HoTen = hoTen.Trim(),
                Email = email,
                Sdt = sdt,
                VaiTro = role,
                TrangThai = true
            };
            user.DoiMatKhau(password);

            _context.NguoiDungs.Add(user);
            await _context.SaveChangesAsync();

            return (true, "Tạo tài khoản nhân viên thành công.", user);
        }

        // UC04.03 - Cập nhật thông tin nhân viên
        public async Task<(bool Success, string Message)> UpdateEmployeeAsync(
            int userId, string hoTen, string email, string sdt, string role)
        {
            if (string.IsNullOrWhiteSpace(hoTen)) return (false, "Họ tên không được để trống.");
            if (string.IsNullOrWhiteSpace(email)) return (false, "Email không được để trống.");
            if (string.IsNullOrWhiteSpace(sdt)) return (false, "Số điện thoại không được để trống.");

            email = email.Trim().ToLower();
            sdt = ValidationHelper.NormalizePhone(sdt);

            if (!ValidationHelper.IsValidEmail(email)) return (false, "Email không đúng định dạng.");
            if (!ValidationHelper.IsValidPhone(sdt)) return (false, "Số điện thoại không đúng định dạng (9-11 chữ số, bắt đầu bằng 0).");
            if (!ValidationHelper.IsValidRole(role)) return (false, "Vai trò không hợp lệ.");

            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Tài khoản nhân viên không tồn tại.");

            bool emailExisted = await _context.NguoiDungs.AnyAsync(u => u.Email.ToLower() == email && u.MaNd != userId);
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

        // UC04.04 - Khóa tài khoản nhân viên
        public async Task<(bool Success, string Message)> LockEmployeeAsync(int userId, int? currentAdminId = null)
        {
            if (currentAdminId.HasValue && currentAdminId.Value == userId)
                return (false, "Không thể tự khóa tài khoản đang đăng nhập.");

            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Tài khoản nhân viên không tồn tại.");

            if (!user.TrangThai)
                return (false, "Tài khoản này đang ở trạng thái Khóa.");

            user.KhoaTaiKhoan();
            await _context.SaveChangesAsync();
            return (true, "Đã khóa tài khoản nhân viên.");
        }

        // UC04.05 - Mở khóa tài khoản nhân viên
        public async Task<(bool Success, string Message)> UnlockEmployeeAsync(int userId)
        {
            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Tài khoản nhân viên không tồn tại.");

            if (user.TrangThai)
                return (false, "Tài khoản này đang ở trạng thái Hoạt động.");

            user.MoKhoaTaiKhoan();
            await _context.SaveChangesAsync();
            return (true, "Đã mở khóa tài khoản nhân viên.");
        }

        // UC04.04 & UC04.05 - Chuyển trạng thái Khóa / Mở khóa tài khoản nhân viên
        public async Task<(bool Success, string Message)> ToggleLockEmployeeAsync(int userId, int? currentAdminId = null)
        {
            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Tài khoản nhân viên không tồn tại.");

            return user.TrangThai
                ? await LockEmployeeAsync(userId, currentAdminId)
                : await UnlockEmployeeAsync(userId);
        }

        // UC04.06 - Đặt lại mật khẩu nhân viên
        public async Task<(bool Success, string Message)> ResetPasswordAsync(int userId, string newPassword = NguoiDung.DefaultResetPassword)
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Trim().Length < ValidationHelper.MinPasswordLength)
                return (false, $"Mật khẩu mới phải có ít nhất {ValidationHelper.MinPasswordLength} ký tự.");

            var user = await _context.NguoiDungs.FindAsync(userId);
            if (user == null) return (false, "Tài khoản nhân viên không tồn tại.");

            user.DatLaiMatKhau(newPassword);

            await _context.SaveChangesAsync();
            return (true, "Đặt lại mật khẩu thành công.");
        }
    }
}
