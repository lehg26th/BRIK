# Audit bảo mật (Chế độ A) — Xuất bản & Lưu trữ bài toán (F-18)

**Ngày audit:** 2026-12-06  
**Phạm vi trực tiếp (F-18):**
- UI & Code-behind: `Admin/Problems.aspx`, `Admin/Problems.aspx.cs`
- Application: `BRIK.Application/Admin/AdminProblemService.cs` (`PublishAsync`, `ArchiveAsync`, `TransitionStatusAsync`), `BRIK.Application/Admin/IAdminProblemService.cs`
- Stylesheet: `Content/css/admin.css`

**Thành phần liên quan đã đối chiếu theo dòng dữ liệu:**
- Phân quyền & chống CSRF/ViewState: `Web.config`, `Web.Release.config`, `Global.asax.cs`, `Security/FormsAuthHelper.cs`, `Security/HttpCurrentUser.cs`, `Account/Login.aspx.cs`, `Site.Master.cs`, `Admin/Admin.Master(.cs)`, `BRIK.Application/Common/AdminAuthorization.cs`
- Domain, Read/Write Store & Nghiệp vụ liên đới: `BRIK.Domain/Entities/Problem.cs`, `BRIK.Domain/Common/DomainErrorCodes.cs`, `BRIK.Application/Common/DomainErrorMessages.cs`, `BRIK.Application/Admin/AdminProblemQueries.cs`, `BRIK.Application/Admin/AdminTestCaseService.cs`, `BRIK.Infrastructure/Persistence/Repositories/ProblemRepository.cs`, `BRIK.Infrastructure/Persistence/ReadStores/EfAdminProblemReadStore.cs`, `BRIK.Infrastructure/Persistence/ReadStores/ProblemReadStore.cs`, `BRIK.Infrastructure/Persistence/Configurations/ProblemConfiguration.cs`, `BRIK.Infrastructure/Persistence/Migrations/202611290202073_InitialCreate.cs`
- Hiển thị công khai & nộp bài sau chuyển trạng thái: `BRIK.Application/Problems/ProblemQueries.cs`, `BRIK.Application/Problems/ProblemWorkspaceQueries.cs`, `Problems/Detail.aspx.cs`, `BRIK.Application/Submissions/SubmissionService.cs`, `BRIK.Application/Judging/JudgeTemplate.cs`
- Client & Flash Toast: `Scripts/admin.js`, `Scripts/site.js`, `Common/Flash.cs`, `Controls/FlashMessage.ascx(.cs)`, `Controls/DifficultyBadge.ascx(.cs)`

**Phương pháp:** Phân tích tĩnh mã nguồn theo luồng dữ liệu (`request → auth/anti-XSRF → EventValidation/ViewState → code-behind → Application → Domain → EF6/SQL → HTML/CSS/JS`) và chạy script `security-scan.ps1 -SkipPackages`. Không sửa code sản phẩm, không chạy web runtime hay thực thi trên database thật.

---

## 1. Tóm tắt kết quả (Executive Summary)

| Mức độ | Số lượng | Chi tiết |
|---|---:|---|
| **Critical** | **0** | Không có lỗ hổng vượt quyền Admin, SQL injection, RCE hay lộ secret. |
| **High** | **0** | Không có IDOR, leo thang đặc quyền, Stored XSS hay CSRF trên thao tác Xuất bản/Lưu trữ. |
| **Medium** | **1** | `M-01`: Race condition (TOCTOU) giữa `AdminProblemService.PublishAsync` và `AdminTestCaseService.DeleteAsync`/`UpdateAsync` có thể đưa bài toán thiếu test lên trạng thái `Published`. |
| **Low** | **2** | `L-01`, `L-02`: Tồn tại từ cấu hình nền toàn dự án (`Web.config` CSP `'unsafe-inline'`/`'unsafe-eval'` và thiếu HSTS / cờ `Secure` không cưỡng bức trên cookie `__AntiXsrfToken` và `brik_flash`). |
| **Khuyến nghị** | **4** | `K-01` (trả 404 khi `NotFound` theo UC-11 E3), `K-02` (fail-closed `UserId` trong `AdminProblemService`), `K-03` (giới hạn tăng trưởng `ViewState` trên `rptProblems`), `K-04` (rà soát NuGet trong `packages.config`). |

