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

        public async Task<List<SanPham>> GetProductsAsync(string? keyword = null, int? categoryId = null, int? brandId = null, bool activeOnly = false)
        {
            var query = _context.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.ThuongHieu)
                .AsQueryable();

            if (activeOnly)
            {
                query = query.Where(s => s.TrangThai);
            }

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim().ToLower();
                query = query.Where(s => s.TenSp.ToLower().Contains(kw) || 
                                         (s.ThongSoKyThuat != null && s.ThongSoKyThuat.ToLower().Contains(kw)));
            }

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                query = query.Where(s => s.MaLoai == categoryId.Value);
            }

            if (brandId.HasValue && brandId.Value > 0)
            {
                query = query.Where(s => s.MaTh == brandId.Value);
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

        public async Task<(bool Success, string Message, int ProductId)> AddProductAsync(SanPham sp)
        {
            if (string.IsNullOrWhiteSpace(sp.TenSp)) return (false, "Tên sản phẩm không được để trống.", 0);
            if (sp.GiaVon < 0) return (false, "Giá vốn không được âm.", 0);
            if (sp.GiaBan < 0) return (false, "Giá bán không được âm.", 0);

            _context.SanPhams.Add(sp);
            await _context.SaveChangesAsync();
            return (true, "Thêm sản phẩm thành công.", sp.MaSp);
        }

        public async Task<(bool Success, string Message)> UpdateProductAsync(SanPham sp)
        {
            var existing = await _context.SanPhams.FindAsync(sp.MaSp);
            if (existing == null) return (false, "Sản phẩm không tồn tại.");

            existing.TenSp = sp.TenSp;
            existing.DonViTinh = sp.DonViTinh;
            existing.MaLoai = sp.MaLoai;
            existing.MaTh = sp.MaTh;
            existing.GiaVon = sp.GiaVon;
            existing.TyLeLoiNhuan = sp.TyLeLoiNhuan;
            existing.GiaBan = sp.GiaBan;
            existing.NguongCanhBao = sp.NguongCanhBao;
            existing.HinhAnh = sp.HinhAnh;
            existing.MoTa = sp.MoTa;
            existing.ThongSoKyThuat = sp.ThongSoKyThuat;
            existing.TrangThai = sp.TrangThai;

            await _context.SaveChangesAsync();
            return (true, "Cập nhật sản phẩm thành công.");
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
