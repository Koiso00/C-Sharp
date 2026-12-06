using System.Diagnostics;
var start = new ProcessStartInfo(@"D:\IT\C#\C-Sharp_new\.build-check\fixed-ui\ComputerStore.AdminApp.exe") { UseShellExecute = false };
start.Environment["COMPUTERSTORE_CONNECTION"] = @"Server=.\SQLEXPRESS;Database=ComputerStoreCodexFixTest2_20261206;Integrated Security=True;TrustServerCertificate=True;Encrypt=False";
Process.Start(start);

