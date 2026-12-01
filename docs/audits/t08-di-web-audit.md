# Audit bảo mật T08 (DI web) + sửa T07 (Problems/Detail.aspx)

Phạm vi: thay đổi chưa commit (App_Start, Security/HttpCurrentUser, Global.asax(.cs), Web.config, packages.config, Default.aspx.cs, Problems/Detail.aspx, problem-detail.css).
Scan tĩnh: Medium=10, Low=5 (không đổi so với trước; 8 Medium là raw SQL trong BRIK.Tests, đã xác minh dùng tham số/hằng; còn lại là customErrors/httpCookies/header = T10/T11). Không có phát hiện mới do scan. NuGet CVE: không kiểm được tự động (packages.config), đánh giá thủ công bên dưới.

## Kết luận: Critical 0 / High 0 / Medium 0 / Low 3 (mới) / Khuyến nghị 4

## Bề mặt tấn công
| Thành phần | Input người dùng | Ghi chú |
|---|---|---|
| Problems/Detail.aspx | hfCurrentSource, txtInitialSource, ddlLanguage (postback) | chưa có ?id=; chưa gọi service, chưa lưu DB |
| Default.aspx | không | chỉ đọc ICurrentUser.IsAuthenticated |
| ScopedWebObjectActivator | không trực tiếp | kiểu do ASP.NET yêu cầu (đường dẫn .aspx do IIS ánh xạ) |

## Xác minh các mục được yêu cầu
1. **Detail.aspx hiển thị lại code**: txtInitialSource/hfCurrentSource không được in ra markup bằng `<%= %>`; chỉ `<%: ActiveLanguage %>` (dòng 273), `<%: hfCurrentSource.ClientID %>` (274), `<%: RunResultText %>` (286) đều encode. Giá trị code được TextBox/HiddenField tự HTML-encode khi render và editor.js nạp bằng setValue (CodeMirror, không innerHTML). innerHTML chỉ có trong editor-demo.js với hằng SOLUTIONS (không dữ liệu người dùng). Không có `<%= %>`. ValidateRequest cấp trang đã bỏ, chỉ tắt ở 2 control: đúng phạm vi tối thiểu. Đạt.
2. **Rò rỉ scope/DbContext**: scope tạo ở BeginRequest, hủy ở EndRequest, lưu trong HttpContext.Items (theo request). ValidateScopes=true chặn resolve scoped từ root. Lưu ý Low-1.
3. **Thread-safety**: `_root` là static ServiceProvider (thread-safe); `_needsInjection` là ConcurrentDictionary; scope theo request. Đạt. `_root` gán 1 lần ở Application_Start, Shutdown set null (race vô hại).
4. **Activator tạo kiểu tùy ý**: serviceType do ASP.NET runtime cung cấp (từ directive .aspx đã biên dịch/handler map), không từ input người dùng; không có đường nào để client chọn tên kiểu. Fallback Activator.CreateInstance NonPublic là cách ASP.NET vẫn làm khi không có activator. Không khai thác được. Đạt (xem Khuyến nghị 1).
5. **Lộ connection string**: ConfigurationErrorsException chỉ nêu tên chuỗi kết nối và tên file mẫu, không in giá trị. Khi lỗi ở Application_Start, trang lỗi mặc định (customErrors chưa cấu hình, RemoteOnly: request từ xa chỉ thấy trang chung; local thấy chi tiết) = T10/T11, đã biết.
6. **Mặc định an toàn khi chưa đăng nhập**: IsAuthenticated null-safe; UserId null khi chưa auth, ép NumberStyles.None và id>0; IsAdmin = IsAuthenticated && IsInRole("Admin"). Đạt. Điều kiện: T21 phải đảm bảo claim NameIdentifier/role chỉ lấy từ ticket đã ký (đã có TODO).
7. **NuGet**: Microsoft.Extensions.DependencyInjection 8.0.1, Abstractions 8.0.2, Bcl.AsyncInterfaces 8.0.0, Tasks.Extensions 4.5.4, Unsafe 4.5.3: không biết CVE đã công bố ảnh hưởng. Nên xác nhận bằng NuGet Package Manager trước khi nộp (không kiểm online theo quy tắc). bindingRedirect đúng dạng 0.0.0.0-x → x, không mở rộng bề mặt.
8. **Encoding**: `<globalization ... utf-8>` vô hại, giảm mojibake; không ảnh hưởng bảo mật.

