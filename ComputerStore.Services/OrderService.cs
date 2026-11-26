using ComputerStore.Core.Entities;
using ComputerStore.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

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

        private async Task<IDbContextTransaction?> BeginTransactionIfSupportedAsync()
        {
            return _context.Database.IsRelational()
                ? await _context.Database.BeginTransactionAsync()
                : null;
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

            if (!ValidationHelper.IsValidPaymentMethod(paymentMethod))
            {
                return (false, "Phương thức thanh toán không hợp lệ.", null);
            }

            var staff = await _context.NguoiDungs.FindAsync(staffId);
            if (staff == null || !staff.TrangThai)
            {
                return (false, "Tài khoản nhân viên không hợp lệ hoặc đang bị khóa.", null);
            }

            if (customerId.HasValue && customerId.Value > 0)
            {
                bool customerExists = await _context.KhachHangs.AnyAsync(c => c.MaKh == customerId.Value);
                if (!customerExists)
                {
                    return (false, "Khách hàng không tồn tại.", null);
                }
            }
            else
            {
                customerId = null;
            }

            if (items.Any(i => i.Quantity <= 0))
            {
                return (false, "Số lượng mua phải lớn hơn 0.", null);
            }

            // Gộp các dòng trùng ProductId để kiểm tra tồn kho chính xác
            var consolidatedItems = items
                .GroupBy(i => i.ProductId)
                .Select(g => (ProductId: g.Key, Quantity: g.Sum(x => x.Quantity)))
                .ToList();

            var productMap = new Dictionary<int, SanPham>();
            foreach (var item in consolidatedItems)
            {
                var sp = await _context.SanPhams.FindAsync(item.ProductId);
                if (sp == null || !sp.TrangThai)
                {
                    return (false, $"Sản phẩm ID {item.ProductId} không khả dụng hoặc đã ngừng kinh doanh.", null);
                }

                if (!sp.KiemTraTonKho(item.Quantity))
                {
                    return (false, $"Sản phẩm '{sp.TenSp}' chỉ còn {sp.SoLuongTon} cái, không đủ đáp ứng.", null);
                }

                productMap[item.ProductId] = sp;
            }

            using var transaction = await BeginTransactionIfSupportedAsync();
            try
            {
                var order = new DonHang
                {
                    MaNd = staffId,
                    MaKh = customerId,
                    NgayDat = DateTime.Now,
                    TrangThai = "ChoThanhToan",
                    PhuongThucThanhToan = paymentMethod,
                    GhiChu = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim()
                };

                _context.DonHangs.Add(order);
                await _context.SaveChangesAsync(); // Lấy MaDh

                decimal subTotal = 0;

                foreach (var item in consolidatedItems)
                {
                    var sp = productMap[item.ProductId];
                    var detail = new ChiTietDonHang
                    {
                        MaDh = order.MaDh,
                        MaSp = item.ProductId,
                        SoLuong = item.Quantity,
                        DonGia = sp.GiaBan,
                        GiaVon = sp.GiaVon // Lưu giá vốn tại thời điểm bán
                    };
                    subTotal += detail.TinhThanhTien();
                    _context.ChiTietDonHangs.Add(detail);
                }

                order.TongTienHang = subTotal;

                // Tự động kiểm tra & áp dụng mã giảm giá hợp lệ tối ưu
                var (bestVoucher, discountAmount) = await _voucherService.EvaluateBestVoucherAsync(subTotal);
                if (bestVoucher != null)
                {
                    order.MaKm = bestVoucher.MaKm;
                    order.TienGiamGia = discountAmount;
                    order.TongTien = Math.Max(0, subTotal - discountAmount);
                }
                else
                {
                    order.TienGiamGia = 0;
                    order.TongTien = subTotal;
                }

                await _context.SaveChangesAsync();
                if (transaction != null) await transaction.CommitAsync();

                return (true, "Tạo đơn hàng thành công, sẵn sàng thanh toán.", order);
            }
            catch (Exception ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
                return (false, $"Lỗi tạo đơn hàng: {ex.Message}", null);
            }
        }

        // UC06.01 - Thanh toán đơn hàng (Transaction trừ kho, chuyển HoanTat, ghi nhận thanh toán)
        public async Task<(bool Success, string Message, ThanhToan? PaymentRecord)> ProcessPaymentAsync(
            int orderId,
            string paymentMethod,
            decimal receivedAmount,
            string? transactionTrace = null,
            bool markForReconciliation = false)
        {
            if (!ValidationHelper.IsValidPaymentMethod(paymentMethod))
            {
                return (false, "Phương thức thanh toán không hợp lệ.", null);
            }

            if (markForReconciliation && paymentMethod == "TienMat")
            {
                return (false, "Chỉ áp dụng trạng thái chờ đối soát cho thanh toán chuyển khoản hoặc thẻ.", null);
            }

            using var transaction = await BeginTransactionIfSupportedAsync();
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

                // Trường hợp E4 (UC06.01): Đã nhận chuyển khoản/thẻ nhưng cần đối soát, chưa chốt Hoàn tất
                if (markForReconciliation)
                {
                    var pendingPayment = new ThanhToan
                    {
                        MaDh = order.MaDh,
                        ThoiDiemThanhToan = DateTime.Now,
                        SoTien = receivedAmount > 0 ? receivedAmount : order.TongTien,
                        PhuongThuc = paymentMethod,
                        TrangThai = "ChoDoiSoat",
                        MaGiaoDich = string.IsNullOrWhiteSpace(transactionTrace) ? null : transactionTrace.Trim()
                    };
                    _context.ThanhToans.Add(pendingPayment);
                    order.PhuongThucThanhToan = paymentMethod;

                    await _context.SaveChangesAsync();
                    if (transaction != null) await transaction.CommitAsync();

                    return (true, "Đã ghi nhận giao dịch chờ đối soát. Đơn hàng giữ trạng thái Chờ thanh toán.", pendingPayment);
                }

                if (receivedAmount < order.TongTien)
                {
                    return (false, $"Số tiền thanh toán ({receivedAmount:N0}đ) chưa đủ so với tổng đơn ({order.TongTien:N0}đ).", null);
                }

                // Kiểm tra lại tồn kho 1 lần nữa tại thời điểm thanh toán
                foreach (var detail in order.ChiTietDonHangs)
                {
                    var sp = await _context.SanPhams.FindAsync(detail.MaSp);
                    if (sp == null || !sp.KiemTraTonKho(detail.SoLuong))
                    {
                        if (transaction != null) await transaction.RollbackAsync();
                        return (false, $"Sản phẩm ID {detail.MaSp} không đủ tồn kho để hoàn tất đơn.", null);
                    }

                    // Trừ tồn kho thực tế
                    sp.CapNhatTonKho(-detail.SoLuong);
                }

                // Ghi nhận lượt dùng mã giảm giá nếu có
                if (order.MaKm.HasValue && order.KhuyenMai != null)
                {
                    if (order.KhuyenMai.DaSuDung >= order.KhuyenMai.SoLuong)
                    {
                        if (transaction != null) await transaction.RollbackAsync();
                        return (false, $"Mã giảm giá '{order.KhuyenMai.MaCode}' đã hết lượt sử dụng.", null);
                    }
                    order.KhuyenMai.DaSuDung += 1;
                }

                // Chuyển trạng thái đơn hàng sang Hoàn tất
                order.CapNhatTrangThai("HoanTat");
                order.PhuongThucThanhToan = paymentMethod;

                // Ghi nhận bản ghi thanh toán
                var payment = new ThanhToan
                {
                    MaDh = order.MaDh,
                    SoTien = order.TongTien,
                    PhuongThuc = paymentMethod,
                    MaGiaoDich = string.IsNullOrWhiteSpace(transactionTrace) ? null : transactionTrace.Trim()
                };
                payment.XacNhanThanhToan();
                _context.ThanhToans.Add(payment);

                await _context.SaveChangesAsync();
                if (transaction != null) await transaction.CommitAsync();

                return (true, "Thanh toán thành công. Đã trừ kho và xuất hóa đơn.", payment);
            }
            catch (Exception ex)
            {
                if (transaction != null) await transaction.RollbackAsync();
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

            if (!order.HuyDon())
            {
                return (false, $"Không thể hủy đơn hàng đã ở trạng thái '{order.TrangThai}'.");
            }

            await _context.SaveChangesAsync();
            return (true, "Đã hủy đơn hàng thành công.");
        }

        // UC03.02 - Tra cứu đơn hàng theo quyền
        public async Task<List<DonHang>> GetOrdersAsync(
            int? staffId = null,
            string? status = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            int? currentUserId = null,
            string? currentUserRole = null)
        {
            if (fromDate.HasValue && toDate.HasValue && fromDate.Value > toDate.Value)
            {
                return new List<DonHang>();
            }

            // UC03.02: Bộ lọc nhân viên không được mở rộng quyền truy cập của Nhân viên
            if (currentUserRole != null && currentUserRole != "Admin")
            {
                staffId = currentUserId ?? -1;
            }

            var query = _context.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.NguoiDung)
                .Include(d => d.KhuyenMai)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                .Include(d => d.ThanhToans)
                .AsQueryable();

            if (staffId.HasValue && staffId.Value != 0)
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

        public async Task<DonHang?> GetOrderByIdAsync(int orderId, int? currentUserId = null, string? currentUserRole = null)
        {
            var order = await _context.DonHangs
                .Include(d => d.KhachHang)
                .Include(d => d.NguoiDung)
                .Include(d => d.KhuyenMai)
                .Include(d => d.ChiTietDonHangs)
                    .ThenInclude(ct => ct.SanPham)
                .Include(d => d.ThanhToans)
                .FirstOrDefaultAsync(d => d.MaDh == orderId);

            if (order != null && currentUserRole != null && currentUserRole != "Admin")
            {
                if (!currentUserId.HasValue || order.MaNd != currentUserId.Value)
                {
                    return null;
                }
            }

            return order;
        }
    }
}
