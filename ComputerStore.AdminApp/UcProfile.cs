using ComputerStore.Core;
using ComputerStore.Services;

namespace ComputerStore.AdminApp;

public class UcProfile : UserControl
{
    public UcProfile(NguoiDung user, Action onProfileUpdated)
    {
        Dock = DockStyle.Fill;
        BackColor = Color.White;
        Padding = new Padding(16);

        var columns = new TableLayoutPanel { Dock = DockStyle.Top, Height = 340, ColumnCount = 2, RowCount = 1 };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        static GroupBox Group(string title) => new()
        {
            Text = title,
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            Font = new Font("Segoe UI", 9, FontStyle.Bold),
            ForeColor = Color.FromArgb(23, 36, 55)
        };

        static TableLayoutPanel Stack()
        {
            var p = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 0, AutoScroll = true };
            p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return p;
        }

        static void AddField(TableLayoutPanel t, string label, TextBox box)
        {
            var row = t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            t.Controls.Add(new Label { Text = label, Dock = DockStyle.Fill, Font = new Font("Segoe UI", 9, FontStyle.Bold), TextAlign = ContentAlignment.BottomLeft }, 0, row);
            row = t.RowCount++;
            t.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
            box.Dock = DockStyle.Top;
            box.Font = new Font("Segoe UI", 10);
            t.Controls.Add(box, 0, row);
        }

        // Left: Personal Info
        var info = Group("Cập nhật thông tin cá nhân");
        var left = Stack();
        var name = new TextBox { Text = user.HoTen };
        var email = new TextBox { Text = user.Email };
        var phone = new TextBox { Text = user.Sdt };
        AddField(left, "Họ và tên:", name);
        AddField(left, "Email:", email);
        AddField(left, "Số điện thoại:", phone);

        var role = new Label
        {
            Text = "Vai trò hiện tại: Admin (Không thể tự thay đổi)",
            AutoSize = true,
            ForeColor = Color.Gray,
            Font = new Font("Segoe UI", 8, FontStyle.Italic),
            Dock = DockStyle.Top
        };
        left.Controls.Add(role, 0, left.RowCount++);
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));

        var infoButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, Height = 46, AutoSize = false };
        infoButtons.Controls.Add(Ui.MakeBtn("LƯU THÔNG TIN", BtnKind.Primary, async (_, _) => await Ui.RunSafe(async () =>
        {
            await using var d = Program.Db();
            await new AuthService(d).UpdateProfileAsync(user.MaNd, name.Text, email.Text, phone.Text, null);
            user.HoTen = name.Text.Trim();
            user.Email = email.Text.Trim().ToLower();
            user.Sdt = phone.Text.Trim();
            onProfileUpdated();
            MessageBox.Show("Đã cập nhật thông tin cá nhân.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        })));
        infoButtons.Controls.Add(Ui.MakeBtn("Hủy thay đổi", BtnKind.Secondary, (_, _) =>
        {
            name.Text = user.HoTen;
            email.Text = user.Email;
            phone.Text = user.Sdt;
        }));
        left.Controls.Add(infoButtons, 0, left.RowCount++);
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        info.Controls.Add(left);

        // Right: Change Password
        var security = Group("Đổi mật khẩu tài khoản");
        var right = Stack();
        var oldPassword = new TextBox { UseSystemPasswordChar = true };
        var newPassword = new TextBox { UseSystemPasswordChar = true };
        var confirm = new TextBox { UseSystemPasswordChar = true };
        AddField(right, "Mật khẩu cũ:", oldPassword);
        AddField(right, "Mật khẩu mới (tối thiểu 5 ký tự):", newPassword);
        AddField(right, "Xác nhận mật khẩu mới:", confirm);

        var passButtons = new FlowLayoutPanel { Dock = DockStyle.Fill, Height = 46 };
        passButtons.Controls.Add(Ui.MakeBtn("ĐỔI MẬT KHẨU", BtnKind.Success, async (_, _) => await Ui.RunSafe(async () =>
        {
            Rules.Require(newPassword.Text == confirm.Text, "Mật khẩu xác nhận không khớp.");
            await using var d = Program.Db();
            await new AuthService(d).ChangePasswordAsync(user.MaNd, oldPassword.Text, newPassword.Text);
            oldPassword.Clear();
            newPassword.Clear();
            confirm.Clear();
            MessageBox.Show("Đã đổi mật khẩu thành công.", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
        })));
        passButtons.Controls.Add(Ui.MakeBtn("Hủy", BtnKind.Secondary, (_, _) =>
        {
            oldPassword.Clear();
            newPassword.Clear();
            confirm.Clear();
        }));
        right.Controls.Add(passButtons, 0, right.RowCount++);
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        security.Controls.Add(right);

        columns.Controls.Add(info, 0, 0);
        columns.Controls.Add(security, 1, 0);
        Controls.Add(columns);
    }
}
