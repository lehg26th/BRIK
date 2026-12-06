# Review OOP & Kiến trúc: F-18 Vòng đời bài toán (`PublishAsync` & `ArchiveAsync`) (Chế độ A)

- **Ngày:** 2026-12-06
- **Người review:** oop-reviewer (Giảng viên & Kiến trúc sư phần mềm)
- **Phạm vi review trực tiếp (các file thay đổi của F-18):**
  - Application: `BRIK.Application/Admin/IAdminProblemService.cs`, `BRIK.Application/Admin/AdminProblemService.cs`
  - Web UI & Assets: `Admin/Problems.aspx`, `Admin/Problems.aspx.cs`, `Content/css/admin.css`
- **Đọc thêm để đối chiếu ngữ cảnh (không sửa/không chấm ngoài phạm vi):** `BRIK.Domain/Entities/Problem.cs`, `BRIK.Domain/Interfaces/IProblemRepository.cs`, `BRIK.Application/Admin/{AdminProblemErrorCodes,AdminProblemListItemDto,AdminProblemQueries}.cs`, `BRIK.Application/Common/{AdminAuthorization,DomainErrorMessages,Error,Result}.cs`, `BRIK.Infrastructure/Persistence/Repositories/ProblemRepository.cs`, `BRIK.Infrastructure/Persistence/Configurations/ProblemConfiguration.cs`, `BRIK.Infrastructure/Persistence/ReadStores/EfAdminProblemReadStore.cs`, `Admin/{Admin.Master,Admin.Master.cs,Problems.aspx.designer.cs,Users.aspx,Users.aspx.cs,Tags.aspx,Tags.aspx.cs}`, `Controls/FlashMessage.ascx.cs`, `Common/Flash.cs`, `Scripts/admin.js`, `Content/css/tokens.css`, `BRIK.Tests/Application/Admin/AdminProblemServiceTests.cs`, `docs/specs/SRS.md`, `docs/reviews/oop-review-admin-users-tags.md`.

---

## 1. Kết quả `check-architecture.ps1`

```text
WARN  [XSS] Problems\Default.aspx:120 unencoded data-binding <%# %> -> use <%#: %>
Architecture check PASSED (1 warning(s)).
```

- **Trạng thái:** **PASSED** (`0` violation, `1` warning).
- Warning duy nhất nằm ở `Problems\Default.aspx:120` (ngoài phạm vi thay đổi của F-18).
- Toàn bộ 5 file trong phạm vi F-18 đạt **0 violation và 0 warning**: không có `using System.Data.Entity` hay `AppDbContext` trong code-behind, không có `<%= %>` hay `<%# %>` thiếu encode, không có `static` mutable field trong Page.

---

## 2. Bảng kiểm tra Web Forms, OOP & Ràng buộc kỹ thuật

