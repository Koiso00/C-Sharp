using ComputerStore.Core.Entities;
using ComputerStore.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ComputerStore.Services
{
    public class InventoryService
    {
        private readonly ComputerStoreContext _context;

        public InventoryService(ComputerStoreContext context)
        {
            _context = context;
        }

        private async Task<IDbContextTransaction?> BeginTransactionIfSupportedAsync()
        {
            return _context.Database.IsRelational()
                ? await _context.Database.BeginTransactionAsync()
                : null;
        }

        // UC09.01 - Tra cứu tồn kho (theo tên hoặc mã sản phẩm)
        public async Task<List<SanPham>> GetInventoryListAsync(string? keyword = null, bool warningOnly = false, bool activeOnly = false)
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
                bool hasCodeId = ValidationHelper.TryParseCodeId(keyword, "SP", out int productId);
                query = query.Where(s => s.TenSp.ToLower().Contains(kw) ||
                                         (hasCodeId && s.MaSp == productId));
            }

            if (warningOnly)
            {
                // Tồn kho <= Ngưỡng cảnh báo
                query = query.Where(s => s.SoLuongTon <= s.NguongCanhBao);
            }

            return await query.OrderBy(s => s.SoLuongTon).ToListAsync();
        }

        // UC09.02 - Lấy danh sách sản phẩm cảnh báo tồn
        public async Task<List<SanPham>> GetStockWarningsAsync()
        {
            return await _context.SanPhams
                .Include(s => s.LoaiSanPham)
                .Where(s => s.SoLuongTon <= s.NguongCanhBao && s.TrangThai)
                .OrderBy(s => s.SoLuongTon)
                .ToListAsync();
        }

        // UC09.03 - Thiết lập ngưỡng cảnh báo
        public async Task<(bool Success, string Message)> UpdateWarningThresholdAsync(int productId, int newThreshold)
        {
            if (newThreshold < 0) return (false, "Ngưỡng cảnh báo không được âm.");

            var sp = await _context.SanPhams.FindAsync(productId);
            if (sp == null) return (false, "Sản phẩm không tồn tại.");

            sp.NguongCanhBao = newThreshold;
            await _context.SaveChangesAsync();
            return (true, "Đã cập nhật ngưỡng cảnh báo.");
        }

        // UC09.04 - Thêm phiếu nhập kho & Tự động tăng tồn kho (Transaction + Giá vốn bình quân)
        public async Task<(bool Success, string Message, int ReceiptId)> CreateImportReceiptAsync(
            int staffId,
            int supplierId,
            List<(int ProductId, int Quantity, decimal ImportPrice)> items)
        {
            if (items == null || !items.Any())
            {
                return (false, "Phiếu nhập phải có ít nhất một sản phẩm.", 0);
            }

            var staffExists = await _context.NguoiDungs.AnyAsync(u => u.MaNd == staffId && u.TrangThai);
            if (!staffExists)
            {
                return (false, "Tài khoản người lập phiếu không hợp lệ.", 0);
            }

            var supplierExists = await _context.NhaCungCaps.AnyAsync(n => n.MaNcc == supplierId);
            if (!supplierExists)
            {
                return (false, "Nhà cung cấp không tồn tại.", 0);
            }

            foreach (var item in items)
            {
                if (item.Quantity <= 0) return (false, "Số lượng nhập phải lớn hơn 0.", 0);
                if (item.ImportPrice < 0) return (false, "Đơn giá nhập không được âm.", 0);
            }

            using var transaction = await BeginTransactionIfSupportedAsync();
            try
            {
                var receipt = new PhieuNhap
                {
                    MaNd = staffId,
                    MaNcc = supplierId,
                    NgayNhap = DateTime.Now,
                    TongTien = 0
                };
                receipt.ChotPhieu();

                _context.PhieuNhaps.Add(receipt);
                await _context.SaveChangesAsync(); // Lấy MaPn

                decimal total = 0;

                foreach (var item in items)
                {
                    var sp = await _context.SanPhams.FindAsync(item.ProductId);
                    if (sp == null)
                    {
                        if (transaction != null) await transaction.RollbackAsync();
                        return (false, $"Sản phẩm ID {item.ProductId} không tồn tại trong hệ thống.", 0);
                    }

                    // Thêm dòng chi tiết
                    var detail = new ChiTietPhieuNhap
                    {
                        MaPn = receipt.MaPn,
                        MaSp = item.ProductId,
                        SoLuong = item.Quantity,
                        DonGiaNhap = item.ImportPrice
                    };
                    total += detail.TinhThanhTien();
                    _context.ChiTietPhieuNhaps.Add(detail);

                    // Cập nhật giá vốn bình quân gia quyền trước khi cộng tồn kho
                    sp.CapNhatGiaVonBinhQuan(item.ImportPrice, item.Quantity);
                    // Tăng tồn kho thực tế đúng 1 lần
                    sp.CapNhatTonKho(item.Quantity);
                    // Tự động tính lại giá bán gợi ý nếu có tỷ lệ lợi nhuận
                    if (sp.TyLeLoiNhuan > 0)
                    {
                        sp.TinhGiaBan();
                    }
                }

                receipt.TongTien = total;
                await _context.SaveChangesAsync();

                if (transaction != null) await transaction.CommitAsync();
                return (true, "Tạo phiếu nhập và cập nhật tồn kho thành công.", receipt.MaPn);
            }
            catch (Exception ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
                return (false, $"Lỗi nhập kho: {ex.Message}", 0);
            }
        }

        public async Task<List<PhieuNhap>> GetImportReceiptsAsync()
        {
            return await _context.PhieuNhaps
                .Include(p => p.NhaCungCap)
                .Include(p => p.NguoiDung)
                .Include(p => p.ChiTietPhieuNhaps)
                    .ThenInclude(ct => ct.SanPham)
                .OrderByDescending(p => p.NgayNhap)
                .ToListAsync();
        }

        public async Task<List<NhaCungCap>> GetSuppliersAsync()
        {
            return await _context.NhaCungCaps.ToListAsync();
        }
    }
}
