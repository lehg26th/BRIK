# Review thiết kế — Render Markdown đề bài (chế độ A)

- Ngày: 2026-12-06
- Người review: oop-reviewer
- Phạm vi (chỉ các file vừa đổi):
  - `BRIK.Application/Abstractions/IMarkdownRenderer.cs` (mới)
  - `BRIK.Infrastructure/Text/MarkdigMarkdownRenderer.cs` (mới)
  - `BRIK.Infrastructure/Text/MarkdownRenderingServiceCollectionExtensions.cs` (mới)
  - `App_Start/DependencyConfig.cs`
  - `Problems/Detail.aspx.cs`, `Problems/Detail.aspx` (đọc kèm để hiểu ngữ cảnh `Literal Mode="PassThrough"`)
- Đọc tham khảo (không review): `BRIK.Tests/Infrastructure/Text/MarkdigMarkdownRendererTests.cs`, `BRIK.Infrastructure/BRIK.Infrastructure.csproj`, `BRIK.JudgeWorker/*.csproj`.

## 1. Kết quả check-architecture

```
powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-feature/scripts/check-architecture.ps1
WARN  [XSS] Problems\Default.aspx:120 unencoded data-binding <%# %> -> use <%#: %>
Architecture check PASSED (1 warning(s)).
```

- **PASSED**, 1 warning. Warning nằm ở `Problems/Default.aspx:120` (`<%# RenderTags(Item.Tags) %>`), **không thuộc** tính năng này (đã có từ trước).
- Kiểm tra thủ công ranh giới: chỉ 4 file tham chiếu `Markdig`/`Ganss.Xss`/`IMarkdownRenderer`: `DependencyConfig.cs`, `IMarkdownRenderer.cs` (chỉ khai báo interface, không `using` thư viện nào), 2 file trong `BRIK.Infrastructure/Text/`, và `Problems/Detail.aspx.cs` (chỉ dùng interface). **Domain và Application không tham chiếu Markdig, HtmlSanitizer hay System.Web.** `PackageReference` Markdig/HtmlSanitizer chỉ có trong `BRIK.Infrastructure.csproj`.

## 2. Trả lời các câu hỏi chính

| Câu hỏi | Kết luận ngắn |
|---|---|
| Interface ở `Application/Abstractions`, impl ở `Infrastructure` có đúng DIP? | **Đúng.** Đây là một "port" hạ tầng giống `IPasswordHasher`, `IClock`: module cấp cao (page/Application) phụ thuộc vào trừu tượng, chi tiết thư viện (Markdig, HtmlSanitizer, AngleSharp) bị nhốt trong Infrastructure. Đổi thư viện chỉ sửa 1 class. |
| Render + sanitize trong 1 class, có nên tách `IHtmlSanitizer`? | **Không nên tách lúc này (YAGNI).** Interface hứa một hợp đồng duy nhất: "Markdown vào → HTML an toàn ra". Sanitize là *bất biến bảo mật* của hợp đồng đó, không phải trách nhiệm thứ hai độc lập. Tách ra sẽ tạo nguy cơ có người gọi render mà quên sanitize. Chỉ tách khi xuất hiện nguồn HTML thứ hai cần sanitize mà không qua Markdown. |
| Render ở Application (DTO có `DescriptionHtml`) hay ở page? | **Giữ ở page là chấp nhận được** (Markdown → HTML là định dạng hiển thị). Có một phương án thay thế đáng cân nhắc, xem mục [Thấp-2]. |
| Code-behind còn mỏng? | Phần thay đổi rất mỏng (1 dòng, `Detail.aspx.cs:157`). Có 1 đoạn code chết do việc gộp constructor (mục [Thấp-1]). |
| Lifetime singleton? | **Đúng.** Không có dependency scoped (không bị captive dependency), pipeline Markdig bất biến sau `Build()`, cấu hình sanitizer chỉ đặt trong constructor, handler `PostProcessNode` là `static` không trạng thái. `ValidateOnBuild = true` (`DependencyConfig.cs:43`) bảo đảm lỗi đăng ký lộ ra ngay khi khởi động. |
| Ranh giới layer | **Đạt** (xem mục 1). |

## 3. Phát hiện (Cao → Thấp)

Không có phát hiện mức **Cao**. Không có phát hiện mức **Trung bình** về OOP/SOLID.

