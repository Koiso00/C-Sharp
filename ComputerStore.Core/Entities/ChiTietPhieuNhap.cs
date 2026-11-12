namespace ComputerStore.Core.Entities
{
    public class ChiTietPhieuNhap
    {
        public int MaCTPN { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGiaNhap { get; set; }
        public decimal ThanhTien { get; set; }

        // Foreign keys
        public int MaPn { get; set; }
        public virtual PhieuNhap PhieuNhap { get; set; } = null!;

        public int MaSp { get; set; }
        public virtual SanPham SanPham { get; set; } = null!;

        // Methods theo Class Diagram
        public decimal TinhThanhTien()
        {
            ThanhTien = SoLuong * DonGiaNhap;
            return ThanhTien;
        }
    }
}
