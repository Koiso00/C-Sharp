namespace ComputerStore.Core.Entities
{
    public class NguoiDung
    {
        public int MaNd { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string Sdt { get; set; } = string.Empty;
        public string MatKhauHash { get; set; } = string.Empty;
        public string MatKhauSalt { get; set; } = string.Empty;
        public string VaiTro { get; set; } = "NhanVien"; // Admin | NhanVien
        public bool TrangThai { get; set; } = true; // true: HoatDong, false: BiKhoa

        // Navigation properties
        public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();
        public virtual ICollection<PhieuNhap> PhieuNhaps { get; set; } = new List<PhieuNhap>();
    }
}
