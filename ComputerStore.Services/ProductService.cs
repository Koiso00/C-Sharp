using ComputerStore.Core.Entities;
using ComputerStore.Data;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.Services
{
    public class ProductService
    {
        private readonly ComputerStoreContext _context;

        public ProductService(ComputerStoreContext context)
        {
            _context = context;
        }

        public static bool IsValidPriceRange(decimal? minPrice, decimal? maxPrice)
        {
            if (minPrice.HasValue && minPrice.Value < 0) return false;
            if (maxPrice.HasValue && maxPrice.Value < 0) return false;
            if (minPrice.HasValue && maxPrice.HasValue && minPrice.Value > maxPrice.Value) return false;
            return true;
        }

        public async Task<List<SanPham>> GetProductsAsync(
            string? keyword = null,
            int? categoryId = null,
            int? brandId = null,
            bool activeOnly = false,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            bool? isActive = null)
        {
            if (!IsValidPriceRange(minPrice, maxPrice))
            {
                return new List<SanPham>();
            }

            var query = _context.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.ThuongHieu)
                .AsQueryable();

            if (activeOnly)
            {
                query = query.Where(s => s.TrangThai);
            }
            else if (isActive.HasValue)
            {
                query = query.Where(s => s.TrangThai == isActive.Value);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim().ToLower();
                bool hasCodeId = ValidationHelper.TryParseCodeId(keyword, "SP", out int productId);
                query = query.Where(s => s.TenSp.ToLower().Contains(kw) ||
                                         (s.ThongSoKyThuat != null && s.ThongSoKyThuat.ToLower().Contains(kw)) ||
                                         (hasCodeId && s.MaSp == productId));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(s => s.MaLoai == categoryId.Value);
            }

            if (brandId.HasValue && brandId.Value > 0)
            {
                query = query.Where(s => s.MaTh == brandId.Value);
            }

            if (minPrice.HasValue)
            {
                query = query.Where(s => s.GiaBan >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(s => s.GiaBan <= maxPrice.Value);
            }

            return await query.OrderByDescending(s => s.MaSp).ToListAsync();
        }

        public async Task<SanPham?> GetProductByIdAsync(int id)
        {
            return await _context.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.ThuongHieu)
                .FirstOrDefaultAsync(s => s.MaSp == id);
        }

        private async Task<(bool IsValid, string ErrorMessage)> ValidateProductAsync(SanPham sp)
        {
            if (string.IsNullOrWhiteSpace(sp.TenSp)) return (false, "Tên sản phẩm không được để trống.");
            if (sp.GiaVon < 0) return (false, "Giá vốn không được âm.");
            if (sp.TyLeLoiNhuan < 0) return (false, "Tỷ lệ lợi nhuận không được âm.");
            if (sp.GiaBan <= 0) return (false, "Giá bán phải lớn hơn 0.");
            if (sp.NguongCanhBao < 0) return (false, "Ngưỡng cảnh báo tồn kho không được âm.");

            bool categoryExists = await _context.LoaiSanPhams.AnyAsync(l => l.MaLoai == sp.MaLoai);
            if (!categoryExists) return (false, "Nhóm hàng không tồn tại.");

            bool brandExists = await _context.ThuongHieus.AnyAsync(t => t.MaTh == sp.MaTh);
            if (!brandExists) return (false, "Thương hiệu không tồn tại.");

            return (true, string.Empty);
        }

        public async Task<(bool Success, string Message, int ProductId)> AddProductAsync(SanPham sp)
        {
            var (isValid, errorMsg) = await ValidateProductAsync(sp);
            if (!isValid) return (false, errorMsg, 0);

            sp.TenSp = sp.TenSp.Trim();
            sp.DonViTinh = string.IsNullOrWhiteSpace(sp.DonViTinh) ? "Cái" : sp.DonViTinh.Trim();
            sp.HinhAnh = string.IsNullOrWhiteSpace(sp.HinhAnh) ? null : sp.HinhAnh.Trim();
            sp.MoTa = string.IsNullOrWhiteSpace(sp.MoTa) ? null : sp.MoTa.Trim();
            sp.ThongSoKyThuat = string.IsNullOrWhiteSpace(sp.ThongSoKyThuat) ? null : sp.ThongSoKyThuat.Trim();
            // UC02.02: Thêm danh mục sản phẩm không thay cho nhập kho
            sp.SoLuongTon = 0;

            _context.SanPhams.Add(sp);
            await _context.SaveChangesAsync();
            return (true, "Thêm sản phẩm thành công.", sp.MaSp);
        }

        public async Task<(bool Success, string Message)> UpdateProductAsync(SanPham sp)
        {
            var (isValid, errorMsg) = await ValidateProductAsync(sp);
            if (!isValid) return (false, errorMsg);

            var existing = await _context.SanPhams.FindAsync(sp.MaSp);
            if (existing == null) return (false, "Sản phẩm không tồn tại.");

            existing.TenSp = sp.TenSp.Trim();
            existing.DonViTinh = string.IsNullOrWhiteSpace(sp.DonViTinh) ? "Cái" : sp.DonViTinh.Trim();
            existing.MaLoai = sp.MaLoai;
            existing.MaTh = sp.MaTh;
            existing.GiaVon = sp.GiaVon;
            existing.TyLeLoiNhuan = sp.TyLeLoiNhuan;
            existing.GiaBan = sp.GiaBan;
            existing.NguongCanhBao = sp.NguongCanhBao;
            existing.HinhAnh = string.IsNullOrWhiteSpace(sp.HinhAnh) ? null : sp.HinhAnh.Trim();
            existing.MoTa = string.IsNullOrWhiteSpace(sp.MoTa) ? null : sp.MoTa.Trim();
            existing.ThongSoKyThuat = string.IsNullOrWhiteSpace(sp.ThongSoKyThuat) ? null : sp.ThongSoKyThuat.Trim();
            existing.TrangThai = sp.TrangThai;

            await _context.SaveChangesAsync();
            return (true, "Cập nhật sản phẩm thành công.");
        }

        // UC02.04 - Ẩn sản phẩm ngừng kinh doanh
        public async Task<(bool Success, string Message)> HideProductAsync(int id)
        {
            var sp = await _context.SanPhams.FindAsync(id);
            if (sp == null) return (false, "Sản phẩm không tồn tại.");
            if (!sp.TrangThai) return (false, "Sản phẩm hiện đã ở trạng thái Ẩn.");

            sp.XoaMem();
            await _context.SaveChangesAsync();
            return (true, "Đã ẩn sản phẩm khỏi danh sách bán hàng.");
        }

        public async Task<(bool Success, string Message)> ToggleHideProductAsync(int id)
        {
            var sp = await _context.SanPhams.FindAsync(id);
            if (sp == null) return (false, "Sản phẩm không tồn tại.");

            sp.TrangThai = !sp.TrangThai;
            await _context.SaveChangesAsync();
            return (true, sp.TrangThai ? "Đã mở kinh doanh lại sản phẩm." : "Đã ẩn sản phẩm khỏi bán hàng.");
        }

        public async Task<List<LoaiSanPham>> GetCategoriesAsync()
        {
            return await _context.LoaiSanPhams.Where(l => l.TrangThai).ToListAsync();
        }

        public async Task<List<ThuongHieu>> GetBrandsAsync()
        {
            return await _context.ThuongHieus.ToListAsync();
        }
    }
}
