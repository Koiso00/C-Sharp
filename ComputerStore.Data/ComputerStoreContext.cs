using ComputerStore.Core;
using Microsoft.EntityFrameworkCore;
namespace ComputerStore.Data;
public class ComputerStoreContext(DbContextOptions<ComputerStoreContext> options):DbContext(options) {
 public DbSet<NguoiDung> NguoiDungs => Set<NguoiDung>(); public DbSet<KhachHang> KhachHangs => Set<KhachHang>(); public DbSet<LoaiSanPham> LoaiSanPhams => Set<LoaiSanPham>(); public DbSet<ThuongHieu> ThuongHieus => Set<ThuongHieu>(); public DbSet<SanPham> SanPhams => Set<SanPham>(); public DbSet<NhaCungCap> NhaCungCaps => Set<NhaCungCap>(); public DbSet<PhieuNhap> PhieuNhaps => Set<PhieuNhap>(); public DbSet<ChiTietPhieuNhap> ChiTietPhieuNhaps => Set<ChiTietPhieuNhap>(); public DbSet<KhuyenMai> KhuyenMais => Set<KhuyenMai>(); public DbSet<DonHang> DonHangs => Set<DonHang>(); public DbSet<ChiTietDonHang> ChiTietDonHangs => Set<ChiTietDonHang>(); public DbSet<ThanhToan> ThanhToans => Set<ThanhToan>();
 protected override void OnModelCreating(ModelBuilder b) {
  foreach(var p in b.Model.GetEntityTypes().SelectMany(e=>e.GetProperties()).Where(p=>p.ClrType==typeof(decimal)||p.ClrType==typeof(decimal?))) p.SetPrecision(18); 
  foreach(var p in b.Model.GetEntityTypes().SelectMany(e=>e.GetProperties()).Where(p=>p.ClrType==typeof(decimal)||p.ClrType==typeof(decimal?))) p.SetScale(2);
  b.Entity<NguoiDung>().HasIndex(x=>x.Email).IsUnique(); b.Entity<KhachHang>().HasIndex(x=>x.Sdt).IsUnique(); b.Entity<KhachHang>().HasIndex(x=>x.MaNd).IsUnique().HasFilter("[MaNd] IS NOT NULL"); b.Entity<KhuyenMai>().HasIndex(x=>x.MaCode).IsUnique();
  b.Entity<KhachHang>().HasOne(x=>x.NguoiDung).WithOne().HasForeignKey<KhachHang>(x=>x.MaNd).OnDelete(DeleteBehavior.SetNull);
  b.Entity<SanPham>().HasOne(x=>x.LoaiSanPham).WithMany().HasForeignKey(x=>x.MaLoai).OnDelete(DeleteBehavior.Restrict); b.Entity<SanPham>().HasOne(x=>x.ThuongHieu).WithMany().HasForeignKey(x=>x.MaTh).OnDelete(DeleteBehavior.Restrict);
  b.Entity<DonHang>().HasOne(x=>x.NguoiDung).WithMany().HasForeignKey(x=>x.MaNd).OnDelete(DeleteBehavior.Restrict); b.Entity<DonHang>().HasOne(x=>x.KhachHang).WithMany().HasForeignKey(x=>x.MaKh).OnDelete(DeleteBehavior.SetNull); b.Entity<DonHang>().HasOne(x=>x.KhuyenMai).WithMany().HasForeignKey(x=>x.MaKm).OnDelete(DeleteBehavior.SetNull);
  b.Entity<PhieuNhap>().HasOne(x=>x.NguoiDung).WithMany().HasForeignKey(x=>x.MaNd).OnDelete(DeleteBehavior.Restrict); b.Entity<PhieuNhap>().HasOne(x=>x.NhaCungCap).WithMany().HasForeignKey(x=>x.MaNcc).OnDelete(DeleteBehavior.Restrict);
  b.Entity<DonHang>().HasMany(x=>x.ChiTiet).WithOne().HasForeignKey(x=>x.MaDh).OnDelete(DeleteBehavior.Cascade); b.Entity<DonHang>().HasMany(x=>x.ThanhToans).WithOne().HasForeignKey(x=>x.MaDh).OnDelete(DeleteBehavior.Cascade); b.Entity<PhieuNhap>().HasMany(x=>x.ChiTiet).WithOne().HasForeignKey(x=>x.MaPn).OnDelete(DeleteBehavior.Cascade);
  b.Entity<ChiTietDonHang>().HasOne(x=>x.SanPham).WithMany().HasForeignKey(x=>x.MaSp).OnDelete(DeleteBehavior.Restrict); b.Entity<ChiTietPhieuNhap>().HasOne(x=>x.SanPham).WithMany().HasForeignKey(x=>x.MaSp).OnDelete(DeleteBehavior.Restrict);
 }
}

