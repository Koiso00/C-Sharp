namespace ComputerStore.Core.Entities
{
    public class KhachHang
    {
        public int MaKh { get; set; }
        public int? MaNd { get; set; }
        public virtual NguoiDung? TaiKhoan { get; set; }
        public string HoTen { get; set; } = string.Empty;
        public string Sdt { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? DiaChi { get; set; }
        public string? GhiChu { get; set; }

        // Navigation properties
        public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();

        // Methods theo Class Diagram
        public void CapNhatThongTin(string hoTen, string sdt, string? email = null, string? diaChi = null)
        {
            HoTen = hoTen;
            Sdt = sdt;
            Email = email;
            DiaChi = diaChi;
        }

        public ICollection<DonHang> LayDanhSachDonHang()
        {
            return DonHangs;
        }
    }
}
