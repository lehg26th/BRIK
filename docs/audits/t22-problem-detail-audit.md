# Audit bảo mật T22 - Problems/Detail.aspx + Controls/CodeEditor.ascx

Nhánh `feature/t22-problem-detail`. Phương pháp: đọc code thủ công + `security-scan.ps1 -SkipPackages`. Không chạy web, không đụng DB, không sửa code.

## Kết luận

Không có Critical/High/Medium khai thác được. 0 Critical, 0 High, 0 Medium, 3 Low, 3 khuyến nghị.

## Kết quả security-scan (`-SkipPackages`)

High=7, Medium=10, Low=1. Không dòng nào thuộc file T22. Đã xác minh:
- 7 "High Hard-coded password": false positive (regex khớp tên biến `Password`/`psi.Password = _credentials.Password` ở AccountInputPatterns, ProcessRunner, RunnerCredentials, test). Không có secret thật.
- Medium Raw SQL: toàn bộ ở `BRIK.Tests` (có tham số `@p0` hoặc câu tĩnh).
- Medium `Common\ErrorPages.cs:145` Response.Write và `Problems\Default.aspx.cs:98`: ngoài phạm vi T22, đã có từ trước.
- Low `Problems\Default.aspx:154` Literal PassThrough: ngoài phạm vi T22.
- Chưa chạy được kiểm tra package NuGet (dùng `-SkipPackages`).

## Bảng bề mặt tấn công T22

| Đầu vào | Nơi dùng | Kiểm soát | Kết quả |
|---|---|---|---|
| `?slug=` | Detail.aspx.cs:38 -> `Slug.TryCreate` -> ProblemReadStore:64 (LINQ tham số hóa) | Value object + EF | OK. Slug lạ/Draft/Archived -> `Error.NotFound` -> `HttpException(404)` (Detail.aspx.cs:41), thông báo cố định |
| `Request.RawUrl` | Detail.aspx.cs:74 | UrlEncode + `FormsAuthHelper.SafeReturnUrl` ở Login | OK (xem L-02) |
| `hfSource` (POST) | CodeEditor.ascx:33, .cs:134 | Chỉ phản chiếu qua `<%: %>`; HiddenField mã hóa attribute | OK |
| `ddlLanguage` (POST) | CodeEditor.ascx.cs:62 | EventValidation + `Enum.IsDefined` | OK |
| Postback event / CommandArgument | Không có (nút Chạy thử/Nộp bài là `disabled`, không handler) | n/a | Chưa có bề mặt, kiểm lại ở T25 |

## Kiểm tra từng điểm yêu cầu

**XSS (F-13 AC3).** Payload `<script>alert(1)</script>` và `[x](javascript:alert(1))` đều không thực thi vì không có đường ra nào không mã hóa:
- Title, breadcrumb, mô tả, giới hạn: `Literal Mode="Encode"` (Detail.aspx:19, 28, 39, 45). Markdown chưa render nên `javascript:` chỉ là text thuần.
- Tag và test mẫu: `<%#: Item %>`, `<%#: Item.Input %>`, `<%#: Item.ExpectedOutput %>` (Detail.aspx:34, 53, 55).
- `Page.Title`: `HtmlTitle` của `<head runat="server">` (Site.Master:8) ghi text thô, nên `HtmlEncode` ở Detail.aspx.cs:52 là đúng và không bị mã hóa hai lần. Site.Master không có `<title>` thủ công nên không double-encode. Title `</title><script>` bị vô hiệu.
- `data-templates`: `JavaScriptSerializer` escape `<`, `>`, `'` thành `<...`, rồi `<%: %>` mã hóa `"` (CodeEditor.ascx:27, .cs:102). Không thoát được attribute. editor.js đọc bằng `JSON.parse`.
- Textarea: `<%: EditorCode %>` mã hóa, nên `</textarea><script>` không thoát được (CodeEditor.ascx:29-30).
- `data-language`/`data-readonly`/`data-target`: lấy từ enum/hằng/ClientID, không từ input người dùng.
- Notice: `<%: MissingStarterCodeMessage %>`, giá trị hằng.
- editor.js: không dùng `innerHTML`/`insertAdjacentHTML`/`eval`/`document.write` (đã grep). Chỉ dùng `cm.setValue`, `textContent`, `hidden`.
- `litLimits` chỉ chứa số từ DTO.

**NF-26/F-20 test ẩn.** ProblemReadStore.cs:82-90 lọc `!t.IsHidden` ngay trong truy vấn, DTO chỉ có `SampleTestDto` (Order/Input/ExpectedOutput). Rất khó lộ. Không có ViewState chứa dữ liệu bài: `rptTags`/`rptSamples`/`hfSource` đều `EnableViewState="false"`. `ProblemWorkspaceDto.Detail` không đi vào ViewState.

