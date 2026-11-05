using ComputerStore.Core.Entities;
using ComputerStore.Data;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.Services
{
    public class OrderService
    {
        private readonly ComputerStoreContext _context;
        private readonly VoucherService _voucherService;

        public OrderService(ComputerStoreContext context, VoucherService voucherService)
        {
            _context = context;
            _voucherService = voucherService;
        }

        // UC03.01 - Lập đơn hàng tại quầy (Trạng thái: ChoThanhToan, Chưa trừ tồn kho)
        public async Task<(bool Success, string Message, DonHang? Order)> CreateOrderAsync(
            int staffId,
            int? customerId,
            List<(int ProductId, int Quantity)> items,
            string paymentMethod = "TienMat",
            string? notes = null)
        {
            if (items == null || !items.Any())
            {
                return (false, "Đơn hàng phải có ít nhất một sản phẩm.", null);
            }

            // 1. Kiểm tra tồn kho khả dụng
            foreach (var item in items)
            {
                if (item.Quantity <= 0) return (false, "Số lượng mua phải lớn hơn 0.", null);

                var sp = await _context.SanPhams.FindAsync(item.ProductId);
                if (sp == null || !sp.TrangThai)
                {
                    return (false, $"Sản phẩm ID {item.ProductId} không khả dụng hoặc đã ngừng kinh doanh.", null);
                }

                if (sp.SoLuongTon < item.Quantity)
                {
                    return (false, $"Sản phẩm '{sp.TenSp}' chỉ còn {sp.SoLuongTon} cái, không đủ đáp ứng.", null);
                }
            }

            // 2. Tạo đơn hàng và tính thành tiền
            var order = new DonHang
            {
                MaNd = staffId,
                MaKh = customerId,
                NgayDat = DateTime.Now,
                TrangThai = "ChoThanhToan",
                PhuongThucThanhToan = paymentMethod,
                GhiChu = notes
            };

            _context.DonHangs.Add(order);
            await _context.SaveChangesAsync(); // Lấy MaDh

            decimal subTotal = 0;

            foreach (var item in items)
            {
                var sp = await _context.SanPhams.FindAsync(item.ProductId);
                decimal lineTotal = item.Quantity * sp!.GiaBan;
                subTotal += lineTotal;

                var detail = new ChiTietDonHang
                {
                    MaDh = order.MaDh,
                    MaSp = item.ProductId,
                    SoLuong = item.Quantity,
                    DonGia = sp.GiaBan,
                    GiaVon = sp.GiaVon, // Lưu giá vốn tại thời điểm bán
                    ThanhTien = lineTotal
                };
                _context.ChiTietDonHangs.Add(detail);
            }

            order.TongTienHang = subTotal;

            // 3. Tự động kiểm tra & áp dụng mã giảm giá hợp lệ tối ưu
            var (bestVoucher, discountAmount) = await _voucherService.EvaluateBestVoucherAsync(subTotal);
            if (bestVoucher != null)
            {
                order.MaKm = bestVoucher.MaKm;
                order.TienGiamGia = discountAmount;
                order.TongTien = subTotal - discountAmount;
            }
            else
            {
                order.TienGiamGia = 0;
                order.TongTien = subTotal;
            }

            await _context.SaveChangesAsync();
            return (true, "Tạo đơn hàng thành công, sẵn sàng thanh toán.", order);
        }

        // UC06.01 - Thanh toán đơn hàng (Transaction trừ kho, chuyển HoanTat, ghi nhận thanh toán)
        public async Task<(bool Success, string Message, ThanhToan? PaymentRecord)> ProcessPaymentAsync(
            int orderId, 
            string paymentMethod, 
            decimal receivedAmount, 
            string? transactionTrace = null)
        {
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var order = await _context.DonHangs
                    .Include(d => d.ChiTietDonHangs)
                    .Include(d => d.KhuyenMai)
                    .FirstOrDefaultAsync(d => d.MaDh == orderId);

                if (order == null) return (false, "Đơn hàng không tồn tại.", null);

                if (order.TrangThai != "ChoThanhToan")
                {
                    return (false, $"Đơn hàng đang ở trạng thái '{order.TrangThai}', không thể thanh toán.", null);
                }

                if (receivedAmount < order.TongTien)
                {
                    return (false, $"Số tiền thanh toán ({receivedAmount:N0}đ) chưa đủ so với tổng đơn ({order.TongTien:N0}đ).", null);
                }

                // Kiểm tra lại tồn kho 1 lần nữa tại thời điểm thanh toán
                foreach (var detail in order.ChiTietDonHangs)
                {
                    var sp = await _context.SanPhams.FindAsync(detail.MaSp);
                    if (sp == null || sp.SoLuongTon < detail.SoLuong)
                    {
                        await transaction.RollbackAsync();
                        return (false, $"Sản phẩm ID {detail.MaSp} không đủ tồn kho để hoàn tất đơn.", null);
                    }

                    // Trừ tồn kho thực tế
                    sp.SoLuongTon -= detail.SoLuong;
                }

                // Ghi nhận lượt dùng mã giảm giá nếu có
                if (order.MaKm.HasValue && order.KhuyenMai != null)
                {
                    order.KhuyenMai.DaSuDung += 1;
                }

                // Chuyển trạng thái đơn hàng sang Hoàn tất
                order.TrangThai = "HoanTat";
                order.PhuongThucThanhToan = paymentMethod;

                // Ghi nhận bản ghi thanh toán
                var payment = new ThanhToan
                {
                    MaDh = order.MaDh,
                    ThoiDiemThanhToan = DateTime.Now,
                    SoTien = order.TongTien,
                    PhuongThuc = paymentMethod,
                    TrangThai = "ThanhCong",
                    MaGiaoDich = transactionTrace
                };
                _context.ThanhToans.Add(payment);

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return (true, "Thanh toán thành công. Đã trừ kho và xuất hóa đơn.", payment);
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return (false, $"Lỗi thanh toán: {ex.Message}", null);
            }
        }

        // UC03.03 - Hủy đơn chờ thanh toán
        public async Task<(bool Success, string Message)> CancelOrderAsync(int orderId, int userId, string userRole)
        {
            var order = await _context.DonHangs.FindAsync(orderId);
            if (order == null) return (false, "Đơn hàng không tồn tại.");

            // Kiểm tra quyền: Nhân viên chỉ được hủy đơn do chính mình lập
            if (userRole != "Admin" && order.MaNd != userId)
            {
                return (false, "Bạn không có quyền hủy đơn hàng do nhân viên khác lập.");
            }

            if (order.TrangThai != "ChoThanhToan")
            {
                return (false, $"Không thể hủy đơn hàng đã ở trạng thái '{order.TrangThai}'.");
            }

            // Vì đơn chờ chưa trừ tồn kho nên chỉ cần đổi trạng thái sang DaHuy
            order.TrangThai = "DaHuy";
            await _context.SaveChangesAsync();
            return (true, "Đã hủy đơn hàng thành công.");
        }

        // UC03.02 - Tra cứu đơn hàng theo quyền
        public async Task<List<DonHang>> GetOrdersAsync(int? staffId = null, string? status = null, DateTime? fromDate = null, DateTime? toDate = null)
        {
            var query = _context.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.NguoiDung)
                .Include(d => d.KhuyenMai)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                .Include(d => d.ThanhToans)
                .AsQueryable();

            if (staffId.HasValue && staffId.Value > 0)
            {
                query = query.Where(d => d.MaNd == staffId.Value);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(d => d.TrangThai == status);
            }

            if (fromDate.HasValue)
            {
                query = query.Where(d => d.NgayDat >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                query = query.Where(d => d.NgayDat <= toDate.Value);
            }

            return await query.OrderByDescending(d => d.NgayDat).ToListAsync();
        }

        public async Task<DonHang?> GetOrderByIdAsync(int orderId)
        {
            return await _context.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.NguoiDung)
                .Include(d => d.KhuyenMai)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                .Include(d => d.ThanhToans)
                .FirstOrDefaultAsync(d => d.MaDh == orderId);
        }
    }
}
