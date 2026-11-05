namespace ComputerStore.Core.Entities
{
    public class KhuyenMai
    {
        public int MaKm { get; set; }
        public string MaCode { get; set; } = string.Empty; // Mã voucher, VD: GIAM10, TET2026
        public string TenKm { get; set; } = string.Empty;
        public decimal TyLeGiam { get; set; } // % giảm (0 - 100)
        public decimal? GiamToiDa { get; set; } // Mức giảm tối đa (VNĐ)
        public decimal DonHangToiThieu { get; set; } = 0; // Đơn tối thiểu áp dụng
        public DateTime NgayBatDau { get; set; }
        public DateTime NgayKetThuc { get; set; }
        public int SoLuong { get; set; } = 100; // Số lượt dùng tối đa
        public int DaSuDung { get; set; } = 0;
        public bool TrangThai { get; set; } = true; // true: HoatDong, false: VoHieu

        // Navigation properties
        public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();
    }
}
