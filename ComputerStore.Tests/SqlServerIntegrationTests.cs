using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ComputerStore.Tests;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("COMPUTERSTORE_TEST_SQL")))
            Skip = "Set COMPUTERSTORE_TEST_SQL to run isolated SQL Server integration tests.";
    }
}

public class SqlServerIntegrationTests
{
    private static async Task RunIsolatedAsync(Func<DbContextOptions<ComputerStoreContext>, Task> test)
    {
        var connection = new SqlConnectionStringBuilder(Environment.GetEnvironmentVariable("COMPUTERSTORE_TEST_SQL"));
        connection.InitialCatalog = "ComputerStoreIntegration_" + Guid.NewGuid().ToString("N");
        var options = new DbContextOptionsBuilder<ComputerStoreContext>().UseSqlServer(connection.ConnectionString).Options;
        await using var setup = new ComputerStoreContext(options);
        try
        {
            await setup.Database.EnsureCreatedAsync();
            DbInitializer.Seed(setup);
            await test(options);
        }
        finally
        {
            await setup.Database.EnsureDeletedAsync();
        }
    }

    private static OrderService Orders(ComputerStoreContext context) => new(context, new VoucherService(context));

    private static async Task<(int CustomerId, int AdminId, int ProductId, int Stock)> PrepareAsync(ComputerStoreContext context)
    {
        var auth = new AuthService(context);
        var registration = await auth.RegisterCustomerAsync("Khách thử", "integration@example.com", "0909999999", "pass123", "Địa chỉ thử");
        Assert.True(registration.Success, registration.Message);
        var customer = (await auth.LoginAsync("integration@example.com", "pass123")).User!;
        var admin = await context.NguoiDungs.FirstAsync(u => u.VaiTro == "Admin");
        var product = await context.SanPhams.FirstAsync(p => p.SoLuongTon >= 2);
        return (customer.MaNd, admin.MaNd, product.MaSp, product.SoLuongTon);
    }

    [SqlServerFact]
    public async Task OnlineFlow_PersistsOrderPaymentInventoryAndReport()
    {
        await RunIsolatedAsync(async options =>
        {
            await using var context = new ComputerStoreContext(options);
            var (customer, admin, product, stock) = await PrepareAsync(context);
            var service = Orders(context);
            var created = await service.CreateCustomerOrderAsync(customer, [(product, 2)], "COD", "Khách thử", "0909999999", "Địa chỉ thử");
            Assert.True(created.Success, created.Message);
            Assert.Equal(stock, (await context.SanPhams.FindAsync(product))!.SoLuongTon);
            var payment = await service.ProcessPaymentAsync(created.Order!.MaDh, "COD", created.Order.TongTien, adminId: admin);
            Assert.True(payment.Success, payment.Message);
            context.ChangeTracker.Clear();
            var saved = await service.GetOrderByIdAsync(created.Order.MaDh, customer, "KhachHang");
            Assert.NotNull(saved);
            Assert.Equal("HoanTat", saved.TrangThai);
            Assert.Equal(admin, saved.MaAdminXuLy);
            Assert.Equal(stock - 2, (await context.SanPhams.FindAsync(product))!.SoLuongTon);
            var report = await new ReportService(context).GetPaymentReconciliationAsync(DateTime.Today, DateTime.Today.AddDays(1));
            Assert.Equal(saved.TongTien, report.GrandTotal);
        });
    }

    [SqlServerFact]
    public async Task ConcurrentApproval_SameOrderCompletesOnce()
    {
        await RunIsolatedAsync(async options =>
        {
            await using var setup = new ComputerStoreContext(options);
            var (customer, admin, product, stock) = await PrepareAsync(setup);
            var created = await Orders(setup).CreateCustomerOrderAsync(customer, [(product, 1)], "COD", "Khách", "0909999999", "Địa chỉ");
            Assert.True(created.Success, created.Message);
            var orderId = created.Order!.MaDh;
            var total = created.Order.TongTien;
            async Task<bool> Approve() { await using var db = new ComputerStoreContext(options); return (await Orders(db).ProcessPaymentAsync(orderId, "COD", total, adminId: admin)).Success; }
            var results = await Task.WhenAll(Task.Run(Approve), Task.Run(Approve));
            Assert.Single(results, x => x);
            setup.ChangeTracker.Clear();
            Assert.Equal(stock - 1, (await setup.SanPhams.FindAsync(product))!.SoLuongTon);
            Assert.Equal(1, await setup.ThanhToans.CountAsync(p => p.MaDh == orderId && p.TrangThai == "ThanhCong"));
        });
    }

    [SqlServerFact]
    public async Task ConcurrentApproval_LastItemCannotBeSoldTwice()
    {
        await RunIsolatedAsync(async options =>
        {
            await using var setup = new ComputerStoreContext(options);
            var (customer, admin, productId, _) = await PrepareAsync(setup);
            var product = (await setup.SanPhams.FindAsync(productId))!;
            product.SoLuongTon = 1;
            await setup.SaveChangesAsync();
            var a = await Orders(setup).CreateCustomerOrderAsync(customer, [(productId, 1)], "COD", "Khách", "0909999999", "Địa chỉ");
            var b = await Orders(setup).CreateCustomerOrderAsync(customer, [(productId, 1)], "COD", "Khách", "0909999999", "Địa chỉ");
            Assert.True(a.Success, a.Message); Assert.True(b.Success, b.Message);
            async Task<bool> Approve(DonHang order) { await using var db = new ComputerStoreContext(options); return (await Orders(db).ProcessPaymentAsync(order.MaDh, "COD", order.TongTien, adminId: admin)).Success; }
            var results = await Task.WhenAll(Task.Run(() => Approve(a.Order!)), Task.Run(() => Approve(b.Order!)));
            Assert.Single(results, x => x);
            setup.ChangeTracker.Clear();
            Assert.Equal(0, (await setup.SanPhams.FindAsync(productId))!.SoLuongTon);
        });
    }

    [SqlServerFact]
    public async Task ConcurrentApprovalAndCancellation_OnlyOneStateWins()
    {
        await RunIsolatedAsync(async options =>
        {
            await using var setup = new ComputerStoreContext(options);
            var (customer, admin, product, stock) = await PrepareAsync(setup);
            var created = await Orders(setup).CreateCustomerOrderAsync(customer, [(product, 1)], "COD", "Khách", "0909999999", "Địa chỉ");
            Assert.True(created.Success, created.Message);
            var order = created.Order!;
            async Task<bool> Approve() { await using var db = new ComputerStoreContext(options); return (await Orders(db).ProcessPaymentAsync(order.MaDh, "COD", order.TongTien, adminId: admin)).Success; }
            async Task<bool> Cancel() { await using var db = new ComputerStoreContext(options); try { return (await Orders(db).CancelOrderAsync(order.MaDh, customer, "KhachHang")).Success; } catch (SqlException) { return false; } }
            var results = await Task.WhenAll(Task.Run(Approve), Task.Run(Cancel));
            Assert.Single(results, x => x);
            setup.ChangeTracker.Clear();
            var saved = (await setup.DonHangs.FindAsync(order.MaDh))!;
            Assert.Contains(saved.TrangThai, new[] { "HoanTat", "DaHuy" });
            Assert.Equal(saved.TrangThai == "HoanTat" ? stock - 1 : stock, (await setup.SanPhams.FindAsync(product))!.SoLuongTon);
        });
    }
}
