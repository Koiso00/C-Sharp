# ComputerStore

Ứng dụng gồm website mua sắm cho khách hàng và ứng dụng Windows Forms dành cho quản trị viên, dùng chung dịch vụ nghiệp vụ và SQL Server.

## Chạy ứng dụng

Yêu cầu .NET 10 SDK và SQL Server Express tại `.\SQLEXPRESS`. Cấu hình mặc định sử dụng cơ sở dữ liệu mới `ComputerStoreOnlineDb`; website tạo cơ sở dữ liệu và dữ liệu mẫu bằng `EnsureCreated` khi chạy lần đầu. CSDL cũ `ComputerStoreDb` không bị xóa. Hãy chạy Web trước khi đăng nhập ứng dụng quản trị lần đầu.

```powershell
dotnet restore ComputerStore.slnx
dotnet run --project ComputerStore.WebApp
dotnet run --project ComputerStore.AdminApp
dotnet test ComputerStore.Tests
```

Admin mẫu: `admin@computerstore.com` / `admin123`. CSDL được tạo mới có thêm khách hàng mẫu `khachhang1@gmail.com` / `kh123`; CSDL đã tồn tại không tự tạo hoặc đặt lại tài khoản này. Khách hàng cũng có thể tạo tài khoản qua trang đăng ký. Có thể thay chuỗi kết nối Web bằng `ConnectionStrings:DefaultConnection`; với Desktop, đặt biến môi trường `COMPUTERSTORE_CONNECTION_STRING` trỏ đến cùng CSDL trước khi khởi chạy.

Khách có thể xem sản phẩm, thêm giỏ, đăng ký, đặt hàng và xem đơn của mình. Đơn chờ chưa trừ kho; Admin xác nhận đã thu tiền để hoàn tất. Chuyển khoản được đối soát thủ công; chưa có tích hợp cổng thanh toán hay vận chuyển.

Đây là phiên bản đang chuyển đổi; cần hoàn tất kiểm thử tích hợp và kiểm tra toàn bộ luồng trước khi sử dụng.
