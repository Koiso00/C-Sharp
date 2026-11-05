namespace ComputerStore.Core.Entities
{
    public class LoaiSanPham
    {
        public int MaLoai { get; set; }
        public string TenLoai { get; set; } = string.Empty; // Laptop, PC Gaming, PC Van Phong, AIO
        public string? MoTa { get; set; }
        public bool TrangThai { get; set; } = true;

        // Navigation properties
        public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();
    }
}
