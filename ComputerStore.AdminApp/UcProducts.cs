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
        private ComboBox cbBrand = null!;
        private ComboBox cbStatus = null!;
        private TextBox txtMinPrice = null!;
        private TextBox txtMaxPrice = null!;
        private Button btnDetail = null!;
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

            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 92 };

            // Hàng 1: Tìm kiếm, Loại, Thương hiệu, Trạng thái
            txtSearch = new TextBox
            {
                Location = new Point(0, 10),
                Size = new Size(210, 28),
                Font = new Font("Segoe UI", 9.5f),
                PlaceholderText = "Tìm tên, mã (#SP...), cấu hình..."
            };
            txtSearch.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) await LoadDataAsync(); };

            cbCategory = new ComboBox
            {
                Location = new Point(220, 10),
                Size = new Size(165, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            cbCategory.SelectedIndexChanged += async (s, e) => { if (!_isLoading) await LoadDataAsync(); };

            cbBrand = new ComboBox
            {
                Location = new Point(395, 10),
                Size = new Size(155, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            cbBrand.SelectedIndexChanged += async (s, e) => { if (!_isLoading) await LoadDataAsync(); };

            cbStatus = new ComboBox
            {
                Location = new Point(560, 10),
                Size = new Size(155, 28),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 9.5f)
            };
            cbStatus.Items.Add(new { Value = (bool?)null, Name = "-- Tất cả trạng thái --" });
            cbStatus.Items.Add(new { Value = (bool?)true, Name = "Đang kinh doanh" });
            cbStatus.Items.Add(new { Value = (bool?)false, Name = "Đã ẩn" });
            cbStatus.DisplayMember = "Name";
            cbStatus.ValueMember = "Value";
            cbStatus.SelectedIndex = 0;
            cbStatus.SelectedIndexChanged += async (s, e) => { if (!_isLoading) await LoadDataAsync(); };

            var btnFilter = new Button
            {
                Text = "Tìm / Lọc",
                Location = new Point(725, 9),
                Size = new Size(85, 30),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnFilter.Click += async (s, e) => await LoadDataAsync();

            var btnReset = new Button
            {
                Text = "Đặt lại",
                Location = new Point(818, 9),
                Size = new Size(72, 30),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnReset.Click += async (s, e) =>
            {
                _isLoading = true;
                txtSearch.Clear();
                txtMinPrice.Clear();
                txtMaxPrice.Clear();
                if (cbCategory.Items.Count > 0) cbCategory.SelectedIndex = 0;
                if (cbBrand.Items.Count > 0) cbBrand.SelectedIndex = 0;
                cbStatus.SelectedIndex = 0;
                _isLoading = false;
                await LoadDataAsync();
            };

            // Hàng 2: Lọc giá & Nút nghiệp vụ
            var lblPrice = new Label { Text = "Giá bán:", Location = new Point(0, 52), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            txtMinPrice = new TextBox { Location = new Point(62, 48), Size = new Size(110, 26), PlaceholderText = "Từ (VNĐ)" };
            var lblDash = new Label { Text = "-", Location = new Point(176, 52), AutoSize = true };
            txtMaxPrice = new TextBox { Location = new Point(188, 48), Size = new Size(110, 26), PlaceholderText = "Đến (VNĐ)" };

            btnDetail = new Button
            {
                Text = "Chi tiết",
                Location = new Point(320, 47),
                Size = new Size(80, 30),
                BackColor = Color.FromArgb(13, 202, 240),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnDetail.Click += async (s, e) =>
            {
                var selected = await GetSelectedProductAsync();
                if (selected != null) ShowProductDetailDialog(selected);
            };

            btnAdd = new Button
            {
                Text = "+ Thêm",
                Location = new Point(410, 47),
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
                Location = new Point(500, 47),
                Size = new Size(70, 30),
                BackColor = Color.FromArgb(255, 193, 7),
                ForeColor = Color.Black,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnEdit.Click += async (s, e) =>
            {
                var selected = await GetSelectedProductAsync();
                if (selected != null) await ShowAddEditDialogAsync(selected);
            };

            btnToggleHide = new Button
            {
                Text = "Ẩn / Mở bán",
                Location = new Point(580, 47),
                Size = new Size(105, 30),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnToggleHide.Click += async (s, e) => await DoToggleHideAsync();

            pnlTop.Controls.AddRange(new Control[]
            {
                txtSearch, cbCategory, cbBrand, cbStatus, btnFilter, btnReset,
                lblPrice, txtMinPrice, lblDash, txtMaxPrice, btnDetail, btnAdd, btnEdit, btnToggleHide
            });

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
            dgvProducts.DoubleClick += async (s, e) =>
            {
                var selected = await GetSelectedProductAsync();
                if (selected != null) ShowProductDetailDialog(selected);
            };

            this.Controls.Add(dgvProducts);
            this.Controls.Add(pnlTop);

            this.Load += async (s, e) =>
            {
                _isLoading = true;
                await LoadFiltersAsync();
                _isLoading = false;
                await LoadDataAsync();
            };
        }

        private async Task LoadFiltersAsync()
        {
            using var context = new ComputerStoreContext();
            var productService = new ProductService(context);

            var cats = await productService.GetCategoriesAsync();
            cbCategory.Items.Clear();
            cbCategory.Items.Add(new { Id = 0, Name = "-- Tất cả danh mục --" });
            foreach (var c in cats) cbCategory.Items.Add(new { Id = c.MaLoai, Name = c.TenLoai });
            cbCategory.DisplayMember = "Name";
            cbCategory.ValueMember = "Id";
            cbCategory.SelectedIndex = 0;

            var brands = await productService.GetBrandsAsync();
            cbBrand.Items.Clear();
            cbBrand.Items.Add(new { Id = 0, Name = "-- Tất cả hãng --" });
            foreach (var b in brands) cbBrand.Items.Add(new { Id = b.MaTh, Name = b.TenTh });
            cbBrand.DisplayMember = "Name";
            cbBrand.ValueMember = "Id";
            cbBrand.SelectedIndex = 0;
        }

        public async Task LoadDataAsync()
        {
            decimal? minPrice = null;
            decimal? maxPrice = null;

            if (!string.IsNullOrWhiteSpace(txtMinPrice.Text))
            {
                if (!decimal.TryParse(txtMinPrice.Text.Trim(), out decimal minVal))
                {
                    MessageBox.Show("Mức giá tối thiểu không hợp lệ.", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtMinPrice.Focus();
                    return;
                }
                minPrice = minVal;
            }

            if (!string.IsNullOrWhiteSpace(txtMaxPrice.Text))
            {
                if (!decimal.TryParse(txtMaxPrice.Text.Trim(), out decimal maxVal))
                {
                    MessageBox.Show("Mức giá tối đa không hợp lệ.", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtMaxPrice.Focus();
                    return;
                }
                maxPrice = maxVal;
            }

            if (!ProductService.IsValidPriceRange(minPrice, maxPrice))
            {
                MessageBox.Show("Khoảng giá lọc không hợp lệ (không được âm và giá từ phải <= giá đến).", "Cảnh báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                int? catId = null;
                if (cbCategory.SelectedItem != null)
                {
                    dynamic selectedCat = cbCategory.SelectedItem;
                    if (selectedCat.Id > 0) catId = selectedCat.Id;
                }

                int? brandId = null;
                if (cbBrand.SelectedItem != null)
                {
                    dynamic selectedBrand = cbBrand.SelectedItem;
                    if (selectedBrand.Id > 0) brandId = selectedBrand.Id;
                }

                bool? isActive = null;
                if (cbStatus.SelectedItem != null)
                {
                    dynamic selectedStatus = cbStatus.SelectedItem;
                    isActive = selectedStatus.Value;
                }

                using var context = new ComputerStoreContext();
                var productService = new ProductService(context);
                var list = await productService.GetProductsAsync(
                    txtSearch.Text.Trim(), catId, brandId, activeOnly: false, minPrice: minPrice, maxPrice: maxPrice, isActive: isActive);

                dgvProducts.DataSource = list.Select(p => new
                {
                    p.MaSp,
                    Mã = "#SP" + p.MaSp.ToString("D4"),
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
                MessageBox.Show("Lỗi tải sản phẩm: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task<SanPham?> GetSelectedProductAsync()
        {
            if (dgvProducts.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn một sản phẩm.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

            int id = (int)dgvProducts.SelectedRows[0].Cells["MaSp"].Value;
            using var context = new ComputerStoreContext();
            var productService = new ProductService(context);
            var sp = await productService.GetProductByIdAsync(id);
            if (sp == null)
            {
                MessageBox.Show("Sản phẩm không còn tồn tại.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                await LoadDataAsync();
            }
            return sp;
        }

        private void ShowProductDetailDialog(SanPham sp)
        {
            var dlg = new Form
            {
                Text = $"Chi tiết sản phẩm #SP{sp.MaSp:D4}",
                Size = new Size(640, 470),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                BackColor = Color.White
            };

            var pic = new PictureBox
            {
                Location = new Point(20, 20),
                Size = new Size(180, 180),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(248, 250, 252)
            };
            if (!string.IsNullOrWhiteSpace(sp.HinhAnh))
            {
                try
                {
                    if (File.Exists(sp.HinhAnh)) pic.Image = Image.FromFile(sp.HinhAnh);
                    else if (Uri.TryCreate(sp.HinhAnh, UriKind.Absolute, out _)) pic.LoadAsync(sp.HinhAnh);
                }
                catch { /* Bỏ qua nếu ảnh không hợp lệ */ }
            }

            var lblInfo = new Label
            {
                Location = new Point(215, 20),
                Size = new Size(390, 205),
                Font = new Font("Segoe UI", 9.5f),
                Text = $"Mã SP: #SP{sp.MaSp:D4}\n" +
                       $"Tên máy tính: {sp.TenSp}\n" +
                       $"Nhóm hàng: {sp.LoaiSanPham?.TenLoai ?? "-"}   |   Thương hiệu: {sp.ThuongHieu?.TenTh ?? "-"}\n" +
                       $"Đơn vị tính: {sp.DonViTinh}   |   Trạng thái: {(sp.TrangThai ? "Đang kinh doanh" : "Đã ẩn")}\n" +
                       $"Giá vốn: {sp.GiaVon:N0} đ   |   Tỷ lệ LN: {(sp.TyLeLoiNhuan * 100):N0}%\n" +
                       $"Giá bán: {sp.GiaBan:N0} đ\n" +
                       $"Tồn kho: {sp.SoLuongTon}   |   Ngưỡng cảnh báo: {sp.NguongCanhBao}"
            };

            var lblSpecsTitle = new Label { Text = "Thông số kỹ thuật:", Location = new Point(20, 225), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtSpecs = new TextBox
            {
                Location = new Point(20, 248),
                Size = new Size(585, 65),
                Multiline = true,
                ReadOnly = true,
                BackColor = Color.FromArgb(248, 250, 252),
                Text = sp.ThongSoKyThuat ?? "(Chưa cập nhật)"
            };

            var lblDescTitle = new Label { Text = "Mô tả:", Location = new Point(20, 322), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtDesc = new TextBox
            {
                Location = new Point(20, 345),
                Size = new Size(585, 65),
                Multiline = true,
                ReadOnly = true,
                BackColor = Color.FromArgb(248, 250, 252),
                Text = sp.MoTa ?? "(Chưa có mô tả)"
            };

            dlg.Controls.AddRange(new Control[] { pic, lblInfo, lblSpecsTitle, txtSpecs, lblDescTitle, txtDesc });
            dlg.ShowDialog(this);
        }

        private async Task DoToggleHideAsync()
        {
            var sp = await GetSelectedProductAsync();
            if (sp == null) return;

            string action = sp.TrangThai ? "ẩn (ngừng kinh doanh)" : "mở kinh doanh lại";
            var confirm = MessageBox.Show($"Bạn có chắc chắn muốn {action} sản phẩm '{sp.TenSp}'?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            using var context = new ComputerStoreContext();
            var productService = new ProductService(context);
            var (success, msg) = sp.TrangThai
                ? await productService.HideProductAsync(sp.MaSp)
                : await productService.ToggleHideProductAsync(sp.MaSp);

            MessageBox.Show(msg, "Kết quả", MessageBoxButtons.OK, success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
            await LoadDataAsync();
        }

        private async Task ShowAddEditDialogAsync(SanPham? sp)
        {
            bool isNew = sp == null;
            var dlg = new Form
            {
                Text = isNew ? "Thêm mới máy tính" : "Chỉnh sửa máy tính",
                Size = new Size(560, 600),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblName = new Label { Text = "Tên máy tính (*):", Location = new Point(25, 18), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtName = new TextBox { Text = sp?.TenSp ?? "", Location = new Point(25, 40), Size = new Size(495, 25) };

            var lblCat = new Label { Text = "Loại máy tính (*):", Location = new Point(25, 72), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var cbDlgCat = new ComboBox { Location = new Point(25, 94), Size = new Size(165, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            var lblBrand = new Label { Text = "Thương hiệu (*):", Location = new Point(205, 72), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var cbDlgBrand = new ComboBox { Location = new Point(205, 94), Size = new Size(165, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            var lblUnit = new Label { Text = "Đơn vị tính:", Location = new Point(385, 72), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtUnit = new TextBox { Text = sp?.DonViTinh ?? "Cái", Location = new Point(385, 94), Size = new Size(135, 25) };

            var lblCost = new Label { Text = "Giá vốn (VNĐ):", Location = new Point(25, 128), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numCost = new NumericUpDown { Location = new Point(25, 150), Size = new Size(165, 25), Maximum = 1000000000, Value = sp?.GiaVon ?? 10000000 };

            var lblMargin = new Label { Text = "Tỷ lệ LN (%):", Location = new Point(205, 128), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numMargin = new NumericUpDown { Location = new Point(205, 150), Size = new Size(105, 25), Maximum = 500, Value = (sp?.TyLeLoiNhuan ?? 0.2m) * 100m };

            var lblPrice = new Label { Text = "Giá bán (VNĐ) (*):", Location = new Point(325, 128), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numPrice = new NumericUpDown { Location = new Point(325, 150), Size = new Size(195, 25), Maximum = 1000000000, Value = sp?.GiaBan ?? 12000000 };

            var lblImg = new Label { Text = "Hình ảnh (Đường dẫn / URL):", Location = new Point(25, 184), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtImg = new TextBox { Text = sp?.HinhAnh ?? "", Location = new Point(25, 206), Size = new Size(405, 25) };
            var btnBrowse = new Button { Text = "Chọn...", Location = new Point(438, 205), Size = new Size(82, 27) };
            btnBrowse.Click += (s, e) =>
            {
                using var ofd = new OpenFileDialog { Filter = "Image Files|*.jpg;*.jpeg;*.png;*.webp;*.bmp" };
                if (ofd.ShowDialog(dlg) == DialogResult.OK) txtImg.Text = ofd.FileName;
            };

            var lblSpecs = new Label { Text = "Thông số kỹ thuật (CPU, RAM, SSD, VGA):", Location = new Point(25, 240), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtSpecs = new TextBox { Text = sp?.ThongSoKyThuat ?? "", Location = new Point(25, 262), Size = new Size(495, 65), Multiline = true };

            var lblDesc = new Label { Text = "Mô tả sản phẩm:", Location = new Point(25, 336), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var txtDesc = new TextBox { Text = sp?.MoTa ?? "", Location = new Point(25, 358), Size = new Size(495, 65), Multiline = true };

            var lblWarn = new Label { Text = "Ngưỡng cảnh báo tồn:", Location = new Point(25, 434), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numWarn = new NumericUpDown { Location = new Point(25, 456), Size = new Size(130, 25), Value = sp?.NguongCanhBao ?? 5 };

            var chkActive = new CheckBox
            {
                Text = "Đang kinh doanh (bỏ chọn để ẩn)",
                Location = new Point(190, 458),
                AutoSize = true,
                Checked = sp?.TrangThai ?? true,
                Enabled = !isNew
            };

            var btnSave = new Button { Text = "LƯU DỮ LIỆU", Location = new Point(135, 505), Size = new Size(160, 40), BackColor = Color.FromArgb(13, 110, 253), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            var btnCancel = new Button { Text = "Hủy", Location = new Point(310, 505), Size = new Size(100, 40), BackColor = Color.FromArgb(108, 117, 125), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            btnCancel.Click += (s, e) => dlg.Close();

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
                    txtName.Focus();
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
                            DonViTinh = txtUnit.Text.Trim(),
                            MaLoai = (int)cbDlgCat.SelectedValue!,
                            MaTh = (int)cbDlgBrand.SelectedValue!,
                            GiaVon = numCost.Value,
                            TyLeLoiNhuan = numMargin.Value / 100m,
                            GiaBan = numPrice.Value,
                            HinhAnh = txtImg.Text.Trim(),
                            ThongSoKyThuat = txtSpecs.Text.Trim(),
                            MoTa = txtDesc.Text.Trim(),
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
                            existing.DonViTinh = txtUnit.Text.Trim();
                            existing.MaLoai = (int)cbDlgCat.SelectedValue!;
                            existing.MaTh = (int)cbDlgBrand.SelectedValue!;
                            existing.GiaVon = numCost.Value;
                            existing.TyLeLoiNhuan = numMargin.Value / 100m;
                            existing.GiaBan = numPrice.Value;
                            existing.HinhAnh = txtImg.Text.Trim();
                            existing.ThongSoKyThuat = txtSpecs.Text.Trim();
                            existing.MoTa = txtDesc.Text.Trim();
                            existing.NguongCanhBao = (int)numWarn.Value;
                            existing.TrangThai = chkActive.Checked;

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

            dlg.Controls.AddRange(new Control[]
            {
                lblName, txtName, lblCat, cbDlgCat, lblBrand, cbDlgBrand, lblUnit, txtUnit,
                lblCost, numCost, lblMargin, numMargin, lblPrice, numPrice,
                lblImg, txtImg, btnBrowse, lblSpecs, txtSpecs, lblDesc, txtDesc,
                lblWarn, numWarn, chkActive, btnSave, btnCancel
            });
            dlg.ShowDialog(this);
        }
    }
}
