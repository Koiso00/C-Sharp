using ComputerStore.Data;
using ComputerStore.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// 1. Cấu hình DbContext dùng chung SQL Server
builder.Services.AddDbContext<ComputerStoreContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection") 
        ?? "Server=.\\SQLEXPRESS;Database=ComputerStoreOnlineDb;Trusted_Connection=True;TrustServerCertificate=True;"));

// 2. Đăng ký các Business Services vào DI Container
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<CustomerService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<VoucherService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession();

// 3. Cấu hình Cookie Authentication cho phân hệ Web Nhân viên
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Login";
        options.LogoutPath = "/Logout";
        options.AccessDeniedPath = "/AccessDenied";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.Events.OnValidatePrincipal = async context =>
        {
            var id = context.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var db = context.HttpContext.RequestServices.GetRequiredService<ComputerStoreContext>();
            if (!int.TryParse(id, out var userId) || !await db.NguoiDungs.AnyAsync(u => u.MaNd == userId && u.TrangThai && u.VaiTro == "KhachHang"))
            {
                context.RejectPrincipal();
                await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(context.HttpContext, CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });

builder.Services.AddRazorPages(options =>
{
    // Bắt buộc xác thực trên toàn bộ ứng dụng trừ trang Login
    options.Conventions.AuthorizeFolder("/");
    options.Conventions.AllowAnonymousToPage("/Login");
    options.Conventions.AllowAnonymousToPage("/Register");
    options.Conventions.AllowAnonymousToPage("/Index");
    options.Conventions.AllowAnonymousToPage("/Shop/Detail");
    options.Conventions.AllowAnonymousToPage("/Shop/Cart");
    options.Conventions.AuthorizePage("/Shop/MyOrders", "Customer");
    options.Conventions.AuthorizeFolder("/Pos", "LegacyStaff");
    options.Conventions.AuthorizeFolder("/Customers", "LegacyStaff");
    options.Conventions.AuthorizeFolder("/Inventory", "LegacyStaff");
    options.Conventions.AuthorizePage("/Orders/Index", "LegacyStaff");
});
builder.Services.AddAuthorization(options => { options.AddPolicy("Customer", policy => policy.RequireRole("KhachHang")); options.AddPolicy("LegacyStaff", policy => policy.RequireRole("NhanVien")); });

var app = builder.Build();

// 4. Khởi tạo & Tự động Seed Data vào SQL Server khi ứng dụng chạy lần đầu
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ComputerStoreContext>();
        DbInitializer.Seed(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Lỗi khi khởi tạo hoặc Seed CSDL.");
    }
}

// Configure HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseSession();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