| Tiêu chí | Kết quả | Bằng chứng & Nhận xét |
|---|---|---|
| Code-behind mỏng, không rò EF/nghiệp vụ | **Đạt** | `Admin/Problems.aspx.cs:1-40` chỉ inject `IAdminProblemQueries` và `IAdminProblemService` qua constructor; không tham chiếu `System.Data.Entity`, `AppDbContext` hay `BRIK.Infrastructure`. Logic kiểm tra quyền Admin, điều kiện BR-17 và lưu DB nằm hoàn toàn trong `AdminProblemService` và `Problem`. Chỉ có lưu ý nhỏ về ngưỡng hiển thị dialog xác nhận ở `:151` (xem **L-2**). |
| Bind entity trực tiếp lên UI | **Đạt (Không)** | `Admin/Problems.aspx:71` giữ `ItemType="BRIK.Application.Admin.AdminProblemListItemDto"`. `EfAdminProblemReadStore.GetProblemsAsync` (`:28-40`) chỉ project cột cần thiết và tổng đếm `SampleTestCount`/`HiddenTestCount`, không lộ entity hay nội dung test ẩn (F-20). |
| `static` mutable field / `Session` làm biến toàn cục | **Đạt (Không)** | `Admin/Problems.aspx.cs:23-24` chỉ khai báo `protected const string` (`CommandPublishProblem`, `CommandArchiveProblem`); các helper `static` (`:100-179`) đều thuần túy (stateless). Không dùng `Session` để giữ state nghiệp vụ (chỉ dùng `Flash.Set` ở `:265` theo cơ chế PRG chung của toàn app). |
| Xử lý postback `ItemCommand`, PRG & `NotFound`/`Forbidden` | **Đạt** | Bỏ `EnableViewState="false"` trên `rptProblems` (`Admin/Problems.aspx:68-73`) giúp `OnItemCommand` bắn đúng sự kiện sau postback. `RptProblems_ItemCommand` (`:82-98`) kiểm tra `CommandArgument` là `int > 0`, gọi `ExecuteStatusTransitionAsync` qua `PageAsyncTask`. Thành công dùng PRG (`Flash.Set` + `Response.Redirect(..., false)` + `CompleteRequest()`, `:265-267`); `Forbidden` ném `HttpException(404)` (`:255-258`); lỗi nghiệp vụ/`NotFound` hiện banner `litError` (`Mode="Encode"`) và nạp lại bảng (`:260-261`). Ghi nhận thêm sự khác biệt nhỏ với `SRS.md:1180` ở **L-3**. |
| `TransitionStatusAsync` DRY & dùng đúng Domain | **Đạt** | `PublishAsync` (`:168-171`) và `ArchiveAsync` (`:173-176`) tái sử dụng trọn vẹn luồng xử lý chung qua `TransitionStatusAsync(int, Action<Problem>, string, CancellationToken)` (`:178-217`), gọi đúng `Problem.Publish()` / `Problem.Archive()` (`BRIK.Domain/Entities/Problem.cs:127-143`) trên aggregate nạp đầy đủ `TestCaseSet` từ `IProblemRepository.GetForUpdateAsync` (`ProblemRepository.cs:27-30,66-71`). Lưu ý nhỏ về cách tạo `NotFound` xem **L-1**. |
| `Trace.TraceInformation` sạch | **Đạt** | `AdminProblemService.cs:211-215` chỉ ghi trace **sau** `_unitOfWork.SaveChangesAsync` thành công; chỉ log `actorUserId` (`int`, lấy qua `GetActorUserId()` ở `:219-222`), `action` là hằng chuỗi nội bộ (`"PublishProblem"`/`"ArchiveProblem"`), và `problemId` (`int`). Không log dữ liệu nhạy cảm hay chuỗi người dùng nhập. |
| C# 7.3 compliance | **Đạt** | Không dùng cú pháp C# 8+ (`record`, `init`, `using var`, switch expression, `[]`, target-typed `new()`, nullable reference types). Toàn bộ dùng `ArgumentNullException("...")`, `out int problemId`, `switch` truyền thống, `Action<Problem>`, `ConfigureAwait(false)`. |
| CSS `.adm-btn-chip--publish` (Light & Dark) | **Đạt** | `Content/css/admin.css:816-827` dùng biến ngữ nghĩa `--adm-emerald-fg`, `--adm-emerald-soft`, `--adm-emerald-soft-hover`, `--adm-emerald-fg-strong`, đã định nghĩa đầy đủ cho cả Light (`admin.css:35-40`, `tokens.css:39-40`) và Dark (`admin.css:90-95`, `tokens.css:117-118`), specificity khớp `.adm-btn-chip--danger` (`:829-840`) và tôn trọng trạng thái disabled. |
| Bảo mật hiển thị & phân quyền 3 lớp | **Đạt** | Mọi binding trong `Admin/Problems.aspx:91-151` dùng `<%#: %>`, `litError` dùng `Mode="Encode"` (`:26`), `data-adm-confirm` được HTML-attribute-encode bởi Web Forms và đọc bằng `getAttribute` sang `window.confirm` (`Scripts/admin.js:536-537`). Phân quyền có 3 lớp: `Web.config` → `Admin.Master.cs:37-40` → `AdminAuthorization.RequireAdmin` (`AdminProblemService.cs:184`). |

---

## 3. Điểm thiết kế tốt (Điểm cộng)

