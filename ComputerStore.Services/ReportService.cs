using ComputerStore.Core.Entities;
using ComputerStore.Data;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.Services
{
    public class ReportService
    {
        private readonly ComputerStoreContext _context;

        public ReportService(ComputerStoreContext context)
        {
            _context = context;
        }

        // UC08.01 - Báo cáo doanh thu theo ngày/tháng/năm
        public async Task<List<RevenueReportItem>> GetRevenueReportAsync(DateTime fromDate, DateTime toDate)
        {
            // Chỉ tính các đơn hàng ở trạng thái 'HoanTat'
            var orders = await _context.DonHangs
                .Where(d => d.TrangThai == "HoanTat" && d.NgayDat >= fromDate && d.NgayDat <= toDate)
                .ToListAsync();

            var result = orders
                .GroupBy(d => d.NgayDat.Date)
                .Select(g => new RevenueReportItem
                {
                    Date = g.Key,
                    OrderCount = g.Count(),
                    TotalRevenue = g.Sum(d => d.TongTien)
                })
                .OrderBy(r => r.Date)
                .ToList();

            return result;
        }

        // UC08.02 - Báo cáo Nhập - Bán - Tồn
        public async Task<List<StockMovementReportItem>> GetStockMovementReportAsync(DateTime fromDate, DateTime toDate)
        {
            var products = await _context.SanPhams
                .Include(s => s.LoaiSanPham)
                .ToListAsync();

            var importedItems = await _context.ChiTietPhieuNhaps
                .Include(ct => ct.PhieuNhap)
                .Where(ct => ct.PhieuNhap.NgayNhap >= fromDate && ct.PhieuNhap.NgayNhap <= toDate)
                .GroupBy(ct => ct.MaSp)
                .Select(g => new { ProductId = g.Key, TotalImported = g.Sum(x => x.SoLuong) })
                .ToDictionaryAsync(x => x.ProductId, x => x.TotalImported);

            var soldItems = await _context.ChiTietDonHangs
                .Include(ct => ct.DonHang)
                .Where(ct => ct.DonHang.TrangThai == "HoanTat" && ct.DonHang.NgayDat >= fromDate && ct.DonHang.NgayDat <= toDate)
                .GroupBy(ct => ct.MaSp)
                .Select(g => new { ProductId = g.Key, TotalSold = g.Sum(x => x.SoLuong) })
                .ToDictionaryAsync(x => x.ProductId, x => x.TotalSold);

            var list = new List<StockMovementReportItem>();
            foreach (var p in products)
            {
                importedItems.TryGetValue(p.MaSp, out int imported);
                soldItems.TryGetValue(p.MaSp, out int sold);

                list.Add(new StockMovementReportItem
                {
                    ProductId = p.MaSp,
                    ProductName = p.TenSp,
                    CategoryName = p.LoaiSanPham?.TenLoai ?? "",
                    ImportedQuantity = imported,
                    SoldQuantity = sold,
                    CurrentStock = p.SoLuongTon,
                    WarningThreshold = p.NguongCanhBao,
                    IsLowStock = p.SoLuongTon <= p.NguongCanhBao
                });
            }

            return list;
        }

        // UC08.03 - Báo cáo Top sản phẩm bán chạy
        public async Task<List<TopSellingProductItem>> GetTopSellingProductsAsync(DateTime fromDate, DateTime toDate, int top = 10)
        {
            var topProducts = await _context.ChiTietDonHangs
                .Include(ct => ct.DonHang)
                .Include(ct => ct.SanPham)
                .Where(ct => ct.DonHang.TrangThai == "HoanTat" && ct.DonHang.NgayDat >= fromDate && ct.DonHang.NgayDat <= toDate)
                .GroupBy(ct => new { ct.MaSp, ct.SanPham.TenSp })
                .Select(g => new TopSellingProductItem
                {
                    ProductId = g.Key.MaSp,
                    ProductName = g.Key.TenSp,
                    QuantitySold = g.Sum(x => x.SoLuong),
                    Revenue = g.Sum(x => x.ThanhTien)
                })
                .OrderByDescending(x => x.QuantitySold)
                .Take(top)
                .ToListAsync();

            return topProducts;
        }

        // UC06.03 - Đối soát và theo dõi thanh toán theo phương thức
        public async Task<PaymentReconciliationReport> GetPaymentReconciliationAsync(DateTime fromDate, DateTime toDate)
        {
            var payments = await _context.ThanhToans
                .Where(t => t.ThoiDiemThanhToan >= fromDate && t.ThoiDiemThanhToan <= toDate)
                .ToListAsync();

            var report = new PaymentReconciliationReport
            {
                TotalCash = payments.Where(p => p.PhuongThuc == "TienMat" && p.TrangThai == "ThanhCong").Sum(p => p.SoTien),
                TotalBankTransfer = payments.Where(p => p.PhuongThuc == "ChuyenKhoan" && p.TrangThai == "ThanhCong").Sum(p => p.SoTien),
                TotalCard = payments.Where(p => p.PhuongThuc == "The" && p.TrangThai == "ThanhCong").Sum(p => p.SoTien),
                Payments = payments
            };

            report.GrandTotal = report.TotalCash + report.TotalBankTransfer + report.TotalCard;
            return report;
        }
    }

    public class RevenueReportItem
    {
        public DateTime Date { get; set; }
        public int OrderCount { get; set; }
        public decimal TotalRevenue { get; set; }
    }

    public class StockMovementReportItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public string CategoryName { get; set; } = string.Empty;
        public int ImportedQuantity { get; set; }
        public int SoldQuantity { get; set; }
        public int CurrentStock { get; set; }
        public int WarningThreshold { get; set; }
        public bool IsLowStock { get; set; }
    }

    public class TopSellingProductItem
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int QuantitySold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class PaymentReconciliationReport
    {
        public decimal TotalCash { get; set; }
        public decimal TotalBankTransfer { get; set; }
        public decimal TotalCard { get; set; }
        public decimal GrandTotal { get; set; }
        public List<ThanhToan> Payments { get; set; } = new List<ThanhToan>();
    }
}
