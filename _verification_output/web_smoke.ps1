$ErrorActionPreference = 'Stop'
$env:ConnectionStrings__ComputerStore = 'Server=.\SQLEXPRESS;Database=ComputerStore_Test_20261206_WebSmoke;Integrated Security=True;TrustServerCertificate=True;Encrypt=False'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$app = Start-Process dotnet -ArgumentList @('D:\IT\C#\C-Sharp\_verification_output\ComputerStore.WebApp.dll', '--urls', 'http://127.0.0.1:5169') -WorkingDirectory 'D:\IT\C#\C-Sharp\ComputerStore.WebApp' -WindowStyle Hidden -PassThru -RedirectStandardOutput 'D:\IT\C#\C-Sharp\_verification_output\web_stdout.log' -RedirectStandardError 'D:\IT\C#\C-Sharp\_verification_output\web_stderr.log'
try {
    for ($i = 0; $i -lt 30; $i++) { try { $homeResponse = Invoke-WebRequest 'http://127.0.0.1:5169/' -SessionVariable session; break } catch { $lastError = $_; Start-Sleep -Milliseconds 500 } }
    if (!$homeResponse -or $homeResponse.Content -notmatch 'Dell Inspiron') { Write-Output $lastError; throw 'Trang chủ không hiển thị sản phẩm mẫu' }
    $detail = Invoke-WebRequest 'http://127.0.0.1:5169/Shop/Detail/1' -WebSession $session
    if ([System.Net.WebUtility]::HtmlDecode($detail.Content) -notmatch 'Còn hàng \(15 cái\)') { throw 'Chi tiết không hiển thị tồn khả dụng' }
    $token = [regex]::Match($detail.Content, 'name="__RequestVerificationToken" type="hidden" value="([^"]+)"').Groups[1].Value
    if (!$token) { throw 'Không tìm thấy token thêm giỏ hàng' }
    $cart = Invoke-WebRequest 'http://127.0.0.1:5169/Shop/Detail/1' -Method Post -WebSession $session -Body @{ quantity = 2; __RequestVerificationToken = $token }
    if ([System.Net.WebUtility]::HtmlDecode($cart.Content) -notmatch 'Dell Inspiron' -or [System.Net.WebUtility]::HtmlDecode($cart.Content) -notmatch 'Có thể đặt: 15') { throw 'Thêm vào giỏ thất bại' }
    $login = Invoke-WebRequest 'http://127.0.0.1:5169/Login' -WebSession $session
    $token = [regex]::Match($login.Content, 'name="__RequestVerificationToken" type="hidden" value="([^"]+)"').Groups[1].Value
    $null = Invoke-WebRequest 'http://127.0.0.1:5169/Login' -Method Post -WebSession $session -Body @{ Email = 'khachhang1@gmail.com'; Password = 'kh123'; __RequestVerificationToken = $token }
    $cart = Invoke-WebRequest 'http://127.0.0.1:5169/Shop/Cart' -WebSession $session
    $token = [regex]::Match($cart.Content, 'name="__RequestVerificationToken" type="hidden" value="([^"]+)"').Groups[1].Value
    $orders = Invoke-WebRequest 'http://127.0.0.1:5169/Shop/Cart?handler=Checkout' -Method Post -WebSession $session -Body @{ address = 'Dia chi kiem thu'; method = 'TienMat'; note = 'Kiem thu web'; __RequestVerificationToken = $token }
    if ($orders.BaseResponse.RequestMessage.RequestUri.AbsolutePath -ne '/Shop/MyOrders') { throw 'Đặt hàng không chuyển đến lịch sử đơn' }
    $detail = Invoke-WebRequest 'http://127.0.0.1:5169/Shop/Detail/1' -WebSession $session
    if ([System.Net.WebUtility]::HtmlDecode($detail.Content) -notmatch 'Còn hàng \(13 cái\)') { throw 'Trang chi tiết không trừ số lượng giữ' }
    Write-Output 'PASS: trang chủ, chi tiết, thêm giỏ, đăng nhập, đặt hàng và tồn khả dụng sau đặt hàng.'
} finally { if ($app -and !$app.HasExited) { Stop-Process -Id $app.Id } }
