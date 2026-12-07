using ComputerStore.Core.Entities;
using ComputerStore.Core.Helpers;

namespace ComputerStore.Data
{
    public static class DbInitializer
    {
        public static void Seed(ComputerStoreContext context)
        {
            // Tự động tạo Database nếu chưa tồn tại
            var createdDatabase = context.Database.EnsureCreated();

            // 1. Seed NguoiDung (Admin)
            if (!context.NguoiDungs.Any())
            {
                var adminSalt = PasswordHelper.GenerateSalt();
                var adminHash = PasswordHelper.HashPassword("admin123", adminSalt);

                context.NguoiDungs.AddRange(
                    new NguoiDung
                    {
                        HoTen = "Quản trị viên Hệ thống",
                        Email = "admin@computerstore.com",
                        Sdt = "0901234567",
                        MatKhauHash = adminHash,
                        MatKhauSalt = adminSalt,
                        VaiTro = "Admin",
                        TrangThai = true
                    }
                );
                context.SaveChanges();
            }

            // 2. Seed LoaiSanPham
            if (!context.LoaiSanPhams.Any())
            {
                context.LoaiSanPhams.AddRange(
                    new LoaiSanPham { TenLoai = "Laptop", MoTa = "Máy tính xách tay văn phòng, mỏng nhẹ", TrangThai = true },
                    new LoaiSanPham { TenLoai = "PC Gaming", MoTa = "Máy tính để bàn cấu hình cao chiến game", TrangThai = true },
                    new LoaiSanPham { TenLoai = "PC Văn Phòng", MoTa = "Máy tính đồng bộ làm việc văn phòng", TrangThai = true },
                    new LoaiSanPham { TenLoai = "All-in-One", MoTa = "Máy tính tất cả trong một nhỏ gọn tiện lợi", TrangThai = true }
                );
                context.SaveChanges();
            }

            // 3. Seed ThuongHieu
            if (!context.ThuongHieus.Any())
            {
                context.ThuongHieus.AddRange(
                    new ThuongHieu { TenTh = "Dell", QuocGia = "Hoa Kỳ" },
                    new ThuongHieu { TenTh = "ASUS", QuocGia = "Đài Loan" },
                    new ThuongHieu { TenTh = "Lenovo", QuocGia = "Trung Quốc" },
                    new ThuongHieu { TenTh = "MSI", QuocGia = "Đài Loan" },
                    new ThuongHieu { TenTh = "HP", QuocGia = "Hoa Kỳ" },
                    new ThuongHieu { TenTh = "Apple", QuocGia = "Hoa Kỳ" }
                );
                context.SaveChanges();
            }

            // 4. Seed SanPham
            if (!context.SanPhams.Any())
            {
                var loaiLaptop = context.LoaiSanPhams.First(l => l.TenLoai == "Laptop");
                var loaiPCGaming = context.LoaiSanPhams.First(l => l.TenLoai == "PC Gaming");
                var thDell = context.ThuongHieus.First(t => t.TenTh == "Dell");
                var thAsus = context.ThuongHieus.First(t => t.TenTh == "ASUS");

                context.SanPhams.AddRange(
                    new SanPham
                    {
                        TenSp = "Laptop Dell Inspiron 15 3520",
                        DonViTinh = "Cái",
                        GiaVon = 12000000m,
                        TyLeLoiNhuan = 0.25m,
                        GiaBan = 15000000m,
                        SoLuongTon = 15,
                        NguongCanhBao = 5,
                        MaLoai = loaiLaptop.MaLoai,
                        MaTh = thDell.MaTh,
                        ThongSoKyThuat = "CPU Intel Core i5-1235U | RAM 8GB | SSD 512GB | Màn hình 15.6 inch FHD 120Hz",
                        MoTa = "Dòng laptop học tập, văn phòng bán chạy nhất của Dell.",
                        TrangThai = true
                    },
                    new SanPham
                    {
                        TenSp = "Laptop ASUS TUF Gaming F15",
                        DonViTinh = "Cái",
                        GiaVon = 16000000m,
                        TyLeLoiNhuan = 0.20m,
                        GiaBan = 19200000m,
                        SoLuongTon = 8,
                        NguongCanhBao = 5,
                        MaLoai = loaiLaptop.MaLoai,
                        MaTh = thAsus.MaTh,
                        ThongSoKyThuat = "CPU Intel Core i5-12500H | RAM 16GB | SSD 512GB | RTX 3050 4GB | 15.6 inch 144Hz",
                        MoTa = "Laptop gaming độ bền chuẩn quân đội, tản nhiệt mát mẻ.",
                        TrangThai = true
                    },
                    new SanPham
                    {
                        TenSp = "PC Gaming ROG Strix G16",
                        DonViTinh = "Bộ",
                        GiaVon = 22000000m,
                        TyLeLoiNhuan = 0.25m,
                        GiaBan = 27500000m,
                        SoLuongTon = 4, // Dưới ngưỡng cảnh báo để test chức năng cảnh báo
                        NguongCanhBao = 5,
                        MaLoai = loaiPCGaming.MaLoai,
                        MaTh = thAsus.MaTh,
                        ThongSoKyThuat = "CPU Core i7-13700F | RAM 32GB RGB | SSD 1TB NVMe | RTX 4060Ti 8GB | Nguồn 750W Gold",
                        MoTa = "Cỗ máy chiến mượt mà mọi tựa game AAA và đồ họa 3D.",
                        TrangThai = true
                    }
                );
                context.SaveChanges();
            }

            // 5. Seed KhachHang
            if (!context.KhachHangs.Any())
            {
                context.KhachHangs.AddRange(
                    new KhachHang
                    {
                        HoTen = "Trần Văn An",
                        Sdt = "0987654321",
                        Email = "an.tran@gmail.com",
                        DiaChi = "123 An Dương Vương, P.4, Q.5, TP.HCM",
                        GhiChu = "Khách quen thường mua linh kiện"
                    },
                    new KhachHang
                    {
                        HoTen = "Lê Thị Bích",
                        Sdt = "0978123456",
                        Email = "bich.le@gmail.com",
                        DiaChi = "456 Nguyễn Tri Phương, Q.10, TP.HCM",
                        GhiChu = "Khách hàng doanh nghiệp nhỏ"
                    }
                );
                context.SaveChanges();
            }

            // Tạo tài khoản khách mẫu nếu chưa có tài khoản KhachHang nào trong CSDL
            if (!context.NguoiDungs.Any(u => u.VaiTro == "KhachHang") && !context.KhachHangs.Any(k => k.Sdt == "0907777888"))
            {
                var sampleCustomer = new NguoiDung
                {
                    HoTen = "Khách hàng mẫu", Email = "khachhang1@gmail.com", Sdt = "0907777888",
                    VaiTro = "KhachHang", TrangThai = true
                };
                sampleCustomer.DoiMatKhau("kh123");
                context.KhachHangs.Add(new KhachHang
                {
                    HoTen = sampleCustomer.HoTen, Email = sampleCustomer.Email, Sdt = sampleCustomer.Sdt,
                    DiaChi = "273 An Dương Vương, Quận 5, TP.HCM", TaiKhoan = sampleCustomer
                });
                context.SaveChanges();
            }

            // 6. Seed NhaCungCap
            if (!context.NhaCungCaps.Any())
            {
                context.NhaCungCaps.AddRange(
                    new NhaCungCap
                    {
                        TenNcc = "Nhà phân phối máy tính Minh An (mẫu)",
                        Sdt = "0900000001",
                        Email = "minhan@example.com",
                        DiaChi = "TP. Hồ Chí Minh"
                    },
                    new NhaCungCap
                    {
                        TenNcc = "Nhà phân phối linh kiện Thiên Hà (mẫu)",
                        Sdt = "0900000002",
                        Email = "thienha@example.com",
                        DiaChi = "TP. Hồ Chí Minh"
                    }
                );
                context.SaveChanges();
            }

            // 7. Seed KhuyenMai
            if (!context.KhuyenMais.Any())
            {
                context.KhuyenMais.AddRange(
                    new KhuyenMai
                    {
                        MaCode = "WELCOME",
                        TenKm = "Khuyến mãi Chào Mừng Khách Mới",
                        TyLeGiam = 5m, // Giảm 5%
                        GiamToiDa = 500000m,
                        DonHangToiThieu = 5000000m,
                        NgayBatDau = DateTime.Now.AddDays(-30),
                        NgayKetThuc = DateTime.Now.AddDays(180),
                        SoLuong = 50,
                        DaSuDung = 0,
                        TrangThai = true
                    },
                    new KhuyenMai
                    {
                        MaCode = "GAMING2026",
                        TenKm = "Tri Ân Game Thủ Giảm Khủng",
                        TyLeGiam = 10m, // Giảm 10%
                        GiamToiDa = 2000000m,
                        DonHangToiThieu = 20000000m,
                        NgayBatDau = DateTime.Now.AddDays(-10),
                        NgayKetThuc = DateTime.Now.AddDays(60),
                        SoLuong = 30,
                        DaSuDung = 0,
                        TrangThai = true
                    }
                );
                context.SaveChanges();
            }
        }
    }
}
