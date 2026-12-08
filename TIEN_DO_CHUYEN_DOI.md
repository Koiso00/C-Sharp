# Tiến độ chuyển đổi ComputerStore

> **Lưu ý:** Đây là nhật ký ghi nhận quá trình chuyển đổi ở các giai đoạn trước (từng dùng CSDL thử nghiệm `ComputerStoreOnlineDb` / `ComputerStoreLocalPreview` và tối đa 30 ca kiểm thử). Phiên bản hoàn chỉnh hiện tại trên nhánh `ban-KAG` đã được chuẩn hóa theo báo cáo `C#NHOM36.docx`: sử dụng CSDL `ComputerStoreDb`, 6 project đúng đặc tả và bộ kiểm thử `ComputerStore.Tests` gồm 19 kịch bản trong `BusinessRuleTests.cs`.

Đối chiếu với kế hoạch đã duyệt: Web mua sắm cho khách hàng, Desktop cho Admin, SQL Server dùng chung và đơn chờ chưa trừ kho.

## Trạng thái ban đầu

- Đã có mã cho đăng ký, đăng nhập, danh mục, giỏ hàng, đặt hàng, duyệt đơn và đối soát COD; Web và Desktop đã biên dịch.
- Chưa xác minh toàn bộ luồng hoặc kiểm thử đồng thời với SQL Server. Bộ kiểm thử chưa chạy được do thiếu gói NuGet; kết nối SQL Server từng lỗi SSPI trong môi trường chạy.
- Cần hoàn thiện xác thực Admin xử lý đơn, giao diện theo báo cáo, hồ sơ khách hàng và kiểm thử; cập nhật các mục bên dưới sau từng hạng mục.

## Công việc tiếp theo

1. Ràng buộc và kiểm tra Admin xử lý đơn; rà soát trạng thái thanh toán.
2. Hoàn thiện hình ảnh, sản phẩm liên quan, khuyến mãi và địa chỉ hồ sơ.
3. Kiểm tra biên dịch, kiểm thử tự động và luồng SQL Server; ghi rõ kết quả hoặc trở ngại thực tế.

## Đã hoàn thành: ràng buộc Admin xử lý đơn trực tuyến

- Bổ sung khóa ngoại tùy chọn từ đơn đến tài khoản Admin xử lý; kiểm tra Admin đang hoạt động tại tầng nghiệp vụ trước khi xử lý đơn trực tuyến.
- Thông báo rõ khi voucher không còn hợp lệ hoặc đã thay đổi. Những đơn cũ không thuộc luồng khách hàng tiếp tục dùng hành vi cũ.
- Đối chiếu kế hoạch: đã bổ sung phần xác thực và liên kết Admin. CSDL mới phải được tạo theo mô hình mới; chưa kiểm thử tích hợp.
- Tiếp theo: hoàn thiện giao diện mua sắm, hồ sơ, sau đó kiểm thử.

## Đã hoàn thành: bổ sung thông tin mua sắm

- Trang chủ hiển thị chương trình khuyến mãi đang hoạt động; trang chi tiết hiển thị hình ảnh nếu sản phẩm có hình và gợi ý tối đa bốn sản phẩm cùng loại.
- Giỏ hàng hiển thị tên và mã voucher được chọn cùng mức giảm. Voucher vẫn được tính lại tại thời điểm đặt và kiểm tra khi duyệt.
- Đối chiếu báo cáo mới: đã bổ sung các thông tin mua sắm còn thiếu trong lần rà soát trước. Chưa kiểm tra trực quan hoặc tích hợp với SQL Server.
- Tiếp theo: bổ sung địa chỉ hồ sơ và kiểm thử.

## Đã hoàn thành: địa chỉ hồ sơ khách hàng

- Khách xem và cập nhật địa chỉ cùng thông tin cá nhân; địa chỉ được kiểm tra độ dài và lưu trong hồ sơ khách. Thông tin giao hàng đã lưu ở các đơn cũ không bị thay đổi.
- Đối chiếu kế hoạch: bổ sung phần quản lý hồ sơ còn thiếu. Web đã biên dịch sau thay đổi; chưa kiểm thử với CSDL thực.
- Tiếp theo: rà soát màn hình quản trị và kiểm thử toàn bộ các thay đổi.

