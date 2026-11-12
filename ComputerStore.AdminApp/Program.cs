using ComputerStore.Data;
using ComputerStore.Services;
using System;
using System.Windows.Forms;

namespace ComputerStore.AdminApp
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            using var context = new ComputerStoreContext();
            var authService = new AuthService(context);

            // Mở form đăng nhập
            using var loginForm = new FormLogin(authService);
            if (loginForm.ShowDialog() == DialogResult.OK && loginForm.LoggedInUser != null)
            {
                // Đăng nhập thành công -> Mở Form Dashboard Quản trị
                Application.Run(new FormMain(loginForm.LoggedInUser));
            }
        }
    }
}
