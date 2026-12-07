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
        public string VaiTro { get; set; } = "KhachHang"; // Admin | KhachHang
        public bool TrangThai { get; set; } = true; // true: HoatDong, false: BiKhoa

        // Navigation properties
        public virtual ICollection<DonHang> DonHangs { get; set; } = new List<DonHang>();
        public virtual ICollection<PhieuNhap> PhieuNhaps { get; set; } = new List<PhieuNhap>();

        // Methods theo Class Diagram
        public bool DangNhap(string password, string storedSalt, string storedHash)
        {
            return Helpers.PasswordHelper.VerifyPassword(password, storedHash, storedSalt) && TrangThai;
        }

        public void DoiMatKhau(string newPassword)
        {
            MatKhauSalt = Helpers.PasswordHelper.GenerateSalt();
            MatKhauHash = Helpers.PasswordHelper.HashPassword(newPassword, MatKhauSalt);
        }

        public void KhoaTaiKhoan()
        {
            TrangThai = false;
        }

        public void MoKhoaTaiKhoan()
        {
            TrangThai = true;
        }

        public const string DefaultResetPassword = "123456";

        public void DatLaiMatKhau(string defaultPassword = DefaultResetPassword)
        {
            DoiMatKhau(defaultPassword);
        }
    }
}