1. **`TransitionStatusAsync` áp dụng DRY đúng mức theo YAGNI/KISS (`BRIK.Application/Admin/AdminProblemService.cs:168-217`):**
   - Thay vì nhân bản quy trình kiểm tra quyền Admin → kiểm tra `id <= 0` → `GetForUpdateAsync` → bắt `DomainException` → `SaveChangesAsync` → `Trace.TraceInformation` ở hai hàm `PublishAsync` và `ArchiveAsync`, service tách một helper private `TransitionStatusAsync` nhận `Action<Problem> transition` và `string traceAction`. Cách dùng delegate đơn giản này đủ gọn, giữ nguyên encapsulation của `Problem` và không đẻ thêm class/pattern thừa.
2. **Bảo toàn bất biến Domain BR-17 xuyên suốt Infrastructure → Domain → Application:**
   - `Problem.Status` có `private set` (`BRIK.Domain/Entities/Problem.cs:61`), chỉ thay đổi qua `Publish()` (`:127-135`) và `Archive()` (`:138-143`).
   - `ProblemRepository.GetForUpdateAsync` (`BRIK.Infrastructure/Persistence/Repositories/ProblemRepository.cs:27-30,66-71`) nạp `WholeAggregate()` kèm `.Include(p => p.TestCaseSet)`, bảo đảm `Problem.HasRequiredTests` kiểm tra chính xác số test mẫu/ẩn khi xuất bản.
   - `DomainErrorMessages.ToError(ex)` (`BRIK.Application/Common/DomainErrorMessages.cs:30-31,63-69`) chuyển `DomainErrorCodes.ProblemPublishRequiresTests` và `DomainErrorCodes.ProblemInvalidTransition` thành thông báo tiếng Việt thân thiện khớp SRS F-18 AC2/AC4.
3. **Sửa đúng điểm cốt lõi của Web Forms `Repeater` & PRG (`Admin/Problems.aspx:68-73`, `Admin/Problems.aspx.cs:82-98,265-267`):**
   - Việc gỡ `EnableViewState="false"` trên `rptProblems` giúp control tree của `Repeater` được khôi phục trong `LoadViewState`, nhờ đó `LinkButton.Command` (`RptProblems_ItemCommand`) kích hoạt đúng và vẫn vượt qua `EnableEventValidation` mặc định.
   - Dùng `protected const string` (`CommandPublishProblem`, `CommandArchiveProblem` ở `Admin/Problems.aspx.cs:23-24`) để cả markup (`Admin/Problems.aspx:146`) lẫn code-behind (`:239,243`) dùng chung một nguồn hằng số, tránh lặp magic string.
   - PRG dùng `Response.Redirect(ResolveUrl("~/Admin/Problems.aspx"), false)` + `Context.ApplicationInstance.CompleteRequest()` tương thích chuẩn với `PageAsyncTask` và `FlashMessage.Page_PreRenderComplete` (`Controls/FlashMessage.ascx.cs:99-105`).
4. **Tái sử dụng JS/CSS nhất quán với các trang Admin khác (`Admin/Problems.aspx:27-29`, `Content/css/admin.css:816-827`):**
   - Bổ sung nút `.adm-alert__close` với `data-adm-alert-close="true"` dùng lại handler sẵn có ở `Scripts/admin.js:415-426` và style ở `Content/css/admin.css:486-523`.
   - `.adm-btn-chip--publish` dựa hoàn toàn trên hệ thống token `--adm-emerald-*` (Light: `#0F766E` trên `#E6F4F1`; Dark: `#00B8A3` trên `rgba(0, 184, 163, 0.12)`), đảm bảo tương phản tốt ở cả hai theme và đồng bộ cấu trúc `:not(:disabled)...:hover` với `.adm-btn-chip--danger` (`:829-840`).

---

## 4. Phát hiện cần lưu ý (Cao → Thấp)

Không phát hiện lỗi mức **Cao** hay **Trung bình** trong phạm vi thay đổi F-18. Các điểm dưới đây đều ở mức **Thấp** (tính nhất quán nội bộ, độ mỏng code-behind, đồng bộ đặc tả và vùng test bổ sung).

### [Thấp] L-1: `BRIK.Application/Admin/AdminProblemService.cs:26,118,124,192,198,224-227` — Không nhất quán cách tạo lỗi `NotFound` giữa `UpdateAsync` và `TransitionStatusAsync`

