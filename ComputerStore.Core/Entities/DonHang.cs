namespace ComputerStore.Core.Entities
{
    public class DonHang
    {
        public int MaDh { get; set; }
        public DateTime NgayDat { get; set; } = DateTime.Now;
        public decimal TongTienHang { get; set; } = 0; // Tổng tiền trước giảm
        public decimal TienGiamGia { get; set; } = 0; // Tiền giảm giá
        public decimal TongTien { get; set; } = 0; // Tiền thực tế sau giảm
        public string TrangThai { get; set; } = "ChoThanhToan"; // ChoThanhToan | HoanTat | DaHuy
        public string PhuongThucThanhToan { get; set; } = "TienMat"; // TienMat | ChuyenKhoan | The
        public string? GhiChu { get; set; }
        public string? TenNguoiNhan { get; set; }
        public string? SdtNguoiNhan { get; set; }
        public string? DiaChiGiaoHang { get; set; }
        public int? MaAdminXuLy { get; set; }
        public virtual NguoiDung? AdminXuLy { get; set; }

        // Foreign keys
        public int? MaKh { get; set; } // Nullable nếu là "Khách lẻ"
        public virtual KhachHang? KhachHang { get; set; }

        public int MaNd { get; set; } // Nhân viên lập đơn
        public virtual NguoiDung NguoiDung { get; set; } = null!;

        public int? MaKm { get; set; } // Khuyến mãi áp dụng nếu có
        public virtual KhuyenMai? KhuyenMai { get; set; }

        // Navigation properties
        public virtual ICollection<ChiTietDonHang> ChiTietDonHangs { get; set; } = new List<ChiTietDonHang>();
        public virtual ICollection<ThanhToan> ThanhToans { get; set; } = new List<ThanhToan>();

        // Methods theo Class Diagram
        public decimal TinhTongTien()
        {
            TongTienHang = ChiTietDonHangs?.Sum(c => c.ThanhTien) ?? 0;
            TongTien = TongTienHang - TienGiamGia;
            if (TongTien < 0) TongTien = 0;
            return TongTien;
        }

        public void ApDungKhuyenMai(KhuyenMai km)
        {
            if (km != null && km.KiemTraHopLe(TongTienHang))
            {
                MaKm = km.MaKm;
                KhuyenMai = km;
                TienGiamGia = km.TinhTienGiam(TongTienHang);
                TinhTongTien();
            }
        }

        public void CapNhatTrangThai(string trangThaiMoi)
        {
            TrangThai = trangThaiMoi;
        }

        public bool HuyDon()
        {
            if (TrangThai == "ChoThanhToan")
            {
                TrangThai = "DaHuy";
                return true;
            }
            return false;
        }
    }
}
