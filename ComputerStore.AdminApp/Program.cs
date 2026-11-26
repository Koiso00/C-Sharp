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

            while (true)
            {
                using var context = new ComputerStoreContext();
                var authService = new AuthService(context);

                // Mở form đăng nhập
                using var loginForm = new FormLogin(authService);
                if (loginForm.ShowDialog() != DialogResult.OK || loginForm.LoggedInUser == null)
                {
                    break;
                }

                // Đăng nhập thành công -> Mở Form Dashboard Quản trị
                using var mainForm = new FormMain(loginForm.LoggedInUser);
                Application.Run(mainForm);

                if (!mainForm.IsLoggedOut)
                {
                    break;
                }
            }
        }
    }
}
