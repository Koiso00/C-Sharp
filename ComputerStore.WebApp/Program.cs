using ComputerStore.Data;
using ComputerStore.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
var builder=WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<ComputerStoreContext>(o=>o.UseSqlServer(builder.Configuration.GetConnectionString("ComputerStore")));
builder.Services.AddScoped<AuthService>();builder.Services.AddScoped<ProductService>();builder.Services.AddScoped<VoucherService>();builder.Services.AddScoped<OrderService>();builder.Services.AddScoped<InventoryService>();builder.Services.AddScoped<CustomerService>();builder.Services.AddScoped<ReportService>();
builder.Services.AddRazorPages();builder.Services.AddDistributedMemoryCache();builder.Services.AddSession(o=>{o.Cookie.HttpOnly=true;o.Cookie.IsEssential=true;});builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o=>{o.LoginPath="/Login";o.AccessDeniedPath="/Login";o.Events.OnValidatePrincipal=async ctx=>{var id=ctx.Principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;var db=ctx.HttpContext.RequestServices.GetRequiredService<ComputerStoreContext>();if(!int.TryParse(id,out var uid)||!await db.NguoiDungs.AnyAsync(x=>x.MaNd==uid&&x.TrangThai&&x.VaiTro=="KhachHang")){ctx.RejectPrincipal();await Microsoft.AspNetCore.Authentication.AuthenticationHttpContextExtensions.SignOutAsync(ctx.HttpContext);}};});builder.Services.AddAuthorization();
var app=builder.Build(); if(!app.Environment.IsDevelopment()){app.UseExceptionHandler("/Error");app.UseHsts();} app.UseStaticFiles();app.UseRouting();app.UseSession();app.UseAuthentication();app.UseAuthorization();app.MapRazorPages();using(var scope=app.Services.CreateScope()) await DbInitializer.SeedAsync(scope.ServiceProvider.GetRequiredService<ComputerStoreContext>());app.Run();

