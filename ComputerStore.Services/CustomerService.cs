using ComputerStore.Core.Entities;
using ComputerStore.Data;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.Services
{
    public class CustomerService
    {
        private readonly ComputerStoreContext _context;

        public CustomerService(ComputerStoreContext context)
        {
            _context = context;
        }

        public async Task<List<KhachHang>> GetCustomersAsync(string? keyword = null)
        {
            var query = _context.KhachHangs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim().ToLower();
                bool hasCodeId = ValidationHelper.TryParseCodeId(keyword, "KH", out int customerId);
                query = query.Where(c => c.HoTen.ToLower().Contains(kw) ||
                                         c.Sdt.Contains(kw) ||
                                         (c.Email != null && c.Email.ToLower().Contains(kw)) ||
                                         (hasCodeId && c.MaKh == customerId));
            }

            return await query.OrderByDescending(c => c.MaKh).ToListAsync();
        }

        public async Task<KhachHang?> GetCustomerByIdAsync(int id)
        {
            return await _context.KhachHangs
                .Include(c => c.DonHangs)
                    .ThenInclude(d => d.ChiTietDonHangs)
                        .ThenInclude(ct => ct.SanPham)
                .FirstOrDefaultAsync(c => c.MaKh == id);
        }

        // UC05.02 - Xem lịch sử mua hàng của khách hàng theo quyền
        public async Task<List<DonHang>> GetCustomerOrdersAsync(int customerId, int? staffId = null)
        {
            var query = _context.DonHangs
                .Include(d => d.NguoiDung)
                .Include(d => d.KhuyenMai)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                .Include(d => d.ThanhToans)
                .Where(d => d.MaKh == customerId);

            if (staffId.HasValue && staffId.Value > 0)
            {
                query = query.Where(d => d.MaNd == staffId.Value);
            }

            return await query.OrderByDescending(d => d.NgayDat).ToListAsync();
        }

        public async Task<KhachHang?> FindByPhoneAsync(string phone)
        {
            string normalized = ValidationHelper.NormalizePhone(phone);
            return await _context.KhachHangs.FirstOrDefaultAsync(c => c.Sdt == normalized || c.Sdt == phone.Trim());
        }

        private static (bool IsValid, string ErrorMessage, string NormalizedPhone, string? NormalizedEmail) ValidateCustomerInput(KhachHang customer)
        {
            if (string.IsNullOrWhiteSpace(customer.HoTen))
                return (false, "Họ tên không được để trống.", string.Empty, null);

            string phone = ValidationHelper.NormalizePhone(customer.Sdt);
            if (!ValidationHelper.IsValidPhone(phone))
                return (false, "Số điện thoại không đúng định dạng (9-11 chữ số, bắt đầu bằng 0).", string.Empty, null);

            string? email = string.IsNullOrWhiteSpace(customer.Email) ? null : customer.Email.Trim();
            if (email != null && !ValidationHelper.IsValidEmail(email))
                return (false, "Email không đúng định dạng.", string.Empty, null);

            return (true, string.Empty, phone, email);
        }

        public async Task<(bool Success, string Message, KhachHang? Customer)> AddCustomerAsync(KhachHang customer)
        {
            var (isValid, errorMsg, phone, email) = ValidateCustomerInput(customer);
            if (!isValid) return (false, errorMsg, null);

            bool existed = await _context.KhachHangs.AnyAsync(c => c.Sdt == phone);
            if (existed) return (false, "Số điện thoại này đã có trên hệ thống.", null);

            customer.HoTen = customer.HoTen.Trim();
            customer.Sdt = phone;
            customer.Email = email;
            customer.DiaChi = string.IsNullOrWhiteSpace(customer.DiaChi) ? null : customer.DiaChi.Trim();
            customer.GhiChu = string.IsNullOrWhiteSpace(customer.GhiChu) ? null : customer.GhiChu.Trim();

            _context.KhachHangs.Add(customer);
            await _context.SaveChangesAsync();

            return (true, "Thêm khách hàng thành công.", customer);
        }

        public async Task<(bool Success, string Message)> UpdateCustomerAsync(KhachHang customer)
        {
            var (isValid, errorMsg, phone, email) = ValidateCustomerInput(customer);
            if (!isValid) return (false, errorMsg);

            var existing = await _context.KhachHangs.FindAsync(customer.MaKh);
            if (existing == null) return (false, "Khách hàng không tồn tại.");

            bool phoneUsed = await _context.KhachHangs.AnyAsync(c => c.Sdt == phone && c.MaKh != customer.MaKh);
            if (phoneUsed) return (false, "Số điện thoại đã thuộc về khách hàng khác.");

            existing.CapNhatThongTin(
                customer.HoTen.Trim(),
                phone,
                email,
                string.IsNullOrWhiteSpace(customer.DiaChi) ? null : customer.DiaChi.Trim());
            existing.GhiChu = string.IsNullOrWhiteSpace(customer.GhiChu) ? null : customer.GhiChu.Trim();

            await _context.SaveChangesAsync();
            return (true, "Cập nhật thông tin khách hàng thành công.");
        }

        public async Task<(bool Success, string Message)> DeleteCustomerAsync(int customerId)
        {
            var customer = await _context.KhachHangs.FindAsync(customerId);
            if (customer == null) return (false, "Khách hàng không tồn tại.");

            // Ràng buộc UC05.05: Không xóa khách hàng đã phát sinh đơn hàng
            bool hasOrders = await _context.DonHangs.AnyAsync(d => d.MaKh == customerId);
            if (hasOrders)
            {
                return (false, "Khách hàng đã phát sinh đơn hàng trong lịch sử. Không thể xóa để bảo toàn dữ liệu giao dịch.");
            }

            _context.KhachHangs.Remove(customer);
            await _context.SaveChangesAsync();
            return (true, "Đã xóa hồ sơ khách hàng.");
        }
    }
}