## Đã hoàn thành: bộ lọc đơn hàng Admin

- Bộ lọc người lập đơn hiển thị khách hàng thay cho danh sách nhân viên, phù hợp với đơn đặt qua Web.
- Đối chiếu kế hoạch: cập nhật phần lọc đơn hàng trực tuyến trên Desktop. Các đơn theo luồng cũ vẫn xem được bằng lựa chọn tất cả.
- Tiếp theo: biên dịch và kiểm thử; xác minh các ca thanh toán và phân quyền với SQL Server.

## Đã hoàn thành: kiểm tra điều kiện trước khi trừ kho

- Khi duyệt đơn, kiểm tra đầy đủ tồn kho và voucher trước khi thay đổi các thực thể đang theo dõi; tránh giữ thay đổi tồn kho trong DbContext khi điều kiện sau đó thất bại.
- Đối chiếu kế hoạch: bổ sung bảo vệ cho tình huống thiếu hàng hoặc voucher hết hiệu lực. Admin đã biên dịch; kiểm thử cạnh tranh đồng thời với SQL Server vẫn cần thực hiện.
- Tiếp theo: chạy kiểm thử, ghi kết quả và các trở ngại.

## Kết quả kiểm tra hiện tại

- `dotnet build ComputerStore.WebApp --no-restore`: thành công, không cảnh báo.
- `dotnet build ComputerStore.AdminApp --no-restore`: thành công, còn 11 cảnh báo nullable tại các màn hình hiện có.
- Đã bổ sung ca kiểm tra từ chối xử lý đơn trực tuyến khi thiếu Admin, dùng tài khoản khách hoặc Admin bị khóa. Các ca COD và hủy đơn chờ đối soát đã được bổ sung trước đó.
- Chưa chạy được bộ test: build dự án Tests báo NU1301 vì không truy cập được `api.nuget.org`; lệnh test không xuất số ca nên không được tính là đạt.
- Lần thử SQL Server trước đó không kết nối được do lỗi SSPI; ứng dụng thử nghiệm cũng không truy cập được khóa Data Protection của người dùng. Chưa xác nhận tạo CSDL mới, thao tác giao diện, cạnh tranh đồng thời hoặc luồng Web → Desktop → Web.
- Mô hình EF có khóa ngoại Admin mới; `EnsureCreated` không cập nhật CSDL đã tồn tại. Cần tạo CSDL thử nghiệm mới hoặc chuẩn bị migration trước khi chạy với CSDL đã tạo từ phiên bản trước; không tự xóa dữ liệu.

## Các việc còn lại so với kế hoạch

1. Khôi phục gói NuGet và chạy toàn bộ test; sửa các ca thất bại, bổ sung ca đăng ký/đặt hàng/phân quyền và voucher nếu cần.
2. Trên môi trường có quyền SQL Server và Data Protection, chạy thử luồng đầy đủ; kiểm tra hai Admin duyệt cùng đơn, nhiều đơn tranh cùng tồn và duyệt đồng thời với hủy.
3. Kiểm tra trực quan website và WinForms, đặc biệt hình ảnh, giỏ, hóa đơn, lọc khách và đối soát; điều chỉnh theo kết quả thực tế.
4. Thống nhất quy trình nghiệp vụ khi đã nhận chuyển khoản nhưng hủy đơn: trạng thái `DaHuy` hiện chỉ kết thúc đối soát trên hệ thống, không tự hoàn tiền.
5. Đối chiếu lại sơ đồ CSDL, tên CSDL, giao diện và kết quả kiểm thử trong báo cáo Word sau khi chạy xác nhận; không ghi kết quả kiểm thử chưa thực hiện.

## Đã hoàn thành: nhãn người xử lý trên hóa đơn

