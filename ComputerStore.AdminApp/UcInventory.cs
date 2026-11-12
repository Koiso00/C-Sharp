using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using System.Drawing;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    public class UcInventory : UserControl
    {
        private readonly int _currentUserId;
        private DataGridView dgvStock = null!;
        private CheckBox chkWarningOnly = null!;
        private Button btnImport = null!;
        private Button btnSetThreshold = null!;

        public UcInventory(int currentUserId)
        {
            _currentUserId = currentUserId;
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(15);

            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 60 };

            chkWarningOnly = new CheckBox
            {
                Text = "Chỉ xem sản phẩm chạm ngưỡng cảnh báo",
                Location = new Point(0, 18),
                Size = new Size(300, 28),
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.Red
            };
            chkWarningOnly.CheckedChanged += async (s, e) => await LoadDataAsync();

            btnImport = new Button
            {
                Text = "+ Lập phiếu nhập kho",
                Location = new Point(310, 15),
                Size = new Size(160, 32),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnImport.Click += async (s, e) => await ShowImportDialogAsync();

            btnSetThreshold = new Button
            {
                Text = "Thiết lập ngưỡng",
                Location = new Point(480, 15),
                Size = new Size(130, 32),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSetThreshold.Click += async (s, e) => await DoSetThresholdAsync();

            pnlTop.Controls.AddRange(new Control[] { chkWarningOnly, btnImport, btnSetThreshold });

            dgvStock = new DataGridView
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

            this.Controls.Add(dgvStock);
            this.Controls.Add(pnlTop);

            this.Load += async (s, e) => await LoadDataAsync();
        }

        public async Task LoadDataAsync()
        {
            try
            {
                using var context = new ComputerStoreContext();
                var inventoryService = new InventoryService(context);
                var list = await inventoryService.GetInventoryListAsync(warningOnly: chkWarningOnly.Checked);

                dgvStock.DataSource = list.Select(p => new
                {
                    p.MaSp,
                    Tên_Máy_Tính = p.TenSp,
                    Loại = p.LoaiSanPham?.TenLoai,
                    Hãng = p.ThuongHieu?.TenTh,
                    Giá_Vốn = p.GiaVon.ToString("N0") + " đ",
                    Tồn_Kho = p.SoLuongTon,
                    Ngưỡng_Báo = p.NguongCanhBao,
                    Tình_Trạng = p.SoLuongTon <= p.NguongCanhBao ? "CẦN NHẬP THÊM" : "Đủ hàng"
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải tồn kho: " + ex.Message);
            }
        }

        private async Task DoSetThresholdAsync()
        {
            if (dgvStock.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn sản phẩm.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int spId = (int)dgvStock.SelectedRows[0].Cells["MaSp"].Value;
            string input = Microsoft.VisualBasic.Interaction.InputBox("Nhập ngưỡng cảnh báo tồn kho mới:", "Thiết lập ngưỡng", "5");
            if (int.TryParse(input, out int newThreshold))
            {
                using var context = new ComputerStoreContext();
                var inventoryService = new InventoryService(context);
                var (succ, msg) = await inventoryService.UpdateWarningThresholdAsync(spId, newThreshold);
                MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                await LoadDataAsync();
            }
        }

        private async Task ShowImportDialogAsync()
        {
            var dlg = new Form
            {
                Text = "Lập phiếu nhập kho",
                Size = new Size(520, 360),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblSup = new Label { Text = "Nhà cung cấp:", Location = new Point(30, 20), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var cbSup = new ComboBox { Location = new Point(30, 42), Size = new Size(440, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            var lblProd = new Label { Text = "Sản phẩm nhập:", Location = new Point(30, 80), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var cbProd = new ComboBox { Location = new Point(30, 102), Size = new Size(440, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            var lblQty = new Label { Text = "Số lượng nhập:", Location = new Point(30, 140), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numQty = new NumericUpDown { Location = new Point(30, 162), Size = new Size(200, 25), Minimum = 1, Maximum = 1000, Value = 10 };

            var lblPrice = new Label { Text = "Đơn giá nhập (VNĐ):", Location = new Point(270, 140), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numPrice = new NumericUpDown { Location = new Point(270, 162), Size = new Size(200, 25), Maximum = 1000000000, Value = 12000000 };

            var btnSubmit = new Button { Text = "LƯU & CẬP NHẬT KHO", Location = new Point(160, 230), Size = new Size(200, 42), BackColor = Color.FromArgb(25, 135, 84), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold) };

            try
            {
                using var ctx = new ComputerStoreContext();
                var invService = new InventoryService(ctx);
                var prodService = new ProductService(ctx);

                var suppliers = await invService.GetSuppliersAsync();
                cbSup.DataSource = suppliers;
                cbSup.DisplayMember = "TenNcc";
                cbSup.ValueMember = "MaNcc";

                var products = await prodService.GetProductsAsync();
                cbProd.DataSource = products;
                cbProd.DisplayMember = "TenSp";
                cbProd.ValueMember = "MaSp";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh mục nhập kho: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            btnSubmit.Click += async (s, e) =>
            {
                if (cbSup.SelectedValue == null || cbProd.SelectedValue == null)
                {
                    MessageBox.Show("Vui lòng chọn nhà cung cấp và sản phẩm.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int supId = (int)cbSup.SelectedValue;
                int prodId = (int)cbProd.SelectedValue;
                int qty = (int)numQty.Value;
                decimal price = numPrice.Value;

                var items = new List<(int, int, decimal)> { (prodId, qty, price) };

                btnSubmit.Enabled = false;
                btnSubmit.Text = "Đang lưu...";
                try
                {
                    using var ctx = new ComputerStoreContext();
                    var invService = new InventoryService(ctx);
                    var (succ, msg, _) = await invService.CreateImportReceiptAsync(_currentUserId, supId, items);

                    MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                    if (succ)
                    {
                        dlg.Close();
                        await LoadDataAsync();
                    }
                }
                finally
                {
                    btnSubmit.Enabled = true;
                    btnSubmit.Text = "LƯU & CẬP NHẬT KHO";
                }
            };

            dlg.Controls.AddRange(new Control[] { lblSup, cbSup, lblProd, cbProd, lblQty, numQty, lblPrice, numPrice, btnSubmit });
            dlg.ShowDialog(this);
        }
    }
}