## Phát hiện (Low, mới do thay đổi này)
- **L-1 [Low] Scope có thể không được dispose khi request lỗi sớm** — App_Start/DependencyConfig.cs:46-54, Global.asax.cs. EndRequest vẫn chạy khi có exception chưa xử lý, nhưng Request bị Server.Transfer/Response.End hoặc async completion không đổi điều này. Nguy cơ thực tế: HttpContext.Current có thể null ở continuation sau await nếu không giữ SynchronizationContext của ASP.NET (CurrentProvider sẽ rơi về `_root`, và với ValidateScopes=true việc resolve scoped sẽ ném lỗi chứ không dùng nhầm scope). Kịch bản: page async dùng ConfigureAwait(false) rồi truy cập HttpCurrentUser -> HttpContext.Current null -> IsAuthenticated=false (fail-closed, an toàn nhưng gây hành vi sai). Đề xuất: HttpCurrentUser nhận HttpContext/principal lúc tạo scope thay vì đọc HttpContext.Current tĩnh khi dùng; hoặc ghi quy ước "không ConfigureAwait(false) trong code cần ICurrentUser".
- **L-2 [Low] Fail-open dùng root provider** — Scoped­WebObjectActivator.cs:56-60. Nếu không có scope (module chạy trước BeginRequest, hoặc request tĩnh), GetService dùng `_root` cho cả kiểu ctor-injection; singleton resolve được, scoped ném lỗi. Không rò dữ liệu nhưng có thể dựng page với dependency singleton chia sẻ. Đề xuất: ném lỗi rõ ràng khi cần injection mà không có scope.
- **L-3 [Low] Tài khoản người dùng tùy ý trong thông báo lỗi cấu hình** — thông báo chỉ lộ tên file mẫu; vô hại với remote nhưng hiển thị ở YSOD khi customErrors Off. Thuộc T10/T11, ghi nhận.

## Khuyến nghị
1. Bổ sung unit/integration test cho ScopedWebObjectActivator (dispose scope, không dùng chéo request).
2. Khi T21 làm xong: Application_PostAuthenticateRequest phải dựng principal từ ticket Forms Auth đã ký (không từ cookie/ header tự do); thêm test IsAdmin với role khác "Admin" (so khớp chuỗi phân biệt hoa/thường tùy provider).
3. Khi Detail.aspx nối vào service (T-submit): kiểm tra độ dài tối đa code ở Application (txtInitialSource/hfCurrentSource không có giới hạn; maxRequestLength mặc định 4MB, nên giới hạn ~64KB để chống DoS) và kiểm quyền ?id bằng ICurrentUser. Hiện chưa có kịch bản khai thác nên không tính lỗ hổng.
4. ValidateRequestMode="Disabled" nghĩa là giá trị code chứa `<script>` đi vào server: mọi chỗ sau này hiển thị code (Submissions/Detail, admin) phải dùng `<%#: %>`/Encode, không bao giờ `<%= %>` hay Label.Text.

## Đã biết, thuộc task khác (không tính)
Forms Auth (T21), Application_Error/trang lỗi (T10), customErrors, httpCookies httpOnly/requireSSL, header bảo mật, X-AspNet-Version (T11).

## Chưa kiểm tra
CVE NuGet thời gian thực (không gửi request internet); smoke test judge và sandbox: thay đổi này không chứa code judge, web không tham chiếu runner (DependencyConfig ghi chú và không đăng ký ICodeRunner), nên không chạy local-sandbox-smoke-test.