**Đánh giá tổng quan các điểm kiểm tra đặc biệt:**
1. **Phân quyền đa tầng:** **Đạt.** Cả 3 lớp (`Web.config <location path="Admin">`, `AdminMaster.Page_Init`, `AdminAuthorization.RequireAdmin`) kết hợp với `Global.OnPostAuthenticateRequestAsync` (nạp lại `Role` và trạng thái khóa từ DB trước `UrlAuthorizationModule`) chặn hoàn toàn Guest và User thường.
2. **Postback / `EventValidation` / `CommandName` & `CommandArgument` tampering (F-18 AC4):** **Đạt ở luồng tuần tự, còn 1 lỗ hổng đồng thời (`M-01`).** `CommandName` và `CommandArgument` nằm trong `ViewState` có MAC gắn `ViewStateUserKey`; `EventValidation` bật mặc định chặn giả mạo `__EVENTTARGET` của bài `Archived` (do `btnTransitionStatus.Visible = false`). Nếu postback cũ/stale hoặc lời gọi service trực tiếp kích hoạt chuyển trạng thái không hợp lệ (`Archived → Published/Archived`, `Draft → Archived`, `Published → Published`) hoặc `Draft` thiếu test mẫu/test ẩn, `Problem.Publish()` / `Problem.Archive()` chặn hoàn toàn mà không ghi DB.
3. **XSS (`data-adm-confirm`, `Flash` toast, `pnlError`) & `Content/css/admin.css`:** **Đạt.** Tên bài toán có `"`, `<`, `>`, `'`, `&` được mã hóa qua `HttpUtility.HtmlAttributeEncode` khi render thuộc tính `data-adm-confirm="..."` (đã kiểm chứng trên .NET Framework 4.7.2) và hiển thị qua `window.confirm(...)` dạng văn bản thuần; toàn bộ markup dùng `<%#: %>`; `litError` dùng `<asp:Literal Mode="Encode" />`; `Flash` toast chỉ đưa `problemId` dạng số nguyên và đi qua `<%: NoticeText %>` + `.textContent`; `Content/css/admin.css` không chứa `url(...)` ngoài hay CSS injection.

---

## 2. Kết quả chạy `security-scan.ps1 -SkipPackages`

Lệnh đã chạy:
```powershell
powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-security/scripts/security-scan.ps1 -SkipPackages
```
Kết quả thô của script: **High = 11, Medium = 12, Low = 8** (exit code `1`).  
**Trong phạm vi 4 file F-18 (`Admin/Problems.aspx`, `Admin/Problems.aspx.cs`, `AdminProblemService.cs`, `Content/css/admin.css`): 0 cảnh báo.** Tất cả 31 cảnh báo thô đều thuộc file ngoài phạm vi hoặc là false positive đã xác minh:

| Mức (Script) | Rule & Vị trí | Kết quả xác minh |
|---|---|---|
| High | `Hard-coded secret in appSettings` — `AppSettings.secrets.config:3` | File bí mật local (`Seed:AdminPassword`), đã có trong `.gitignore` và `<hiddenSegments>` (`Web.config:67`). |
| High (×10) | `Hard-coded password in connection string` — `AccountInputPatterns.cs:31`, `ChangePasswordRequest.cs:11-13`, `ProcessRunner.cs:200`, `RunnerCredentials.cs:23,29,49`, `AccountServiceTests.cs:148,172` | **False positive** (tên biến/thuộc tính chứa chữ `Password`), ngoài phạm vi F-18. |
| Medium (×10) | `Raw SQL API (verify parameters)` — `BRIK.Tests/Infrastructure/Persistence/*.cs` | Ngoài phạm vi (test tích hợp EF6 dùng `@p0` hoặc câu SQL tĩnh). |
| Medium (×2) | `Response.Write` — `Common/ErrorPages.cs:145`; `Raw HTML assignment` — `Problems/Default.aspx.cs:107` | Ngoài phạm vi (`ErrorPages.cs` đã gọi `HttpUtility.HtmlEncode`; `TextBox.Text` nhận chuỗi tìm kiếm). |
| Low (×8) | `Label.Text` (`Admin/Tags.aspx.cs:355`, `Admin/TestCases.aspx.cs:433,435,437`), `TestCases.aspx` (tên file khớp `Test*.aspx`), `Literal PassThrough` (`Problems/Default.aspx:154`, `Problems/Detail.aspx:44,48`) | Ngoài phạm vi F-18 (các vị trí trong `Tags`/`TestCases` là gán `string.Empty`). |
| NuGet check | Bỏ qua do tham số `-SkipPackages` | Chưa kiểm tra package đợt này; lưu ý thêm `BRIK.csproj` dùng `packages.config` (`K-04`). |

---

## 3. Bản đồ bề mặt tấn công (Attack Surface — F-18)

