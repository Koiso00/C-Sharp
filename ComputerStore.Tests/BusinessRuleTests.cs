using ComputerStore.Core.Entities;
using ComputerStore.Core.Helpers;
using ComputerStore.Data;
using ComputerStore.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ComputerStore.Tests
{
    public class BusinessRuleTests
    {
        private ComputerStoreContext GetInMemoryContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<ComputerStoreContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .Options;

            var context = new ComputerStoreContext(options);
            DbInitializer.Seed(context);
            return context;
        }

        // 1. UC01 - Mật khẩu, khóa tài khoản, đăng ký khách hàng & cập nhật hồ sơ
        [Fact]
        public void PasswordHelper_HashAndVerify_ShouldBeConsistent()
        {
            string password = "SecretPassword@123";
            string salt = PasswordHelper.GenerateSalt();
            string hash = PasswordHelper.HashPassword(password, salt);

            Assert.True(PasswordHelper.VerifyPassword(password, hash, salt));
            Assert.False(PasswordHelper.VerifyPassword("WrongPassword", hash, salt));
        }

        [Fact]
        public async Task AuthService_LockedAccount_ShouldRejectLogin()
        {
            using var context = GetInMemoryContext(nameof(AuthService_LockedAccount_ShouldRejectLogin));
            var authService = new AuthService(context);

            var customer = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "KhachHang");
            customer.KhoaTaiKhoan();
            await context.SaveChangesAsync();

            var (loginSucc, msg, user) = await authService.LoginAsync(customer.Email, "kh123");
            Assert.False(loginSucc);
            Assert.Null(user);
            Assert.Contains("khóa", msg, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task AuthService_RegisterCustomer_ShouldEnforceValidationAndUniqueness()
        {
            using var context = GetInMemoryContext(nameof(AuthService_RegisterCustomer_ShouldEnforceValidationAndUniqueness));
            var auth = new AuthService(context);

            Assert.False((await auth.RegisterCustomerAsync("An", "bad-email", "0909999999", "pass123", "Địa chỉ")).Success);
            Assert.False((await auth.RegisterCustomerAsync("An", "an@example.com", "0909999999", "123", "Địa chỉ")).Success);
            Assert.False((await auth.RegisterCustomerAsync("Trùng", "khachhang1@gmail.com", "0909999998", "pass123", "Địa chỉ")).Success);
            Assert.True((await auth.RegisterCustomerAsync("An", "an@example.com", "0909999999", "pass123", "Địa chỉ")).Success);
            Assert.True((await auth.RegisterCustomerAsync("Bình Không ĐC", "binh@example.com", "0908888777", "pass123", null)).Success);
            Assert.False((await auth.RegisterCustomerAsync("An khác", "khac@example.com", "0909999999", "pass123", "Địa chỉ")).Success);

            var login = await auth.LoginAsync("an@example.com", "pass123");
            Assert.True(login.Success);
            Assert.Equal("KhachHang", login.User!.VaiTro);
            Assert.Equal(login.User.MaNd, (await context.KhachHangs.SingleAsync(k => k.Email == "an@example.com")).MaNd);
        }

        [Fact]
        public async Task AuthService_ChangePasswordAndUpdateProfile_ShouldValidateAndPersist()
        {
            using var context = GetInMemoryContext(nameof(AuthService_ChangePasswordAndUpdateProfile_ShouldValidateAndPersist));
            var authService = new AuthService(context);
            var customer = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "KhachHang");

            var (badEmailSucc, _) = await authService.UpdateProfileAsync(customer.MaNd, "Khách Mới", "email-sai", "0907777888");
            Assert.False(badEmailSucc);

            var (updSucc, _) = await authService.UpdateProfileAsync(customer.MaNd, "Khách Đã Sửa", "kh.moi@computerstore.com", "0988777666");
            Assert.True(updSucc);

            var (badPassSucc, _) = await authService.ChangePasswordAsync(customer.MaNd, "sai-mat-khau", "newpass123");
            Assert.False(badPassSucc);

            var (chgSucc, _) = await authService.ChangePasswordAsync(customer.MaNd, "kh123", "newpass123");
            Assert.True(chgSucc);

            var (loginSucc, _, _) = await authService.LoginAsync("kh.moi@computerstore.com", "newpass123");
            Assert.True(loginSucc);
        }

        // 2. UC03 - Sản phẩm: Thêm mới tồn = 0, lọc giá & ẩn sản phẩm không lặp
        [Fact]
        public async Task ProductService_AddProduct_ShouldStartWithZeroStockAndFilterByPrice()
        {
            using var context = GetInMemoryContext(nameof(ProductService_AddProduct_ShouldStartWithZeroStockAndFilterByPrice));
            var productService = new ProductService(context);
            var loai = await context.LoaiSanPhams.FirstAsync();
            var th = await context.ThuongHieus.FirstAsync();

            var newSp = new SanPham
            {
                TenSp = "Laptop Test Rule",
                MaLoai = loai.MaLoai,
                MaTh = th.MaTh,
                GiaVon = 10000000m,
                GiaBan = 13000000m,
                SoLuongTon = 99
            };

            var (addSucc, _, _) = await productService.AddProductAsync(newSp);
            Assert.True(addSucc);
            Assert.Equal(0, newSp.SoLuongTon);

            var invalidRange = await productService.GetProductsAsync(minPrice: 20000000m, maxPrice: 10000000m);
            Assert.Empty(invalidRange);

            var validRange = await productService.GetProductsAsync(minPrice: 12000000m, maxPrice: 16000000m);
            Assert.Contains(validRange, p => p.TenSp == "Laptop Test Rule");
        }

        [Fact]
        public async Task ProductService_HideProduct_ShouldNotRepeatWhenAlreadyHidden()
        {
            using var context = GetInMemoryContext(nameof(ProductService_HideProduct_ShouldNotRepeatWhenAlreadyHidden));
            var productService = new ProductService(context);
            var sp = await context.SanPhams.FirstAsync(p => p.TrangThai);

            var (firstSucc, _) = await productService.HideProductAsync(sp.MaSp);
            Assert.True(firstSucc);

            var (secondSucc, msg) = await productService.HideProductAsync(sp.MaSp);
            Assert.False(secondSucc);
            Assert.Contains("Ẩn", msg);
        }

        // 3. UC04 & UC06 - Đơn hàng, Thanh toán, Chờ đối soát & Phân quyền Khách hàng
        [Fact]
        public async Task OrderService_CreatePendingAndCancel_ShouldNotAffectStock()
        {
            using var context = GetInMemoryContext(nameof(OrderService_CreatePendingAndCancel_ShouldNotAffectStock));
            var orderService = new OrderService(context, new VoucherService(context));
            var customer = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "KhachHang");
            var sp = await context.SanPhams.FirstAsync(p => p.SoLuongTon > 3);
            int initialStock = sp.SoLuongTon;

            var (createSucc, _, order) = await orderService.CreateOrderAsync(
                customer.MaNd, null, new List<(int, int)> { (sp.MaSp, 2) }, "TienMat");

            Assert.True(createSucc);
            Assert.NotNull(order);
            Assert.Equal("ChoThanhToan", order.TrangThai);
            Assert.Equal(initialStock, (await context.SanPhams.FindAsync(sp.MaSp))!.SoLuongTon);

            var (cancelSucc, _) = await orderService.CancelOrderAsync(order.MaDh, customer.MaNd, "KhachHang");
            Assert.True(cancelSucc);
            Assert.Equal("DaHuy", (await context.DonHangs.FindAsync(order.MaDh))!.TrangThai);
            Assert.Equal(initialStock, (await context.SanPhams.FindAsync(sp.MaSp))!.SoLuongTon);
        }

        [Fact]
        public async Task OrderService_CreateOrder_DuplicateProductExceedingStock_ShouldFail()
        {
            using var context = GetInMemoryContext(nameof(OrderService_CreateOrder_DuplicateProductExceedingStock_ShouldFail));
            var orderService = new OrderService(context, new VoucherService(context));
            var customer = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "KhachHang");
            var sp = await context.SanPhams.FirstAsync(p => p.SoLuongTon == 4);

            var (succ, msg, _) = await orderService.CreateOrderAsync(
                customer.MaNd, null, new List<(int, int)> { (sp.MaSp, 3), (sp.MaSp, 3) });

            Assert.False(succ);
            Assert.Contains("không đủ", msg, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task OrderService_ProcessPayment_ShouldDeductStockIncrementVoucherAndPreventDuplicate()
        {
            using var context = GetInMemoryContext(nameof(OrderService_ProcessPayment_ShouldDeductStockIncrementVoucherAndPreventDuplicate));
            var orderService = new OrderService(context, new VoucherService(context));
            var admin = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "Admin");
            var customer = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "KhachHang");
            var sp = await context.SanPhams.FirstAsync(p => p.GiaBan == 15000000m);
            int initialStock = sp.SoLuongTon;

            var (_, _, order) = await orderService.CreateOrderAsync(
                customer.MaNd, null, new List<(int, int)> { (sp.MaSp, 2) }, "TienMat");
            Assert.NotNull(order);
            Assert.NotNull(order.MaKm);

            var voucherBefore = await context.KhuyenMais.FindAsync(order.MaKm);
            int usedBefore = voucherBefore!.DaSuDung;

            var (paySucc, _, payment) = await orderService.ProcessPaymentAsync(order.MaDh, "TienMat", order.TongTien, adminId: admin.MaNd);
            Assert.True(paySucc);
            Assert.NotNull(payment);
            Assert.Equal("ThanhCong", payment.TrangThai);
            Assert.Equal("HoanTat", (await context.DonHangs.FindAsync(order.MaDh))!.TrangThai);
            Assert.Equal(initialStock - 2, (await context.SanPhams.FindAsync(sp.MaSp))!.SoLuongTon);
            Assert.Equal(usedBefore + 1, (await context.KhuyenMais.FindAsync(order.MaKm))!.DaSuDung);

            var (dupSucc, _, _) = await orderService.ProcessPaymentAsync(order.MaDh, "TienMat", order.TongTien, adminId: admin.MaNd);
            Assert.False(dupSucc);
        }

        [Fact]
        public async Task OrderService_ProcessPayment_MarkForReconciliation_ShouldKeepPending()
        {
            using var context = GetInMemoryContext(nameof(OrderService_ProcessPayment_MarkForReconciliation_ShouldKeepPending));
            var orderService = new OrderService(context, new VoucherService(context));
            var admin = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "Admin");
            var customer = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "KhachHang");
            var sp = await context.SanPhams.FirstAsync(p => p.SoLuongTon >= 2);
            int initialStock = sp.SoLuongTon;

            var (_, _, order) = await orderService.CreateOrderAsync(
                customer.MaNd, null, new List<(int, int)> { (sp.MaSp, 1) }, "ChuyenKhoan");

            var (succ, _, payment) = await orderService.ProcessPaymentAsync(
                order!.MaDh, "ChuyenKhoan", order.TongTien, "VCB-123456", markForReconciliation: true, adminId: admin.MaNd);

            Assert.True(succ);
            Assert.NotNull(payment);
            Assert.Equal("ChoDoiSoat", payment.TrangThai);
            Assert.Equal("ChoThanhToan", (await context.DonHangs.FindAsync(order.MaDh))!.TrangThai);
            Assert.Equal(initialStock, (await context.SanPhams.FindAsync(sp.MaSp))!.SoLuongTon);

            var (finalSucc, _, finalPay) = await orderService.ProcessPaymentAsync(
                order.MaDh, "ChuyenKhoan", order.TongTien, "VCB-123456", markForReconciliation: false, adminId: admin.MaNd);
            Assert.True(finalSucc);
            Assert.Equal("ThanhCong", finalPay!.TrangThai);
            Assert.All(await context.ThanhToans.Where(t => t.MaDh == order.MaDh).ToListAsync(),
                t => Assert.Contains(t.TrangThai, new[] { "ThanhCong", "ChoDoiSoat", "ThatBai" }));
        }

        [Fact]
        public async Task OrderService_Authorization_CustomerCannotAccessOrCancelOtherCustomerOrder()
        {
            using var context = GetInMemoryContext(nameof(OrderService_Authorization_CustomerCannotAccessOrCancelOtherCustomerOrder));
            var auth = new AuthService(context);
            var orderService = new OrderService(context, new VoucherService(context));

            Assert.True((await auth.RegisterCustomerAsync("Khách 2", "khach2@computerstore.com", "0911222333", "kh123", "TP.HCM")).Success);
            var kh1 = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "KhachHang" && u.Email == "khachhang1@gmail.com");
            var kh2 = await context.NguoiDungs.FirstAsync(u => u.Email == "khach2@computerstore.com");

            var sp = await context.SanPhams.FirstAsync();
            var (_, _, orderOfKh1) = await orderService.CreateOrderAsync(kh1.MaNd, null, new List<(int, int)> { (sp.MaSp, 1) });
            Assert.NotNull(orderOfKh1);

            var deniedOrder = await orderService.GetOrderByIdAsync(orderOfKh1.MaDh, kh2.MaNd, "KhachHang");
            Assert.Null(deniedOrder);

            var filteredList = await orderService.GetOrdersAsync(staffId: kh1.MaNd, currentUserId: kh2.MaNd, currentUserRole: "KhachHang");
            Assert.Empty(filteredList);

            var (cancelDenied, _) = await orderService.CancelOrderAsync(orderOfKh1.MaDh, kh2.MaNd, "KhachHang");
            Assert.False(cancelDenied);

            var adminView = await orderService.GetOrderByIdAsync(orderOfKh1.MaDh, currentUserRole: "Admin");
            Assert.NotNull(adminView);
        }

        [Fact]
        public async Task CustomerWebFlow_RegisterAndCreateOnlineOrder_ShouldPreserveStockUntilApproved()
        {
            using var context = GetInMemoryContext(nameof(CustomerWebFlow_RegisterAndCreateOnlineOrder_ShouldPreserveStockUntilApproved));
            var auth = new AuthService(context);
            Assert.True((await auth.RegisterCustomerAsync("Trần Thị Minh", "minh@example.com", "0909999999", "pass123", "TP.HCM")).Success);

            var user = (await auth.LoginAsync("minh@example.com", "pass123")).User!;
            var customer = await auth.GetOrEnsureCustomerProfileAsync(user.MaNd);
            Assert.NotNull(customer);

            var admin = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "Admin");
            var product = await context.SanPhams.FirstAsync(p => p.SoLuongTon >= 5);
            int initialStock = product.SoLuongTon;

            var service = new OrderService(context, new VoucherService(context));
            var result = await service.CreateCustomerOrderAsync(user.MaNd, customer.MaKh, [(product.MaSp, 2)], "COD", "273 An Dương Vương, Q.5");
            Assert.True(result.Success, result.Message);

            var order = Assert.IsType<DonHang>(result.Order);
            Assert.Equal("ChoThanhToan", order.TrangThai);
            Assert.Equal(initialStock, product.SoLuongTon);

            Assert.True((await service.ProcessPaymentAsync(order.MaDh, "TienMat", order.TongTien, adminId: admin.MaNd)).Success);
            Assert.Equal("HoanTat", order.TrangThai);
            Assert.Equal(initialStock - 2, product.SoLuongTon);
        }

        // 4. UC05 - Khách hàng: Chặn xóa khách đã có đơn & Lịch sử mua theo phạm vi sở hữu
        [Fact]
        public async Task CustomerService_DeleteCustomerWithOrders_ShouldFail()
        {
            using var context = GetInMemoryContext(nameof(CustomerService_DeleteCustomerWithOrders_ShouldFail));
            var custService = new CustomerService(context);

            var cust = await context.KhachHangs.FirstAsync();
            var user = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "KhachHang");

            context.DonHangs.Add(new DonHang
            {
                MaKh = cust.MaKh,
                MaNd = user.MaNd,
                TongTien = 15000000m,
                TrangThai = "HoanTat"
            });
            await context.SaveChangesAsync();

            var (success, msg) = await custService.DeleteCustomerAsync(cust.MaKh);

            Assert.False(success);
            Assert.Contains("Không thể xóa", msg);
        }

        [Fact]
        public async Task CustomerService_GetCustomerOrders_ShouldFilterByOwnerScope()
        {
            using var context = GetInMemoryContext(nameof(CustomerService_GetCustomerOrders_ShouldFilterByOwnerScope));
            var custService = new CustomerService(context);
            var auth = new AuthService(context);
            await auth.RegisterCustomerAsync("Khách Khác", "khkhac@computerstore.com", "0933444555", "kh123", "TP.HCM");

            var cust = await context.KhachHangs.FirstAsync();
            var kh1 = await context.NguoiDungs.FirstAsync(u => u.Email == "khachhang1@gmail.com");
            var kh2 = await context.NguoiDungs.FirstAsync(u => u.Email == "khkhac@computerstore.com");

            context.DonHangs.Add(new DonHang { MaKh = cust.MaKh, MaNd = kh1.MaNd, TongTien = 1000000m, TrangThai = "HoanTat" });
            await context.SaveChangesAsync();

            var kh1Orders = await custService.GetCustomerOrdersAsync(cust.MaKh, kh1.MaNd);
            var kh2Orders = await custService.GetCustomerOrdersAsync(cust.MaKh, kh2.MaNd);

            Assert.Single(kh1Orders);
            Assert.Empty(kh2Orders);
        }

        // 5. UC07 - Mã giảm giá: Chọn voucher tối ưu & Không vô hiệu hóa lặp
        [Fact]
        public async Task VoucherService_EvaluateBestVoucher_ShouldReturnHighestDiscount()
        {
            using var context = GetInMemoryContext(nameof(VoucherService_EvaluateBestVoucher_ShouldReturnHighestDiscount));
            var voucherService = new VoucherService(context);

            var (bestVoucher, discountAmount) = await voucherService.EvaluateBestVoucherAsync(25000000m);

            Assert.NotNull(bestVoucher);
            Assert.Equal("GAMING2026", bestVoucher.MaCode);
            Assert.Equal(2000000m, discountAmount);
        }

        [Fact]
        public async Task VoucherService_DisableVoucher_ShouldNotRepeatWhenAlreadyDisabled()
        {
            using var context = GetInMemoryContext(nameof(VoucherService_DisableVoucher_ShouldNotRepeatWhenAlreadyDisabled));
            var voucherService = new VoucherService(context);
            var km = await context.KhuyenMais.FirstAsync();

            var (firstSucc, _) = await voucherService.DisableVoucherAsync(km.MaKm);
            Assert.True(firstSucc);

            var (secondSucc, _) = await voucherService.DisableVoucherAsync(km.MaKm);
            Assert.False(secondSucc);
        }

        // 6. UC08 & UC06.03 - Báo cáo doanh thu & Đối soát thanh toán
        [Fact]
        public async Task ReportService_RevenueAndReconciliation_ShouldExcludePendingAndCancelledOrders()
        {
            using var context = GetInMemoryContext(nameof(ReportService_RevenueAndReconciliation_ShouldExcludePendingAndCancelledOrders));
            var reportService = new ReportService(context);
            var customer = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "KhachHang");

            var d1 = new DonHang { MaNd = customer.MaNd, NgayDat = DateTime.Today.AddHours(9), TongTien = 10000000m, TrangThai = "HoanTat", PhuongThucThanhToan = "TienMat" };
            var d2 = new DonHang { MaNd = customer.MaNd, NgayDat = DateTime.Today.AddHours(10), TongTien = 5000000m, TrangThai = "ChoThanhToan", PhuongThucThanhToan = "TienMat" };
            var d3 = new DonHang { MaNd = customer.MaNd, NgayDat = DateTime.Today.AddHours(11), TongTien = 7000000m, TrangThai = "DaHuy", PhuongThucThanhToan = "TienMat" };
            context.DonHangs.AddRange(d1, d2, d3);
            await context.SaveChangesAsync();

            context.ThanhToans.AddRange(
                new ThanhToan { MaDh = d1.MaDh, SoTien = 10000000m, PhuongThuc = "TienMat", TrangThai = "ThanhCong", ThoiDiemThanhToan = DateTime.Now },
                new ThanhToan { MaDh = d2.MaDh, SoTien = 5000000m, PhuongThuc = "ChuyenKhoan", TrangThai = "ChoDoiSoat", ThoiDiemThanhToan = DateTime.Now }
            );
            await context.SaveChangesAsync();

            var revenue = await reportService.GetRevenueReportAsync(DateTime.Today, DateTime.Today.AddDays(1), RevenueGrouping.Month);
            Assert.Single(revenue);
            Assert.Equal(1, revenue[0].OrderCount);
            Assert.Equal(10000000m, revenue[0].TotalRevenue);

            var reconciliation = await reportService.GetPaymentReconciliationAsync(DateTime.Today, DateTime.Today.AddDays(1));
            Assert.Equal(10000000m, reconciliation.GrandTotal);
            Assert.Equal(1, reconciliation.PendingReconciliationCount);
            Assert.Equal(5000000m, reconciliation.PendingReconciliationTotal);
        }

        // 7. UC09 - Cảnh báo tồn kho & Nhập kho cập nhật tồn + giá vốn bình quân
        [Fact]
        public async Task InventoryService_WarningThreshold_ShouldIdentifyLowStock()
        {
            using var context = GetInMemoryContext(nameof(InventoryService_WarningThreshold_ShouldIdentifyLowStock));
            var invService = new InventoryService(context);

            var warnings = await invService.GetStockWarningsAsync();

            Assert.Contains(warnings, sp => sp.SoLuongTon <= sp.NguongCanhBao);
        }

        [Fact]
        public async Task InventoryService_CreateImportReceipt_ShouldUpdateStockAndWeightedAverageCost()
        {
            using var context = GetInMemoryContext(nameof(InventoryService_CreateImportReceipt_ShouldUpdateStockAndWeightedAverageCost));
            var invService = new InventoryService(context);
            var admin = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "Admin");
            var supplier = await context.NhaCungCaps.FirstAsync();
            var sp = await context.SanPhams.FirstAsync(p => p.SoLuongTon == 15 && p.GiaVon == 12000000m);

            // Nhập thêm 5 cái giá 14,000,000 => Giá vốn BQ = (12M*15 + 14M*5) / 20 = 12,500,000
            var (succ, _, receiptId) = await invService.CreateImportReceiptAsync(
                admin.MaNd,
                supplier.MaNcc,
                new List<(int, int, decimal)> { (sp.MaSp, 5, 14000000m) });

            Assert.True(succ);
            Assert.True(receiptId > 0);

            var updatedSp = await context.SanPhams.FindAsync(sp.MaSp);
            Assert.NotNull(updatedSp);
            Assert.Equal(20, updatedSp.SoLuongTon);
            Assert.Equal(12500000m, updatedSp.GiaVon);
        }
    }
}