- Hóa đơn Web và bản in Desktop hiển thị Admin xử lý thay vì nhầm người đặt hàng là thu ngân; chi tiết đơn gọi người đặt là người đặt.
- Đối chiếu kế hoạch: điều chỉnh thông tin hóa đơn cho luồng khách hàng đặt hàng và Admin duyệt.
- Đã biên dịch lại Web thành công không cảnh báo và Desktop thành công với 11 cảnh báo nullable. Chưa xác minh hiển thị thực tế với CSDL.
- Việc tiếp theo: các mục kiểm thử và đối chiếu báo cáo ở trên vẫn còn nguyên.

## Đã hoàn thành: khôi phục gói kiểm thử

- Đã khôi phục thành công các gói cho `ComputerStore.Tests` từ nguồn NuGet chính thức, không thay đổi cấu hình nguồn NuGet toàn cục.
- NuGet cảnh báo gói phụ thuộc `System.Security.Cryptography.Pkcs` 9.0.11 có lỗ hổng đã công bố; cần rà soát phiên bản phụ thuộc và phương án cập nhật.
- Tiếp theo: chạy toàn bộ bộ test, sửa lỗi và bổ sung các kịch bản khách hàng trực tuyến.

## Đã hoàn thành: chạy bộ kiểm thử hiện có

- `dotnet test ComputerStore.Tests/ComputerStore.Tests.csproj --no-restore --logger "console;verbosity=normal"`: 21/21 kiểm thử đạt, không bỏ qua.
- Các ca sử dụng EF Core InMemory; kết quả không chứng minh transaction hoặc kiểm soát đồng thời trên SQL Server.
- Tiếp theo: bổ sung kiểm thử đăng ký, đặt hàng trực tuyến, phân quyền khách và voucher hết hiệu lực, sau đó chạy lại toàn bộ.

## Đã hoàn thành: kiểm thử luồng khách hàng và voucher

- Bổ sung ba ca: đăng ký hợp lệ/không hợp lệ và chống trùng; đặt đơn không trừ kho, bảo vệ quyền sở hữu, Admin duyệt và chặn duyệt lặp; voucher hết hạn không làm thay đổi kho hay hoàn tất đơn.
- Chạy lại toàn bộ: **24/24 kiểm thử đạt**, không bỏ qua. Không phát hiện ca thất bại cần sửa trong lần chạy này.
- Các ca dùng EF Core InMemory, không thay thế kiểm thử tích hợp SQL Server, khóa giao dịch hoặc xử lý đồng thời.
- Cảnh báo NU1902/NU1903 cho `System.Security.Cryptography.Pkcs` 9.0.11 vẫn còn; chưa thay đổi phiên bản phụ thuộc trong hạng mục kiểm thử này.
- Công việc tiếp theo theo kế hoạch: kiểm thử SQL Server và cạnh tranh đồng thời; kiểm tra giao diện Web/WinForms và đối chiếu báo cáo Word với kết quả thực tế.

## Đã chuẩn bị: kiểm thử SQL Server độc lập

- Kết nối SQL Server cục bộ thành công khi chạy ngoài sandbox; trong sandbox `sqlcmd` bị lỗi bảo mật Windows.
- Bổ sung các ca tích hợp tạo CSDL tên ngẫu nhiên riêng cho từng ca và xóa CSDL thử nghiệm sau khi chạy: luồng đặt/duyệt/báo cáo, duyệt trùng, cạnh tranh hàng cuối và duyệt đồng thời với hủy.
- Chỉ chạy các ca SQL khi đặt `COMPUTERSTORE_TEST_SQL`; chưa coi là đạt cho đến khi chạy xong và kiểm tra kết quả.
- Tiếp theo: chạy các ca SQL và sửa các lỗi thực tế; tiếp tục kiểm tra giao diện sau đó.

## Đã hoàn thành: kiểm thử nghiệp vụ với SQL Server