```csharp
// AdminProblemService.cs:118, 124 (UpdateAsync)
return Result.Failure(Error.NotFound("Problem"));
// -> Code = "Problem.NotFound", Message = "Không tìm thấy dữ liệu yêu cầu."

// AdminProblemService.cs:26, 224-227 (TransitionStatusAsync)
private const string ProblemNotFoundMessage = "Không tìm thấy bài toán.";
private static Result ProblemNotFoundFailure()
{
    return Result.Failure(new Error(ErrorType.NotFound, "Problem.NotFound", ProblemNotFoundMessage));
}
```

- **Vi phạm:** Không nhất quán nội bộ (consistency) và lặp chuỗi định danh `"Problem.NotFound"` thay vì đưa vào `AdminProblemErrorCodes`.
- **Hậu quả:** Cùng một mã lỗi `"Problem.NotFound"` trong cùng class `AdminProblemService` lại trả hai thông báo khác nhau (`"Không tìm thấy dữ liệu yêu cầu."` ở `UpdateAsync` và `"Không tìm thấy bài toán."` ở `PublishAsync`/`ArchiveAsync`). Ngoài ra, trong khi `AdminUserErrorCodes.UserNotFound` và `AdminTagErrorCodes.TagNotFound` được khai báo làm hằng số chuẩn, `AdminProblemErrorCodes.cs:4-16` chưa có `ProblemNotFound`.
- **Đề xuất (C# 7.3):** Nếu giữ thông báo riêng `"Không tìm thấy bài toán."` (rõ nghĩa hơn khi hiển thị banner trên `/Admin/Problems.aspx`), nên thêm `public const string ProblemNotFound = "Problem.NotFound";` vào `AdminProblemErrorCodes.cs` và cân nhắc dùng `ProblemNotFoundFailure()` thống nhất cho cả `UpdateAsync` (vẫn là `ErrorType.NotFound` nên `ProblemEdit.aspx.cs` xử lý 404 không đổi).

---

### [Thấp] L-2: `Admin/Problems.aspx.cs:151,145-179,227-268` & `Admin/Problems.aspx:146-150` — Ngưỡng BR-17 rò nhẹ sang điều kiện bật confirm và lặp biểu thức 3 ngôi trong markup

```csharp
// Admin/Problems.aspx.cs:151
if (item.SampleTestCount >= 1 && item.HiddenTestCount >= 1)
{
    button.Attributes["data-adm-confirm"] = ...;
}
```

```xml
<%-- Admin/Problems.aspx:146-150 --%>
CommandName='<%#: Item.Status == ProblemStatus.Published ? CommandArchiveProblem : CommandPublishProblem %>'
...
CssClass='<%#: Item.Status == ProblemStatus.Published ? "adm-btn-chip adm-btn-chip--danger" : "adm-btn-chip adm-btn-chip--publish" %>'>
<i data-lucide="<%#: Item.Status == ProblemStatus.Published ? "archive" : "send" %>" aria-hidden="true"></i>
<span><%#: Item.Status == ProblemStatus.Published ? "Lưu trữ" : "Xuất bản" %></span>
```

- **Vi phạm:** Rò rỉ nhẹ tri thức luật nghiệp vụ BR-17 (`SampleTestCount >= 1 && HiddenTestCount >= 1`, vốn thuộc `Problem.HasRequiredTests` ở `Problem.cs:105-108`) vào tầng Presentation, kèm lặp biểu thức điều kiện hiển thị trong `.aspx`; ngoài ra `ExecuteStatusTransitionAsync` (`:227-268`, 42 dòng) và `ConfigureTransitionButton` (`:145-179`, 35 dòng) vượt nhẹ ngưỡng 30 dòng của `SKILL.md`.
- **Hậu quả:** Rất nhỏ — bảo mật và invariant vẫn an toàn tuyệt đối vì `Problem.Publish()` luôn kiểm tra lại trên server. Tuy nhiên nếu quy tắc tối thiểu số test của BR-17 thay đổi sau này, UI sẽ phải cập nhật song song với Domain; còn nếu giữ thiết kế hiện tại để tránh hiện hộp confirm gây hiểu nhầm cho bài nháp chưa đủ test thì hoàn toàn chấp nhận được theo KISS.
- **Đề xuất:** Có thể giữ nguyên theo KISS, hoặc nếu muốn tách sạch hoàn toàn tri thức BR-17 khỏi code-behind thì thêm property tính sẵn `public bool HasRequiredTests` / `CanPublish` trên `AdminProblemListItemDto` (hoặc truyền qua read-store/DTO).

---

### [Thấp] L-3: `Admin/Problems.aspx.cs:255-261` vs `docs/specs/SRS.md:1180` — Sai khác nhẹ giữa UX danh sách Admin và tài liệu đặc tả `UC-11 E3`

- **Chi tiết:** `Admin/Problems.aspx.cs:255-261` chỉ ném `HttpException(404)` với `ErrorType.Forbidden`, còn khi `actionResult.Error.Type == ErrorType.NotFound` (ví dụ `CommandArgument` không tồn tại hoặc bài vừa bị xóa/đổi ở tab khác) thì gọi `ShowError(actionResult.Error.Message)` (`"Không tìm thấy bài toán."`) và nạp lại bảng (`LoadProblemsAsync(cancellationToken, preserveError: true)`).
- **Đánh giá:** Cách làm này **hợp lý về UX và đồng bộ** với hai trang danh sách Admin khác (`Admin/Users.aspx.cs:421-428` và `Admin/Tags.aspx.cs:272-279,399-405` sau review Vòng 2 M-1), đồng thời không làm suy yếu NF-24 vì người dùng không phải Admin đã bị chặn ở `Web.config`, `Admin.Master.cs:37-40`, và `AdminAuthorization.RequireAdmin`. Tuy nhiên `docs/specs/SRS.md:1180` (`UC-11` Ngoại lệ `E3`) hiện vẫn ghi: *"`CommandArgument` bị sửa thành Id không tồn tại → `/NotFound.aspx`"*.
- **Đề xuất:** Giữ nguyên hành vi hiện tại trên `Admin/Problems.aspx.cs` để thống nhất toàn bộ khu vực Admin, và cập nhật `docs/specs/SRS.md:1180` (cũng như kiểm tra lại `manual-checklist` tương ứng) cho khớp thực tế.

---

### [Thấp] L-4: Ghi nhận giới hạn concurrency KISS và chi tiết CSS reduced-motion

- **Giới hạn concurrency mức KISS (`BRIK.Infrastructure/Persistence/Configurations/ProblemConfiguration.cs:1-48`):** Entity `Problem` không có `RowVersion`. Dưới mức cô lập mặc định `ReadCommitted`, nếu hai Admin thao tác đồng thời (Admin A bấm Xuất bản đúng lúc Admin B xóa test ẩn cuối cùng trên `TestCases.aspx`), hai transaction có thể cùng đọc trạng thái trước khi commit và ghi đè chéo. Đây là đánh đổi KISS nhất quán với phần còn lại của dự án (như đã ghi nhận ở `domain-layer-review.md` và `oop-review-admin-users-tags.md`), nên ghi nhận vào phần hạn chế của báo cáo đồ án.
- **Chi tiết CSS nhỏ (`Content/css/admin.css:776,2210-2226`):** `.adm-btn-chip` (và biến thể `--publish`, `--danger`) có `transition: background-color 0.15s ease, border-color 0.15s ease, color 0.15s ease;` nhưng chưa nằm trong block `@media (prefers-reduced-motion: reduce)` ở cuối file (`:2210-2226`) — lỗi kế thừa từ `.adm-btn-chip` ban đầu, ảnh hưởng không đáng kể.
- **Ghi chú đối chiếu test hiện có:** `BRIK.Tests/Application/Admin/AdminProblemServiceTests.cs:395-608` đã có bộ unit test cho `PublishAsync` và `ArchiveAsync` (cùng `BRIK.Tests/Domain/ProblemTests.cs:165-255`), trong đó đang assert `Error.Code == "Problem.NotFound"` (`:429,445,550,566`), phù hợp với gợi ý ở **L-1** là chỉ trích xuất hằng số `AdminProblemErrorCodes.ProblemNotFound = "Problem.NotFound"` mà không đổi giá trị chuỗi mã lỗi.
