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
    }
}
