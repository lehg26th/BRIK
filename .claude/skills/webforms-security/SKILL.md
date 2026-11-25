---
name: webforms-security
description: Rà soát và hiện thực bảo mật cho BRIK (ASP.NET Web Forms, .NET Framework 4.7.2) theo OWASP Top 10 — threat model, Forms Authentication + PBKDF2, phân quyền thư mục/role, IDOR qua query string và CommandArgument, CSRF (ViewStateUserKey/anti-XSRF), XSS (<%= %>, Label.Text, Markdown), SQL injection, Web.config (customErrors, cookie, headers, request limits), quản lý secret, NuGet có lỗ hổng; có script quét tự động. Dùng khi người dùng nói "bảo mật", "security review", "đăng nhập", "phân quyền", "XSS", "CSRF", "OWASP", "lộ secret", "Web.config".
---

# Bảo mật ASP.NET Web Forms

Tài nguyên:
- `scripts/security-scan.ps1` – quét tĩnh: secret hard-code, SQL nối chuỗi, `<%= %>`/`Label.Text` không mã hóa, `ValidateRequest="false"`, `EnableViewStateMac="false"`, cấu hình `Web.config` nguy hiểm (`customErrors Off`, `debug=true`, cookie không `requireSSL`/`httpOnly`, thiếu `<location path="Admin">`), `Process.Start` nguy hiểm, băm yếu, package có lỗ hổng.
  Chạy: `powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-security/scripts/security-scan.ps1` (thêm `-SkipPackages` để bỏ bước gọi NuGet).
- `references/secure-setup.md` – code/cấu hình chuẩn: Web.config bảo mật, Forms Auth + principal tùy biến, PBKDF2, anti-XSRF trong Site.Master, rate limit đăng nhập, render Markdown an toàn, security headers, trang lỗi.
- `references/threat-model.md` – STRIDE cho BRIK + test case bảo mật.

## Chế độ

| Yêu cầu | Chế độ |
|---|---|
| "review bảo mật", "kiểm tra lỗ hổng" | **A. Audit** |
| "làm đăng nhập", "thêm phân quyền", "chống CSRF", "rate limit" | **B. Hiện thực** |
| "threat model", "phần bảo mật trong báo cáo" | **C. Tài liệu**, dùng `references/threat-model.md` |

## A. Audit — quy trình

1. **Quét tự động**: chạy `security-scan.ps1`. Kết quả chỉ là *manh mối*, chưa phải kết luận. Phải mở file để xác minh từng phát hiện.
2. **Lập bản đồ bề mặt tấn công**: liệt kê mọi `.aspx`/`.ashx`/`.asmx` và mọi event handler (`OnClick`, `OnCommand`, `OnItemCommand`, `OnRowDeleting`). Với mỗi mục, ghi lại:

| Trang / handler | Cần đăng nhập? (Web.config + code) | Role | ID lấy từ đâu (query, CommandArgument, HiddenField) | Service có kiểm tra sở hữu? | Dữ liệu nhạy cảm hiển thị |
|---|---|---|---|---|---|

3. **Kiểm tra theo checklist** bên dưới, đi theo dòng dữ liệu: request → control/query string → validator → code-behind → service → DB/process → render HTML.
4. **Xác minh khả năng khai thác**: mỗi phát hiện phải có kịch bản cụ thể, ví dụ "User B mở `/Submissions/Detail.aspx?id=15` (của A) và thấy code của A". Không có kịch bản thì hạ xuống "khuyến nghị".
5. **Chấm mức độ**:

| Mức | Tiêu chí |
|---|---|
| Critical | RCE, chạy code người dùng ngoài sandbox, bypass đăng nhập hoàn toàn, lộ `machineKey`/connection string có quyền cao |
| High | IDOR, leo quyền lên Admin, SQL injection, XSS lưu trữ, lộ test ẩn, mật khẩu băm yếu, CSRF trên thao tác Admin |
| Medium | Thiếu rate limit đăng nhập/nộp bài, `customErrors Off` (lộ stack trace), cookie thiếu `requireSSL`/`HttpOnly`, open redirect `ReturnUrl` |
| Low | Thiếu security headers, header `X-AspNet-Version`, log thừa thông tin, thông báo lỗi tiết lộ email tồn tại |

6. **Báo cáo**:
   ```
   [High] IDOR — BRIK/Submissions/Detail.aspx.cs:31
   Kịch bản: user B mở /Submissions/Detail.aspx?id=<id của A> → thấy source code của A
   Nguyên nhân: SubmissionQueries.GetDetailAsync lấy theo id, không so OwnerId với ICurrentUser
   Sửa: <diff ngắn>
   Kiểm chứng: test GetDetailAsync_OtherUsersSubmission_ReturnsNotFound
   ```