| Trang / Handler / Method | Cần đăng nhập? (`Web.config` + code) | Role yêu cầu | Nguồn input / ID | Service kiểm tra quyền & luật nghiệp vụ? | Tác động & dữ liệu trả ra |
|---|---|---|---|---|---|
| `GET /Admin/Problems.aspx` (`Page_Load` → `LoadProblemsAsync`) | Có (`<location path="Admin">`, `AdminMaster.Page_Init`) | `Admin` | Không nhận query/form ID | Có (`AdminProblemQueries.GetProblemsAsync` gọi `AdminAuthorization.RequireAdmin`) | Danh sách bài (`Id`, `Title`, `Slug`, `Difficulty`, `Status`, `SampleTestCount`, `HiddenTestCount`). Không truy xuất nội dung test ẩn (`BR-19`). |
| `POST /Admin/Problems.aspx` (`RptProblems_ItemCommand` → `ExecuteStatusTransitionAsync`) | Có + Anti-XSRF (`ViewStateUserKey`) + `EventValidation` | `Admin` | `CommandName` (`PublishProblem` / `ArchiveProblem`) và `CommandArgument` (`Item.Id`) từ MAC-signed `ViewState` của `LinkButton` | Có (`AdminProblemService.PublishAsync` / `ArchiveAsync` → `TransitionStatusAsync` kiểm tra `RequireAdmin`, `id > 0`, tồn tại `Problem`, máy trạng thái `Problem.Publish()` / `Problem.Archive()`) | Chuyển trạng thái `Draft → Published` (hiển thị công khai & cho phép nộp bài) hoặc `Published → Archived` (ẩn khỏi công khai & chặn nộp bài). Ghi nhận `M-01` khi thao tác đồng thời với quản lý test case. |
| `AdminProblemService.PublishAsync` / `ArchiveAsync` (gọi trực tiếp lớp Application) | Có (qua `ICurrentUser`) | `Admin` | `int id` | Có (`AdminAuthorization.RequireAdmin`, `Problem.Publish()`, `Problem.Archive()`) | Lưu DB qua `IUnitOfWork` và ghi `Trace.TraceInformation` chỉ gồm `actorUserId`, `action`, `problemId`. |

---

## 4. Kiểm tra chi tiết theo 3 trọng tâm

### 4.1. Phân quyền đa tầng (`Web.config`, `AdminMaster`, `AdminAuthorization.RequireAdmin`)
- **Tầng 1 (`Web.config:32-39` & `Global.asax.cs:33-42`):**
  - `<location path="Admin">` đặt `<allow roles="Admin" /><deny users="*" />`. Toàn bộ `App_Start/` và `Global.asax.cs` không có `MapPageRoute` nào đi vòng qua đường dẫn `/Admin`.
  - Tại `OnPostAuthenticateRequestAsync` (chạy trước `UrlAuthorizationModule`), `FormsAuthHelper.RestoreAndValidatePrincipalAsync` (`Security/FormsAuthHelper.cs:112-140`) đọc DB cho mọi request động để nạp `Role` hiện tại và thu hồi phiên ngay (`ClearPrincipal`) nếu tài khoản bị khóa/xóa. Do đó Admin bị hạ quyền hoặc bị khóa sẽ mất quyền truy cập `/Admin/Problems.aspx` ngay ở request kế tiếp.
  - User thường (`Role = User`) mở `/Admin/Problems.aspx` bị `UrlAuthorizationModule` chuyển sang `/Account/Login.aspx?ReturnUrl=...`, sau đó `Account/Login.aspx.cs:37-41` chuyển về `~/` kèm toast cảnh báo (không lộ dữ liệu Admin).
- **Tầng 2 (`Admin/Admin.Master.cs:34-40, 83-90`):**
  - `Admin/Problems.aspx` khai báo `MasterPageFile="~/Admin/Admin.Master"`. Trong pha `Init` (trước `Page_Load` và mọi postback event), `AdminMaster.Page_Init` kiểm tra `IsCurrentUserAdmin()` và ném `HttpException(404)` nếu không phải Admin.
- **Tầng 3 (`AdminProblemQueries.cs:35`, `AdminProblemService.cs:184-188`):**
  - Mọi phương thức công khai của `AdminProblemQueries` và `AdminProblemService` (`CreateAsync`, `UpdateAsync`, `PublishAsync`, `ArchiveAsync` qua `TransitionStatusAsync`) đều gọi `AdminAuthorization.RequireAdmin(_currentUser)` đầu tiên trước khi truy vấn repository/read store.
  - Khi nhận `ErrorType.Forbidden`, `Admin/Problems.aspx.cs:193-196, 255-258` ném `HttpException(404)` đúng quy ước NF-24.

