# Audit bảo mật: render Markdown đề bài

Phạm vi: `IMarkdownRenderer`, `MarkdigMarkdownRenderer`, `Problems/Detail.aspx(.cs)`, package/binding redirect. Review tĩnh, không chạy mạng (không tra advisory online).

## Kết quả: 0 Critical, 0 High, 1 Medium, 4 Low

### M-1 [Medium] Description không giới hạn độ dài, render đồng bộ trên mỗi request (DoS)
- `BRIK.Domain/Entities/Problem.cs:243` dùng `Guard.RequiredVerbatim(description, "Description")` (overload không có maxLength); `ProblemConfiguration.cs:21` là `IsMaxLength()` (nvarchar(max)). Giới hạn thực tế duy nhất là `maxRequestLength="1024"` (1 MB) ở `Web.config:18`.
- Kịch bản: Admin (hoặc tài khoản admin bị chiếm) lưu 1 MB Markdown lồng sâu (`> > > ...`, `*_*_...`, nhiều bảng). Mọi người dùng mở `/Problems/Detail.aspx?slug=...` đều kích hoạt Markdig + parse AngleSharp trên 1 MB, tốn CPU/RAM trên thread request. Không có cache.
- Đề xuất: thêm `MaxDescriptionLength` (ví dụ 20 000 ký tự) ở Domain + Application + `MaxLength` trên textbox; cân nhắc cache HTML đã render theo `(ProblemId, RowVersion)`.
- Mức Medium (không phải High) vì chỉ Admin ghi được Description.

### L-1 [Low] Link tương đối và protocol-relative được giữ
- `MarkdigMarkdownRenderer.cs:66-74`: chỉ lọc scheme; `[x](//evil.com)` hoặc `[x](/Admin/...)` vẫn sống (không có scheme nên không bị chặn). Kịch bản: Admin cố ý/bị lừa dán link `//evil.com/login` trông như link nội bộ. Rel `noopener noreferrer nofollow` được thêm nên không có tabnabbing.
- Đề xuất: trong `PostProcessNode`, xóa `href` không bắt đầu bằng `http://`/`https://` (hoặc cho phép `/` nhưng cấm `//`).

### L-2 [Low] CSP vẫn cho `script-src 'unsafe-inline' 'unsafe-eval'` (có sẵn, không do thay đổi này)
- `Web.config:77`. Output sanitizer không có script/style/on*/img nên thay đổi này không bị CSP ảnh hưởng và cũng không dựa vào CSP. Nhưng CSP hiện không hoạt động như lớp bảo vệ thứ hai nếu sanitizer lỗi. Đề xuất ghi vào hạn chế; về lâu dài bỏ `unsafe-inline` khi Site.Master hết inline script.

### L-3 [Low] Gói chưa thể xác nhận advisory
- Sandbox không gọi internet; `security-scan.ps1` nói rõ không kiểm được `packages.config`. Theo kiến thức của tôi không có CVE đã biết cho Markdig 1.6.0, HtmlSanitizer 9.2.1039, AngleSharp 1.7.2 (các advisory AngleSharp cũ thuộc nhánh < 0.17), AngleSharp.Css 1.0.2, System.Text.Encoding.CodePages 8.0.0 và các gói System.* kể trên, nhưng cần xác nhận. Hành động: chạy `dotnet list BRIK.Infrastructure/BRIK.Infrastructure.csproj package --vulnerable --include-transitive` (SDK-style nên kiểm được) và xem NuGet Package Manager cho `BRIK.csproj`.

### L-4 [Low] Thread-safety singleton dựa vào tài liệu thư viện
- `MarkdownRenderingServiceCollectionExtensions.cs:15`: `HtmlSanitizer` dùng chung giữa request đồng thời. `Sanitize` được coi là an toàn khi không đổi cấu hình sau khi dựng, nhưng nên có 1 test đồng thời (Parallel.For vài trăm lần, so output) để chắc chắn. Nếu fail, chuyển sang scoped/pool.

## Đã kiểm, không có lỗ hổng

