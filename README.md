# ComputerStore SGU

Giải pháp .NET 10 gồm website Razor Pages, ứng dụng quản trị WinForms và SQL Server dùng chung.

## Khởi chạy

1. Cài .NET 10 SDK và SQL Server. Cấu hình `ConnectionStrings:ComputerStore` trong `ComputerStore.WebApp/appsettings.json`. Mặc định là `Server=.\SQLEXPRESS;Database=ComputerStoreSguV1;Integrated Security=True;TrustServerCertificate=True;Encrypt=False`.
2. Với ứng dụng quản trị, đặt biến môi trường `COMPUTERSTORE_CONNECTION` nếu không dùng kết nối mặc định. Tài khoản Windows chạy ứng dụng cần quyền kết nối và tạo cơ sở dữ liệu.
3. Chạy `dotnet restore ComputerStore.sln`, `dotnet build ComputerStore.sln`, sau đó `dotnet run --project ComputerStore.WebApp --urls http://localhost:5107` và `dotnet run --project ComputerStore.AdminApp` trên Windows.
4. Khi cơ sở dữ liệu chưa tồn tại, ứng dụng dùng EF Core EnsureCreated và tạo dữ liệu mẫu. Với cơ sở dữ liệu đã có bảng, EnsureCreated không nâng cấp schema; hãy dùng một database mới cho phiên bản này. Dữ liệu mẫu chỉ được thêm khi bảng người dùng rỗng.

Tài khoản mẫu trên database mới: Admin `admin@computerstore.com` / `admin123`; khách hàng `khachhang1@gmail.com` / `kh123`. Không sử dụng tài khoản mẫu cho môi trường vận hành thật.

## Kiểm tra

`dotnet run --project ComputerStore.Tests` kiểm tra mật khẩu và cấu trúc mô hình. Để kiểm tra nghiệp vụ trên SQL Server, đặt `COMPUTERSTORE_TEST_CONNECTION` trỏ đến **database kiểm thử riêng chưa tồn tại**, sau đó chạy `dotnet run --project ComputerStore.Tests -- --integration`. Bài kiểm tra tạo dữ liệu và giao dịch trong database này; không dùng database đang vận hành. Chạy dưới tài khoản Windows có quyền kết nối SQL Server.

## Tình trạng hiện tại

Đơn hàng chờ giữ số lượng tồn và lượt voucher cho đến khi được thanh toán hoặc hủy; không có cơ chế tự hết hạn. Đơn có giao dịch chờ đối soát không thể hủy cho đến khi được xử lý. Báo cáo bán dựa trên thời điểm thanh toán thành công; tồn cuối kỳ được tính lùi từ tồn hiện tại và các giao dịch nhập/bán sau kỳ. Cách tính này yêu cầu lịch sử nhập, bán đầy đủ và không có điều chỉnh tồn ngoài hệ thống.

Chưa có EF migrations: EnsureCreated không nâng cấp schema database hiện hữu. Nếu model thay đổi, sao lưu và dùng database mới hoặc xây dựng, kiểm thử migration riêng trước khi nâng cấp. Các thay đổi nghiệp vụ hiện tại không yêu cầu thay đổi schema. Chưa kiểm thử đầy đủ giao diện WinForms, in ấn và đồng thời.
