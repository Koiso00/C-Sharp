using ComputerStore.Core.Entities;
using ComputerStore.Data;
using ComputerStore.Services;
using System.Drawing;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    public class UcProducts : UserControl
    {
        private DataGridView dgvProducts = null!;
        private TextBox txtSearch = null!;
        private ComboBox cbCategory = null!;
        private Button btnAdd = null!;
        private Button btnEdit = null!;
        private Button btnToggleHide = null!;
        private bool _isLoading = false;

        public UcProducts()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Dock = DockStyle.Fill;
            this.BackColor = Color.White;
            this.Padding = new Padding(15);

            // Panel Top
            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 60 };

            txtSearch = new TextBox
            {
                Location = new Point(0, 15),
                Size = new Size(240, 28),
                Font = new Font("Segoe UI", 10),
                PlaceholderText = "Tìm theo tên máy tính..."
            };
            txtSearch.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) await LoadDataAsync(); };

            cbCategory = new ComboBox
            {
                Location = new Point(250, 15),
                Size = new Size(180, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10)
            };
            cbCategory.SelectedIndexChanged += async (s, e) => {
                if (!_isLoading) await LoadDataAsync();
            };

            var btnFilter = new Button
            {
                Text = "Tìm",
                Location = new Point(440, 14),
                Size = new Size(70, 30),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnFilter.Click += async (s, e) => await LoadDataAsync();

            btnAdd = new Button
            {
                Text = "+ Thêm",
                Location = new Point(520, 14),
                Size = new Size(80, 30),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnAdd.Click += async (s, e) => await ShowAddEditDialogAsync(null);

            btnEdit = new Button
            {
                Text = "Sửa",
                Location = new Point(610, 14),
                Size = new Size(70, 30),
                BackColor = Color.FromArgb(255, 193, 7),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnEdit.Click += async (s, e) => {
                var selected = await GetSelectedProductAsync();
                if (selected != null) await ShowAddEditDialogAsync(selected);
            };

            btnToggleHide = new Button
            {
                Text = "Ẩn / Hiện",
                Location = new Point(690, 14),
                Size = new Size(90, 30),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnToggleHide.Click += async (s, e) => await DoToggleHideAsync();

            pnlTop.Controls.AddRange(new Control[] { txtSearch, cbCategory, btnFilter, btnAdd, btnEdit, btnToggleHide });

            // DataGridView
            dgvProducts = new DataGridView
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

            this.Controls.Add(dgvProducts);
            this.Controls.Add(pnlTop);

            this.Load += async (s, e) => {
                _isLoading = true;
                await LoadCategoriesAsync();
                _isLoading = false;
                await LoadDataAsync();
            };
        }

        private async Task LoadCategoriesAsync()
        {
            using var context = new ComputerStoreContext();
            var productService = new ProductService(context);
            var cats = await productService.GetCategoriesAsync();

            cbCategory.Items.Clear();
            cbCategory.Items.Add(new { Id = 0, Name = "-- Tất cả danh mục --" });
            foreach (var c in cats)
            {
                cbCategory.Items.Add(new { Id = c.MaLoai, Name = c.TenLoai });
            }
            cbCategory.DisplayMember = "Name";
            cbCategory.ValueMember = "Id";
            cbCategory.SelectedIndex = 0;
        }

        public async Task LoadDataAsync()
        {
            try
            {
                int? catId = null;
                if (cbCategory.SelectedItem != null)
                {
                    dynamic selected = cbCategory.SelectedItem;
                    if (selected.Id > 0) catId = selected.Id;
                }

                using var context = new ComputerStoreContext();
                var productService = new ProductService(context);
                var list = await productService.GetProductsAsync(txtSearch.Text.Trim(), catId);

                dgvProducts.DataSource = list.Select(p => new
                {
                    p.MaSp,
                    Tên_Sản_Phẩm = p.TenSp,
                    Loại = p.LoaiSanPham?.TenLoai,
                    Hãng = p.ThuongHieu?.TenTh,
                    Giá_Vốn = p.GiaVon.ToString("N0") + " đ",
                    Giá_Bán = p.GiaBan.ToString("N0") + " đ",
                    Tồn_Kho = p.SoLuongTon,
                    Ngưỡng_Báo = p.NguongCanhBao,
                    Trạng_Thái = p.TrangThai ? "Đang bán" : "Đã ẩn"
                }).ToList();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải sản phẩm: " + ex.Message);
            }
        }

        private async Task<SanPham?> GetSelectedProductAsync()
        {
            if (dgvProducts.SelectedRows.Count == 0) return null;
            int id = (int)dgvProducts.SelectedRows[0].Cells["MaSp"].Value;

            using var context = new ComputerStoreContext();
            var productService = new ProductService(context);
            return await productService.GetProductByIdAsync(id);
        }

        private async Task DoToggleHideAsync()
        {
            var sp = await GetSelectedProductAsync();
            if (sp == null)
            {
                MessageBox.Show("Vui lòng chọn sản phẩm cần thao tác.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var context = new ComputerStoreContext();
            var productService = new ProductService(context);
            var (success, msg) = await productService.ToggleHideProductAsync(sp.MaSp);
            MessageBox.Show(msg, "Kết quả", MessageBoxButtons.OK, success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            await LoadDataAsync();
        }

        private async Task ShowAddEditDialogAsync(SanPham? sp)
        {
            bool isNew = sp == null;
            var dlg = new Form
            {
                Text = isNew ? "Thêm mới máy tính" : "Chỉnh sửa máy tính",
                Size = new Size(500, 520),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblName = new Label { Text = "Tên máy tính:", Location = new Point(30, 20), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtName = new TextBox { Text = sp?.TenSp ?? "", Location = new Point(30, 42), Size = new Size(420, 25) };

            var lblCat = new Label { Text = "Loại máy tính:", Location = new Point(30, 75), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var cbDlgCat = new ComboBox { Location = new Point(30, 97), Size = new Size(200, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            var lblBrand = new Label { Text = "Thương hiệu:", Location = new Point(250, 75), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var cbDlgBrand = new ComboBox { Location = new Point(250, 97), Size = new Size(200, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            var lblCost = new Label { Text = "Giá vốn (VNĐ):", Location = new Point(30, 130), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numCost = new NumericUpDown { Location = new Point(30, 152), Size = new Size(200, 25), Maximum = 1000000000, Value = sp?.GiaVon ?? 10000000 };

            var lblPrice = new Label { Text = "Giá bán (VNĐ):", Location = new Point(250, 130), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numPrice = new NumericUpDown { Location = new Point(250, 152), Size = new Size(200, 25), Maximum = 1000000000, Value = sp?.GiaBan ?? 12500000 };

            var lblSpecs = new Label { Text = "Thông số kỹ thuật (CPU, RAM, SSD, VGA):", Location = new Point(30, 185), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtSpecs = new TextBox { Text = sp?.ThongSoKyThuat ?? "", Location = new Point(30, 207), Size = new Size(420, 50), Multiline = true };

            var lblWarn = new Label { Text = "Ngưỡng cảnh báo tồn:", Location = new Point(30, 265), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numWarn = new NumericUpDown { Location = new Point(30, 287), Size = new Size(120, 25), Value = sp?.NguongCanhBao ?? 5 };

            var btnSave = new Button { Text = "LƯU DỮ LIỆU", Location = new Point(160, 420), Size = new Size(160, 40), BackColor = Color.FromArgb(13, 110, 253), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold) };

            try
            {
                using var ctx = new ComputerStoreContext();
                var prodService = new ProductService(ctx);
                var cats = await prodService.GetCategoriesAsync();
                cbDlgCat.DataSource = cats;
                cbDlgCat.DisplayMember = "TenLoai";
                cbDlgCat.ValueMember = "MaLoai";
                if (sp != null) cbDlgCat.SelectedValue = sp.MaLoai;

                var brands = await prodService.GetBrandsAsync();
                cbDlgBrand.DataSource = brands;
                cbDlgBrand.DisplayMember = "TenTh";
                cbDlgBrand.ValueMember = "MaTh";
                if (sp != null) cbDlgBrand.SelectedValue = sp.MaTh;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải thông tin danh mục: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            btnSave.Click += async (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text))
                {
                    MessageBox.Show("Vui lòng nhập tên máy tính.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (cbDlgCat.SelectedValue == null || cbDlgBrand.SelectedValue == null)
                {
                    MessageBox.Show("Vui lòng chọn loại máy và thương hiệu.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                btnSave.Enabled = false;
                btnSave.Text = "Đang lưu...";
                try
                {
                    using var ctx = new ComputerStoreContext();
                    var prodService = new ProductService(ctx);

                    if (isNew)
                    {
                        var newSp = new SanPham
                        {
                            TenSp = txtName.Text.Trim(),
                            MaLoai = (int)cbDlgCat.SelectedValue!,
                            MaTh = (int)cbDlgBrand.SelectedValue!,
                            GiaVon = numCost.Value,
                            GiaBan = numPrice.Value,
                            ThongSoKyThuat = txtSpecs.Text.Trim(),
                            NguongCanhBao = (int)numWarn.Value,
                            SoLuongTon = 0,
                            TrangThai = true
                        };
                        var (succ, msg, _) = await prodService.AddProductAsync(newSp);
                        MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                        if (succ) dlg.Close();
                    }
                    else
                    {
                        var existing = await prodService.GetProductByIdAsync(sp!.MaSp);
                        if (existing != null)
                        {
                            existing.TenSp = txtName.Text.Trim();
                            existing.MaLoai = (int)cbDlgCat.SelectedValue!;
                            existing.MaTh = (int)cbDlgBrand.SelectedValue!;
                            existing.GiaVon = numCost.Value;
                            existing.GiaBan = numPrice.Value;
                            existing.ThongSoKyThuat = txtSpecs.Text.Trim();
                            existing.NguongCanhBao = (int)numWarn.Value;

                            var (succ, msg) = await prodService.UpdateProductAsync(existing);
                            MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                            if (succ) dlg.Close();
                        }
                    }
                    await LoadDataAsync();
                }
                finally
                {
                    btnSave.Enabled = true;
                    btnSave.Text = "LƯU DỮ LIỆU";
                }
            };

            dlg.Controls.AddRange(new Control[] { lblName, txtName, lblCat, cbDlgCat, lblBrand, cbDlgBrand, lblCost, numCost, lblPrice, numPrice, lblSpecs, txtSpecs, lblWarn, numWarn, btnSave });
            dlg.ShowDialog(this);
        }
    }
}
