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
        [Fact]
        public async Task FreshDatabase_CreatesLinkedSampleCustomer_WithoutResettingExistingAccount()
        {
            using var context = GetInMemoryContext(nameof(FreshDatabase_CreatesLinkedSampleCustomer_WithoutResettingExistingAccount));
            var auth = new AuthService(context);
            var login = await auth.LoginAsync("khachhang1@gmail.com", "kh123");
            Assert.True(login.Success);
            var customer = await context.KhachHangs.SingleAsync(k => k.MaNd == login.User!.MaNd);
            Assert.Equal("KhachHang", login.User!.VaiTro);
            Assert.Equal("0907777888", customer.Sdt);
            login.User.DoiMatKhau("newpass123");
            await context.SaveChangesAsync();
            DbInitializer.Seed(context);
            Assert.True((await auth.LoginAsync("khachhang1@gmail.com", "newpass123")).Success);
            Assert.False((await auth.LoginAsync("khachhang1@gmail.com", "kh123")).Success);
        }

        [Fact]
        public async Task OnlineOrder_SavesNoteAndRejectsOverlongNote()
        {
            using var context = GetInMemoryContext(nameof(OnlineOrder_SavesNoteAndRejectsOverlongNote));
            var customer = (await new AuthService(context).LoginAsync("khachhang1@gmail.com", "kh123")).User!;
            var product = await context.SanPhams.FirstAsync(p => p.SoLuongTon > 0);
            var service = new OrderService(context, new VoucherService(context));
            var rejected = await service.CreateCustomerOrderAsync(customer.MaNd, [(product.MaSp, 1)], "COD", "Khách", "0907777888", "Địa chỉ", new string('x', 1001));
            Assert.False(rejected.Success);
            Assert.Empty(await context.DonHangs.ToListAsync());
            var created = await service.CreateCustomerOrderAsync(customer.MaNd, [(product.MaSp, 1)], "COD", "Khách", "0907777888", "Địa chỉ", " Giao buổi chiều ");
            Assert.True(created.Success, created.Message);
            Assert.Equal("Giao buổi chiều", created.Order!.GhiChu);
        }

        [Fact]
        public async Task RegisterCustomer_ValidatesInputsAndCreatesLinkedAccount()
        {
            using var context = GetInMemoryContext(nameof(RegisterCustomer_ValidatesInputsAndCreatesLinkedAccount));
            var auth = new AuthService(context);
            Assert.False((await auth.RegisterCustomerAsync("An", "bad-email", "0909999999", "pass123", "Địa chỉ")).Success);
            Assert.False((await auth.RegisterCustomerAsync("An", "an@example.com", "0909999999", "123", "Địa chỉ")).Success);
            Assert.True((await auth.RegisterCustomerAsync("An", "an@example.com", "0909999999", "pass123", "Địa chỉ")).Success);
            Assert.False((await auth.RegisterCustomerAsync("An khác", "an@example.com", "0909999998", "pass123", "Địa chỉ")).Success);
            Assert.False((await auth.RegisterCustomerAsync("An khác", "khac@example.com", "0909999999", "pass123", "Địa chỉ")).Success);
            var login = await auth.LoginAsync("an@example.com", "pass123");
            Assert.True(login.Success);
            Assert.Equal("KhachHang", login.User!.VaiTro);
            Assert.Equal(login.User.MaNd, (await context.KhachHangs.SingleAsync(k => k.Email == "an@example.com")).MaNd);
        }

        [Fact]
        public async Task CustomerOrder_PreservesStockAndRestrictsAccessUntilAdminApproves()
        {
            using var context = GetInMemoryContext(nameof(CustomerOrder_PreservesStockAndRestrictsAccessUntilAdminApproves));
            var auth = new AuthService(context);
            Assert.True((await auth.RegisterCustomerAsync("An", "an@example.com", "0909999999", "pass123", "Địa chỉ")).Success);
            Assert.True((await auth.RegisterCustomerAsync("Binh", "binh@example.com", "0909999998", "pass123", "Địa chỉ")).Success);
            var customer = (await auth.LoginAsync("an@example.com", "pass123")).User!;
            var other = (await auth.LoginAsync("binh@example.com", "pass123")).User!;
            var admin = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "Admin");
            var product = await context.SanPhams.FirstAsync(p => p.SoLuongTon >= 2);
            var initialStock = product.SoLuongTon;
            var service = new OrderService(context, new VoucherService(context));
            var result = await service.CreateCustomerOrderAsync(customer.MaNd, [(product.MaSp, 2)], "COD", "Người nhận", "0909999999", "Địa chỉ giao hàng");
            Assert.True(result.Success, result.Message);
            var order = Assert.IsType<DonHang>(result.Order);
            Assert.Equal(initialStock, product.SoLuongTon);
            Assert.Equal("Địa chỉ giao hàng", order.DiaChiGiaoHang);
            Assert.Null(await service.GetOrderByIdAsync(order.MaDh, other.MaNd, "KhachHang"));
            Assert.Empty(await service.GetOrdersAsync(currentUserId: other.MaNd, currentUserRole: "KhachHang"));
            Assert.False((await service.CancelOrderAsync(order.MaDh, other.MaNd, "KhachHang")).Success);
            Assert.True((await service.ProcessPaymentAsync(order.MaDh, "COD", order.TongTien, adminId: admin.MaNd)).Success);
            Assert.Equal(initialStock - 2, product.SoLuongTon);
            Assert.Equal(admin.MaNd, order.MaAdminXuLy);
            Assert.False((await service.ProcessPaymentAsync(order.MaDh, "COD", order.TongTien, adminId: admin.MaNd)).Success);
        }

        [Fact]
        public async Task CustomerOrder_ExpiredVoucherDoesNotChangeStockOrCompleteOrder()
        {
            using var context = GetInMemoryContext(nameof(CustomerOrder_ExpiredVoucherDoesNotChangeStockOrCompleteOrder));
            var auth = new AuthService(context);
            Assert.True((await auth.RegisterCustomerAsync("An", "an@example.com", "0909999999", "pass123", "Địa chỉ")).Success);
            var customer = (await auth.LoginAsync("an@example.com", "pass123")).User!;
            var admin = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "Admin");
            var product = await context.SanPhams.FirstAsync(p => p.GiaBan == 15000000m);
            var stock = product.SoLuongTon;
            var service = new OrderService(context, new VoucherService(context));
            var result = await service.CreateCustomerOrderAsync(customer.MaNd, [(product.MaSp, 2)], "COD", "An", "0909999999", "Địa chỉ");
            Assert.True(result.Success, result.Message);
            var order = Assert.IsType<DonHang>(result.Order);
            Assert.NotNull(order.MaKm);
            var voucher = await context.KhuyenMais.FindAsync(order.MaKm);
            voucher!.NgayKetThuc = DateTime.Now.AddDays(-1);
            await context.SaveChangesAsync();
            var payment = await service.ProcessPaymentAsync(order.MaDh, "COD", order.TongTien, adminId: admin.MaNd);
            Assert.False(payment.Success);
            Assert.Equal(stock, product.SoLuongTon);
            Assert.Equal("ChoThanhToan", order.TrangThai);
            Assert.Empty(await context.ThanhToans.Where(p => p.MaDh == order.MaDh).ToListAsync());
        }

        [Fact]
        public async Task OnlineOrder_OnlyActiveAdminCanApprove()
        {
            var options = new DbContextOptionsBuilder<ComputerStoreContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            using var context = new ComputerStoreContext(options);
            var customer = new NguoiDung { HoTen = "Khách", Email = "kh@example.com", Sdt = "0900000001", VaiTro = "KhachHang", TrangThai = true };
            var admin = new NguoiDung { HoTen = "Admin", Email = "ad@example.com", Sdt = "0900000002", VaiTro = "Admin", TrangThai = false };
            context.NguoiDungs.AddRange(customer, admin);
            await context.SaveChangesAsync();
            var order = new DonHang { MaNd = customer.MaNd, TrangThai = "ChoThanhToan", TongTien = 100 };
            context.DonHangs.Add(order);
            await context.SaveChangesAsync();
            var service = new OrderService(context, new VoucherService(context));
            Assert.False((await service.ProcessPaymentAsync(order.MaDh, "COD", 100)).Success);
            Assert.False((await service.ProcessPaymentAsync(order.MaDh, "COD", 100, adminId: customer.MaNd)).Success);
            Assert.False((await service.ProcessPaymentAsync(order.MaDh, "COD", 100, adminId: admin.MaNd)).Success);
            Assert.Equal("ChoThanhToan", order.TrangThai);
        }

        [Fact]
        public async Task CancelOrder_CancelsPendingReconciliationOnlyForAuthorizedOwner()
        {
            var options = new DbContextOptionsBuilder<ComputerStoreContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            using var context = new ComputerStoreContext(options);
            var order = new DonHang { MaNd = 1, TrangThai = "ChoThanhToan" };
            context.DonHangs.Add(order);
            await context.SaveChangesAsync();
            context.ThanhToans.Add(new ThanhToan { MaDh = order.MaDh, TrangThai = "ChoDoiSoat", SoTien = 100, PhuongThuc = "ChuyenKhoan" });
            await context.SaveChangesAsync();
            var service = new OrderService(context, new VoucherService(context));
            Assert.False((await service.CancelOrderAsync(order.MaDh, 2, "KhachHang")).Success);
            Assert.Equal("ChoDoiSoat", (await context.ThanhToans.SingleAsync()).TrangThai);
            Assert.True((await service.CancelOrderAsync(order.MaDh, 1, "KhachHang")).Success);
            Assert.Equal("DaHuy", (await context.ThanhToans.SingleAsync()).TrangThai);
            Assert.Equal("DaHuy", order.TrangThai);
            var report = await new ReportService(context).GetPaymentReconciliationAsync(DateTime.Today, DateTime.Today.AddDays(1));
            Assert.Equal(0, report.PendingReconciliationCount);
        }

        [Fact]
        public async Task Reconciliation_IncludesSuccessfulCodAndExcludesPendingCod()
        {
            var options = new DbContextOptionsBuilder<ComputerStoreContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
            using var context = new ComputerStoreContext(options);
            var order = new DonHang { MaNd = 1, TrangThai = "HoanTat" };
            context.DonHangs.Add(order);
            await context.SaveChangesAsync();
            context.ThanhToans.AddRange(
                new ThanhToan { MaDh = order.MaDh, SoTien = 100, PhuongThuc = "COD", TrangThai = "ThanhCong" },
                new ThanhToan { MaDh = order.MaDh, SoTien = 50, PhuongThuc = "COD", TrangThai = "ChoDoiSoat" });
            await context.SaveChangesAsync();
            var report = await new ReportService(context).GetPaymentReconciliationAsync(DateTime.Today, DateTime.Today.AddDays(1));
            Assert.Equal(100m, report.TotalCash);
            Assert.Equal(100m, report.GrandTotal);
            Assert.Equal(1, report.PendingReconciliationCount);
        }

        private ComputerStoreContext GetInMemoryContext(string dbName)
        {
            var options = new DbContextOptionsBuilder<ComputerStoreContext>()
                .UseInMemoryDatabase(databaseName: dbName)
                .Options;

            var context = new ComputerStoreContext(options);
            DbInitializer.Seed(context);
            if (!context.NguoiDungs.Any(u => u.VaiTro == "NhanVien"))
            {
                var staff = new NguoiDung { HoTen = "Nhân viên kiểm thử", Email = "nhanvien1@computerstore.com", Sdt = "0912345678", VaiTro = "NhanVien", TrangThai = true };
                staff.DoiMatKhau("nv123");
                context.NguoiDungs.Add(staff);
                context.SaveChanges();
            }
            return context;
        }

        // 1. UC01.01 - Kiểm tra mã hóa mật khẩu kèm Salt & chặn tài khoản bị khóa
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
            var empService = new EmployeeService(context);
            var authService = new AuthService(context);

            var staff = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "NhanVien");
            var (lockSucc, _) = await empService.LockEmployeeAsync(staff.MaNd);
            Assert.True(lockSucc);

            var (loginSucc, msg, user) = await authService.LoginAsync(staff.Email, "nv123");
            Assert.False(loginSucc);
            Assert.Null(user);
            Assert.Contains("khóa", msg, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task AuthService_ChangePasswordAndUpdateProfile_ShouldValidateAndPersist()
        {
            using var context = GetInMemoryContext(nameof(AuthService_ChangePasswordAndUpdateProfile_ShouldValidateAndPersist));
            var authService = new AuthService(context);
            var staff = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "NhanVien");

            // Sai định dạng email phải bị từ chối
            var (badEmailSucc, _) = await authService.UpdateProfileAsync(staff.MaNd, "Nhân viên Mới", "email-sai", "0912345678");
            Assert.False(badEmailSucc);

            // Cập nhật hợp lệ
            var (updSucc, _) = await authService.UpdateProfileAsync(staff.MaNd, "Nhân viên Đã Sửa", "nv.moi@computerstore.com", "0988777666");
            Assert.True(updSucc);

            // Đổi mật khẩu sai mật khẩu cũ -> thất bại
            var (badPassSucc, _) = await authService.ChangePasswordAsync(staff.MaNd, "sai-mat-khau", "newpass123");
            Assert.False(badPassSucc);

            // Đổi mật khẩu hợp lệ -> đăng nhập được bằng mật khẩu mới
            var (chgSucc, _) = await authService.ChangePasswordAsync(staff.MaNd, "nv123", "newpass123");
            Assert.True(chgSucc);

            var (loginSucc, _, _) = await authService.LoginAsync("nv.moi@computerstore.com", "newpass123");
            Assert.True(loginSucc);
        }

        // 2. UC02 - Sản phẩm: Thêm mới tồn = 0, lọc giá & ẩn sản phẩm không lặp
        [Fact]
        public async Task ProductService_AddProduct_ShouldStartWithZeroStockAndFilterByPrice()
        {
            using var context = GetInMemoryContext(nameof(ProductService_AddProduct_ShouldStartWithZeroStockAndFilterByPrice));
            var prodService = new ProductService(context);
            var cat = await context.LoaiSanPhams.FirstAsync();
            var brand = await context.ThuongHieus.FirstAsync();

            var (succ, _, newId) = await prodService.AddProductAsync(new SanPham
            {
                TenSp = "Laptop Test Rule",
                MaLoai = cat.MaLoai,
                MaTh = brand.MaTh,
                GiaVon = 10000000m,
                GiaBan = 13000000m,
                SoLuongTon = 99 // Cố tình truyền > 0, phải bị ép về 0 theo UC02.02
            });

            Assert.True(succ);
            var created = await prodService.GetProductByIdAsync(newId);
            Assert.NotNull(created);
            Assert.Equal(0, created.SoLuongTon);

            // Khoảng giá không hợp lệ (min > max)
            Assert.False(ProductService.IsValidPriceRange(20000000m, 10000000m));
            var emptyInvalid = await prodService.GetProductsAsync(minPrice: 20000000m, maxPrice: 10000000m);
            Assert.Empty(emptyInvalid);

            // Khoảng giá hợp lệ
            var filtered = await prodService.GetProductsAsync(minPrice: 12000000m, maxPrice: 16000000m);
            Assert.All(filtered, p => Assert.InRange(p.GiaBan, 12000000m, 16000000m));
        }

        [Fact]
        public async Task ProductService_HideProduct_ShouldNotRepeatWhenAlreadyHidden()
        {
            using var context = GetInMemoryContext(nameof(ProductService_HideProduct_ShouldNotRepeatWhenAlreadyHidden));
            var prodService = new ProductService(context);
            var sp = await context.SanPhams.FirstAsync();

            var (firstSucc, _) = await prodService.HideProductAsync(sp.MaSp);
            Assert.True(firstSucc);

            var (secondSucc, msg) = await prodService.HideProductAsync(sp.MaSp);
            Assert.False(secondSucc);
            Assert.Contains("Ẩn", msg);
        }

        // 3. UC03 & UC06 - Tạo đơn chờ không trừ kho, Hủy đơn chờ, Thanh toán trừ kho & Phân quyền
        [Fact]
        public async Task OrderService_CreatePendingAndCancel_ShouldNotAffectStock()
        {
            using var context = GetInMemoryContext(nameof(OrderService_CreatePendingAndCancel_ShouldNotAffectStock));
            var orderService = new OrderService(context, new VoucherService(context));
            var staff = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "NhanVien");
            var sp = await context.SanPhams.FirstAsync(p => p.SoLuongTon >= 5);
            int initialStock = sp.SoLuongTon;

            var (createSucc, _, order) = await orderService.CreateOrderAsync(staff.MaNd, null, new List<(int, int)> { (sp.MaSp, 2) });
            Assert.True(createSucc);
            Assert.NotNull(order);
            Assert.Equal("ChoThanhToan", order.TrangThai);
            Assert.Equal(initialStock, (await context.SanPhams.FindAsync(sp.MaSp))!.SoLuongTon);

            var (cancelSucc, _) = await orderService.CancelOrderAsync(order.MaDh, staff.MaNd, "NhanVien");
            Assert.True(cancelSucc);
            Assert.Equal("DaHuy", (await context.DonHangs.FindAsync(order.MaDh))!.TrangThai);
            Assert.Equal(initialStock, (await context.SanPhams.FindAsync(sp.MaSp))!.SoLuongTon);
        }

        [Fact]
        public async Task OrderService_CreateOrder_DuplicateProductExceedingStock_ShouldFail()
        {
            using var context = GetInMemoryContext(nameof(OrderService_CreateOrder_DuplicateProductExceedingStock_ShouldFail));
            var orderService = new OrderService(context, new VoucherService(context));
            var staff = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "NhanVien");
            var sp = await context.SanPhams.FirstAsync(p => p.SoLuongTon == 4);

            // Truyền 2 dòng trùng sản phẩm: 3 + 3 = 6 > 4
            var (succ, msg, _) = await orderService.CreateOrderAsync(
                staff.MaNd, null, new List<(int, int)> { (sp.MaSp, 3), (sp.MaSp, 3) });

            Assert.False(succ);
            Assert.Contains("không đủ", msg, StringComparison.OrdinalIgnoreCase);
        }

        [Fact]
        public async Task OrderService_ProcessPayment_ShouldDeductStockIncrementVoucherAndPreventDuplicate()
        {
            using var context = GetInMemoryContext(nameof(OrderService_ProcessPayment_ShouldDeductStockIncrementVoucherAndPreventDuplicate));
            var orderService = new OrderService(context, new VoucherService(context));
            var staff = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "NhanVien");
            var sp = await context.SanPhams.FirstAsync(p => p.GiaBan == 15000000m); // Laptop Dell 15tr, tồn 15 -> áp WELCOME (-500k)
            int initialStock = sp.SoLuongTon;

            var (_, _, order) = await orderService.CreateOrderAsync(staff.MaNd, null, new List<(int, int)> { (sp.MaSp, 2) });
            Assert.NotNull(order);
            Assert.True(order.MaKm.HasValue);

            var voucherBefore = (await context.KhuyenMais.FindAsync(order.MaKm.Value))!.DaSuDung;

            // Thanh toán thành công
            var (paySucc, _, payment) = await orderService.ProcessPaymentAsync(order.MaDh, "TienMat", order.TongTien);
            Assert.True(paySucc);
            Assert.NotNull(payment);
            Assert.Equal("ThanhCong", payment.TrangThai);
            Assert.Equal("HoanTat", (await context.DonHangs.FindAsync(order.MaDh))!.TrangThai);
            Assert.Equal(initialStock - 2, (await context.SanPhams.FindAsync(sp.MaSp))!.SoLuongTon);
            Assert.Equal(voucherBefore + 1, (await context.KhuyenMais.FindAsync(order.MaKm.Value))!.DaSuDung);

            // Chống thanh toán trùng lặp lần 2
            var (dupSucc, _, _) = await orderService.ProcessPaymentAsync(order.MaDh, "TienMat", order.TongTien);
            Assert.False(dupSucc);
        }

        [Fact]
        public async Task OrderService_ProcessPayment_MarkForReconciliation_ShouldKeepPending()
        {
            using var context = GetInMemoryContext(nameof(OrderService_ProcessPayment_MarkForReconciliation_ShouldKeepPending));
            var orderService = new OrderService(context, new VoucherService(context));
            var staff = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "NhanVien");
            var sp = await context.SanPhams.FirstAsync();
            int initialStock = sp.SoLuongTon;

            var (_, _, order) = await orderService.CreateOrderAsync(staff.MaNd, null, new List<(int, int)> { (sp.MaSp, 1) }, "ChuyenKhoan");
            Assert.NotNull(order);

            var (recSucc, _, payment) = await orderService.ProcessPaymentAsync(order.MaDh, "ChuyenKhoan", order.TongTien, "FT999", markForReconciliation: true);
            Assert.True(recSucc);
            Assert.NotNull(payment);
            Assert.Equal("ChoDoiSoat", payment.TrangThai);
            Assert.Equal("ChoThanhToan", (await context.DonHangs.FindAsync(order.MaDh))!.TrangThai);
            Assert.Equal(initialStock, (await context.SanPhams.FindAsync(sp.MaSp))!.SoLuongTon);
        }

        [Fact]
        public async Task OrderService_Authorization_StaffCannotAccessOrCancelOtherStaffOrder()
        {
            using var context = GetInMemoryContext(nameof(OrderService_Authorization_StaffCannotAccessOrCancelOtherStaffOrder));
            var empService = new EmployeeService(context);
            var orderService = new OrderService(context, new VoucherService(context));

            var staff1 = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "NhanVien");
            var (_, _, staff2) = await empService.CreateEmployeeAsync("Nhân viên 2", "nv2@computerstore.com", "0911222333", "nv123", "NhanVien");
            Assert.NotNull(staff2);

            var sp = await context.SanPhams.FirstAsync();
            var (_, _, orderOfStaff1) = await orderService.CreateOrderAsync(staff1.MaNd, null, new List<(int, int)> { (sp.MaSp, 1) });
            Assert.NotNull(orderOfStaff1);

            // Nhân viên 2 không xem được chi tiết đơn của Nhân viên 1
            var deniedOrder = await orderService.GetOrderByIdAsync(orderOfStaff1.MaDh, staff2.MaNd, "NhanVien");
            Assert.Null(deniedOrder);

            // Nhân viên 2 truyền staffId của Nhân viên 1 vào bộ lọc vẫn bị khóa về phạm vi của chính mình
            var filteredList = await orderService.GetOrdersAsync(staffId: staff1.MaNd, currentUserId: staff2.MaNd, currentUserRole: "NhanVien");
            Assert.Empty(filteredList);

            // Nhân viên 2 không hủy được đơn của Nhân viên 1
            var (cancelDenied, _) = await orderService.CancelOrderAsync(orderOfStaff1.MaDh, staff2.MaNd, "NhanVien");
            Assert.False(cancelDenied);

            // Admin xem được toàn bộ
            var adminView = await orderService.GetOrderByIdAsync(orderOfStaff1.MaDh, currentUserRole: "Admin");
            Assert.NotNull(adminView);
        }

        // 4. UC04 - Nhân viên: Validate vai trò, chặn tự khóa, đặt lại mật khẩu không tự mở khóa
        [Fact]
        public async Task EmployeeService_Rules_ShouldEnforceRoleAndLockConstraints()
        {
            using var context = GetInMemoryContext(nameof(EmployeeService_Rules_ShouldEnforceRoleAndLockConstraints));
            var empService = new EmployeeService(context);
            var admin = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "Admin");

            var (badRoleSucc, _, _) = await empService.CreateEmployeeAsync("Test", "test@store.com", "0909000111", "nv123", "SuperUser");
            Assert.False(badRoleSucc);

            var (selfLockSucc, _) = await empService.LockEmployeeAsync(admin.MaNd, admin.MaNd);
            Assert.False(selfLockSucc);

            var staff = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "NhanVien");
            await empService.LockEmployeeAsync(staff.MaNd, admin.MaNd);
            var (resetSucc, _) = await empService.ResetPasswordAsync(staff.MaNd);
            Assert.True(resetSucc);

            // Đặt lại mật khẩu không tự mở khóa tài khoản (UC04.06)
            Assert.False((await context.NguoiDungs.FindAsync(staff.MaNd))!.TrangThai);
        }

        // 5. UC05 - Khách hàng: Chặn xóa khách đã có đơn & Lịch sử mua theo quyền Nhân viên
        [Fact]
        public async Task CustomerService_DeleteCustomerWithOrders_ShouldFail()
        {
            using var context = GetInMemoryContext(nameof(CustomerService_DeleteCustomerWithOrders_ShouldFail));
            var custService = new CustomerService(context);

            var cust = await context.KhachHangs.FirstAsync();
            var staff = await context.NguoiDungs.FirstAsync();

            context.DonHangs.Add(new DonHang
            {
                MaKh = cust.MaKh,
                MaNd = staff.MaNd,
                TongTien = 15000000m,
                TrangThai = "HoanTat"
            });
            await context.SaveChangesAsync();

            var (success, msg) = await custService.DeleteCustomerAsync(cust.MaKh);

            Assert.False(success);
            Assert.Contains("Không thể xóa", msg);
        }

        [Fact]
        public async Task CustomerService_GetCustomerOrders_ShouldRespectStaffScope()
        {
            using var context = GetInMemoryContext(nameof(CustomerService_GetCustomerOrders_ShouldRespectStaffScope));
            var custService = new CustomerService(context);
            var empService = new EmployeeService(context);

            var cust = await context.KhachHangs.FirstAsync();
            var staff1 = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "NhanVien");
            var (_, _, staff2) = await empService.CreateEmployeeAsync("NV Khác", "nvkhac@computerstore.com", "0933444555", "nv123", "NhanVien");

            context.DonHangs.Add(new DonHang { MaKh = cust.MaKh, MaNd = staff1.MaNd, TongTien = 1000000m, TrangThai = "HoanTat" });
            await context.SaveChangesAsync();

            var staff1Orders = await custService.GetCustomerOrdersAsync(cust.MaKh, staff1.MaNd);
            var staff2Orders = await custService.GetCustomerOrdersAsync(cust.MaKh, staff2!.MaNd);

            Assert.Single(staff1Orders);
            Assert.Empty(staff2Orders);
        }

        // 6. UC07 - Mã giảm giá: Chọn voucher tối ưu & Không vô hiệu hóa lặp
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

        // 7. UC08 & UC06.03 - Báo cáo doanh thu & Đối soát thanh toán
        [Fact]
        public async Task ReportService_RevenueAndReconciliation_ShouldExcludePendingAndCancelledOrders()
        {
            using var context = GetInMemoryContext(nameof(ReportService_RevenueAndReconciliation_ShouldExcludePendingAndCancelledOrders));
            var reportService = new ReportService(context);
            var staff = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "NhanVien");

            var d1 = new DonHang { MaNd = staff.MaNd, NgayDat = DateTime.Today.AddHours(9), TongTien = 10000000m, TrangThai = "HoanTat", PhuongThucThanhToan = "TienMat" };
            var d2 = new DonHang { MaNd = staff.MaNd, NgayDat = DateTime.Today.AddHours(10), TongTien = 5000000m, TrangThai = "ChoThanhToan", PhuongThucThanhToan = "TienMat" };
            var d3 = new DonHang { MaNd = staff.MaNd, NgayDat = DateTime.Today.AddHours(11), TongTien = 7000000m, TrangThai = "DaHuy", PhuongThucThanhToan = "TienMat" };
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

        // 8. UC09 - Cảnh báo tồn kho & Nhập kho cập nhật tồn + giá vốn bình quân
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
