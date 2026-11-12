namespace ComputerStore.Core.Entities
{
    public class NhaCungCap
    {
        public int MaNcc { get; set; }
        public string TenNcc { get; set; } = string.Empty;
        public string Sdt { get; set; } = string.Empty;
        public string? DiaChi { get; set; }
        public string? Email { get; set; }

        // Navigation properties
        public virtual ICollection<PhieuNhap> PhieuNhaps { get; set; } = new List<PhieuNhap>();

        // Methods theo Class Diagram
        public void CapNhatThongTin(string tenNcc, string sdt, string? diaChi = null, string? email = null)
        {
            TenNcc = tenNcc;
            Sdt = sdt;
            DiaChi = diaChi;
            Email = email;
        }

        public ICollection<PhieuNhap> LayDanhSachPhieuNhap()
        {
            return PhieuNhaps;
        }
    }
}
