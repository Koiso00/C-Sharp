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
        private TextBox txtSearch = null!;
        private CheckBox chkWarningOnly = null!;
        private DataGridView dgvStock = null!;

        private DataGridView dgvReceipts = null!;
        private DataGridView dgvReceiptDetails = null!;
        private List<PhieuNhap> _loadedReceipts = new();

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

            var tabs = new TabControl { Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9.5f) };

            // === TAB 1: Tồn kho & Cảnh báo ===
            var tabStock = new TabPage("Tồn kho & Ngưỡng cảnh báo") { Padding = new Padding(10), BackColor = Color.White };
            var pnlTop = new Panel { Dock = DockStyle.Top, Height = 60 };

            txtSearch = new TextBox
            {
                Location = new Point(0, 15),
                Size = new Size(230, 28),
                PlaceholderText = "Tìm tên hoặc mã SP (#SP...)..."
            };
            txtSearch.KeyDown += async (s, e) => { if (e.KeyCode == Keys.Enter) await LoadStockAsync(); };

            var btnSearch = new Button
            {
                Text = "Tìm",
                Location = new Point(240, 14),
                Size = new Size(65, 30),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSearch.Click += async (s, e) => await LoadStockAsync();

            chkWarningOnly = new CheckBox
            {
                Text = "Chỉ xem SP chạm ngưỡng",
                Location = new Point(318, 17),
                Size = new Size(195, 26),
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                ForeColor = Color.Red
            };
            chkWarningOnly.CheckedChanged += async (s, e) => await LoadStockAsync();

            var btnImport = new Button
            {
                Text = "+ Lập phiếu nhập kho",
                Location = new Point(525, 14),
                Size = new Size(160, 32),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnImport.Click += async (s, e) => await ShowImportDialogAsync();

            var btnSetThreshold = new Button
            {
                Text = "Thiết lập ngưỡng",
                Location = new Point(695, 14),
                Size = new Size(135, 32),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            btnSetThreshold.Click += async (s, e) => await DoSetThresholdAsync();

            pnlTop.Controls.AddRange(new Control[] { txtSearch, btnSearch, chkWarningOnly, btnImport, btnSetThreshold });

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
            dgvStock.DataBindingComplete += (s, e) =>
            {
                if (!dgvStock.Columns.Contains("Tình_Trạng")) return;
                foreach (DataGridViewRow row in dgvStock.Rows)
                {
                    if (row.Cells["Tình_Trạng"].Value?.ToString() == "CẦN NHẬP THÊM")
                    {
                        row.DefaultCellStyle.BackColor = Color.FromArgb(254, 226, 226);
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(153, 27, 27);
                    }
                }
            };

            tabStock.Controls.Add(dgvStock);
            tabStock.Controls.Add(pnlTop);

            // === TAB 2: Lịch sử phiếu nhập kho ===
            var tabReceipts = new TabPage("Lịch sử Phiếu nhập kho") { Padding = new Padding(10), BackColor = Color.White };
            var pnlReceiptTop = new Panel { Dock = DockStyle.Top, Height = 45 };
            var btnRefreshReceipts = new Button
            {
                Text = "Tải lại danh sách",
                Location = new Point(0, 6),
                Size = new Size(140, 30),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            btnRefreshReceipts.Click += async (s, e) => await LoadReceiptsAsync();
            pnlReceiptTop.Controls.Add(btnRefreshReceipts);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                SplitterDistance = 260
            };

            dgvReceipts = new DataGridView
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
            dgvReceipts.SelectionChanged += (s, e) => ShowSelectedReceiptDetails();

            dgvReceiptDetails = new DataGridView
            {
                Dock = DockStyle.Fill,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                Font = new Font("Segoe UI", 9)
            };

            split.Panel1.Controls.Add(dgvReceipts);
            split.Panel2.Controls.Add(dgvReceiptDetails);

            tabReceipts.Controls.Add(split);
            tabReceipts.Controls.Add(pnlReceiptTop);

            tabs.TabPages.Add(tabStock);
            tabs.TabPages.Add(tabReceipts);
            this.Controls.Add(tabs);

            this.Load += async (s, e) =>
            {
                await LoadStockAsync();
                await LoadReceiptsAsync();
            };
        }

        public async Task LoadStockAsync()
        {
            try
            {
                using var context = new ComputerStoreContext();
                var inventoryService = new InventoryService(context);
                var list = await inventoryService.GetInventoryListAsync(
                    txtSearch.Text.Trim(),
                    warningOnly: chkWarningOnly.Checked,
                    activeOnly: chkWarningOnly.Checked);

                dgvStock.DataSource = list.Select(p => new
                {
                    p.MaSp,
                    Mã_SP = "#SP" + p.MaSp.ToString("D4"),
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

        private async Task LoadReceiptsAsync()
        {
            try
            {
                using var context = new ComputerStoreContext();
                var inventoryService = new InventoryService(context);
                _loadedReceipts = await inventoryService.GetImportReceiptsAsync();

                dgvReceipts.DataSource = _loadedReceipts.Select(r => new
                {
                    r.MaPn,
                    Mã_Phiếu = "#PN" + r.MaPn.ToString("D5"),
                    Ngày_Nhập = r.NgayNhap.ToString("dd/MM/yyyy HH:mm"),
                    Nhà_Cung_Cấp = r.NhaCungCap?.TenNcc ?? "-",
                    Người_Lập = r.NguoiDung?.HoTen ?? "-",
                    Số_Dòng = r.ChiTietPhieuNhaps.Count,
                    Tổng_Tiền = r.TongTien.ToString("N0") + " đ",
                    Trạng_Thái = AdminDialogs.FormatOrderStatus(r.TrangThai)
                }).ToList();

                ShowSelectedReceiptDetails();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải phiếu nhập kho: " + ex.Message);
            }
        }

        private void ShowSelectedReceiptDetails()
        {
            if (dgvReceipts.SelectedRows.Count == 0)
            {
                dgvReceiptDetails.DataSource = null;
                return;
            }

            int maPn = (int)dgvReceipts.SelectedRows[0].Cells["MaPn"].Value;
            var receipt = _loadedReceipts.FirstOrDefault(r => r.MaPn == maPn);
            if (receipt == null)
            {
                dgvReceiptDetails.DataSource = null;
                return;
            }

            dgvReceiptDetails.DataSource = receipt.ChiTietPhieuNhaps.Select(ct => new
            {
                Mã_SP = "#SP" + ct.MaSp.ToString("D4"),
                Tên_Sản_Phẩm = ct.SanPham?.TenSp ?? $"SP #{ct.MaSp}",
                Số_Lượng_Nhập = ct.SoLuong,
                Đơn_Giá_Nhập = ct.DonGiaNhap.ToString("N0") + " đ",
                Thành_Tiền = ct.ThanhTien.ToString("N0") + " đ"
            }).ToList();
        }

        private async Task DoSetThresholdAsync()
        {
            if (dgvStock.SelectedRows.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn sản phẩm.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int spId = (int)dgvStock.SelectedRows[0].Cells["MaSp"].Value;
            string spName = dgvStock.SelectedRows[0].Cells["Tên_Máy_Tính"].Value?.ToString() ?? "";
            int currentThreshold = (int)dgvStock.SelectedRows[0].Cells["Ngưỡng_Báo"].Value;

            using var dlg = new Form
            {
                Text = "Thiết lập ngưỡng cảnh báo tồn kho",
                Size = new Size(400, 215),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblProd = new Label
            {
                Text = $"Sản phẩm: {spName}\nNgưỡng cảnh báo hiện tại: {currentThreshold}",
                Location = new Point(20, 15),
                Size = new Size(345, 42),
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            var lblNew = new Label { Text = "Ngưỡng mới (số nguyên >= 0):", Location = new Point(20, 65), AutoSize = true };
            var txtVal = new TextBox { Location = new Point(20, 88), Size = new Size(340, 26), Text = currentThreshold.ToString() };

            var btnSave = new Button
            {
                Text = "Lưu ngưỡng",
                Location = new Point(150, 130),
                Size = new Size(105, 32),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };
            var btnCancel = new Button
            {
                Text = "Hủy",
                Location = new Point(265, 130),
                Size = new Size(95, 32),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnCancel.Click += (s, e) => dlg.Close();

            btnSave.Click += async (s, e) =>
            {
                if (!int.TryParse(txtVal.Text.Trim(), out int newThreshold) || newThreshold < 0)
                {
                    MessageBox.Show("Ngưỡng cảnh báo phải là số nguyên không âm (>= 0).", "Dữ liệu không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtVal.Focus();
                    return;
                }

                using var context = new ComputerStoreContext();
                var inventoryService = new InventoryService(context);
                var (succ, msg) = await inventoryService.UpdateWarningThresholdAsync(spId, newThreshold);
                MessageBox.Show(msg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                if (succ)
                {
                    dlg.Close();
                    await LoadStockAsync();
                }
            };

            dlg.Controls.AddRange(new Control[] { lblProd, lblNew, txtVal, btnSave, btnCancel });
            dlg.ShowDialog(this);
        }

        private async Task ShowImportDialogAsync()
        {
            var dlg = new Form
            {
                Text = "Lập phiếu nhập kho",
                Size = new Size(760, 520),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lblSup = new Label { Text = "Nhà cung cấp (*):", Location = new Point(20, 15), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var cbSup = new ComboBox { Location = new Point(20, 37), Size = new Size(340, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            var lblProd = new Label { Text = "Sản phẩm nhập (*):", Location = new Point(20, 75), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var cbProd = new ComboBox { Location = new Point(20, 97), Size = new Size(280, 25), DropDownStyle = ComboBoxStyle.DropDownList };

            var lblQty = new Label { Text = "Số lượng:", Location = new Point(315, 75), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numQty = new NumericUpDown { Location = new Point(315, 97), Size = new Size(90, 25), Minimum = 1, Maximum = 10000, Value = 5 };

            var lblPrice = new Label { Text = "Đơn giá nhập (VNĐ):", Location = new Point(420, 75), AutoSize = true, Font = new Font("Segoe UI", 9, FontStyle.Bold) };
            var numPrice = new NumericUpDown { Location = new Point(420, 97), Size = new Size(165, 25), Maximum = 1000000000, Value = 12000000 };

            var btnAddLine = new Button
            {
                Text = "+ Thêm dòng",
                Location = new Point(600, 95),
                Size = new Size(125, 29),
                BackColor = Color.FromArgb(13, 110, 253),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            var dgvLines = new DataGridView
            {
                Location = new Point(20, 140),
                Size = new Size(705, 240),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.WhiteSmoke,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false
            };

            var btnRemoveLine = new Button
            {
                Text = "Xóa dòng chọn",
                Location = new Point(20, 392),
                Size = new Size(125, 32),
                BackColor = Color.FromArgb(220, 53, 69),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 9, FontStyle.Bold)
            };

            var lblTotal = new Label
            {
                Text = "Tổng tiền phiếu nhập: 0 đ",
                Location = new Point(165, 398),
                AutoSize = true,
                Font = new Font("Segoe UI", 10.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 53, 69)
            };

            var btnSubmit = new Button
            {
                Text = "LƯU & CẬP NHẬT KHO",
                Location = new Point(415, 425),
                Size = new Size(190, 40),
                BackColor = Color.FromArgb(25, 135, 84),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };

            var btnCancel = new Button
            {
                Text = "Hủy",
                Location = new Point(615, 425),
                Size = new Size(110, 40),
                BackColor = Color.FromArgb(108, 117, 125),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnCancel.Click += (s, e) => dlg.Close();

            List<SanPham> products;
            try
            {
                using var ctx = new ComputerStoreContext();
                var invService = new InventoryService(ctx);
                var prodService = new ProductService(ctx);

                cbSup.DataSource = await invService.GetSuppliersAsync();
                cbSup.DisplayMember = "TenNcc";
                cbSup.ValueMember = "MaNcc";

                products = await prodService.GetProductsAsync();
                cbProd.DataSource = products;
                cbProd.DisplayMember = "TenSp";
                cbProd.ValueMember = "MaSp";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Lỗi tải danh mục nhập kho: " + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            var pendingLines = new List<(int ProductId, string ProductName, int Quantity, decimal ImportPrice)>();

            void RefreshLinesGrid()
            {
                dgvLines.DataSource = null;
                dgvLines.DataSource = pendingLines.Select(x => new
                {
                    x.ProductId,
                    Mã_SP = "#SP" + x.ProductId.ToString("D4"),
                    Tên_Sản_Phẩm = x.ProductName,
                    Số_Lượng = x.Quantity,
                    Đơn_Giá_Nhập = x.ImportPrice.ToString("N0") + " đ",
                    Thành_Tiền = (x.Quantity * x.ImportPrice).ToString("N0") + " đ"
                }).ToList();

                decimal total = pendingLines.Sum(x => x.Quantity * x.ImportPrice);
                lblTotal.Text = $"Tổng tiền phiếu nhập: {total:N0} đ";
            }

            cbProd.SelectedIndexChanged += (s, e) =>
            {
                if (cbProd.SelectedItem is SanPham sp && sp.GiaVon > 0)
                {
                    numPrice.Value = Math.Min(numPrice.Maximum, sp.GiaVon);
                }
            };

            btnAddLine.Click += (s, e) =>
            {
                if (cbProd.SelectedItem is not SanPham sp) return;
                int qty = (int)numQty.Value;
                decimal price = numPrice.Value;

                int existingIdx = pendingLines.FindIndex(x => x.ProductId == sp.MaSp);
                if (existingIdx >= 0)
                {
                    var cur = pendingLines[existingIdx];
                    pendingLines[existingIdx] = (cur.ProductId, cur.ProductName, cur.Quantity + qty, price);
                }
                else
                {
                    pendingLines.Add((sp.MaSp, sp.TenSp, qty, price));
                }
                RefreshLinesGrid();
            };

            btnRemoveLine.Click += (s, e) =>
            {
                if (dgvLines.SelectedRows.Count == 0) return;
                int prodId = (int)dgvLines.SelectedRows[0].Cells["ProductId"].Value;
                pendingLines.RemoveAll(x => x.ProductId == prodId);
                RefreshLinesGrid();
            };

            btnSubmit.Click += async (s, e) =>
            {
                if (cbSup.SelectedValue == null)
                {
                    MessageBox.Show("Vui lòng chọn nhà cung cấp.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!pendingLines.Any())
                {
                    MessageBox.Show("Vui lòng thêm ít nhất một dòng sản phẩm vào phiếu nhập.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                int supId = (int)cbSup.SelectedValue;
                var items = pendingLines.Select(x => (x.ProductId, x.Quantity, x.ImportPrice)).ToList();

                btnSubmit.Enabled = false;
                btnSubmit.Text = "Đang lưu...";
                try
                {
                    using var ctx = new ComputerStoreContext();
                    var invService = new InventoryService(ctx);
                    var (succ, msg, receiptId) = await invService.CreateImportReceiptAsync(_currentUserId, supId, items);

                    string fullMsg = succ ? $"{msg}\nMã phiếu: #PN{receiptId:D5}" : msg;
                    MessageBox.Show(fullMsg, "Thông báo", MessageBoxButtons.OK, succ ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
                    if (succ)
                    {
                        dlg.Close();
                        await LoadStockAsync();
                        await LoadReceiptsAsync();
                    }
                }
                finally
                {
                    btnSubmit.Enabled = true;
                    btnSubmit.Text = "LƯU & CẬP NHẬT KHO";
                }
            };

            dlg.Controls.AddRange(new Control[]
            {
                lblSup, cbSup, lblProd, cbProd, lblQty, numQty, lblPrice, numPrice,
                btnAddLine, dgvLines, btnRemoveLine, lblTotal, btnSubmit, btnCancel
            });
            dlg.ShowDialog(this);
        }
    }
}
