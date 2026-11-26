using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using System.Drawing;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    public class UcVouchers : UserControl
    {
        private DataGridView dgvVouchers = null!;
        private Button btnAdd = null!;
        private Button btnDisable = null!;
        private Button btnDetail = null!;

        public UcVouchers()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(15);

            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 60 };

            btnAdd = new Button
            {
                Text = "+ Tạo mã giảm giá mới",
                Location = new Point(0, 14),
                Size = new Size(180, 32),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAdd.Click += async (s, e) => await ShowAddVoucherDialogAsync();

            btnDetail = new Button
            {
                Text = "Xem chi tiết",
                Location = new Point(190, 14),
                Size = new Size(115, 32),
                BackColor = Color.FromArgb(13, 202, 240),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnDetail.Click += async (s, e) => await ShowVoucherDetailAsync();

            btnDisable = new Button
            {
                Text = "Vô hiệu hóa mã",
                Location = new Point(315, 14),
                Size = new Size(140, 32),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnDisable.Click += async (s, e) => await DoDisableVoucherAsync();

            pnlTop.Controls.AddRange(new Control[] { btnAdd, btnDetail, btnDisable });

            dgvVouchers = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.WhiteSmoke,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                Font = new Font("Segoe UI", 9)
            };
            dgvVouchers.DoubleClick += async (s, e) => await ShowVoucherDetailAsync();

            this.Controls.Add(dgvVouchers);
            this.Controls.Add(pnlTop);

            this.Load += async (s, e) => await LoadDataAsync();
        }

        public async Task LoadDataAsync()
        {
            try
            {
                using var context = new ComputerStoreContext();
                var voucherService = new VoucherService(context);
                var list = await voucherService.GetVouchersAsync();

                dgvVouchers.DataSource = list.Select(v => new
                {
                    v.MaKm,
                    Mã_Voucher = v.MaCode,
                    Tên_Chương_Trình = v.TenKm,
                    Giảm = v.TyLeGiam + "%",
                    Giảm_Tối_Đa = v.GiamToiDa.HasValue ? v.GiamToiDa.Value.ToString("N0") + " đ" : "Không giới hạn",
                    Đơn_Tối_Thiểu = v.DonHangToiThieu.ToString("N0") + " đ",
                    Hiệu_Lực_Từ = v.NgayBatDau.ToString("dd/MM/yyyy"),
                    Hiệu_Lực_Đến = v.NgayKetThuc.ToString("dd/MM/yyyy"),
                    Đã_Dùng = $"{v.DaSuDung} / {v.SoLuong}",
                    Trạng_Thái = v.TrangThai ? "Hoạt động" : "Vô hiệu"
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải mã giảm giá: " + ex.Message);
            }
        }

        private async Task<KhuyenMai?> GetSelectedVoucherAsync()
        {
            if (dgvVouchers.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một mã giảm giá.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

            int id = (int)dgvVouchers.SelectedRows[0].Cells["MaKm"].Value;
            using var context = new ComputerStoreContext();
            var km = await context.KhuyenMais.FindAsync(id);
            if (km == null)
            {
                MessageBox.Show("Mã giảm giá không còn tồn tại.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                await LoadDataAsync();
            }
            return km;
        }

        private async Task ShowVoucherDetailAsync()
        {
            var km = await GetSelectedVoucherAsync();
            if (km == null) return;

            string info = $"Mã voucher: {km.MaCode}\n" +
                          $"Tên chương trình: {km.TenKm}\n" +
                          $"Tỷ lệ giảm: {km.TyLeGiam}%\n" +
                          $"Mức giảm tối đa: {(km.GiamToiDa.HasValue ? km.GiamToiDa.Value.ToString("N0") + " đ" : "Không giới hạn")}\n" +
                          $"Giá trị đơn tối thiểu: {km.DonHangToiThieu:N0} đ\n" +
                          $"Thời gian áp dụng: {km.NgayBatDau:dd/MM/yyyy HH:mm} - {km.NgayKetThuc:dd/MM/yyyy HH:mm}\n" +
                          $"Lượt sử dụng: {km.DaSuDung} / {km.SoLuong}\n" +
                          $"Trạng thái: {(km.TrangThai ? "Hoạt động" : "Vô hiệu")}";

            MessageBox.Show(info, $"Điều kiện mã giảm giá {km.MaCode}", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task ShowAddVoucherDialogAsync()
        {
            var dlg = new Form
            {
                Text = "Tạo mã giảm giá khuyến mãi mới",
                Size = new Size(460, 440),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblCode = new Label { Text = "Mã Voucher (viết hoa, không dấu) (*):", Location = new Point(30, 15), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtCode = new TextBox { Location = new Point(30, 37), Size = new Size(380, 25), CharacterCasing = CharacterCasing.Upper };

            var lblName = new Label { Text = "Tên chương trình ưu đãi (*):", Location = new Point(30, 70), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtName = new TextBox { Location = new Point(30, 92), Size = new Size(380, 25) };

            var lblRate = new Label { Text = "Tỷ lệ giảm (%) (*):", Location = new Point(30, 125), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numRate = new NumericUpDown { Location = new Point(30, 147), Size = new Size(180, 25), Minimum = 1, Maximum = 100, Value = 10 };

            var lblMax = new Label { Text = "Giảm tối đa (VNĐ, 0 = không GH):", Location = new Point(230, 125), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numMax = new NumericUpDown { Location = new Point(230, 147), Size = new Size(180, 25), Maximum = 100000000, Value = 500000 };

            var lblMin = new Label { Text = "Giá trị đơn tối thiểu (VNĐ):", Location = new Point(30, 180), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numMin = new NumericUpDown { Location = new Point(30, 202), Size = new Size(180, 25), Maximum = 1000000000, Value = 5000000 };

            var lblQty = new Label { Text = "Số lượng mã phát hành:", Location = new Point(230, 180), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numQty = new NumericUpDown { Location = new Point(230, 202), Size = new Size(180, 25), Minimum = 1, Maximum = 10000, Value = 50 };

            var lblStart = new Label { Text = "Ngày bắt đầu:", Location = new Point(30, 235), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var dtpStart = new DateTimePicker { Location = new Point(30, 257), Size = new Size(180, 25), Format = DateTimePickerFormat.Short, Value = DateTime.Today };

            var lblEnd = new Label { Text = "Ngày kết thúc:", Location = new Point(230, 235), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var dtpEnd = new DateTimePicker { Location = new Point(230, 257), Size = new Size(180, 25), Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(30) };

            var btnSave = new Button
            {
                Text = "TẠO MÃ GIẢM GIÁ",
                Location = new Point(65, 320),
                Size = new Size(185, 42),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            var btnCancel = new Button
            {
                Text = "Hủy",
                Location = new Point(265, 320),
                Size = new Size(110, 42),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnCancel.Click += (s, e) => dlg.Close();

            btnSave.Click += async (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtCode.Text) || string.IsNullOrWhiteSpace(txtName.Text))
                {
                    MessageBox.Show("Vui lòng điền mã code và tên chương trình.", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                btnSave.Enabled = false;
                btnSave.Text = "Đang lưu...";
                try
                {
                    using var context = new ComputerStoreContext();
                    var voucherService = new VoucherService(context);

                    var km = new KhuyenMai
                    {
                        MaCode = txtCode.Text.Trim().ToUpper(),
                        TenKm = txtName.Text.Trim(),
                        TyLeGiam = numRate.Value,
                        GiamToiDa = numMax.Value > 0 ? numMax.Value : null,
                        DonHangToiThieu = numMin.Value,
                        SoLuong = (int)numQty.Value,
                        DaSuDung = 0,
                        NgayBatDau = dtpStart.Value.Date,
                        NgayKetThuc = dtpEnd.Value.Date.AddDays(1).AddSeconds(-1),
                        TrangThai = true
                    };

                    var (succ, msg, _) = await voucherService.CreateVoucherAsync(km);
                    MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                    if (succ)
                    {
                        dlg.Close();
                        await LoadDataAsync();
                    }
                }
                finally
                {
                    btnSave.Enabled = true;
                    btnSave.Text = "TẠO MÃ GIẢM GIÁ";
                }
            };

            dlg.Controls.AddRange(new Control[]
            {
                lblCode, txtCode, lblName, txtName, lblRate, numRate, lblMax, numMax,
                lblMin, numMin, lblQty, numQty, lblStart, dtpStart, lblEnd, dtpEnd, btnSave, btnCancel
            });
            dlg.ShowDialog(this);
        }

        private async Task DoDisableVoucherAsync()
        {
            var km = await GetSelectedVoucherAsync();
            if (km == null) return;

            if (!km.TrangThai)
            {
                MessageBox.Show($"Mã giảm giá '{km.MaCode}' hiện đã ở trạng thái Vô hiệu.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var confirm = MessageBox.Show(
                $"Bạn có chắc chắn muốn vô hiệu hóa mã giảm giá '{km.MaCode}'?\n(Các đơn hàng đã lưu vẫn giữ nguyên dữ liệu lịch sử)",
                "Xác nhận vô hiệu hóa",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            using var context = new ComputerStoreContext();
            var voucherService = new VoucherService(context);
            var (succ, msg) = await voucherService.DisableVoucherAsync(km.MaKm);
            MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            await LoadDataAsync();
        }
    }
}
