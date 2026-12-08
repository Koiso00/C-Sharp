# ComputerStore SGU

Hệ thống Quản lý và Bán Máy Tính (Đồ án môn học Lập trình C# - Nhóm 36), gồm **Phân hệ Web Khách hàng** (`ComputerStore.WebApp`, ASP.NET Core Razor Pages) và **Phân hệ Desktop Quản trị** (`ComputerStore.AdminApp`, Windows Forms), dùng chung tầng nghiệp vụ (`ComputerStore.Services`), tầng dữ liệu (`ComputerStore.Data`) và cơ sở dữ liệu SQL Server `ComputerStoreDb`.

## Cấu trúc Solution

- `ComputerStore.Core`: 12 thực thể miền và `PasswordHelper` (SHA-256 + Salt 32 bytes).
- `ComputerStore.Data`: `ComputerStoreContext` (EF Core 10.0.14) và `DbInitializer` (tự tạo CSDL & Seed dữ liệu mẫu).
- `ComputerStore.Services`: 7 lớp Service nghiệp vụ dùng chung (`AuthService`, `ProductService`, `OrderService`, `CustomerService`, `VoucherService`, `InventoryService`, `ReportService`) và `ValidationHelper`.
- `ComputerStore.WebApp`: Website mua sắm trực tuyến dành cho Khách hàng (`http://localhost:5107`).
- `ComputerStore.AdminApp`: Ứng dụng Windows Forms dành cho Quản trị viên (Admin).
- `ComputerStore.Tests`: 19 kịch bản kiểm thử đơn vị tự động với xUnit và EF Core InMemory (`BusinessRuleTests.cs`).

## Chạy ứng dụng

Yêu cầu **.NET 10 SDK/Runtime** (hoặc bật `$env:DOTNET_ROLL_FORWARD = "Major"` nếu dùng máy chỉ có runtime mới hơn) và **SQL Server Express** tại `.\SQLEXPRESS`. Mặc định cả WebApp và AdminApp đều kết nối tới cơ sở dữ liệu `ComputerStoreDb`. Hãy chạy WebApp trước để `EnsureCreated` tự khởi tạo CSDL và dữ liệu mẫu cho lần đầu.

```powershell
dotnet restore ComputerStore.slnx
dotnet run --project ComputerStore.WebApp
dotnet run --project ComputerStore.AdminApp
dotnet test ComputerStore.Tests/ComputerStore.Tests.csproj
```

- **Tài khoản mẫu (`DbInitializer.Seed`):**
  - Admin (Desktop): `admin@computerstore.com` / `admin123`
  - Khách hàng (Web): `khachhang1@gmail.com` / `kh123` (hoặc đăng ký mới tại `/Register`)
- **Tùy chỉnh SQL Server:** Có thể ghi đè chuỗi kết nối cho WebApp bằng `ConnectionStrings:DefaultConnection` (hoặc biến môi trường `ConnectionStrings__DefaultConnection`), và cho AdminApp bằng biến môi trường `COMPUTERSTORE_CONNECTION_STRING`.

## Luồng nghiệp vụ chính

Khách hàng duyệt/lọc sản phẩm, thêm vào giỏ hàng Session, tự động áp dụng mã giảm giá tốt nhất và đặt hàng trực tuyến (trạng thái `ChoThanhToan`, chưa trừ tồn kho). Admin tiếp nhận đơn trên Desktop WinForms để duyệt thu tiền hoàn tất (trừ kho trong Transaction), nhập kho tính giá vốn bình quân gia quyền, xem 4 báo cáo + biểu đồ GDI+ và đối soát thanh toán. Chi tiết đặc tả và thiết kế xem tại `C#NHOM36.docx`.
