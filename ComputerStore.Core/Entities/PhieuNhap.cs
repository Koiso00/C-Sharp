namespace ComputerStore.Core.Entities
{
    public class PhieuNhap
    {
        public int MaPn { get; set; }
        public DateTime NgayNhap { get; set; } = DateTime.Now;
        public decimal TongTien { get; set; } = 0;
        public string TrangThai { get; set; } = "HoanTat"; // ChotPhieu

        // Foreign keys
        public int MaNcc { get; set; }
        public virtual NhaCungCap NhaCungCap { get; set; } = null!;

        public int MaNd { get; set; }
        public virtual NguoiDung NguoiDung { get; set; } = null!;

        // Navigation properties
        public virtual ICollection<ChiTietPhieuNhap> ChiTietPhieuNhaps { get; set; } = new List<ChiTietPhieuNhap>();

        // Methods theo Class Diagram
        public decimal TinhTongTien()
        {
            TongTien = ChiTietPhieuNhaps?.Sum(x => x.ThanhTien) ?? 0;
            return TongTien;
        }

        public void ChotPhieu()
        {
            TrangThai = "HoanTat";
        }
    }
}
