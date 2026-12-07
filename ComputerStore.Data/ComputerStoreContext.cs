using ComputerStore.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.Data
{
    public class ComputerStoreContext : DbContext
    {
        public ComputerStoreContext()
        {
        }

        public ComputerStoreContext(DbContextOptions<ComputerStoreContext> options)
            : base(options)
        {
        }

        public virtual DbSet<NguoiDung> NguoiDungs { get; set; } = null!;
        public virtual DbSet<KhachHang> KhachHangs { get; set; } = null!;
        public virtual DbSet<LoaiSanPham> LoaiSanPhams { get; set; } = null!;
        public virtual DbSet<ThuongHieu> ThuongHieus { get; set; } = null!;
        public virtual DbSet<SanPham> SanPhams { get; set; } = null!;
        public virtual DbSet<NhaCungCap> NhaCungCaps { get; set; } = null!;
        public virtual DbSet<PhieuNhap> PhieuNhaps { get; set; } = null!;
        public virtual DbSet<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; } = null!;
        public virtual DbSet<DonHang> DonHangs { get; set; } = null!;
        public virtual DbSet<ChiTietDonHang> ChiTietDonHangs { get; set; } = null!;
        public virtual DbSet<KhuyenMai> KhuyenMais { get; set; } = null!;
        public virtual DbSet<ThanhToan> ThanhToans { get; set; } = null!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                // Cho phép cả Desktop và các context tạo trực tiếp dùng cùng cấu hình khi chạy thử.
                var connectionString = Environment.GetEnvironmentVariable("COMPUTERSTORE_CONNECTION_STRING");
                optionsBuilder.UseSqlServer(string.IsNullOrWhiteSpace(connectionString)
                    ? "Server=.\\SQLEXPRESS;Database=ComputerStoreOnlineDb;Trusted_Connection=True;TrustServerCertificate=True;"
                    : connectionString);
            }
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // 1. NguoiDung
            modelBuilder.Entity<NguoiDung>(entity =>
            {
                entity.HasKey(e => e.MaNd);
                entity.Property(e => e.HoTen).HasMaxLength(150).IsRequired();
                entity.Property(e => e.Email).HasMaxLength(150).IsRequired();
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.Sdt).HasMaxLength(20).IsRequired();
                entity.Property(e => e.MatKhauHash).HasMaxLength(256).IsRequired();
                entity.Property(e => e.MatKhauSalt).HasMaxLength(256).IsRequired();
                entity.Property(e => e.VaiTro).HasMaxLength(50).IsRequired().HasDefaultValue("NhanVien");
                entity.Property(e => e.TrangThai).HasDefaultValue(true);
            });

            // 2. KhachHang
            modelBuilder.Entity<KhachHang>(entity =>
            {
                entity.HasKey(e => e.MaKh);
                entity.HasIndex(e => e.MaNd).IsUnique().HasFilter("[MaNd] IS NOT NULL");
                entity.HasOne(e => e.TaiKhoan).WithMany().HasForeignKey(e => e.MaNd).OnDelete(DeleteBehavior.Restrict);
                entity.Property(e => e.HoTen).HasMaxLength(150).IsRequired();
                entity.Property(e => e.Sdt).HasMaxLength(20).IsRequired();
                entity.HasIndex(e => e.Sdt).IsUnique();
                entity.Property(e => e.Email).HasMaxLength(150);
                entity.Property(e => e.DiaChi).HasMaxLength(255);
            });

            // 3. LoaiSanPham
            modelBuilder.Entity<LoaiSanPham>(entity =>
            {
                entity.HasKey(e => e.MaLoai);
                entity.Property(e => e.TenLoai).HasMaxLength(100).IsRequired();
                entity.Property(e => e.MoTa).HasMaxLength(255);
                entity.Property(e => e.TrangThai).HasDefaultValue(true);
            });

            // 4. ThuongHieu
            modelBuilder.Entity<ThuongHieu>(entity =>
            {
                entity.HasKey(e => e.MaTh);
                entity.Property(e => e.TenTh).HasMaxLength(100).IsRequired();
                entity.Property(e => e.QuocGia).HasMaxLength(100);
            });

            // 5. SanPham
            modelBuilder.Entity<SanPham>(entity =>
            {
                entity.HasKey(e => e.MaSp);
                entity.Property(e => e.TenSp).HasMaxLength(200).IsRequired();
                entity.Property(e => e.DonViTinh).HasMaxLength(50).HasDefaultValue("Cái");
                entity.Property(e => e.GiaVon).HasPrecision(18, 2).IsRequired();
                entity.Property(e => e.TyLeLoiNhuan).HasPrecision(5, 2).HasDefaultValue(0.2m);
                entity.Property(e => e.GiaBan).HasPrecision(18, 2).IsRequired();
                entity.Property(e => e.SoLuongTon).HasDefaultValue(0);
                entity.Property(e => e.NguongCanhBao).HasDefaultValue(5);
                entity.Property(e => e.TrangThai).HasDefaultValue(true);

                entity.HasOne(e => e.LoaiSanPham)
                    .WithMany(l => l.SanPhams)
                    .HasForeignKey(e => e.MaLoai)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.ThuongHieu)
                    .WithMany(t => t.SanPhams)
                    .HasForeignKey(e => e.MaTh)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 6. NhaCungCap
            modelBuilder.Entity<NhaCungCap>(entity =>
            {
                entity.HasKey(e => e.MaNcc);
                entity.Property(e => e.TenNcc).HasMaxLength(200).IsRequired();
                entity.Property(e => e.Sdt).HasMaxLength(20).IsRequired();
                entity.Property(e => e.DiaChi).HasMaxLength(255);
                entity.Property(e => e.Email).HasMaxLength(150);
            });

            // 7. PhieuNhap
            modelBuilder.Entity<PhieuNhap>(entity =>
            {
                entity.HasKey(e => e.MaPn);
                entity.Property(e => e.TongTien).HasPrecision(18, 2).HasDefaultValue(0);
                entity.Property(e => e.TrangThai).HasMaxLength(50).HasDefaultValue("HoanTat");

                entity.HasOne(e => e.NhaCungCap)
                    .WithMany(ncc => ncc.PhieuNhaps)
                    .HasForeignKey(e => e.MaNcc)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.NguoiDung)
                    .WithMany(nd => nd.PhieuNhaps)
                    .HasForeignKey(e => e.MaNd)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 8. ChiTietPhieuNhap
            modelBuilder.Entity<ChiTietPhieuNhap>(entity =>
            {
                entity.HasKey(e => e.MaCTPN);
                entity.Property(e => e.DonGiaNhap).HasPrecision(18, 2);
                entity.Property(e => e.ThanhTien).HasPrecision(18, 2);

                entity.HasOne(e => e.PhieuNhap)
                    .WithMany(pn => pn.ChiTietPhieuNhaps)
                    .HasForeignKey(e => e.MaPn)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.SanPham)
                    .WithMany(sp => sp.ChiTietPhieuNhaps)
                    .HasForeignKey(e => e.MaSp)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 9. KhuyenMai
            modelBuilder.Entity<KhuyenMai>(entity =>
            {
                entity.HasKey(e => e.MaKm);
                entity.Property(e => e.MaCode).HasMaxLength(50).IsRequired();
                entity.HasIndex(e => e.MaCode).IsUnique();
                entity.Property(e => e.TenKm).HasMaxLength(150).IsRequired();
                entity.Property(e => e.TyLeGiam).HasPrecision(5, 2);
                entity.Property(e => e.GiamToiDa).HasPrecision(18, 2);
                entity.Property(e => e.DonHangToiThieu).HasPrecision(18, 2);
                entity.Property(e => e.TrangThai).HasDefaultValue(true);
            });

            // 10. DonHang
            modelBuilder.Entity<DonHang>(entity =>
            {
                entity.HasKey(e => e.MaDh);
                entity.HasOne(e => e.AdminXuLy).WithMany().HasForeignKey(e => e.MaAdminXuLy).OnDelete(DeleteBehavior.Restrict);
                entity.Property(e => e.TongTienHang).HasPrecision(18, 2).HasDefaultValue(0);
                entity.Property(e => e.TienGiamGia).HasPrecision(18, 2).HasDefaultValue(0);
                entity.Property(e => e.TongTien).HasPrecision(18, 2).HasDefaultValue(0);
                entity.Property(e => e.TrangThai).HasMaxLength(50).HasDefaultValue("ChoThanhToan");
                entity.Property(e => e.PhuongThucThanhToan).HasMaxLength(50).HasDefaultValue("TienMat");

                entity.HasOne(e => e.KhachHang)
                    .WithMany(kh => kh.DonHangs)
                    .HasForeignKey(e => e.MaKh)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.SetNull);

                entity.HasOne(e => e.NguoiDung)
                    .WithMany(nd => nd.DonHangs)
                    .HasForeignKey(e => e.MaNd)
                    .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.KhuyenMai)
                    .WithMany(km => km.DonHangs)
                    .HasForeignKey(e => e.MaKm)
                    .IsRequired(false)
                    .OnDelete(DeleteBehavior.SetNull);
            });

            // 11. ChiTietDonHang
            modelBuilder.Entity<ChiTietDonHang>(entity =>
            {
                entity.HasKey(e => e.MaCTDH);
                entity.Property(e => e.DonGia).HasPrecision(18, 2);
                entity.Property(e => e.GiaVon).HasPrecision(18, 2);
                entity.Property(e => e.ThanhTien).HasPrecision(18, 2);

                entity.HasOne(e => e.DonHang)
                    .WithMany(dh => dh.ChiTietDonHangs)
                    .HasForeignKey(e => e.MaDh)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.SanPham)
                    .WithMany(sp => sp.ChiTietDonHangs)
                    .HasForeignKey(e => e.MaSp)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            // 12. ThanhToan
            modelBuilder.Entity<ThanhToan>(entity =>
            {
                entity.HasKey(e => e.MaTt);
                entity.Property(e => e.SoTien).HasPrecision(18, 2);
                entity.Property(e => e.PhuongThuc).HasMaxLength(50);
                entity.Property(e => e.TrangThai).HasMaxLength(50).HasDefaultValue("ThanhCong");
                entity.Property(e => e.MaGiaoDich).HasMaxLength(100);

                entity.HasOne(e => e.DonHang)
                    .WithMany(dh => dh.ThanhToans)
                    .HasForeignKey(e => e.MaDh)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
