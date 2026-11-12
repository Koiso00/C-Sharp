namespace ComputerStore.Core.Entities
{
    public class ThuongHieu
    {
        public int MaTh { get; set; }
        public string TenTh { get; set; } = string.Empty; // Dell, Asus, HP, Lenovo, MSI, Apple,...
        public string? QuocGia { get; set; }

        // Navigation properties
        public virtual ICollection<SanPham> SanPhams { get; set; } = new List<SanPham>();

        // Methods theo Class Diagram
        public ICollection<SanPham> LayDanhSachSanPham()
        {
            return SanPhams;
        }
    }
}
