using ComputerStore.Data;
using ComputerStore.Services;
using Microsoft.EntityFrameworkCore;

namespace ComputerStore.AdminApp;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LoginForm());
    }

    public static ComputerStoreContext Db() => new(
        new DbContextOptionsBuilder<ComputerStoreContext>()
            .UseSqlServer(
                Environment.GetEnvironmentVariable("COMPUTERSTORE_CONNECTION")
                ?? "Server=.\\SQLEXPRESS;Database=ComputerStoreSguV1;Integrated Security=True;TrustServerCertificate=True;Encrypt=False")
            .Options);
}

public class LoginForm : Form
{
    readonly TextBox email = new() { Anchor = AnchorStyles.Left | AnchorStyles.Right, Font = new Font("Segoe UI", 11), PlaceholderText = "Email hoặc số điện thoại" };
    readonly TextBox password = new() { Anchor = AnchorStyles.Left | AnchorStyles.Right, Font = new Font("Segoe UI", 11), UseSystemPasswordChar = true };

    public LoginForm()
    {
        Text = "Hệ thống Quản trị - Đăng nhập";
        ClientSize = new Size(430, 500);
        MinimumSize = new Size(420, 520);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(242, 245, 249);
        Font = new Font("Segoe UI", 10);
        MaximizeBox = false;

        var header = new Panel { Dock = DockStyle.Top, Height = 135, BackColor = Color.FromArgb(29, 57, 110) };
        header.Controls.Add(new Label { Text = "Cửa hàng Máy tính SGU", ForeColor = Color.FromArgb(200, 216, 244), Dock = DockStyle.Top, Height = 40, TextAlign = ContentAlignment.TopCenter, Font = new Font("Segoe UI", 11) });
        header.Controls.Add(new Label { Text = "ADMINISTRATOR", ForeColor = Color.White, Dock = DockStyle.Top, Height = 70, TextAlign = ContentAlignment.BottomCenter, Font = new Font("Segoe UI", 20, FontStyle.Bold) });

        var body = new TableLayoutPanel { Dock = DockStyle.Top, Padding = new Padding(45, 28, 45, 0), ColumnCount = 1, RowCount = 6, Height = 300 };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        foreach (var h in new[] { 26, 38, 28, 38, 35, 46 }) body.RowStyles.Add(new RowStyle(SizeType.Absolute, h));

        body.Controls.Add(new Label { Text = "Tài khoản (Email / SĐT):", Font = new Font("Segoe UI", 10, FontStyle.Bold), Dock = DockStyle.Fill }, 0, 0);
        body.Controls.Add(email, 0, 1);
        body.Controls.Add(new Label { Text = "Mật khẩu:", Font = new Font("Segoe UI", 10, FontStyle.Bold), Dock = DockStyle.Fill, TextAlign = ContentAlignment.BottomLeft }, 0, 2);
        body.Controls.Add(password, 0, 3);

        var login = new Button { Text = "ĐĂNG NHẬP", Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Height = 44, BackColor = Color.FromArgb(18, 101, 239), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 11, FontStyle.Bold) };
        login.FlatAppearance.BorderSize = 0;
        body.Controls.Add(login, 0, 5);

        Controls.Add(body);
        Controls.Add(header);
        AcceptButton = login;

        login.Click += async (_, _) =>
        {
            login.Enabled = false;
            try
            {
                await using var db = Program.Db();
                await DbInitializer.SeedAsync(db);
                var input = email.Text.Trim();
                var account = await db.NguoiDungs.AsNoTracking().SingleOrDefaultAsync(x => x.Email == input.ToLower() || x.Sdt == input);
                var u = account == null ? null : await new AuthService(db).LoginAsync(account.Email, password.Text, "Admin");
                if (u == null)
                {
                    MessageBox.Show("Đăng nhập thất bại hoặc không có quyền Admin.", "Đăng nhập", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                Hide();
                using var main = new MainForm(u);
                main.ShowDialog();
                password.Clear();
                Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message, "Lỗi kết nối");
            }
            finally
            {
                login.Enabled = true;
            }
        };
    }
}
