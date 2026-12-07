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
                ? await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable)
                : null;
        }

        public async Task<(bool Success, string Message, DonHang? Order)> CreateCustomerOrderAsync(int userId, int customerId, List<(int ProductId, int Quantity)> items, string method, string address, string? notes = null)
        {
            var user = await _context.NguoiDungs.FindAsync(userId);
            var customer = await _context.KhachHangs.FirstOrDefaultAsync(k => k.MaKh == customerId && k.MaNd == userId);
            if (user == null || !user.TrangThai || user.VaiTro != "KhachHang" || customer == null)
                return (false, "Tài khoản khách hàng không hợp lệ.", null);
            if ((method != "COD" && method != "TienMat" && method != "ChuyenKhoan") || string.IsNullOrWhiteSpace(address))
                return (false, "Thông tin giao hàng hoặc phương thức thanh toán không hợp lệ.", null);
            if (notes?.Trim().Length > 1000) return (false, "Ghi chú không được quá 1000 ký tự.", null);

            string paymentMethod = method == "COD" ? "TienMat" : method;
            string deliveryNote = $"[Đơn đặt Online] Giao đến: {address.Trim()} ({(method == "ChuyenKhoan" ? "Chuyển khoản" : "COD")})";
            string fullNotes = string.IsNullOrWhiteSpace(notes) ? deliveryNote : $"{deliveryNote} | {notes.Trim()}";
            return await CreateOrderAsync(userId, customer.MaKh, items, paymentMethod, notes: fullNotes);
        }

        // UC04.01 - Khởi tạo đơn hàng (Trạng thái: ChoThanhToan, Chưa trừ tồn kho)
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
                return (false, "Tài khoản người dùng không hợp lệ hoặc đang bị khóa.", null);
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
            bool markForReconciliation = false,
            int? adminId = null)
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
                    .Include(d => d.NguoiDung)
                    .FirstOrDefaultAsync(d => d.MaDh == orderId);

                if (order == null) return (false, "Đơn hàng không tồn tại.", null);

                if (order.NguoiDung?.VaiTro == "KhachHang" &&
                    (!adminId.HasValue || !await _context.NguoiDungs.AnyAsync(u => u.MaNd == adminId.Value && u.VaiTro == "Admin" && u.TrangThai)))
                    return (false, "Chỉ quản trị viên đang hoạt động được xử lý đơn trực tuyến.", null);

                if (order.TrangThai != "ChoThanhToan")
                {
                    return (false, $"Đơn hàng đang ở trạng thái '{order.TrangThai}', không thể thanh toán.", null);
                }

                // Trường hợp E3 (UC06.01): Đã nhận chuyển khoản/thẻ nhưng cần đối soát, chưa chốt Hoàn tất
                if (markForReconciliation)
                {
                    if (await _context.ThanhToans.AnyAsync(p => p.MaDh == orderId && p.TrangThai == "ChoDoiSoat"))
                        return (false, "Đơn đã có giao dịch chờ đối soát.", null);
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
                var productsToUpdate = new List<(SanPham Product, int Quantity)>();
                foreach (var detail in order.ChiTietDonHangs)
                {
                    var sp = await _context.SanPhams.FindAsync(detail.MaSp);
                    if (sp == null || !sp.KiemTraTonKho(detail.SoLuong))
                    {
                        if (transaction != null) await transaction.RollbackAsync();
                        return (false, $"Sản phẩm ID {detail.MaSp} không đủ tồn kho để hoàn tất đơn.", null);
                    }

                    productsToUpdate.Add((sp, detail.SoLuong));
                }

                // Ghi nhận lượt dùng mã giảm giá nếu có
                if (order.MaKm.HasValue && order.KhuyenMai != null)
                {
                    if (!order.KhuyenMai.KiemTraHopLe(order.TongTienHang) || order.KhuyenMai.TinhTienGiam(order.TongTienHang) != order.TienGiamGia)
                    {
                        if (transaction != null) await transaction.RollbackAsync();
                    return (false, $"Mã giảm giá '{order.KhuyenMai.MaCode}' không còn hợp lệ hoặc đã thay đổi.", null);
                    }
                }

                foreach (var item in productsToUpdate) item.Product.CapNhatTonKho(-item.Quantity);
                if (order.KhuyenMai != null) order.KhuyenMai.DaSuDung += 1;

                // Chuyển trạng thái đơn hàng sang Hoàn tất
                order.CapNhatTrangThai("HoanTat");
                order.PhuongThucThanhToan = paymentMethod;

                // Ghi nhận bản ghi thanh toán (ThanhCong | ChoDoiSoat | ThatBai)
                var pendingPayments = await _context.ThanhToans
                    .Where(p => p.MaDh == orderId && p.TrangThai == "ChoDoiSoat")
                    .ToListAsync();

                ThanhToan payment;
                if (pendingPayments.Count > 0)
                {
                    payment = pendingPayments[0];
                    payment.SoTien = order.TongTien;
                    payment.PhuongThuc = paymentMethod;
                    if (!string.IsNullOrWhiteSpace(transactionTrace))
                    {
                        payment.MaGiaoDich = transactionTrace.Trim();
                    }
                    payment.XacNhanThanhToan();

                    for (int i = 1; i < pendingPayments.Count; i++)
                    {
                        pendingPayments[i].CapNhatTrangThai("ThatBai");
                    }
                }
                else
                {
                    payment = new ThanhToan
                    {
                        MaDh = order.MaDh,
                        SoTien = order.TongTien,
                        PhuongThuc = paymentMethod,
                        MaGiaoDich = string.IsNullOrWhiteSpace(transactionTrace) ? null : transactionTrace.Trim()
                    };
                    payment.XacNhanThanhToan();
                    _context.ThanhToans.Add(payment);
                }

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

        // UC04.03 - Hủy đơn chờ thanh toán
        public async Task<(bool Success, string Message)> CancelOrderAsync(int orderId, int userId, string userRole)
        {
            using var transaction = await BeginTransactionIfSupportedAsync();
            var order = await _context.DonHangs.FindAsync(orderId);
            if (order == null) return (false, "Đơn hàng không tồn tại.");

            // Kiểm tra quyền: Khách hàng chỉ được hủy đơn của chính mình; Admin được hủy đơn chờ toàn hệ thống
            if (userRole != "Admin" && order.MaNd != userId)
            {
                return (false, "Bạn không có quyền hủy đơn hàng của tài khoản khác.");
            }

            if (!order.HuyDon())
            {
                return (false, $"Không thể hủy đơn hàng đã ở trạng thái '{order.TrangThai}'.");
            }

            var pendingPayments = await _context.ThanhToans
                .Where(p => p.MaDh == orderId && p.TrangThai == "ChoDoiSoat")
                .ToListAsync();
            foreach (var payment in pendingPayments) payment.CapNhatTrangThai("ThatBai");

            await _context.SaveChangesAsync();
            if (transaction != null) await transaction.CommitAsync();
            return (true, "Đã hủy đơn hàng thành công.");
        }

        // UC04.02 - Tra cứu đơn hàng theo quyền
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

            // UC04.02: Khách hàng chỉ xem được đơn hàng thuộc chính tài khoản của mình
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

        public async Task<List<DonHang>> GetCustomerOrdersByProfileAsync(int userId)
        {
            return await GetOrdersAsync(currentUserId: userId, currentUserRole: "KhachHang");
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