### 4.2. Postback, `EventValidation`, `CommandName` & `CommandArgument` tampering (F-18 AC4)
- **Chống CSRF (`Site.Master.cs:77-116`):** `Page.ViewStateUserKey` gắn với cookie `HttpOnly` `__AntiXsrfToken` (`SameSite=Lax`), kiểm tra ở `Master_Page_PreLoad` cùng `User.Identity.Name` trước khi chạy bất kỳ sự kiện postback nào. Mọi thao tác đổi trạng thái đều là POST postback, không có endpoint GET làm thay đổi trạng thái.
- **Bảo vệ `ViewState` & `EventValidation`:**
  - `Web.config`, `Admin.Master` và `Admin/Problems.aspx` không tắt `EnableViewStateMac` (bắt buộc bật trên .NET 4.7.2) và không tắt `EnableEventValidation` (mặc định `true`).
  - `btnTransitionStatus` là `<asp:LinkButton>` (`Admin/Problems.aspx:142-151`); mã client chỉ phát sinh `__doPostBack('<UniqueID>','')` với `eventArgument` rỗng. `CommandName` (`PublishProblem` / `ArchiveProblem`) và `CommandArgument` (`Item.Id`) được lấy từ server-side `ViewState` đã ký MAC, không tin tham số client.
- **Kịch bản giả mạo postback gọi Publish/Archive trên bài `Archived` (F-18 AC4):**
  1. Khi bài toán đã ở trạng thái `Archived` lúc tải trang: `ConfigureTransitionButton` (`Admin/Problems.aspx.cs:177-178`) đặt `button.Visible = false` → control không render ra HTML và không được đăng ký với `ClientScriptManager.RegisterForEventValidation`. Nếu kẻ tấn công (hoặc Admin thử sửa POST body) gửi `__EVENTTARGET` trỏ tới `btnTransitionStatus` của dòng `Archived`, `EventValidation` từ chối ngay (`Invalid postback or callback argument`), trả về `/Error.aspx` (500) và không gọi `RptProblems_ItemCommand`.
  2. Khi trang bị cũ (stale ViewState — bài vốn `Draft` hoặc `Published` lúc render nhưng đã bị `Archived` ở tab/request khác) hoặc khi gọi trực tiếp `PublishAsync`/`ArchiveAsync`: `AdminProblemService.TransitionStatusAsync` nạp `Problem` mới nhất từ DB và gọi `problem.Publish()` / `problem.Archive()` (`BRIK.Domain/Entities/Problem.cs:127-143`). Cả hai đều kiểm tra trạng thái nguồn (`Status != Draft` / `Status != Published`) và ném `DomainException(DomainErrorCodes.ProblemInvalidTransition)`. `DomainErrorMessages.ToError` trả về `"Không thể chuyển trạng thái bài toán."`, `_unitOfWork.SaveChangesAsync` không được gọi, và `pnlError` hiển thị lỗi.
  - *Ghi chú đối chiếu SRS:* Mức bảo vệ thực tế mạnh hơn tối thiểu (chặn kép ở cả `EventValidation` lẫn Domain). Chuỗi lỗi hiển thị là `"Không thể chuyển trạng thái bài toán."` (`DomainErrorMessages.cs:30`), hơi dài hơn cụm `"Không thể chuyển trạng thái"` ghi tóm tắt ở `SRS.md:369`.
- **Kịch bản giả mạo postback gọi Publish trên bài `Draft` thiếu test (F-18 AC2):**
  - Dù nút **Xuất bản** vẫn hiển thị trên bài `Draft` chưa đủ test (và không gắn `data-adm-confirm` theo `Admin/Problems.aspx.cs:158-161`), khi postback gửi lên (hoặc bị giả mạo), `problem.Publish()` (`Problem.cs:131-133`) kiểm tra `!HasRequiredTests` (`SampleTestCount >= 1 && HiddenTestCount >= 1`), ném `ProblemPublishRequiresTests` → hiển thị `"Bài cần ít nhất 1 test mẫu và 1 test ẩn để xuất bản."`, không lưu DB.
- **Kịch bản sửa `CommandName` / `CommandArgument`:**
  - `RptProblems_ItemCommand` (`Admin/Problems.aspx.cs:86-98, 237-251`) kiểm tra `int.TryParse(..., out problemId)` với `problemId <= 0` và `switch (commandName)` chỉ chấp nhận `CommandPublishProblem` hoặc `CommandArchiveProblem`; mọi giá trị khác trả lỗi `"Thao tác không hợp lệ."`.