7. Sửa (nếu được yêu cầu) theo thứ tự Critical → Low. Mỗi bản sửa kèm test hồi quy (skill `dotnet-testing`) hoặc một mục trong checklist thủ công. Sau đó chạy lại script và `dotnet test`.

## Checklist (OWASP Top 10 ánh xạ vào Web Forms)

**A01 – Broken Access Control (IDOR, phân quyền)**
- `<location path="Admin">` với `<allow roles="Admin"/><deny users="*"/>`. Service Admin **vẫn** kiểm tra `ICurrentUser.IsInRole("Admin")` (phòng trường hợp trang bị di chuyển hoặc route mới bỏ qua `location`).
- Mọi ID từ `Request.QueryString`, `CommandArgument`, `HiddenField`, `DataKeys` đều là input không tin cậy. Service phải lọc theo `UserId` lấy từ ticket (`ICurrentUser`). Không sở hữu thì trả **404**.
- Không lấy `UserId`/`Role` từ `Session`, ViewState, cookie tự tạo hay HiddenField.
- `ReturnUrl` sau đăng nhập: chỉ chấp nhận URL cục bộ (`FormsAuthentication.GetRedirectUrl` + kiểm tra bắt đầu bằng `/` và không phải `//`), để chống open redirect.
- `MapPageRoute` (nếu dùng): route trỏ tới trang Admin vẫn phải chịu `location` (dùng `checkPhysicalUrlAccess: true`, mặc định).

**A02 – Cryptographic Failures**
- Mật khẩu: PBKDF2-SHA256 (`Rfc2898DeriveBytes(password, salt, iterations, HashAlgorithmName.SHA256)`), salt 16 byte ngẫu nhiên, ≥ 100.000 vòng, so sánh constant-time. Cấm MD5/SHA1 và băm không salt.
- HTTPS bắt buộc: `requireSSL="true"` cho forms cookie, `<httpCookies requireSSL="true" httpOnlyCookies="true" sameSite="Lax"/>`, HSTS header.
- Token ngẫu nhiên (reset mật khẩu, nếu có) lấy từ `RNGCryptoServiceProvider`, không dùng `Random`.

**A03 – Injection (SQL, XSS)**
- EF6 LINQ hoặc `SqlQuery`/`ExecuteSqlCommand` **có tham số**. Cấm nối chuỗi input vào SQL. Cấm `SqlDataSource` với `SelectCommand` ghép chuỗi.
- XSS: dùng `<%: %>`, `<%#: %>`, `Literal Mode="Encode"`, `HttpUtility.HtmlEncode`. **`asp:Label.Text`, `Literal` (mặc định PassThrough), `<%= %>`, `Response.Write` đều KHÔNG mã hóa.** `BoundField` mặc định `HtmlEncode="true"`, không được tắt. `HyperLink.NavigateUrl`/`href` từ dữ liệu người dùng phải chặn `javascript:`.
- Đặt dữ liệu vào JavaScript: dùng `HttpUtility.JavaScriptStringEncode` hoặc `data-*` attribute đã mã hóa, không ghép chuỗi vào `<script>`.
- Markdown đề bài/bình luận: Markdig với `.DisableHtml()` rồi qua HtmlSanitizer (whitelist). Không render HTML thô do Admin nhập.
- Không tắt `ValidateRequest` cho cả trang. Editor code cần gửi `<`/`>` thì dùng `ValidateRequestMode="Disabled"` **chỉ cho control đó**, hoặc đọc qua `Request.Unvalidated.Form[...]`, và luôn mã hóa khi hiển thị lại.

