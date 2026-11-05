using ComputerStore.Core.Entities;
using ComputerStore.Data;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.Services
{
    public class InventoryService
    {
        private readonly ComputerStoreContext _context;

        public InventoryService(ComputerStoreContext context)
        {
            _context = context;
        }

        // UC09.01 - Tra cứu tồn kho
        public async Task<List<SanPham>> GetInventoryListAsync(string? keyword = null, bool warningOnly = false)
        {
            var query = _context.SanPhams
                .Include(s => s.LoaiSanPham)
                .Include(s => s.ThuongHieu)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(keyword))
            {
                string kw = keyword.Trim().ToLower();
                query = query.Where(s => s.TenSp.ToLower().Contains(kw));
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

        // UC09.04 - Thêm phiếu nhập kho & Tự động tăng tồn kho (Transaction)
        public async Task<(bool Success, string Message, int ReceiptId)> CreateImportReceiptAsync(
            int staffId, 
            int supplierId, 
            List<(int ProductId, int Quantity, decimal ImportPrice)> items)
        {
            if (items == null || !items.Any())
            {
                return (false, "Phiếu nhập phải có ít nhất một sản phẩm.", 0);
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var receipt = new PhieuNhap
                {
                    MaNd = staffId,
                    MaNcc = supplierId,
                    NgayNhap = DateTime.Now,
                    TrangThai = "HoanTat",
                    TongTien = 0
                };

                _context.PhieuNhaps.Add(receipt);
                await _context.SaveChangesAsync(); // Lấy MaPn

                decimal total = 0;

                foreach (var item in items)
                {
                    if (item.Quantity <= 0)
                    {
                        await transaction.RollbackAsync();
                        return (false, "Số lượng nhập phải lớn hơn 0.", 0);
                    }
                    if (item.ImportPrice < 0)
                    {
                        await transaction.RollbackAsync();
                        return (false, "Đơn giá nhập không được âm.", 0);
                    }

                    var sp = await _context.SanPhams.FindAsync(item.ProductId);
                    if (sp == null)
                    {
                        await transaction.RollbackAsync();
                        return (false, $"Sản phẩm ID {item.ProductId} không tồn tại.", 0);
                    }

                    decimal lineTotal = item.Quantity * item.ImportPrice;
                    total += lineTotal;

                    // Thêm dòng chi tiết
                    var detail = new ChiTietPhieuNhap
                    {
                        MaPn = receipt.MaPn,
                        MaSp = item.ProductId,
                        SoLuong = item.Quantity,
                        DonGiaNhap = item.ImportPrice,
                        ThanhTien = lineTotal
                    };
                    _context.ChiTietPhieuNhaps.Add(detail);

                    // Tăng tồn kho thực tế đúng 1 lần
                    sp.SoLuongTon += item.Quantity;

                    // Cập nhật giá vốn mới nhất hoặc bình quân
                    sp.GiaVon = item.ImportPrice;
                    // Tự động tính lại giá bán gợi ý nếu có tỷ lệ lợi nhuận
                    if (sp.TyLeLoiNhuan > 0)
                    {
                        sp.GiaBan = sp.GiaVon * (1 + sp.TyLeLoiNhuan);
                    }
                }

                receipt.TongTien = total;
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
                return (true, "Tạo phiếu nhập và cập nhật tồn kho thành công.", receipt.MaPn);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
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