- **Hiệu lực sau khi Xuất bản / Lưu trữ ở khu vực công khai:**
  - `ProblemReadStore.BuildFilteredQuery` (`:115`) và `GetDetailBySlugAsync` (`:66-67`) lọc `p.Status == ProblemStatus.Published` cho Guest/User; `ProblemWorkspaceQueries.GetBySlugAsync` (`:59`) đặt `canSubmit = isAuthenticated && detail.Status == ProblemStatus.Published`; `SubmissionService.CreatePendingAsync` (`:72-75`) kiểm tra lại `_problems.IsPublishedAsync(...)` trên server trước khi tạo `Submission`.

### 4.3. XSS trên `data-adm-confirm`, `Flash` toast, `pnlError` & an toàn `Content/css/admin.css`
- **Thuộc tính `data-adm-confirm` (`Admin/Problems.aspx.cs:153-156, 170-173` & `Scripts/admin.js:536-537`):**
  - Tiêu đề bài toán (`Item.Title`, tối đa 200 ký tự) qua `ProblemEdit.aspx` chịu ASP.NET Request Validation mặc định (`<script`, `<img` bị chặn 400), nhưng các ký tự `"`, `'`, `&`, `a < b`, `>` vẫn hợp lệ (hoặc chuỗi chứa thẻ HTML có thể tồn tại từ seed/service).
  - `button.Attributes["data-adm-confirm"] = ...` được ASP.NET `HtmlTextWriter.AddAttribute(key, value)` (mặc định `fEncode = true`) gọi `HttpUtility.HtmlAttributeEncode` khi render thuộc tính nháy kép `data-adm-confirm="..."`.
  - Đã kiểm chứng trực tiếp với `System.Web.HttpUtility.HtmlAttributeEncode` trên .NET Framework 4.7.2 cho chuỗi `Title "quote" <tag> > 'single' & end` → cho kết quả:
    `Title &quot;quote&quot; &lt;tag> > &#39;single&#39; &amp; end`
    Vì `"` được mã hóa thành `&quot;` và `<` thành `&lt;`, không thể thoát khỏi ngữ cảnh thuộc tính nháy kép để chèn event handler (như `onclick=`) hay đóng thẻ `<a>`; ký tự `>` không có khả năng đóng thuộc tính trong HTML5.
  - Phía client (`Scripts/admin.js:536-537`) đọc bằng `confirmBtn.getAttribute('data-adm-confirm')` và truyền vào `window.confirm(message)` — hộp thoại nguyên bản của trình duyệt chỉ hiển thị text thuần, không parse HTML/JS.
- **Các binding khác trên `Admin/Problems.aspx`:**
  - `data-title`, `data-slug`, `data-id`, `data-diff`, `data-status`, `Item.Title`, `Item.Slug`, `Item.SampleTestCount`, `Item.HiddenTestCount` đều dùng `<%#: %>` (HTML-encoded).
  - Liên kết xem đề bài (`:99, :120`) dùng `Uri.EscapeDataString(Item.Slug ?? string.Empty)` bọc trong `<%#: %>` và gắn `rel="noopener noreferrer"` cùng `target="_blank"`.
  - `initProblemsPage` (`Scripts/admin.js:336-388`) chỉ đọc `getAttribute(...)`, tìm chuỗi bằng `indexOf` và cập nhật `countBadgeEl.textContent` — không dùng `innerHTML`, `eval` hay `RegExp` từ dữ liệu bài toán.
- **`Flash` toast (`Admin/Problems.aspx.cs:241, 245, 265`):**
  - Thông báo thành công chỉ ghép số nguyên `problemId` (`"Đã xuất bản bài toán #{0}."` / `"Đã lưu trữ bài toán #{0}."`), không ghép `Title`.
  - Khi render, `Controls/FlashMessage.ascx:5` dùng `<%: NoticeText %>` (HTML-encoded) và `Scripts/site.js:369, 447` đọc/ghi qua `.textContent`.
- **`pnlError` / `litError` (`Admin/Problems.aspx:24-30`, `Admin/Problems.aspx.cs:270-280`):**
  - `<asp:Literal ID="litError" runat="server" Mode="Encode" />` tự động HTML-encode mọi nội dung gán vào `litError.Text`; ngoài ra các thông báo lỗi đều là hằng tiếng Việt từ `Problems.aspx.cs` hoặc `DomainErrorMessages`. Nút đóng `.adm-alert__close` khai báo `type="button"` nên không vô tình kích hoạt postback.
