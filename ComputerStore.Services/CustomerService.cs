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
                query = query.Where(c => c.HoTen.ToLower().Contains(kw) || 
                                         c.Sdt.Contains(kw) || 
                                         (c.Email != null && c.Email.ToLower().Contains(kw)));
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

        public async Task<KhachHang?> FindByPhoneAsync(string phone)
        {
            return await _context.KhachHangs.FirstOrDefaultAsync(c => c.Sdt == phone.Trim());
        }

        public async Task<(bool Success, string Message, KhachHang? Customer)> AddCustomerAsync(KhachHang customer)
        {
            if (string.IsNullOrWhiteSpace(customer.HoTen)) return (false, "Họ tên không được để trống.", null);
            if (string.IsNullOrWhiteSpace(customer.Sdt)) return (false, "Số điện thoại không được để trống.", null);

            bool existed = await _context.KhachHangs.AnyAsync(c => c.Sdt == customer.Sdt.Trim());
            if (existed) return (false, "Số điện thoại này đã có trên hệ thống.", null);

            customer.Sdt = customer.Sdt.Trim();
            _context.KhachHangs.Add(customer);
            await _context.SaveChangesAsync();

            return (true, "Thêm khách hàng thành công.", customer);
        }

        public async Task<(bool Success, string Message)> UpdateCustomerAsync(KhachHang customer)
        {
            var existing = await _context.KhachHangs.FindAsync(customer.MaKh);
            if (existing == null) return (false, "Khách hàng không tồn tại.");

            bool phoneUsed = await _context.KhachHangs.AnyAsync(c => c.Sdt == customer.Sdt.Trim() && c.MaKh != customer.MaKh);
            if (phoneUsed) return (false, "Số điện thoại đã thuộc về khách hàng khác.");

            existing.HoTen = customer.HoTen;
            existing.Sdt = customer.Sdt.Trim();
            existing.Email = customer.Email;
            existing.DiaChi = customer.DiaChi;
            existing.GhiChu = customer.GhiChu;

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
