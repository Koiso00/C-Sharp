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

        // 1. Kiểm tra mã hóa mật khẩu kèm Salt (UC01)
        [Fact]
        public void PasswordHelper_HashAndVerify_ShouldBeConsistent()
        {
            string password = "SecretPassword@123";
            string salt = PasswordHelper.GenerateSalt();
            string hash = PasswordHelper.HashPassword(password, salt);

            Assert.True(PasswordHelper.VerifyPassword(password, hash, salt));
            Assert.False(PasswordHelper.VerifyPassword("WrongPassword", hash, salt));
        }

        // 2. Ràng buộc UC05.05: Không được xóa khách hàng đã phát sinh đơn hàng
        [Fact]
        public async Task CustomerService_DeleteCustomerWithOrders_ShouldFail()
        {
            using var context = GetInMemoryContext("Test_DeleteCustomer");
            var custService = new CustomerService(context);

            var cust = await context.KhachHangs.FirstAsync();
            var staff = await context.NguoiDungs.FirstAsync();

            // Tạo 1 đơn hàng gắn với khách
            context.DonHangs.Add(new Core.Entities.DonHang
            {
                MaKh = cust.MaKh,
                MaNd = staff.MaNd,
                TongTien = 15000000m,
                TrangThai = "HoanTat"
            });
            await context.SaveChangesAsync();

            // Thử xóa khách
            var (success, msg) = await custService.DeleteCustomerAsync(cust.MaKh);

            Assert.False(success);
            Assert.Contains("Không thể xóa", msg);
        }

        // 3. Ràng buộc UC07: Tự động đánh giá Voucher giảm giá tối ưu
        [Fact]
        public async Task VoucherService_EvaluateBestVoucher_ShouldReturnHighestDiscount()
        {
            using var context = GetInMemoryContext("Test_Voucher");
            var voucherService = new VoucherService(context);

            // Đơn 25 triệu: 
            // - WELCOME (5%, max 500k) => 500k
            // - GAMING2026 (10%, min 20tr, max 2tr) => 2tr
            var (bestVoucher, discountAmount) = await voucherService.EvaluateBestVoucherAsync(25000000m);

            Assert.NotNull(bestVoucher);
            Assert.Equal("GAMING2026", bestVoucher.MaCode);
            Assert.Equal(2000000m, discountAmount);
        }

        // 4. Ràng buộc UC09: Cảnh báo hàng tồn kho khi Tồn <= Ngưỡng
        [Fact]
        public async Task InventoryService_WarningThreshold_ShouldIdentifyLowStock()
        {
            using var context = GetInMemoryContext("Test_Inventory");
            var invService = new InventoryService(context);

            var warnings = await invService.GetStockWarningsAsync();

            // PC Gaming ROG Strix G16 có tồn 4, ngưỡng 5 -> Phải nằm trong danh sách cảnh báo
            Assert.Contains(warnings, sp => sp.SoLuongTon <= sp.NguongCanhBao);
        }
    }
}
