namespace ComputerStore.Core.Entities
{
    public class SanPham
    {
        public int MaSp { get; set; }
        public string TenSp { get; set; } = string.Empty;
        public string DonViTinh { get; set; } = "Cái";
        public decimal GiaVon { get; set; }
        public decimal TyLeLoiNhuan { get; set; } = 0.2m; // 20%
        public decimal GiaBan { get; set; }
        public int SoLuongTon { get; set; } = 0;
        public int NguongCanhBao { get; set; } = 5; // Ngưỡng cảnh báo tồn kho
        public string? HinhAnh { get; set; }
        public string? MoTa { get; set; }
        public string? ThongSoKyThuat { get; set; } // CPU, RAM, SSD, VGA, Màn hình...
        public bool TrangThai { get; set; } = true; // true: DangKinhDoanh, false: An (NgungKinhDoanh)

        // Foreign keys
        public int MaLoai { get; set; }
        public virtual LoaiSanPham LoaiSanPham { get; set; } = null!;

        public int MaTh { get; set; }
        public virtual ThuongHieu ThuongHieu { get; set; } = null!;

        // Navigation properties
        public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
        public virtual ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; } = new List<ChiTietPhieuNhap>();

        // Methods theo Class Diagram
        public decimal TinhGiaBan()
        {
            GiaBan = GiaVon * (1 + TyLeLoiNhuan);
            return GiaBan;
        }

        public void CapNhatGiaVonBinhQuan(decimal giaNhapMoi, int soLuongNhap)
        {
            if (SoLuongTon + soLuongNhap > 0)
            {
                GiaVon = ((GiaVon * SoLuongTon) + (giaNhapMoi * soLuongNhap)) / (SoLuongTon + soLuongNhap);
            }
        }

        public void CapNhatTonKho(int soLuong)
        {
            SoLuongTon += soLuong;
        }

        public bool KiemTraTonKho(int soLuongYeuCau)
        {
            return SoLuongTon >= soLuongYeuCau;
        }

        public void XoaMem()
        {
            TrangThai = false;
        }
    }
}