- Chạy bốn ca tích hợp với SQL Server cục bộ ngoài sandbox: **4/4 đạt**. Đã xác minh luồng đăng ký, tạo đơn, Admin duyệt, tồn kho và đối soát; duyệt đồng thời cùng đơn; hai đơn cạnh tranh sản phẩm cuối; duyệt đồng thời với hủy.
- Mỗi ca tạo CSDL thử nghiệm tên ngẫu nhiên riêng và tự xóa sau khi kiểm thử; không dùng CSDL vận hành. Bộ ca được bật bằng biến `COMPUTERSTORE_TEST_SQL`.
- Các ca kiểm tra tầng service với SQL Server, chưa kiểm tra thao tác Web hoặc WinForms, hình thức hóa đơn và kết nối giữa hai giao diện.
- Tiếp theo: chạy lại toàn bộ bộ test và kiểm tra giao diện cùng luồng Web → Desktop → Web; rà soát cảnh báo gói phụ thuộc.

## Đã hoàn thành: kiểm tra luồng Web qua HTTP

- Chạy Web ngoài sandbox với SQL Server và CSDL thử nghiệm riêng. Kiểm tra HTTP cho thấy người chưa đăng nhập được chuyển tới trang đăng nhập khi mở đơn cá nhân; đăng ký, đăng nhập, thêm sản phẩm vào giỏ, tạo đơn COD và xem đơn chờ đều trả kết quả mong đợi.
- Kiểm tra này sử dụng HTTP có cookie và antiforgery, không phải kiểm tra trực quan trình duyệt. Chưa thao tác WinForms và chưa kiểm tra luồng Web → Desktop → Web từ đầu đến cuối.
- Tiếp theo: kiểm tra trực quan hai giao diện, chạy bộ test đầy đủ và rà soát cảnh báo gói phụ thuộc.

## Đã hoàn thành: chạy toàn bộ kiểm thử với SQL Server

- Chạy `dotnet test` với `COMPUTERSTORE_TEST_SQL` ngoài sandbox: **28/28 kiểm thử đạt**, không bỏ qua, gồm 24 ca InMemory và 4 ca SQL Server.
- CSDL HTTP thử nghiệm `ComputerStoreUiCheck_20261207` đã được xóa sau khi dừng ứng dụng. Không thay đổi CSDL vận hành.
- NuGet vẫn báo NU1902/NU1903 cho `System.Security.Cryptography.Pkcs` 9.0.11.
- Còn lại so với kế hoạch: kiểm tra trực quan Web và WinForms, duyệt đơn thực tế qua WinForms rồi xem lại Web; kiểm tra cảnh báo gói và đối chiếu báo cáo Word.

## Đã hoàn thành: cập nhật phụ thuộc PKCS