1. XSS / PassThrough
   - `litDescription` chỉ được gán tại `Problems/Detail.aspx.cs:157` bằng `RenderToSafeHtml(problem.Description)`; grep không có chỗ nào khác gán (designer chỉ khai báo field). ViewState: Literal không lưu `Text` đáng kể và code gán lại mỗi request; `EnableViewStateMac` vẫn bật nên không giả mạo được. Rủi ro còn lại là bảo trì: ai đó gán thêm chuỗi thô, đã có comment cảnh báo ở `.aspx:44-47`.
   - Đường bypass: raw HTML bị `DisableHtml()` escape; `<` trong code span được Markdig encode thành `&lt;`, sanitizer parse lại thành text nên không mutation (không có `noscript/svg/math/style/template` trong allowlist). Scheme `javascript:`/`data:`/`vbscript:` (kể cả entity-encoded `&#106;avascript:` hoặc có tab/newline) bị loại bởi `AllowedSchemes` sau khi AngleSharp decode. Autolink (`UseAutoLinks`) chỉ sinh `http(s)://`/`www.`. Reference-style link đi chung đường href nên bị lọc như nhau. `AllowedAttributes` chỉ `href`, `align`; `rel` thêm sau sanitize (`:97`). `KeepChildNodes=true` chỉ giữ text node con, không giữ tag không cho phép.
   - Lưu ý tính năng: Markdig mới xuất `style="text-align:..."` cho bảng; sanitizer bỏ style nên căn cột mất (chỉ thẩm mỹ).
   - Các nơi khác dùng Description: `Admin/ProblemEdit.aspx.cs:189` gán vào `TextBox.Text` (được encode); read store/DTO không đưa vào list, meta tag hay JSON. Không thấy chỗ nào khác ra HTML.
2. CSP: xem L-2. Không inline script/style/img/data URL nào được thêm. Link http(s) ra ngoài không bị `default-src` chặn (điều hướng không bị CSP hạn chế).
3. Binding redirect: DLL thực tế trong `packages/` khớp: Unsafe 6.1.2 có assembly version 6.0.3.0 (redirect `0.0.0.0-6.0.3.0 -> 6.0.3.0` đúng, `BRIK.csproj:115` tham chiếu đúng version/HintPath), System.Memory/Buffers 4.0.5.0, Vectors 4.1.6.0, Immutable 10.0.0.11, CodePages 8.0.0.0, đều khớp `Web.config:107-141`. Gói Unsafe 4.5.3 cũ vẫn còn trong thư mục `packages` nhưng không được tham chiếu (vô hại). Rủi ro runtime còn lại: chỉ xác nhận được bằng chạy thật (tránh `FileLoadException` ở các assembly khác như EF6, Newtonsoft nếu chúng yêu cầu Unsafe cũ; redirect bao phủ từ 0.0.0.0 nên ổn).
4. Hạn chế đầu vào: xem M-1.

## Kết quả security-scan.ps1
`Low=7, High=11, Medium=11`. Không có phát hiện nào thuộc thay đổi này ngoài 2 dòng Low "Literal PassThrough" ở `Problems/Detail.aspx:44,48` (đã xác minh an toàn như trên; `Problems/Default.aspx:154 litPagerButtons` ngoài phạm vi, nên xác minh riêng). Các High là dương tính giả do rule khớp từ "password" (DTO, `RunnerCredentials`, test), ngoại trừ:
- `BRIK.JudgeWorker/AppSettings.secrets.config:5` chứa secret thật `Judge:RunnerPassword` (không in giá trị). File này đã gitignore (`.gitignore:490`) và không nằm trong `git ls-files`, nên không phải lỗi commit; chỉ cần đảm bảo không bị đóng gói/chia sẻ.
- Medium khác (`ErrorPages.cs:145 Response.Write`, `Problems/Default.aspx.cs:107`) ngoài phạm vi, chưa xác minh.

## Chưa kiểm tra được
- Advisory online cho gói (không có mạng), build thật và chạy `MarkdigMarkdownRendererTests` (tôi không chạy test), hành vi runtime của redirect.