### [Thấp-1] Bất biến "PassThrough chỉ nhận HTML đã sanitize" chỉ được giữ bằng comment
- Bằng chứng: `Problems/Detail.aspx:44-48` (`<asp:Literal ID="litDescription" ... Mode="PassThrough" />`), `Problems/Detail.aspx.cs:156-157`.
- Nguyên tắc: bảo mật theo thiết kế (secure by default); ưu tiên số 1 của dự án.
- Hậu quả: hôm nay code đúng. Nhưng nếu sau này có người gán `litDescription.Text = problem.Description` (ví dụ khi sửa nhanh), trang sẽ thành XSS lưu trữ mà compiler, test và `check-architecture.ps1` đều không phát hiện (script hiện chỉ bắt `<%= %>` và `<%# %>`, không bắt `Mode="PassThrough"`).
- Đề xuất (chọn 1, đơn giản nhất trước):
  1. (đề xuất) Thêm một luật vào `check-architecture.ps1`/`security-scan.ps1`: mọi `Mode="PassThrough"` phải nằm trong danh sách cho phép (hiện chỉ `Problems/Detail.aspx`). Việc này thuộc vùng ghi của `feature-developer`/`security-auditor`, không phải reviewer.
  2. (đề xuất, chỉ khi Markdown được dùng ở ≥ 2 trang, ví dụ bình luận) Gói thành User Control `MarkdownView.ascx` nhận `Markdown` và tự gọi `IMarkdownRenderer`; như vậy literal `PassThrough` chỉ tồn tại ở 1 chỗ trong toàn repo.
- Không đề xuất kiểu `SafeHtml` value object: đúng về lý thuyết nhưng quá tay cho 1 điểm sử dụng (YAGNI).

### [Thấp-2] Vị trí render: page vs Application
- Bằng chứng: `Problems/Detail.aspx.cs:157`; DTO `BRIK.Application/Problems/ProblemDetailDto.cs:14` vẫn chỉ có `Description` (Markdown thô).
- Phân tích hai phương án:

| | A. Render ở page (hiện tại) | B. `ProblemWorkspaceQueries` trả thêm `DescriptionHtml` (đề xuất) |
|---|---|---|
| Ưu | Đơn giản; DTO giữ dữ liệu thuần; Application không biết tới "HTML" | Page không thể "quên" sanitize; logic test được bằng unit test Application với renderer giả |
| Nhược | Bất biến bảo mật nằm ở UI (mục Thấp-1) | DTO mang chuỗi HTML (một quyết định hiển thị) vào Application; thêm 1 dependency cho query service |

- Khuyến nghị: **giữ phương án A**. Lý do: chỉ có 1 trang hiển thị, renderer đã được unit test riêng (`MarkdigMarkdownRendererTests.cs`, gồm test payload XSS và test gọi song song), và trước hội đồng dễ giải thích "page gọi một port hiển thị qua interface". Chuyển sang B khi có ≥ 2 nơi hiển thị cùng một Markdown.

### [Thấp-3] Code chết sau khi gộp constructor
- Bằng chứng: `Problems/Detail.aspx.cs:90-94` (`if (_submissionService == null) { ... "Chức năng nộp bài chưa được khởi tạo." }`), trong khi constructor DI `Detail.aspx.cs:39` đã ném `ArgumentNullException` nếu `submissionService` null.
- Hậu quả: nhánh này không bao giờ chạy qua constructor DI; nó chỉ còn ý nghĩa với `protected Detail()` (chỉ dùng cho Designer). Người đọc dễ hiểu nhầm rằng service là tùy chọn. Nhỏ nhưng giảng viên có thể hỏi.
- Đề xuất: xóa nhánh `if` này (giữ nguyên hành vi thật).

### [Thấp-4] Thuộc tính `align` trong allowlist có thể không có tác dụng
- Bằng chứng: `BRIK.Infrastructure/Text/MarkdigMarkdownRenderer.cs:67`.
- Phân tích: theo hiểu biết của reviewer, `UsePipeTables()` của Markdig sinh căn lề cột dưới dạng `style="text-align: ..."` chứ không phải `align="..."`. Vì `style` bị loại (đúng về bảo mật), căn lề cột (`|:--:|`) sẽ mất âm thầm, và mục `align` trong allowlist trở thành cấu hình chết.
- Đề xuất: kiểm chứng bằng 1 test nhỏ (`| a |\n|:-:|\n| b |`). Nếu đúng như trên: hoặc xóa `align` khỏi allowlist cho gọn, hoặc chấp nhận và ghi chú "không hỗ trợ căn lề cột". **Không** mở `style`/`text-align` chỉ vì căn lề.

### [Thấp-5] JudgeWorker nhận phụ thuộc bắc cầu không dùng tới
- Bằng chứng: `BRIK.JudgeWorker/*.csproj:21` tham chiếu `BRIK.Infrastructure`; `BRIK.Infrastructure.csproj` nay có `Markdig`, `HtmlSanitizer` (kéo theo `AngleSharp`, `AngleSharp.Css`).
- Hậu quả: thư mục output của JudgeWorker chứa thêm vài DLL không dùng. Không ảnh hưởng chạy (JudgeWorker không gọi `AddMarkdownRendering`, đúng như comment `MarkdownRenderingServiceCollectionExtensions.cs:7`).
- Đề xuất: **chấp nhận** (KISS). Tách project `BRIK.Infrastructure.Web` chỉ cho renderer là quá tay với đồ án.

