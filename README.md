# Hệ Thống Quản Lý và Bán Máy Tính (ComputerStore)

Đồ án môn học **Lập trình C# (.NET)** – Trường Đại học Sài Gòn (SGU).

- **Giảng viên hướng dẫn:** ThS. Cao Thái Phương Thanh
- **Thực hiện:** Nhóm 36
  | STT | Họ và tên | MSSV |
  | :-: | :--- | :---: |
  | 1 | Nguyễn Trần Minh Kiệt | 3124411144 |
  | 2 | Nguyễn Mạnh Thắng | 3124411283 |
  | 3 | Lê Văn Phong | 3124411227 |

- **Báo cáo chi tiết:** [`C#NHOM36.docx`](./C%23NHOM36.docx)

---

## 1. Giới thiệu tổng quan

**ComputerStore** là hệ thống phần mềm quản lý cửa hàng và bán lẻ máy tính được thiết kế theo kiến trúc đa tầng dùng chung nghiệp vụ (**Shared Business Logic Layer**), tách biệt rõ ràng hai phân hệ theo đúng vai trò vận hành tại cửa hàng:

1. **Phân hệ Web POS (`ComputerStore.WebApp` – ASP.NET Core Razor Pages):** Dành riêng cho **Nhân viên bán hàng** tại quầy thực hiện tra cứu máy tính, lập đơn hàng chờ, tự động xét áp dụng mã giảm giá tốt nhất, thu tiền (Tiền mặt / Chuyển khoản / Thẻ POS), in hóa đơn, quản lý hồ sơ khách hàng và tra cứu tồn kho cảnh báo.
2. **Phân hệ Desktop Quản trị (`ComputerStore.AdminApp` – Windows Forms):** Dành riêng cho **Chủ cửa hàng (Admin)** quản trị toàn diện danh mục máy tính, đơn hàng toàn cửa hàng, nhập kho theo lô (tính giá vốn bình quân gia quyền), nhân viên, khách hàng, chương trình khuyến mãi, đối soát giao dịch và xem báo cáo thống kê trực quan (biểu đồ GDI+).

---

## 2. Công nghệ sử dụng

- **Nền tảng & Ngôn ngữ:** C# / .NET 10 (`net10.0`, `net10.0-windows`)
- **Giao diện Web POS:** ASP.NET Core Razor Pages, Cookie Authentication, Bootstrap 5
- **Giao diện Quản trị:** Windows Forms (WinForms), GDI+ Charting, `PrintPreviewDialog`
- **Truy cập dữ liệu & CSDL:** Entity Framework Core (Code-First), Microsoft SQL Server (`.\SQLEXPRESS`, CSDL `ComputerStoreDb` gồm 12 bảng đạt chuẩn 3NF)
- **Bảo mật:** Băm mật khẩu một chiều `SHA-256` kết hợp `Salt` ngẫu nhiên 32 bytes (`PasswordHelper`)
- **Kiểm thử tự động:** xUnit 2.9.3 + EF Core InMemory (15 kịch bản kiểm thử quy tắc nghiệp vụ cốt lõi)

---

## 3. Cấu trúc giải pháp (`ComputerStore.slnx`)

```text
ComputerStore.slnx
├── ComputerStore.Core/          # 12 lớp thực thể miền (Entities) & tiện ích băm mật khẩu PasswordHelper
├── ComputerStore.Data/          # ComputerStoreContext (EF Core) & DbInitializer (tự tạo DB + Seed dữ liệu mẫu)
├── ComputerStore.Services/      # 8 lớp xử lý nghiệp vụ dùng chung (Auth, Product, Order, Customer, Employee, Voucher, Inventory, Report)
├── ComputerStore.WebApp/        # Phân hệ Web POS bán hàng tại quầy dành cho Nhân viên
├── ComputerStore.AdminApp/      # Phân hệ Desktop quản trị nội bộ dành cho Admin (Windows Forms)
├── ComputerStore.Tests/         # Dự án kiểm thử đơn vị (Unit Tests với xUnit)
└── C#NHOM36.docx                # Tài liệu báo cáo đồ án hoàn chỉnh của Nhóm 36
```

---

## 4. Hướng dẫn cài đặt và chạy chương trình

### Yêu cầu môi trường
- **.NET 10 SDK** trở lên
- **SQL Server Express** (`.\SQLEXPRESS`) đang hoạt động trên máy cục bộ *(hoặc cập nhật chuỗi kết nối trong `ComputerStore.Data/ComputerStoreContext.cs` và `ComputerStore.WebApp/appsettings.json` nếu dùng instance khác)*.
- Khi khởi chạy lần đầu, `DbInitializer.Seed()` sẽ **tự động khởi tạo CSDL `ComputerStoreDb`** cùng dữ liệu mẫu ban đầu.

### Chạy phân hệ Web POS (Nhân viên bán hàng)
```bash
dotnet run --project ComputerStore.WebApp
```
Sau đó mở trình duyệt tại địa chỉ hiển thị trên terminal (ví dụ `http://localhost:5099`).

### Chạy phân hệ Desktop Quản trị (Admin – Windows Forms)
```bash
dotnet run --project ComputerStore.AdminApp
```
*(Hoặc mở `ComputerStore.slnx` bằng Visual Studio 2022/2026 và đặt dự án cần chạy làm Startup Project).*

### Chạy bộ kiểm thử tự động (Unit Tests)
```bash
dotnet test ComputerStore.Tests
```

---

## 5. Tài khoản đăng nhập mẫu (Seed Data)

| Vai trò | Phân hệ sử dụng | Tài khoản (Email / SĐT) | Mật khẩu |
| :--- | :--- | :--- | :--- |
| **Chủ cửa hàng (Admin)** | Desktop WinForms (`ComputerStore.AdminApp`) | `admin@computerstore.com` / `0901234567` | `admin123` |
| **Nhân viên bán hàng** | Web POS (`ComputerStore.WebApp`) | `nhanvien1@computerstore.com` / `0912345678` | `nv123` |