**HiddenField `ValidateRequestMode="Disabled"`.** Chỉ tắt ở control này, không tắt cấp trang (không vi phạm quy tắc "không tắt ValidateRequest"). Giá trị POST được phản chiếu lại ở hai chỗ, cả hai đều mã hóa (textarea qua `<%: %>`, HiddenField.value qua mã hóa attribute của HiddenField). Không XSS phản chiếu. Lưu ý: `requestValidationMode="4.5"` (Web.config:16) cho phép `ValidateRequestMode` theo control. Đã xác nhận.

**Draft/Archived.** `ProblemQueries.GetBySlugAsync` truyền `_currentUser.IsAdmin`; non-Admin chỉ thấy `Published`. `longest-valid-parentheses` (Draft) với user thường/khách -> 404. Admin vẫn xem được và phần Nộp bài (T25) cần dùng `CanSubmit` (xem L-01).

**ReturnUrl.** `Request.RawUrl` luôn bắt đầu bằng `/Problems/Detail.aspx`, UrlEncode, và `Login.aspx.cs:26`/`LoginForm.ascx.cs:123` đều qua `SafeReturnUrl` (chặn `//`, `/\`, host tuyệt đối). Không có open redirect trong luồng T22. Link `data-auth-modal="login"` do site.js xử lý bằng delegation, không inline handler.

**CSP / inline script.** T22 không thêm inline `<script>`, `onclick`, `style=` JS nào; mọi cấu hình đi qua `data-*`. Script tải từ file (`Detail.aspx:98-101`).

## Phát hiện

### L-01 [Low] `phSubmit` dùng `IsAuthenticated` thay vì `CanSubmit` - Detail.aspx.cs:72
`ProblemWorkspaceDto.CanSubmit` (GĐ-09: chỉ Published) đã tính nhưng code-behind bỏ qua. Hiện nút bị `disabled` nên chưa khai thác được. Kịch bản: khi T25 bật nút, Admin mở bài Draft (`?slug=longest-valid-parentheses`) vẫn thấy nút Nộp bài; nếu `SubmissionService` quên kiểm tra trạng thái thì nộp được vào bài Draft. Đề xuất: `phSubmit.Visible = workspace.CanSubmit` và bảo đảm `SubmissionService` kiểm tra lại `Status == Published` phía server.

### L-02 [Low] `SafeReturnUrl` chưa chặn tab/ký tự điều khiển - Security\FormsAuthHelper.cs:115 (đã có từ trước, không thuộc T22)
`/<TAB>/evil.com` bắt đầu bằng `/` nhưng không bắt đầu bằng `//`; trình duyệt bỏ tab/CR/LF khi phân tích URL, nên có thể thành `//evil.com`. Kịch bản: `Login.aspx?ReturnUrl=%2F%09%2Fevil.com` -> redirect sau đăng nhập tới evil.com (tùy cách Response.Redirect/Header xử lý). Đề xuất: từ chối chuỗi có ký tự `< 0x20`, dùng thêm `Uri.TryCreate(..., UriKind.Relative)` hoặc kiểm tra `char.IsControl`. T22 không thể bị khai thác vì RawUrl do server sinh, nhưng phía Login nhận ReturnUrl tùy ý.

### L-03 [Low] CSP cho phép `'unsafe-inline'` và `'unsafe-eval'` trong `script-src` - Web.config:50 (đã có từ trước)
Khiến CSP không còn là lớp phòng thủ thứ hai nếu có lỗi XSS. Trang T22 không cần inline script (không có), và `eval` không dùng. Kiểm tra xem site.js/lucide/CodeMirror có cần `unsafe-eval` thật không; nếu không, bỏ cả hai (dùng nonce nếu cần inline).

## Khuyến nghị (không có kịch bản khai thác)

1. Trang gửi mã nguồn hai lần (textarea không có `name` nên không bị POST, đúng; chỉ `hfSource` được gửi). Giữ `maxRequestLength=1024` KB (Web.config:16) và kiểm tra độ dài ở service T25 (GĐ-29), tránh dùng lượng ViewState/CPU lớn.
2. `HttpRequestValidationException` khi `?slug=<script>` (bị validation chặn lúc đọc `Request.QueryString`) sẽ ra 400/lỗi chung thay vì 404; đảm bảo `Application_Error` xử lý và không lộ stack trace. Chưa chạy web để xác nhận trang lỗi.
3. Khi render Markdown (về sau), bắt buộc dùng Markdig + HtmlSanitizer và chặn scheme `javascript:`/`data:`; test lại F-13 AC3 bằng payload `[x](javascript:alert(1))`. Hiện an toàn vì chỉ hiển thị text mã hóa.

## Chưa kiểm tra được

- Chưa chạy ứng dụng: chưa xác nhận bằng HTML thực tế (view-source) và trang lỗi cho `slug` có `<`.
- Chưa kiểm package NuGet (`-SkipPackages`).
- Không áp dụng smoke test judge cho T22 (không có code judge trong phạm vi).
- Nút Chạy thử/Nộp bài chưa có handler (T25): CSRF/IDOR/ViewStateUserKey cho postback nộp bài chưa thể audit.
