namespace ComputerStore.Core.Entities
{
    public class ThanhToan
    {
        public int MaTt { get; set; }
        public DateTime ThoiDiemThanhToan { get; set; } = DateTime.Now;
        public decimal SoTien { get; set; }
        public string PhuongThuc { get; set; } = "TienMat"; // TienMat | ChuyenKhoan | The
        public string TrangThai { get; set; } = "ThanhCong"; // ThanhCong | ChoDoiSoat | DaDoiSoat | DaHuy | ThatBai
        public string? MaGiaoDich { get; set; } // Mã giao dịch ngân hàng / trace POS

        // Foreign keys
        public int MaDh { get; set; }
        public virtual DonHang DonHang { get; set; } = null!;

        // Methods theo Class Diagram
        public void XacNhanThanhToan()
        {
            TrangThai = "ThanhCong";
            ThoiDiemThanhToan = DateTime.Now;
        }

        public string KiemTraTrangThai()
        {
            return TrangThai;
        }

        public void CapNhatTrangThai(string trangThaiMoi)
        {
            TrangThai = trangThaiMoi;
        }
    }
}
