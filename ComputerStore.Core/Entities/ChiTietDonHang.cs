namespace ComputerStore.Core.Entities
{
    public class ChiTietDonHang
    {
        public int MaCTDH { get; set; }
        public int SoLuong { get; set; }
        public decimal DonGia { get; set; } // Giá bán tại thời điểm lập đơn
        public decimal GiaVon { get; set; } // Giá vốn tại thời điểm lập đơn (để tính lãi gộp)
        public decimal ThanhTien { get; set; }

        // Foreign keys
        public int MaDh { get; set; }
        public virtual DonHang DonHang { get; set; } = null!;

        public int MaSp { get; set; }
        public virtual SanPham SanPham { get; set; } = null!;

        // Methods theo Class Diagram
        public decimal TinhThanhTien()
        {
            ThanhTien = SoLuong * DonGia;
            return ThanhTien;
        }
    }
}
