# Audit bảo mật — sửa lỗi luồng Register/Login (T18/T21)

Phạm vi: các thay đổi sửa lỗi mật khẩu chứa `<`, đăng ký đồng thời, rate limit đăng nhập chỉ đếm lần thất bại, và hiển thị lỗi validate.
Phương pháp: đọc code + `security-scan.ps1 -SkipPackages`; kết quả Playwright do agent chính chạy riêng.

## Tóm tắt

| Mức | Số | Trạng thái |
|---|---|---|
| Critical | 0 | |
| High | 0 | |
| Medium | 2 | M1, M2 sửa ở vòng 2 |
| Low | 5 | ghi vào phần hạn chế |

## Phát hiện

### [Medium] M1 — Rate limit IP có TOCTOU
`AccountService.LoginAsync` gọi `IsLimited` ở đầu hàm, còn `RecordAttempt` chỉ chạy sau PBKDF2 `Verify` và truy vấn DB. Khi một IP gửi song song hàng trăm request, tất cả đều qua bước kiểm tra lúc bộ đếm còn 0, nên giới hạn 20 lần bị vượt.
Lockout theo tài khoản cũng không chặn được, vì `User` không có `RowVersion`: các request song song cùng đọc `FailedLoginCount = N` rồi cùng ghi `N + 1` (lost update).
**Đề xuất:** dùng `TryAcquire` atomic (kiểm tra và đếm trong một khóa) trước bước Verify. Đăng nhập thành công gọi `Release` để hoàn lại đúng lượt của chính nó. Lockout cần `RowVersion` hoặc `UPDATE ... SET FailedLoginCount = FailedLoginCount + 1`. Việc này phải thêm migration, để làm sau. 

### [Medium] M2 — Prune của `MemoryRateLimiter` quét toàn bộ trên mỗi request
Khi có hơn 4096 bucket còn hạn, mỗi request phải duyệt O(n), nên kẻ tấn công nắm nhiều IP có thể gây DoS CPU.
**Đề xuất:** chỉ prune theo chu kỳ (tối đa 1 lần mỗi phút) và đặt trần cho số bucket.

### [Low] L1 — Prune race với lượt ghi
Có thể mất một lượt đếm trên bucket vừa hết hạn. Fixed window cho phép dồn tới khoảng 2 lần giới hạn quanh ranh giới cửa sổ.

### [Low] L2 — Lộ sự tồn tại của tài khoản qua thông báo khóa và thời gian phản hồi
Tài khoản bị khóa nhận thông báo khác với user không tồn tại. Nhánh `user == null` không chạy PBKDF2 nên trả lời nhanh hơn.
**Đề xuất:** chạy hash giả khi không tìm thấy user. Có thể chấp nhận giữ thông báo khóa vì lợi ích UX.

### [Low] L3 — Đăng ký lộ username và email đã tồn tại; trang Register không có rate limit
Hai thông báo trùng username và trùng email khác nhau. Nhánh race mới dùng thông báo chung nên không lộ thêm.
**Đề xuất:** giới hạn tần suất đăng ký theo IP.

### [Low] L4 — Khóa theo IP dùng chung sau NAT/proxy
20 lần sai của một người sẽ khóa cả nhóm dùng chung IP. Không đọc `X-Forwarded-For` là đúng, vì header này giả mạo được.

### [Low] L5 — CSP còn `'unsafe-inline' 'unsafe-eval'` (`Web.config`)
Validator của Web Forms cần hai giá trị này, nên CSP gần như không chống được XSS. Lỗi đã có từ trước, không do lần sửa này.

## Đã kiểm tra và đạt
- `ValidateRequestMode="Disabled"` chỉ đặt trên 3 ô mật khẩu. Trang và các ô khác vẫn được request validation (`requestValidationMode="4.5"`). Mật khẩu không bị render lại, không vào ViewState và không được ghi log. `litError` dùng `Mode="Encode"`, chỉ nhận thông báo cố định.
- `UnitOfWork` chỉ chuyển `DbUpdateException` chứa SqlException 2601/2627 thành `UniqueConstraintViolationException`, các lỗi khác vẫn được ném ra. Thông báo cố định, không lộ tên index hay câu SQL.
- Mọi nhánh đăng nhập thất bại đều được đếm. Đăng nhập thành công không reset bộ đếm IP.
- `novalidate` chỉ tắt validation của trình duyệt, server vẫn kiểm tra `Page.IsValid` và validate lại ở Application. `ValidationDisplay` và `site.js` chỉ ghi giá trị hằng (class, `aria-invalid`), không dùng `innerHTML` hay `eval`.

## security-scan.ps1
High = 4 (`ProcessRunner.cs`, `RunnerCredentials.cs`): khả năng cao là false positive (đọc mật khẩu runner từ cấu hình), chưa xác minh. Medium = 10, Low = 1, nằm trong `BRIK.Tests`, `ErrorPages.cs` và `Problems/*`, ngoài phạm vi lần này.

## Chưa kiểm tra
- `Problems/Default.aspx`: `txtSearch` đang có `ValidateRequestMode="Disabled"` và nhận giá trị từ `Request.QueryString["q"]`, cần kiểm tra việc mã hóa đầu ra. Trang này thuộc thành viên khác.