- **`Content/css/admin.css`:**
  - Các lớp thêm/sử dụng cho F-18 (`.adm-btn-chip--publish`, `.adm-btn-chip--danger`, `.badge-status--published/draft/archived`, `.adm-alert*`) chỉ dùng biến CSS cục bộ và giá trị màu chuẩn.
  - Hai khai báo `url("data:image/svg+xml,...")` có sẵn trong file (`Content/css/admin.css:1022, 1150`) là SVG tĩnh cố định, hợp lệ với chính sách CSP `img-src 'self' data:` tại `Web.config:77`. Không có URL ngoại, `expression()` hay `javascript:`.

---

## 5. Chi tiết các lỗ hổng phát hiện

### [Medium] M-01 — Race condition (TOCTOU) giữa `PublishAsync` và thao tác xóa/sửa Test Case có thể đưa bài toán thiếu test lên trạng thái `Published`

- **Vị trí:**
  - `BRIK.Application/Admin/AdminProblemService.cs:168-217` (`PublishAsync`, `ArchiveAsync`, `TransitionStatusAsync`)
  - `BRIK.Application/Admin/AdminTestCaseService.cs:105-190` (`UpdateAsync`, `DeleteAsync`)
  - `BRIK.Infrastructure/Persistence/Repositories/ProblemRepository.cs:27-30, 66-71` (`GetForUpdateAsync`)
  - `BRIK.Infrastructure/Persistence/Configurations/ProblemConfiguration.cs:7-47` và `BRIK.Infrastructure/Persistence/Migrations/202611290202073_InitialCreate.cs:28-44, 57-71`
- **Nguyên nhân:** Cả `AdminProblemService.TransitionStatusAsync` lẫn `AdminTestCaseService.UpdateAsync`/`DeleteAsync` đều nạp aggregate `Problem` qua `_problems.GetForUpdateAsync(id)` trong mức cô lập mặc định `READ COMMITTED`, không đặt khóa cập nhật (`UPDLOCK`, `HOLDLOCK`) trên dòng `dbo.Problems` và không có giao dịch tuần tự hóa bao trọn bước đọc kiểm tra invariant (`HasRequiredTests` / `EnsurePublishedInvariant`) với bước ghi. Lưu ý: kể cả nếu chỉ thêm `RowVersion` trên `Problems` cũng **không** ngăn được tình huống này vì `AdminTestCaseService.DeleteAsync`/`UpdateAsync` chỉ thực thi `DELETE`/`UPDATE` trên bảng `dbo.TestCases` mà không sửa cột nào của bảng `dbo.Problems`.
- **Kịch bản khai thác / sự cố:**
  1. Bài toán `#10` đang ở trạng thái `Draft` và có đúng 1 test mẫu (`#1`) cùng 1 test ẩn (`#2`).
  2. Hai phiên Admin (2 Admin cùng quản trị hoặc 1 Admin mở 2 tab `/Admin/Problems.aspx` và `/Admin/TestCases.aspx?problemId=10`) gửi đồng thời 2 request:
     - **Request 1 (`POST /Admin/Problems.aspx`):** bấm **Xuất bản** → gọi `AdminProblemService.PublishAsync(10)`.
     - **Request 2 (`POST /Admin/TestCases.aspx?problemId=10`):** bấm **Xóa** test ẩn `#2` (hoặc bấm chuyển `#2` thành test mẫu) → gọi `AdminTestCaseService.DeleteAsync(10, 2)` (hoặc `UpdateAsync`).
  3. Trước khi một bên kịp commit, cả hai cùng đọc được `Problem #10` với `Status = Draft`, `SampleTestCount = 1`, `HiddenTestCount = 1`.
  4. **Request 1** gọi `problem.Publish()` → thỏa `HasRequiredTests` → ghi `UPDATE dbo.Problems SET Status = 1 WHERE Id = 10` và commit.
  5. **Request 2** gọi `problem.RemoveTestCase(2)` → bản thể `Problem` trong bộ nhớ của Request 2 vẫn có `Status = Draft` (`IsPublished == false`) nên **bỏ qua** `EnsurePublishedInvariant` → EF6 thực thi `DELETE FROM dbo.TestCases WHERE Id = 2` và commit thành công.
  6. **Hậu quả:** Bài toán `#10` trở thành `Published` trên `/Problems/Default.aspx` và nhận nộp bài dù chỉ còn test mẫu (0 test ẩn) — người dùng chỉ cần vượt qua test mẫu công khai là đạt `Accepted` và nhận điểm xếp hạng `/Leaderboard.aspx`; nếu test mẫu và test ẩn cùng bị xóa song song trong cửa sổ này, bài toán `Published` còn 0 test case khiến mọi lần nộp bài rơi vào `JudgeTemplate.SelectOrderedTests` (`tests.Count == 0`, `JudgeTemplate.cs:61-62`) và trả `InternalError`. *(Cùng cơ chế cũng xảy ra nếu `AdminProblemService.UpdateAsync` đổi `FunctionSignature` song song với `AdminTestCaseService.AddAsync`.)*