### Ngoài phạm vi OOP (ghi lại để agent chính kiểm chứng)
- `Web.config` nâng binding redirect `System.Runtime.CompilerServices.Unsafe` 4.0.4.1 → 6.0.3.0 và thêm `System.Collections.Immutable` 10.0.0.11. Cần build MSBuild + chạy trang thật để xác nhận không có lỗi nạp assembly; reviewer không chạy build.
- `CreatePendingSubmissionAsync` (`Detail.aspx.cs:86-128`, ~42 dòng) vượt ngưỡng 20 dòng của handler, nhưng đã có từ trước, không thuộc thay đổi này.

## 4. Điểm thiết kế tốt (điểm cộng)

1. **DIP/port đúng chuẩn và nhất quán với dự án**: `IMarkdownRenderer` đặt cạnh `IPasswordHasher`, `IClock` trong `Application/Abstractions`; impl `public sealed` trong `Infrastructure/Text`; đăng ký qua extension method riêng giống `AddProblemQueries`/`AddProblemReadStore` (`DependencyConfig.cs:37-39`). Page chỉ biết interface (`Detail.aspx.cs:25,36`).
2. **Phòng thủ nhiều lớp được thiết kế có chủ đích** (`MarkdigMarkdownRenderer.cs:40-86`): Markdig `DisableHtml()` thoát HTML thô, rồi HtmlSanitizer với allowlist tối thiểu (xóa sạch tag/attribute/scheme mặc định rồi chỉ thêm lại cái cần), chỉ `http/https`, không `img/style/class/data-*`, ép `rel="noopener noreferrer nofollow"` bằng `PostProcessNode` (ghi đè cả `rel` giả mạo). Interface nêu rõ hợp đồng bảo mật trong XML doc (`IMarkdownRenderer.cs:3-7`), không chỉ là chi tiết của impl.
3. **Lifetime và thread-safety được lập luận rõ**: singleton có remarks giải thích vì sao an toàn (`MarkdigMarkdownRenderer.cs:16-21`), handler là `static`, cấu hình không lộ ra ngoài; có test `Render_ParallelCalls_AreDeterministic` và test đăng ký DI chứng minh.
4. **Gộp constructor**: từ 2 constructor public (dễ làm activator chọn sai overload, để `_submissionService` null) xuống 1 constructor DI với guard clause đầy đủ (`Detail.aspx.cs:33-44`). 3 dependency, dưới ngưỡng SRP (> 5).
5. **Đơn giản đúng mức (YAGNI)**: 1 interface, 1 method, không tách sanitizer, không cache, không factory. Dễ trình bày trước hội đồng.

## 5. Sơ đồ lớp (chỉ class đang tồn tại)

```mermaid
classDiagram
    direction LR
    namespace Application {
        class IMarkdownRenderer {
            <<interface>>
            +RenderToSafeHtml(markdown string) string
        }
    }
    namespace Infrastructure {
        class MarkdigMarkdownRenderer {
            <<sealed>>
            -MarkdownPipeline _pipeline
            -HtmlSanitizer _sanitizer
            +RenderToSafeHtml(markdown string) string
            -CreateSanitizer()$ HtmlSanitizer
            -AddSafeLinkRel(sender, e)$
        }
        class MarkdownRenderingServiceCollectionExtensions {
            <<static>>
            +AddMarkdownRendering(services) IServiceCollection
        }
    }
    namespace Web {
        class Detail {
            -IProblemWorkspaceQueries _workspace
            -ISubmissionService _submissionService
            -IMarkdownRenderer _markdownRenderer
            -Bind(workspace ProblemWorkspaceDto)
        }
        class DependencyConfig {
            <<static>>
            +Register()
        }
    }
    MarkdigMarkdownRenderer ..|> IMarkdownRenderer
    Detail --> IMarkdownRenderer : uses
    MarkdownRenderingServiceCollectionExtensions ..> MarkdigMarkdownRenderer : registers singleton
    DependencyConfig ..> MarkdownRenderingServiceCollectionExtensions : calls
```

## 6. Kết luận

Thiết kế đạt yêu cầu, không có vấn đề Cao/Trung bình. Khuyến nghị: sửa nhanh [Thấp-3] (xóa code chết), kiểm chứng [Thấp-4] bằng 1 test, và cân nhắc thêm luật quét `Mode="PassThrough"` cho [Thấp-1]. Các mục còn lại nên giữ nguyên theo KISS/YAGNI.