- Xác định gói 9.0.11 được kéo theo bởi EF Core SQL Server → Microsoft.Data.SqlClient. Đã bổ sung tham chiếu trực tiếp phiên bản 9.0.21, phiên bản đã vá theo hai thông báo [GHSA-846f-f764-76mx](https://github.com/advisories/GHSA-846f-f764-76mx) và [GHSA-2fmv-rv2c-59x7](https://github.com/advisories/GHSA-2fmv-rv2c-59x7).
- Khôi phục solution thành công từ nguồn NuGet chính thức, không còn cảnh báo NU1902/NU1903 trong lần restore này. Cần chạy lại toàn bộ kiểm thử sau nâng cấp.
- Tiếp theo: kiểm thử lại với SQL Server và kiểm tra giao diện Web/WinForms.

## Đã kiểm tra: giao diện Web công khai

- Mở ứng dụng với CSDL thử nghiệm riêng; quan sát trang chủ, trang chi tiết và giỏ hàng trên trình duyệt. Khuyến mãi, danh mục, thông số, sản phẩm liên quan, giỏ và voucher hiển thị; thêm hàng vào giỏ thành công.
- Dữ liệu mẫu chưa có ảnh, nên chưa kiểm chứng việc hiển thị ảnh có thật. Chưa kiểm tra các màn hình khách đã đăng nhập hoặc thao tác WinForms trong lần này.
- Tiếp theo: chạy lại test sau cập nhật PKCS và kiểm tra luồng đăng nhập/duyệt đơn trên hai giao diện.

## Đã hoàn thành: kiểm thử sau cập nhật PKCS

- Chạy lại bộ kiểm thử với SQL Server sau khi cập nhật phụ thuộc: **28/28 đạt**, không bỏ qua; lần chạy không xuất cảnh báo NU1902/NU1903 trước đó.
- Đối chiếu kế hoạch: đã kiểm tra lại nghiệp vụ service và SQL Server sau nâng cấp. Kiểm thử trực quan WinForms và luồng giao diện hai phân hệ vẫn còn.
- CSDL `ComputerStoreVisualCheck_20261207` tạo để xem Web đã được xóa sau kiểm tra; không thay đổi CSDL vận hành.

## Khởi chạy cục bộ

- Website đang chạy tại `http://localhost:5107`, trả HTTP 200; sử dụng CSDL thử nghiệm riêng `ComputerStoreLocalPreview` với dữ liệu mẫu.
- Chưa chạy Desktop cùng Web: Desktop hiện mặc định dùng `ComputerStoreOnlineDb`, khác CSDL thử nghiệm của Web. Chạy với CSDL mặc định đã bị xét duyệt tự động từ chối do khả năng tạo hoặc thay đổi dữ liệu trong CSDL đó.
- Việc tiếp theo: thống nhất CSDL dùng chung cho hai ứng dụng trước khi kiểm tra luồng Web → Desktop → Web.

## Đã thực hiện: điều chỉnh giao diện Web theo ảnh tham chiếu

- Thiết kế lại bố cục chung, trang chủ và bộ lọc, thẻ sản phẩm, chi tiết, giỏ hàng, lịch sử đơn, đăng ký và đăng nhập theo tông xanh và nền xám trong ảnh tham chiếu; hóa đơn in hiện hữu được giữ lại.
- Giao diện dùng dữ liệu sản phẩm, voucher, giỏ và đơn thực tế; có bố cục thích ứng màn hình nhỏ và nút thao tác dùng các handler hiện có.
- Đã biên dịch Web và kiểm tra trực quan trang chủ với CSDL preview; đang kiểm tra lại các trang khác và các tương tác sau chỉnh sửa.
- Tiếp theo: xác minh các trang và hành vi Web sau thay đổi, chạy lại kiểm thử phù hợp, ghi rõ các giới hạn còn lại.

## Đã kiểm tra: giao diện Web sau điều chỉnh

- Web biên dịch thành công không cảnh báo. Kiểm thử tự động: 24 ca InMemory đạt, 4 ca SQL Server được bỏ qua trong lần chạy này vì không bật cấu hình SQL tích hợp; trước thay đổi giao diện, 28/28 đã đạt với SQL Server.
- Đã xem trực quan trang chủ, chi tiết sản phẩm, giỏ hàng và đăng ký; kiểm tra thêm sản phẩm, bộ đếm giỏ và mức giảm WELCOME. Kiểm tra HTTP trang chủ, chi tiết, giỏ, đăng nhập và đăng ký trả 200.
- Sửa lỗi hiển thị mã sản phẩm/đơn hàng do cú pháp Razor trong lần kiểm tra. Giao diện hóa đơn hiện hữu được giữ lại; chưa kiểm tra trực quan lịch sử đơn và hóa đơn với tài khoản đã đăng nhập trong lần này.
- Web preview đang chạy tại `http://localhost:5107` với CSDL riêng `ComputerStoreLocalPreview`. Tiếp theo: kiểm tra màn hình sau đăng nhập, ảnh sản phẩm thật và luồng duyệt đơn qua WinForms dùng chung CSDL.

## Mở ứng dụng quản trị WinForms

- Đã mở cửa sổ `Hệ thống Quản Trị - Đăng nhập` theo yêu cầu. Ứng dụng Desktop mặc định kết nối `ComputerStoreOnlineDb`; Web preview trước đó dùng `ComputerStoreLocalPreview`, nên hai phân hệ chưa dùng chung dữ liệu.
- Tiếp theo: cấu hình một CSDL thử nghiệm dùng chung trước khi kiểm tra luồng đặt và duyệt đơn liên phân hệ.

## Đã xử lý: cấu hình kết nối WinForms preview

- Sau lỗi đăng nhập CSDL trong cửa sổ cũ, đã kiểm tra SQL Server ngoài sandbox: CSDL `ComputerStoreLocalPreview` tồn tại và có một Admin hoạt động.
- `ComputerStoreContext` hỗ trợ biến môi trường `COMPUTERSTORE_CONNECTION_STRING` cho các context tạo trực tiếp, giữ nguyên chuỗi kết nối mặc định nếu biến không được cung cấp. Đã biên dịch bản WinForms preview riêng và mở cửa sổ đăng nhập bằng cấu hình trỏ vào cùng CSDL preview của Web.
- Cửa sổ mới đã xuất hiện; chưa tự đăng nhập hay xác nhận lỗi đã hết ở giao diện. Cửa sổ cũ không bị đóng tự động.
- Tiếp theo: đăng nhập trên cửa sổ mới và kiểm tra luồng Web → WinForms → Web; chạy lại kiểm thử sau thay đổi cấu hình.
- Sau thay đổi, 24 kiểm thử InMemory đạt; 4 kiểm thử SQL Server được bỏ qua vì không bật cấu hình tích hợp trong lần chạy này.

## Đã thực hiện: xác nhận mật khẩu và ghi chú đơn

- Trang đăng ký bổ sung xác nhận mật khẩu và kiểm tra tại server. Nghiệp vụ đơn trực tuyến nhận ghi chú tối đa 1.000 ký tự và lưu cùng đơn; đang nối ô nhập trên giỏ hàng.
- Đối chiếu báo cáo: hai trường trước đây còn thiếu đã được bổ sung ở tầng xử lý; chưa coi luồng hoàn tất đến khi kiểm thử.
- Tiếp theo: các thao tác giỏ, thông tin giao hàng mặc định, dữ liệu mẫu và kiểm thử.

## Đã thực hiện: thao tác giỏ và giao nhận

- Bổ sung nút tăng/giảm, xóa từng dòng và xóa toàn bộ; server vẫn kiểm tra số lượng và tồn kho. Người đã đăng nhập được điền trước tên, số điện thoại và địa chỉ từ hồ sơ.
- Bổ sung ô ghi chú đơn hàng và giữ thông tin nhập khi đặt hàng thất bại. Giá trị ghi chú được chuyển vào nghiệp vụ tạo đơn.
- Đối chiếu báo cáo: các khác biệt về thao tác giỏ và thông tin nhận hàng đã có mã xử lý. Chưa xác nhận qua kiểm thử HTTP trong trạng thái hoàn tất.
- Tiếp theo: kiểm tra dữ liệu khách mẫu và chạy kiểm thử.

## Đã thực hiện: tài khoản khách mẫu cho CSDL mới

- CSDL được tạo mới có tài khoản `khachhang1@gmail.com` với mật khẩu mẫu theo báo cáo và hồ sơ liên kết. Chỉ seed khi CSDL vừa tạo; CSDL đã tồn tại không bị thêm hoặc đặt lại tài khoản.
- README cập nhật tài khoản mẫu và biến cấu hình Desktop dùng cùng CSDL. Mật khẩu này chỉ dành cho dữ liệu demo.
- Tiếp theo: kiểm thử đăng ký, các thao tác giỏ, ghi chú, dữ liệu mẫu và luồng tích hợp.

## Đã hoàn thành: kiểm thử lại sau bổ sung chức năng

- Biên dịch Web thành công không cảnh báo; Admin biên dịch thành công, còn 11 cảnh báo nullable hiện có. Bổ sung hai ca kiểm thử cho tài khoản khách mẫu và ghi chú đơn hàng.
- Chạy bộ test với SQL Server trên các CSDL thử nghiệm riêng: **30/30 đạt**, không bỏ qua. Chưa tính đây là kiểm thử giao diện Web/WinForms từ đầu đến cuối.
- Đã sửa mã hóa đơn hiển thị mã đơn, phương thức COD và dùng SĐT nhận hàng đã lưu; chi tiết đơn WinForms có thêm người nhận, địa chỉ và ghi chú.
- Tiếp theo: kiểm tra HTTP các thao tác giỏ và đăng ký mới; kiểm tra trực quan và đối chiếu Word.

## Đã hoàn thành: kiểm tra HTTP đăng ký và giỏ hàng

- Kiểm tra HTTP xác nhận server từ chối mật khẩu xác nhận sai; nút tăng, giảm và xóa toàn bộ cập nhật giỏ đúng.
- Trên CSDL thử nghiệm tạo mới, đăng nhập tài khoản khách mẫu, xác nhận tự điền hồ sơ, đặt đơn và kiểm tra trực tiếp SQL thấy ghi chú, địa chỉ, trạng thái chờ được lưu. CSDL thử nghiệm riêng đã được xóa sau khi kiểm tra.
- Website preview tại `http://localhost:5107` được khởi động lại với CSDL preview hiện có. Tài khoản khách mẫu chỉ được tạo trên CSDL mới, không tự thêm vào CSDL preview đã tồn tại.
- Còn lại: kiểm tra trực quan WinForms và hóa đơn, luồng Web → WinForms → Web qua giao diện và cập nhật báo cáo Word theo kết quả đã kiểm chứng.

## Đã kiểm tra: lịch sử đơn và hóa đơn Web

- Quan sát lịch sử đơn hoàn tất và hóa đơn trong phiên khách hàng đang đăng nhập. Hóa đơn hiển thị mã đơn, người xử lý, sản phẩm, giảm giá và phương thức thanh toán.
- Phát hiện và sửa lỗi Razor hiển thị nguyên văn biểu thức thay vì số lượng trên lịch sử đơn. Cần khởi chạy lại Web để áp dụng bản sửa.
- Chưa kiểm tra trực quan WinForms sau khi bổ sung thông tin giao hàng và ghi chú, hoặc thao tác duyệt đơn xuyên suốt hai giao diện.
- Đã biên dịch và khởi động lại Web sau sửa; xác nhận trên trang lịch sử đơn số lượng hiển thị đúng `(x1)`.

## Đã hoàn thành: chuẩn bị .gitignore

- Bổ sung `.gitignore` cho kết quả build .NET, dữ liệu Visual Studio, file cấu hình cá nhân, kết quả test, log và cơ sở dữ liệu cục bộ.
- Git đã theo dõi 497 tệp trong các thư mục `bin`/`obj`; `.gitignore` không tự ngừng theo dõi các tệp này. Cần loại chúng khỏi Git index để thay đổi có hiệu lực, đồng thời giữ file trên máy.
- Đã thử bỏ theo dõi bằng `git rm --cached`, nhưng Git báo `.git/index.lock` đang tồn tại và có tiến trình Git; chưa thay đổi index và không tự xóa lock.
- Tiếp theo: kiểm tra danh sách thay đổi trước khi commit và tiếp tục kiểm thử luồng Web → WinForms → Web.

## Đã thực hiện: dữ liệu mẫu và cấu trúc giỏ hàng

- Theo yêu cầu, bỏ qua khác biệt về tài khoản khách mẫu; không thay đổi hoặc đặt lại các tài khoản đã có.
- Thay hai tên nhà cung cấp mặc định bằng tên nhà phân phối máy tính/linh kiện giả định có nhãn `(mẫu)`, với thông tin liên hệ ví dụ; thay đổi seed chỉ áp dụng khi danh sách nhà cung cấp được khởi tạo mới.
- Tách `Helpers/CartSessionHelper.cs` theo mô tả trong báo cáo, giữ nguyên khóa Session và hành vi giỏ hàng.
- Tiếp theo: kiểm tra CSDL preview để cập nhật chính xác hai dòng mẫu đang hiển thị, không đổi dữ liệu nhà cung cấp khác; kiểm thử lại và ghi nhận khác biệt chưa giải quyết.

## Đã thực hiện: đổi tên hai nhà cung cấp trong preview

- Đổi tên chính xác hai bản ghi mẫu trong `ComputerStoreLocalPreview` thành nhà phân phối máy tính/linh kiện giả định; mỗi lệnh khớp và cập nhật đúng một dòng. Giữ mã nhà cung cấp, lịch sử nhập hàng và thông tin liên hệ hiện có.
- Danh sách nhà cung cấp trong cửa sổ WinForms đang mở có thể cần đóng/mở lại màn hình để tải lại dữ liệu.
- Tiếp theo: kiểm thử cấu trúc giỏ sau khi tách helper và rà soát các khác biệt cần cập nhật trong báo cáo, không thay đổi tài khoản khách mẫu.

## Đã kiểm tra: đối chiếu và kiểm thử sau điều chỉnh

- SQL xác nhận hai tên nhà cung cấp preview đã được cập nhật đúng dấu tiếng Việt. Dữ liệu seed mới dùng thông tin liên hệ giả định; hai bản ghi preview chỉ đổi tên, còn liên hệ cũ để tránh tự ý thay dữ liệu khác.
- Web build thành công; chạy toàn bộ test với SQL Server trên CSDL thử nghiệm riêng: **30/30 đạt**. Các kiểm thử này chưa xác nhận lại thao tác giỏ bằng trình duyệt sau khi tách helper.
- Theo yêu cầu, không điều chỉnh tài khoản khách mẫu. Tên CSDL trong báo cáo `ComputerStoreDb` vẫn khác cấu hình hiện tại; không tự ý đổi CSDL hay xóa/chuyển dữ liệu. Báo cáo Word vẫn ghi 19 test trong khi kết quả thực tế là 30 test; cần cập nhật báo cáo sau khi nhóm xác nhận cách trình bày.
- Còn cần kiểm tra trực quan luồng Web → WinForms → Web và đối chiếu báo cáo Word với cấu hình thực tế.

## Kiểm tra trước khi đồng bộ tên CSDL với báo cáo

- SQL Server hiện có cả `ComputerStoreDb` và `ComputerStoreLocalPreview`; mỗi CSDL có 12 bảng, 1 đơn hàng và 2 tài khoản tại thời điểm kiểm tra.
- `ComputerStoreDb` thiếu các cột `KhachHangs.MaNd` và bốn cột thông tin giao hàng/Admin xử lý trong `DonHangs` so với preview. Chuyển cấu hình trực tiếp sang CSDL cũ có thể làm ứng dụng mới lỗi; đổi tên preview trùng với CSDL có sẵn cũng cần phương án giữ dữ liệu.
- Chưa đổi tên, xóa hay ghi đè CSDL nào. Cần xác định dữ liệu nào làm dữ liệu chính trước khi chuẩn bị chuyển đổi an toàn.

## Khởi chạy local bằng CSDL preview

- Đã chạy bản Web build mới tại `http://localhost:5110`, kiểm tra HTTP 200; phiên cũ tại cổng 5107 được giữ nguyên.
- Đã khởi chạy WinForms với cấu hình `ComputerStoreLocalPreview`, cùng CSDL với Web mới. Chưa tự đăng nhập hoặc xác nhận toàn bộ luồng giao diện.
- Chưa thay đổi quyết định về hai CSDL `ComputerStoreDb` và `ComputerStoreLocalPreview`; dữ liệu hiện có được giữ nguyên.

## Dừng chạy local

- Đã dừng hai phiên Web do trợ lý khởi chạy tại cổng 5107 và 5110; cả hai cổng không còn phản hồi khi kiểm tra.
- Đã dừng tiến trình WinForms preview 13680. Tiến trình WinForms cũ 24460 vẫn xuất hiện trong danh sách sau yêu cầu đóng; chưa xác nhận dừng được tiến trình này. Không thay đổi CSDL.
