using ComputerStore.Core.Entities;
using ComputerStore.Data;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.Services
{
    public class VoucherService
    {
        private readonly ComputerStoreContext _context;

        public VoucherService(ComputerStoreContext context)
        {
            _context = context;
        }

        // UC07.01 - Xem danh sách voucher
        public async Task<List<KhuyenMai>> GetVouchersAsync()
        {
            return await _context.KhuyenMais
                .OrderByDescending(k => k.MaKm)
                .ToListAsync();
        }

        // UC07.02 - Tạo mã giảm giá mới
        public async Task<(bool Success, string Message, int VoucherId)> CreateVoucherAsync(KhuyenMai km)
        {
            if (string.IsNullOrWhiteSpace(km.MaCode)) return (false, "Mã code không được để trống.", 0);
            if (string.IsNullOrWhiteSpace(km.TenKm)) return (false, "Tên chương trình không được để trống.", 0);
            if (km.TyLeGiam <= 0 || km.TyLeGiam > 100) return (false, "Tỷ lệ giảm phải lớn hơn 0% và tối đa 100%.", 0);
            if (km.GiamToiDa.HasValue && km.GiamToiDa.Value < 0) return (false, "Mức giảm tối đa không được âm.", 0);
            if (km.DonHangToiThieu < 0) return (false, "Giá trị đơn hàng tối thiểu không được âm.", 0);
            if (km.SoLuong <= 0) return (false, "Số lượng mã phát hành phải lớn hơn 0.", 0);
            if (km.NgayBatDau > km.NgayKetThuc) return (false, "Ngày bắt đầu không được lớn hơn ngày kết thúc.", 0);

            km.MaCode = km.MaCode.Trim().ToUpper();
            km.TenKm = km.TenKm.Trim();
            km.DaSuDung = 0;

            bool existed = await _context.KhuyenMais.AnyAsync(k => k.MaCode == km.MaCode);
            if (existed) return (false, "Mã giảm giá này đã tồn tại trên hệ thống.", 0);

            _context.KhuyenMais.Add(km);
            await _context.SaveChangesAsync();
            return (true, "Tạo mã giảm giá thành công.", km.MaKm);
        }

        // UC07.03 - Vô hiệu hóa mã giảm giá
        public async Task<(bool Success, string Message)> DisableVoucherAsync(int id)
        {
            var km = await _context.KhuyenMais.FindAsync(id);
            if (km == null) return (false, "Mã giảm giá không tồn tại.");

            if (!km.TrangThai)
                return (false, $"Mã giảm giá '{km.MaCode}' hiện đã ở trạng thái vô hiệu.");

            km.TrangThai = false;
            await _context.SaveChangesAsync();
            return (true, $"Đã vô hiệu hóa mã giảm giá '{km.MaCode}'.");
        }

        // Tự động kiểm tra & tìm mã giảm giá tối ưu cho đơn hàng trực tuyến (UC04.01)
        public async Task<(KhuyenMai? Voucher, decimal DiscountAmount)> EvaluateBestVoucherAsync(decimal orderTotal)
        {
            var now = DateTime.Now;
            var activeVouchers = await _context.KhuyenMais
                .Where(k => k.TrangThai && 
                            k.NgayBatDau <= now && 
                            k.NgayKetThuc >= now && 
                            k.DaSuDung < k.SoLuong &&
                            orderTotal >= k.DonHangToiThieu)
                .ToListAsync();

            if (!activeVouchers.Any()) return (null, 0);

            KhuyenMai? best = null;
            decimal maxDiscount = 0;

            foreach (var v in activeVouchers)
            {
                decimal discount = (orderTotal * v.TyLeGiam) / 100m;
                if (v.GiamToiDa.HasValue && discount > v.GiamToiDa.Value)
                {
                    discount = v.GiamToiDa.Value;
                }

                if (discount > maxDiscount)
                {
                    maxDiscount = discount;
                    best = v;
                }
            }

            return (best, maxDiscount);
        }
    }
}