- **Đề xuất sửa:**
  Ở tầng `Infrastructure` (qua một cơ chế transaction/lock trong repository hoặc `IUnitOfWork`), khóa hàng `dbo.Problems` bằng `WITH (UPDLOCK, HOLDLOCK)` cho `problemId` (hoặc chạy trong `IsolationLevel.Serializable` / `sp_getapplock` theo `"Problem:" + id`) bao trọn cả các thao tác `PublishAsync`, `ArchiveAsync`, `UpdateAsync` và `AdminTestCaseService.AddAsync`/`UpdateAsync`/`DeleteAsync`:
  ```csharp
  // Ý tưởng ở Infrastructure (trong giao dịch bao trọn GetForUpdateAsync + SaveChangesAsync):
  // SELECT Id FROM dbo.Problems WITH (UPDLOCK, HOLDLOCK) WHERE Id = @p0
  // Đảm bảo chỉ một thao tác ghi trên cùng aggregate Problem (và TestCases của nó) được kiểm tra invariant & commit tại một thời điểm.
  ```
- **Kiểm chứng:** Viết test tích hợp `Category=Database` chạy đồng thời (`Task.WhenAll`) `PublishAsync(problemId)` và `DeleteAsync(problemId, onlyHiddenId)` từ 2 scope/`DbContext` riêng biệt; khẳng định sau khi cả 2 kết thúc, không bao giờ tồn tại trạng thái `Status == Published` với `HiddenTestCount < 1` hoặc `SampleTestCount < 1`.

---

### [Low] L-01 — `Content-Security-Policy` còn `'unsafe-inline'` và `'unsafe-eval'` (vấn đề nền toàn dự án)

- **Vị trí:** `Web.config:77`
- **Nguyên nhân:** Header `Content-Security-Policy` cấu hình `script-src 'self' 'unsafe-inline' 'unsafe-eval'` để tương thích với cơ chế `__doPostBack` và Validation Controls của ASP.NET Web Forms.
- **Kịch bản khai thác:** Nếu một lỗ hổng XSS phát sinh ở bất kỳ trang nào cùng origin (hoặc khu vực Admin), CSP không ngăn được script nội tuyến tự động kích hoạt `javascript:__doPostBack(...)` trên `/Admin/Problems.aspx` để xuất bản nháp chưa hoàn chỉnh hoặc lưu trữ vĩnh viễn các bài toán đang hoạt động dưới phiên của Admin nạn nhân.
- **Đề xuất sửa:** Nếu giữ nguyên để tương thích Web Forms postback (`LinkButton`), cần ghi rõ đánh đổi này vào phần hạn chế của báo cáo đồ án; nếu nâng cấp bảo mật sâu hơn, cân nhắc áp dụng CSP nonce cho script sinh bởi Web Forms.
- **Kiểm chứng:** Kiểm tra response header của `GET /Admin/Problems.aspx` sau khi điều chỉnh (hoặc ghi nhận trong tài liệu threat model).

---

### [Low] L-02 — Thiếu header `Strict-Transport-Security` (HSTS) và cookie `__AntiXsrfToken` / `brik_flash` phụ thuộc `Request.IsSecureConnection` (vấn đề nền toàn dự án)

- **Vị trí:** `Web.config:72-78` (`customHeaders`), `Site.Master.cs:92` (`__AntiXsrfToken`), `Common/Flash.cs:52` (`brik_flash`)
- **Nguyên nhân:** `Web.config` chưa đặt `Strict-Transport-Security`; ngoài ra `Site.Master.cs:92` và `Common/Flash.cs:52` gán `Secure = Request.IsSecureConnection` (khi đi qua HTTP thuần, thuộc tính `Secure` của cookie trở thành `false`, ghi đè `<httpCookies requireSSL="true" />` tại `Web.config:29`).
- **Kịch bản khai thác:** Nếu trình duyệt Admin bị điều hướng qua `http://` trước khi chuyển sang `https://` trong tấn công mạng trung gian (SSL stripping), việc thiếu HSTS cho phép đánh cắp hoặc chèn cookie `__AntiXsrfToken` qua kênh cleartext (cookie `.BRIKAUTH` an toàn hơn nhờ `requireSSL="true"` tại `Web.config:27`).
- **Đề xuất sửa:** Thêm `<add name="Strict-Transport-Security" value="max-age=31536000" />` vào `Web.Release.config` (khi triển khai HTTPS thực tế) và cân nhắc dùng `FormsAuthentication.RequireSSL && Request.IsSecureConnection` (hoặc ép `true` trên môi trường HTTPS).
- **Kiểm chứng:** Kiểm tra response headers và thuộc tính `Secure` của cookie trên kết nối HTTPS.