**A04 – Insecure Design / A05 – Security Misconfiguration**
- `<compilation debug="false">` ở Release (Web.Release.config đã `RemoveAttributes(debug)`), `<customErrors mode="RemoteOnly" defaultRedirect="~/Error.aspx" redirectMode="ResponseRewrite">` cùng `<httpErrors>` cho 404/500.
- `<httpRuntime enableVersionHeader="false" maxRequestLength="1024" requestValidationMode="4.5">`, `<requestLimits maxAllowedContentLength="1048576">`. Xóa header `X-Powered-By`.
- Security headers: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Content-Security-Policy` (cho phép CDN đang dùng), `Strict-Transport-Security`.
- `Trace.axd` tắt ở Release. Không để trang test/debug (`Test.aspx`, `Default2.aspx`).
- ViewState: `EnableViewStateMac` luôn bật (mặc định). Không lưu dữ liệu nhạy cảm vào ViewState (nó chỉ được ký, **không mã hóa**). Cần thì đặt `ViewStateEncryptionMode="Always"`.
- `EnableEventValidation` giữ mặc định `true` để chặn giả mạo `CommandArgument`/giá trị DropDownList.

**A07 – Identification & Authentication Failures**
- Forms Auth: `timeout="30" slidingExpiration="true"`, `cookieless="UseCookies"`, `protection="All"`. "Ghi nhớ đăng nhập" tối đa 14 ngày.
- Đăng xuất: `FormsAuthentication.SignOut()` + `Session.Abandon()` + xóa cookie session.
- Đăng nhập sai: thông báo chung ("Tên đăng nhập hoặc mật khẩu không đúng"). Rate limit theo IP (MemoryCache) và khóa tạm theo tài khoản (5 lần/15 phút, lưu trong DB).
- Session fixation: sau khi đăng nhập thì cấp ID session mới (xóa cookie `ASP.NET_SessionId` + `Session.Abandon()` trước khi set ticket). Tốt nhất là không dùng Session cho dữ liệu xác thực.
- User bị khóa: kiểm tra lúc đăng nhập. Nếu cần hủy phiên ngay thì lưu `SecurityStamp` trong ticket và đối chiếu (có cache) trong `PostAuthenticateRequest`.

**CSRF**
- `Site.Master` đặt `ViewStateUserKey` = anti-XSRF token (mẫu có sẵn trong template Web Forms của VS, xem `secure-setup.md` §4). Mọi thao tác thay đổi dữ liệu phải là **postback** (POST). Không thay đổi dữ liệu qua GET (`Delete.aspx?id=`).
- Handler `.ashx` nhận POST phải tự kiểm tra token.

**A08 – Software & Data Integrity / A06 – Vulnerable Components**
- `dotnet list <SDK-project> package --vulnerable --include-transitive` cho các project SDK-style. Với project web dùng `packages.config`: xem *NuGet Package Manager → Updates* / cảnh báo vulnerability trong VS, hoặc chuyển sang PackageReference.
- Thư viện JS (Bootstrap, CodeMirror, jQuery) để local trong `Scripts/`, hoặc dùng CDN có `integrity` + `crossorigin`.

**A09 – Logging & Monitoring**
- Log: đăng nhập thất bại, truy cập 404 do sai chủ sở hữu (lặp lại), thao tác Admin (ai, làm gì, lúc nào), lỗi judge. Không log mật khẩu, cookie, ticket, toàn bộ source code.

**A10 – SSRF / Unrestricted Resource Consumption**
- Không có tính năng nhận URL từ người dùng để server tự fetch. Nếu có (import đề) thì whitelist domain.
- Giới hạn: `SourceCode` ≤ 64KB (service + `maxRequestLength`), `pageSize` ≤ 100, nộp bài ≤ 5/phút/user, judge giới hạn đồng thời/timeout/RAM (skill `code-execution-sandbox`).
- Timer polling của UpdatePanel ≥ 2s và tự tắt khi có verdict.

**Secret**
- `Web.config` được commit **không** chứa secret: `<connectionStrings configSource="ConnectionStrings.config"/>`, `<appSettings file="AppSettings.secrets.config">`. Hai file thật nằm trong `.gitignore`, chỉ commit `*.example.config`.
- Mật khẩu tài khoản chấm bài (`Judge:RunnerPassword`) chỉ nằm trong `BRIK.JudgeWorker/AppSettings.secrets.config`, không có trong `Web.config` của web, không được log. Web không cần và không được biết mật khẩu này.
- `machineKey`: nếu cần cố định (web farm), đặt trong file tách riêng hoặc mã hóa section bằng `aspnet_regiis -pef`, không commit giá trị thật.

## B. Hiện thực

1. Đọc `Web.config`, `Global.asax.cs`, `Site.Master(.cs)` hiện tại để xác định cái gì đã có.
2. Lấy đoạn tương ứng từ `references/secure-setup.md` rồi **gộp** vào cấu hình hiện có (không ghi đè toàn bộ `Web.config`). Cập nhật cả `Web.Release.config` nếu cần transform.
3. Thêm package cần thiết (Markdig, HtmlSanitizer) qua NuGet trong VS để có bindingRedirect.
4. Tạo file bí mật local: `ConnectionStrings.config`, `AppSettings.secrets.config` (từ `*.example.config`). Kiểm tra `.gitignore` đã loại trừ chúng.
5. Viết test: service trả NotFound khi sai chủ sở hữu, Forbidden khi không phải Admin, rate limit; và checklist thủ công cho trang (truy cập `/Admin` khi là User, XSS trong bình luận, CSRF).
6. Chạy build, `dotnet test`, `security-scan.ps1`.
