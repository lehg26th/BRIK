# Audit bảo mật: popup đăng nhập/đăng ký (AuthModal)

Phạm vi: Controls/LoginForm, RegisterForm, AuthModal, AuthModalSignal, AuthRedirectMode; Account/Login, Register; Site.Master; Scripts/site.js (initAuthModal, initEnterSubmit); Async="true" ở Default.aspx và Problems/Detail.aspx. Chỉ đọc code, không chạy ứng dụng nên các mục "cần xác minh" chưa có PoC. security-scan.ps1 -SkipPackages không có phát hiện nào thuộc phạm vi này.

Tổng: Critical 0 / High 0 / Medium 3 / Low 4.

## Phát hiện

### M1 [Medium] Open redirect còn lại trong SafeReturnUrl (ký tự tab)
Security/FormsAuthHelper.cs:107-123. Hàm chỉ chặn "//" và "/\". Chuỗi `/%09/evil.com` đã được giải mã thành "/\t/evil.com" khi đọc từ `Request.QueryString["ReturnUrl"]` (LoginForm.ascx.cs:122, Account/Login.aspx.cs:26). Chuỗi này vượt qua kiểm tra. Response.Redirect chỉ chặn CR/LF, còn trình duyệt bỏ tab khi phân tích URL, nên `Location: /<TAB>/evil.com` thành `//evil.com`.
Kịch bản: kẻ tấn công gửi `https://brik/Account/Login.aspx?ReturnUrl=/%09/evil.com`. Nạn nhân đăng nhập xong và bị chuyển sang evil.com (phishing).
Đường modal (`Request.RawUrl`) khó khai thác hơn vì RawUrl không được giải mã và http.sys từ chối tab thô. Lỗi này có từ trước nhưng đường ReturnUrl vẫn mở.
Sửa: ngoài các điều kiện hiện có, từ chối khi có ký tự điều khiển hoặc khoảng trắng (`char.IsControl`), ký tự `\`, hoặc `:` trước ký tự `/` đầu tiên. An toàn nhất là `Uri.TryCreate(s, UriKind.Relative)` cộng với kiểm tra `Url.IsLocalUrl` tương đương. Thêm unit test cho `/\t/x`, `/%2F/x`, `/ /x`.

### M2 [Medium] Mật khẩu có thể nằm trong __VIEWSTATE của trang host (cần xác minh)
Controls/LoginForm.ascx:24, RegisterForm.ascx:27 và :47. TextMode=Password không in `value` ra HTML, nhưng `LoadPostData` gán `Text`, nên ViewState["Text"] bị đánh dấu dirty và có thể được tuần tự hóa vào __VIEWSTATE khi trang render lại (đăng nhập hoặc đăng ký thất bại). Web.config không đặt viewStateEncryptionMode hay machineKey. Mặc định chỉ có MAC chứ không mã hóa, nên mật khẩu chỉ là base64.
Modal đưa rủi ro này lên mọi trang có Master, cùng với hfCurrentSource và txtInitialSource trên Detail.aspx (ViewState to hơn).
Kịch bản: người dùng đăng nhập sai trên trang chung, mật khẩu nằm trong HTML. Cache, proxy hoặc extension đọc được nó.
Sửa: thêm `EnableViewState="false"` cho 3 ô mật khẩu (vẫn nhận postback bình thường). Có thể thêm `ViewStateEncryptionMode="Always"` trong `<pages>`. Xác minh bằng cách decode __VIEWSTATE sau một lần đăng nhập sai.

### M3 [Medium] SignIn không đổi Session ID (fixation chưa được vá hết)
Security/FormsAuthHelper.cs:25-29. `Session.Abandon()` không xóa cookie ASP.NET_SessionId. Request kế tiếp mang cùng ID sẽ được cấp session mới với ID cũ. Hàm SignOut có expire cookie (dòng 75) còn SignIn thì không.
Kịch bản: kẻ tấn công cài cookie session biết trước (ví dụ từ subdomain). Sau khi nạn nhân đăng nhập, ID vẫn là giá trị đó.
Mức độ giảm nhờ auth nằm ở cookie Forms riêng chứ không nằm trong session. Chỉ ảnh hưởng dữ liệu session (Flash, AuthModalSignal).
Về thứ tự được hỏi: không có race. Trong cùng request đăng nhập, Flash.Set bị chặn bởi `SessionAbandonedItemKey` (Flash.cs:32). AuthModalSignal.RequestLoginTab (AuthModalSignal.cs:21) chỉ gọi khi đăng ký, mà đăng ký không gọi SignIn. Nhưng RequestLoginTab không có guard `SessionAbandonedItemKey` giống Flash.Set, nên nên thêm cho đồng nhất.
Sửa: sau Abandon, expire cookie ASP.NET_SessionId (hoặc `SessionIDManager.SaveSessionID` với ID mới). Cân nhắc đổi cả cookie anti-XSRF.

### L1 [Low] Cờ AuthModalSignal có thể "kẹt" khi trang đích không render modal
Controls/AuthModal.ascx.cs:55-64. `TakeLoginTabRequest` chỉ chạy khi `Visible`. Nếu đích sau đăng ký là trang non-Async (Problems/Default.aspx và các trang khác chưa thêm Async), cờ nằm lại trong session. Trang kế tiếp có modal sẽ tự mở tab login mà người dùng không yêu cầu. Chỉ ảnh hưởng UX, không phải lỗ hổng. Đồng thời các trang non-Async khiến link header dẫn sang /Account/Login.aspx (đã nêu trong tài liệu thiết kế).
Sửa: khi host non-Async thì xóa cờ, hoặc thêm Async="true" cho mọi trang dùng Site.Master.

### L2 [Low] Stale-form sau khi đăng nhập ở tab khác
Site.Master.cs:97-101. ViewStateUserKey cộng với kiểm tra username ném InvalidOperationException khi trang guest (có modal) được postback sau khi tab khác đã đăng nhập. Kết quả là trang lỗi chung 500, an toàn nhưng UX xấu. Đây là hành vi anti-CSRF đúng, nên xử lý bằng thông điệp thân thiện thay vì nới kiểm tra.

### L3 [Low] Request validation làm hỏng postback của modal
Nhập `<` vào tên đăng nhập hoặc email trong modal sẽ ném HttpRequestValidationException cho cả trang host (Application_Error → trang lỗi). Đây là hành vi đúng về bảo mật. Mật khẩu đã tắt validation đúng chỗ. Nên bắt lỗi và hiện thông báo thay vì chuyển trang lỗi.

### L4 [Low] CSP vẫn dùng `'unsafe-inline' 'unsafe-eval'` cho script
Web.config:50. Tính năng modal không thêm inline script hay `<%= %>`, nên không xấu đi. Validators của Web Forms đang cần `unsafe-inline`, nên giữ lại vẫn làm giảm hiệu quả CSP nếu có XSS.

## Các mục đã kiểm và đạt

- Open redirect qua RawUrl: `//evil.com` và `/\evil` bị chặn bởi SafeReturnUrl, kết quả rơi về `~/`. `%5C` trong RawUrl không được giải mã nên không phải backslash. Phần còn lại nằm ở M1.
- CSRF: Site.Master.cs:84 đặt ViewStateUserKey ở Page_Init cho mọi trang có Master, và PreLoad kiểm tra token cộng username. Postback từ modal trên trang host được bảo vệ. Cookie anti-XSRF có HttpOnly, Secure, SameSite=Lax.
- XSS: `data-auto-open="<%: AutoOpenTab %>"` chỉ nhận hằng "login"/"register"/rỗng, và đã được encode. site.js chỉ dùng `getAttribute`, `textContent` và `setAttribute`. `setTab` chuẩn hóa mọi giá trị khác thành 'login', không có innerHTML trong khối modal. litError/litNotice dùng Mode="Encode". Không có `<%= %>` trong AuthModal hay Site.Master, không có inline script mới.
- EventValidation: không bị tắt. Các control modal đăng ký sự kiện bình thường. Validator có ValidationGroup riêng (ModalLogin/ModalRegister), không chặn lẫn nhau với nút của trang host (btnRun/btnSubmit ở Detail.aspx). Khi AuthModal Visible=false lúc postback thì control của nó không xử lý sự kiện.
- Request validation trên Detail.aspx: chỉ tắt theo control (txtInitialSource, hfCurrentSource, 2 ô mật khẩu). Các ô username/email của modal vẫn được kiểm tra. `requestValidationMode="4.5"` giữ nguyên.
- Clickjacking: `X-Frame-Options: DENY` và `frame-ancestors 'none'` không bị ảnh hưởng, modal chỉ là DOM nội trang. `form-action 'self'` tương thích với postback.
- Chấp thuận IDOR/quyền: modal không nhận id nào. Rate limit và lockout vẫn ở AccountService, lấy IP qua Request.UserHostAddress.
- Modal ẩn cho user đã đăng nhập, /Account/* và trang lỗi, khớp thiết kế.

## Chưa kiểm tra được
- Chưa chạy trang thật nên M1 và M2 chưa có PoC. Cần decode __VIEWSTATE và gửi request `ReturnUrl=/%09/evil.com`.
- Chưa duyệt toàn bộ trang dùng Site.Master để biết trang nào còn non-Async.
- Không có phần judge/sandbox trong phạm vi, nên không chạy smoke test.