---

## 6. Khuyến nghị (không có kịch bản khai thác trực tiếp)

1. **`K-01` — Đồng bộ xử lý `ErrorType.NotFound` trong `Admin/Problems.aspx.cs:253-263` theo UC-11 E3:**  
   Hiện `ExecuteStatusTransitionAsync` chỉ ném `HttpException(404)` cho `ErrorType.Forbidden`, còn khi `AdminProblemService.TransitionStatusAsync` trả `Problem.NotFound` (`id <= 0` hoặc bài không tồn tại) thì hiển thị lỗi nội tuyến `"Không tìm thấy bài toán."` qua `ShowError`. Vì chỉ Admin đã xác thực mới gọi được handler này nên không có rủi ro lộ thông tin hay vượt quyền, nhưng để khớp đặc tả `UC-11 E3` (`SRS.md:1180`) và nhất quán với `Admin/ProblemEdit.aspx.cs:267`, `Admin/TestCases.aspx.cs:488`, nên cân nhắc ném `HttpException(404)` khi `actionResult.Error.Type == ErrorType.NotFound`.
2. **`K-02` — Fail-closed khi `_currentUser.UserId` rỗng trong `AdminProblemService.cs`:**  
   `AdminProblemService.GetActorUserId()` (`:219-222`) trả `0` nếu `UserId` null thay vì fail-closed `Forbidden` như `AdminUserService.RequireAdminActor`. Ở runtime web hiện tại `FormsAuthHelper` luôn gán `NameIdentifier > 0`, và mọi Admin đều có quyền ngang nhau trên `Problem`, nên không có kịch bản leo thang quyền; tuy nhiên kiểm tra `UserId > 0` giúp bảo đảm log `Trace.TraceInformation` không bao giờ ghi `actorUserId=0`.
3. **`K-03` — Giới hạn kích thước `ViewState` trên `Admin/Problems.aspx:68-73` khi số bài toán lớn:**  
   Để phục vụ `RptProblems_ItemCommand`, thuộc tính `EnableViewState="false"` trên `rptProblems` đã được gỡ bỏ (`Admin/Problems.aspx:68-73`), khiến toàn bộ danh sách bài toán (kèm `data-adm-confirm` chứa `Title` tới 200 ký tự trên từng dòng) được tuần tự hóa vào `__VIEWSTATE`. Do chỉ Admin mới tạo được bài toán (không có nguồn spam công khai như đăng ký user ở `Users.aspx`), rủi ro DoS từ bên ngoài rất thấp; tuy nhiên nếu ngân hàng đề lên tới hàng nghìn bài, kích thước POST có thể chạm ngưỡng `maxRequestLength="1024"` (`Web.config:18, 64`) hoặc vượt mục tiêu `NF-09` (`ViewState <= 10 KB`). Khuyến nghị tắt `EnableViewState` cho `DifficultyBadge`/nội dung tĩnh hoặc chuyển sang phân trang server-side khi mở rộng quy mô.
4. **`K-04` — Rà soát thủ công NuGet trong `packages.config` của project web `BRIK`:**  
   Đợt kiểm tra này chạy với `-SkipPackages`, đồng thời `BRIK.csproj` dùng `packages.config` nên cần kiểm tra thủ công các package web (đặc biệt `HtmlSanitizer`, `Markdig`, `AngleSharp`, `Newtonsoft.Json`) trong Visual Studio → *Manage NuGet Packages*.

---

## 7. Hạng mục chưa kiểm tra được trong đợt audit này

- Chưa chạy `dotnet test` hay chạy ứng dụng thực tế trên IIS Express / LocalDB để kiểm chứng HTML render (`view-source`), hành vi runtime của `EventValidation`, và test đồng thời thực tế trên SQL Server cho `M-01`.
- Chưa kiểm tra lỗ hổng NuGet package (`-SkipPackages` và giới hạn của `packages.config` trong `BRIK.csproj`).
