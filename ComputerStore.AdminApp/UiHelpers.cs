using ComputerStore.Core;

namespace ComputerStore.AdminApp;

public enum BtnKind { Primary, Success, Warning, Danger, Info, Secondary }

internal static class Ui
{
    public static Button MakeBtn(string text, BtnKind kind, EventHandler onClick)
    {
        var (bg, fg) = kind switch
        {
            BtnKind.Success => (Color.FromArgb(25, 135, 84), Color.White),
            BtnKind.Warning => (Color.FromArgb(255, 193, 7), Color.Black),
            BtnKind.Danger => (Color.FromArgb(220, 53, 69), Color.White),
            BtnKind.Info => (Color.FromArgb(13, 202, 240), Color.Black),
            BtnKind.Secondary => (Color.FromArgb(108, 117, 125), Color.White),
            _ => (Color.FromArgb(13, 110, 253), Color.White)
        };
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            MinimumSize = new Size(76, 30),
            Height = 30,
            FlatStyle = FlatStyle.Flat,
            BackColor = bg,
            ForeColor = fg,
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            Padding = new Padding(8, 0, 8, 0),
            Margin = new Padding(3, 4, 3, 4),
            Cursor = Cursors.Hand
        };
        b.FlatAppearance.BorderSize = 0;
        b.Click += onClick;
        return b;
    }

    public static DataGridView MakeGrid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            MultiSelect = false,
            BackgroundColor = Color.FromArgb(242, 244, 247),
            BorderStyle = BorderStyle.FixedSingle,
            RowHeadersVisible = false,
            EnableHeadersVisualStyles = false,
            ColumnHeadersHeight = 32,
            RowTemplate = { Height = 28 }
        };
        g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(226, 235, 244);
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(20, 34, 50);
        g.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(0, 111, 203);
        g.DefaultCellStyle.SelectionForeColor = Color.White;
        g.DefaultCellStyle.Font = new Font("Segoe UI", 9);
        return g;
    }

    public static int SelectedId(DataGridView g) =>
        g.CurrentRow == null
            ? throw new InvalidOperationException("Vui lòng chọn một dòng trong bảng.")
            : Convert.ToInt32(g.CurrentRow.Cells[0].Value);

    public static async Task RunSafe(Func<Task> action, Func<Task>? onSuccess = null)
    {
        try
        {
            await action();
            if (onSuccess != null) await onSuccess();
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.GetBaseException().Message, "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    public static string OrderStatusText(DonHang o)
    {
        if (o.TrangThai == "ChoThanhToan" && o.ThanhToans.Any(t => t.TrangThai == "ChoDoiSoat"))
            return "Chờ đối soát";
        return o.TrangThai switch
        {
            "ChoThanhToan" => "Chờ thanh toán",
            "HoanTat" => "Hoàn tất",
            "DaHuy" => "Đã hủy",
            _ => o.TrangThai
        };
    }

    public static string PaymentMethodText(string method) => method switch
    {
        "TienMat" => "Tiền mặt",
        "ChuyenKhoan" => "Chuyển khoản",
        "The" => "Thẻ",
        _ => method
    };
}
