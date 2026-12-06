# Audit bảo mật (Chế độ A) — Quản lý Người dùng & Quản lý Tag (Admin)

**Ngày audit:** 2026-12-06  
**Phạm vi:**
- UI & Master Page: `Admin/Users.aspx`, `Admin/Users.aspx.cs`, `Admin/Tags.aspx`, `Admin/Tags.aspx.cs`, `Admin/Admin.Master`, `Admin/Admin.Master.cs`
- Application: `BRIK.Application/Admin/AdminUserQueries.cs`, `AdminUserService.cs`, `AdminTagQueries.cs`, `AdminTagService.cs`, `BRIK.Application/Common/AdminAuthorization.cs`
- Infrastructure: `BRIK.Infrastructure/Persistence/ReadStores/EfAdminUserReadStore.cs`, `EfAdminTagReadStore.cs`, `BRIK.Infrastructure/Persistence/Repositories/UserRepository.cs`, `TagRepository.cs`, `UnitOfWork.cs`, `UserConfiguration.cs`
- Client & Cơ chế nền liên quan: `Scripts/admin.js` (`initUsersPage`, `initTagsPage`, `initConfirmActions`, `createPager`), `Scripts/site.js` (`initServerToasts`, `buildToast`), `Controls/FlashMessage.ascx(.cs)`, `Common/Flash.cs`, `Site.Master.cs`, `Global.asax.cs`, `Security/FormsAuthHelper.cs`, `Security/HttpCurrentUser.cs`, `Web.config`

**Phương pháp:** Đọc mã nguồn theo dòng dữ liệu (`request → control/ViewState → code-behind → Application → EF6/SQL → HTML/JS`) và chạy quét tĩnh `security-scan.ps1` (bao gồm kiểm tra NuGet SDK-style). Không sửa code sản phẩm, không chạy web runtime hay đụng database.

---

## 1. Tóm tắt kết quả

### Vòng 1 (Initial Audit)

| Mức độ | Số lượng | Ghi chú |
|---|---:|---|
| **Critical** | **0** | Không có bypass xác thực/phân quyền, SQLi, RCE |
| **High** | **0** | Không có IDOR, leo thang đặc quyền từ User thường, Stored XSS hay CSRF thao tác Admin |
| **Medium** | **2** | `M-01` (TOCTOU mất Admin cuối cùng khi 2 Admin thao tác đồng thời), `M-02` (DoS vượt giới hạn ViewState 1 MB trên `/Admin/Users.aspx`) |
| **Low** | **4** | `L-01` *(đã sửa vòng 2)*, `L-02` *(đã sửa vòng 2)* + `L-03`, `L-04` (tồn tại sẵn ở `Web.config` / `Site.Master.cs`) |
| **Khuyến nghị** | **3** | Không có kịch bản khai thác trực tiếp; khuyến nghị cải thiện độ sạch code & quy trình |

### Vòng 2 (Delta Audit — cập nhật `TemporaryLock`, thu hồi phiên F-09, `Trace`, focus UX)

| Mức độ | Phần bổ sung Vòng 2 | Tổng còn mở sau Vòng 2 | Ghi chú |
|---|---:|---:|---|
| **Critical** | **0** | **0** | — |
| **High** | **0** | **0** | — |
| **Medium** | **0 mới** | **2** | `M-01` *(cần lưu ý phạm vi nay gồm cả `TemporaryLockAsync`)*, `M-02` *(chưa sửa)* |
| **Low** | **1 mới** | **3** | Mới: `L-05` (dùng chung `LockedUntil` cho BR-20 và Admin `TemporaryLock` khiến 5 lần sai mật khẩu ép đăng xuất phiên đang mở). Đã đóng: `L-01`, `L-02`. Còn mở từ nền dự án: `L-03`, `L-04`. |

---

## 2. Kết quả chạy `security-scan.ps1`

Lệnh đã chạy: `powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-security/scripts/security-scan.ps1`  
Kết quả thô của script: **High = 11, Medium = 11, Low = 8** (exit code 1). Đã xác minh từng dòng liên quan:

| Mức (Script) | Rule & Vị trí | Kết quả xác minh |
|---|---|---|
| High | `Hard-coded secret in appSettings` — `AppSettings.secrets.config:3` | File bí mật local (`Seed:AdminPassword`), đã nằm trong `.gitignore:490` và `hiddenSegments` (`Web.config:67`). Chỉ là cấu hình dev local, không commit. |
| High (×10) | `Hard-coded password in connection string` — `AccountInputPatterns.cs:31`, `ChangePasswordRequest.cs:11-13`, `ProcessRunner.cs:200`, `RunnerCredentials.cs:23,29,49`, `AccountServiceTests.cs:148,172` | **False positive**: regex khớp tên biến/thuộc tính `Password`, ngoài phạm vi đợt audit này. |
| Medium (×9) | `Raw SQL API` — `BRIK.Tests/...` | **Ngoài phạm vi** (test integration EF, dùng `@p0` hoặc câu SQL tĩnh). |
| Medium (×2) | `ErrorPages.cs:145` (`Response.Write`), `Problems/Default.aspx.cs:107` | **Ngoài phạm vi** (`ErrorPages.cs` mã hóa qua `HttpUtility.HtmlEncode`). |
| **Low** | `Label.Text assignment` — `Admin/Tags.aspx.cs:311` (`lblNameError.Text = string.Empty;`) | **False positive (trong phạm vi)**: dòng 311 gán chuỗi rỗng; chỗ gán lỗi thực tế ở dòng `331` đã dùng `HttpUtility.HtmlEncode(message ?? string.Empty)`. Xem Khuyến nghị `K-01`. |
| Low (×7) | `Admin/TestCases.aspx*`, `Problems/Default.aspx:154`, `Problems/Detail.aspx:44,48` | **Ngoài phạm vi**. |
| NuGet check | Các project SDK-style (`Domain`, `Application`, `Infrastructure`, `JudgeWorker`, `Tests`) | **0 package có lỗ hổng** được báo từ `dotnet list package --vulnerable --include-transitive`. Lưu ý: `BRIK.csproj` dùng `packages.config` nên script không kiểm tra tự động được (xem Khuyến nghị `K-03`). |

---

## 3. Bản đồ bề mặt tấn công (Attack Surface)

| Trang / Handler | Cần đăng nhập? (`Web.config` + code) | Role yêu cầu | Đầu vào / Nguồn ID | Service có kiểm tra quyền & sở hữu/luật? | Dữ liệu nhạy cảm hiển thị / tác động |
|---|---|---|---|---|---|
| `GET /Admin/Users.aspx` (`Page_Load` → `LoadUsersAsync`) | Có (`<location path="Admin">`, `AdminMaster.Page_Init`) | `Admin` | Không nhận query/form ID | Có: `AdminUserQueries.GetUsersAsync` gọi `AdminAuthorization.RequireAdmin(_currentUser)` | Hiển thị `Id`, `UserName`, `Email`, `Role`, trạng thái khóa, thống kê nộp bài (không lấy `PasswordHash`, `FailedLoginCount`). |
| `POST /Admin/Users.aspx` (`RptUsers_ItemCommand` → `ExecuteUserActionAsync`) | Có + Anti-XSRF (`ViewStateUserKey`) + `EventValidation` | `Admin` | `CommandName` & `CommandArgument` (`targetUserId`) từ `LinkButton` trong MAC-signed ViewState | Có: `AdminUserService.SetLockAsync` / `ChangeRoleAsync` kiểm tra `RequireAdmin`, `targetUserId > 0`, tồn tại user, không tự khóa/tự đổi role, chặn khóa/hạ quyền Admin cuối cùng, `Enum.IsDefined`. | Khóa/mở khóa tài khoản, nâng User lên Admin hoặc hạ Admin xuống User. **Ghi nhận race condition `M-01` & ViewState DoS `M-02`.** |
| `GET /Admin/Tags.aspx` (`Page_Load` → `LoadTagsAsync`) | Có (`<location path="Admin">`, `AdminMaster.Page_Init`) | `Admin` | Không nhận query/form ID | Có: `AdminTagQueries.GetTagsAsync` gọi `AdminAuthorization.RequireAdmin(_currentUser)` | Danh sách `Id`, `Name`, `ProblemCount`, `CreatedAt`. |
| `POST /Admin/Tags.aspx` (`BtnSave_Click` → `SaveTagAsync`) | Có + Anti-XSRF + `EventValidation` | `Admin` | `txtTagName.Text` (ValidationGroup `AdminTag`, `ValidateRequest` bật), `EditingTagId` (`int?` từ MAC-signed ViewState) | Có: `AdminTagService.CreateAsync` / `RenameAsync` kiểm tra `RequireAdmin`, trim/rỗng/max 50 ký tự, trùng tên + unique index `IX_Tags_Name`. | Tạo tag mới hoặc đổi tên tag đang chọn. |
| `POST /Admin/Tags.aspx` (`BtnCancelEdit_Click`) | Có + Anti-XSRF | `Admin` | Không | Có: `LoadTagsAsync` gọi `AdminTagQueries.GetTagsAsync` (`RequireAdmin`). | Reset trạng thái sửa trong ViewState và tải lại danh sách. |
| `POST /Admin/Tags.aspx` (`RptTags_ItemCommand`: `EditTag` / `DeleteTag`) | Có + Anti-XSRF + `EventValidation` | `Admin` | `CommandName` & `CommandArgument` (`tagId`) từ `LinkButton` trong MAC-signed ViewState | Có: `EditTag` qua `AdminTagQueries.GetTagsAsync` (`RequireAdmin`); `DeleteTag` qua `AdminTagService.DeleteAsync` (`RequireAdmin`, `tagId > 0`, tồn tại tag). | Nạp tag vào form sửa hoặc xóa tag (cascade xóa liên kết `ProblemTags`, giữ nguyên `Problems`). |

---

## 4. Đánh giá chi tiết 4 hạng mục trọng tâm

### 4.1. Phân quyền đa tầng
- **Tầng 1 (`Web.config:32-39`):** `<location path="Admin">` khai báo `<allow roles="Admin" /><deny users="*" />`. Không có `MapPageRoute` nào trỏ vào `/Admin/*` có thể đi vòng qua `<location>`.
- **Làm tươi Role & thu hồi phiên bị khóa (`Global.asax.cs:33-42`, `Security/FormsAuthHelper.cs:112-140`, `EfAccountProfileReadStore.cs:156-180`):** Trên mọi request động (không phải static asset), `OnPostAuthenticateRequestAsync` đọc trạng thái hiện hành từ DB (`GetActiveUserStateAsync`):
  - Nếu `state == null || state.IsLocked` → `ClearPrincipal` hủy `.BRIKAUTH`, session bị xóa ngay lập tức.
  - Role đưa vào `ClaimsPrincipal` lấy từ `state.Role` trong DB (không tin role cũ lưu trong ticket). Do `PostAuthenticateRequest` chạy trước `UrlAuthorizationModule`, Admin bị hạ quyền hoặc bị khóa sẽ bị chặn ngay ở request kế tiếp.
- **Tầng 2 (`Admin/Admin.Master.cs:34-40, 83-90`):** `AdminMaster.Page_Init` kiểm tra `IsCurrentUserAdmin()` (`IsAuthenticated && IsInRole("Admin")`), ném `HttpException(404)` nếu không phải Admin.
- **Tầng 3 (Application Services & Queries):** Cả 4 class `AdminUserQueries`, `AdminUserService`, `AdminTagQueries`, `AdminTagService` đều gọi `AdminAuthorization.RequireAdmin(_currentUser)` ở dòng đầu tiên của mọi public method trước khi chạm repository/read store. Khi `ErrorType.Forbidden` hoặc `ErrorType.NotFound`, cả `Users.aspx.cs` (`:234, 297`) và `Tags.aspx.cs` (`:357`) đều ném `HttpException(404)` theo quy ước NF-24.
- **Kết luận mục 4.1:** Đạt yêu cầu phân quyền đa tầng; còn 1 điểm phòng thủ chiều sâu ở `AdminUserService` nếu `UserId` bị null (`L-01`).

### 4.2. Leo thang đặc quyền / tự khóa / mất Admin cuối cùng
- **Chặn tự khóa & tự mở khóa (`AdminUserService.cs:61-66`):** Kiểm tra `targetUserId == _currentUser.UserId.Value` trước nhánh `lockAccount`, nên Admin không thể tự khóa hay tự mở khóa (kể cả khi bị tạm khóa `LockedUntil` trong lúc còn phiên cũ) — trả về `Error.Validation(CannotLockSelf)`. Trên UI (`Users.aspx.cs:182-188, 205-212`), nút tự thao tác bị disable (`Enabled = false`).
- **Chặn tự đổi vai trò (`AdminUserService.cs:109-114`):** Kiểm tra `targetUserId == _currentUser.UserId.Value`, chặn cả tự hạ quyền lẫn tự đổi role, trả về `Error.Validation(CannotChangeOwnRole)`.
- **Kiểm tra enum `Role` không hợp lệ (`AdminUserService.cs:116-121`, `User.cs:129`):** Kiểm tra `!Enum.IsDefined(typeof(Role), newRole)` và gọi lại `Guard.DefinedEnum` ở Domain, ngăn gán giá trị `(Role)99` hoặc `(Role)0`. Ngoài ra `Users.aspx.cs:274-293` không đọc tên `Role` từ client mà ánh xạ cố định từ `CommandName` (`PromoteToAdmin` → `Role.Admin`, `DemoteToUser` → `Role.User`).
- **Bảo vệ Admin cuối cùng (`AdminUserService.cs:68-75, 123-130, 145-156`, `UserRepository.cs:50-53`):**
  - Với thao tác tuần tự, khóa hoặc hạ quyền một Admin đang hoạt động (`user.Role == Role.Admin && !user.IsLocked`) kiểm tra `CountActiveAdminsAsync() <= 1` (`Role == Role.Admin && !IsLocked`) và chặn với `Error.Conflict(LastActiveAdmin)`.
  - Nếu mục tiêu là Admin đã bị khóa sẵn (`IsLocked == true`), hạ xuống `User` không làm giảm số Admin hoạt động nên được phép (đúng thiết kế).
  - **Lỗ hổng phát hiện:** Khi 2 Admin đang hoạt động đồng thời gửi request chéo để khóa/hạ quyền lẫn nhau, kiểm tra `CountActiveAdminsAsync()` bị **TOCTOU race condition** dẫn tới còn 0 Admin hoạt động (`M-01`).

### 4.3. EventValidation, CommandArgument / ViewState Tampering & CSRF
- **CSRF / Anti-XSRF (`Site.Master.cs:77-116`):** `Page.ViewStateUserKey` được gắn với cookie `HttpOnly` `__AntiXsrfToken` (`SameSite=Lax`) và đối chiếu cả token lẫn `Context.User.Identity.Name` trong `Master_Page_PreLoad` trước khi chạy `Page_Load` hay bất kỳ sự kiện postback nào. Mọi thao tác thay đổi dữ liệu ở `Users.aspx` và `Tags.aspx` đều là POST postback (không có endpoint GET làm thay đổi trạng thái).
- **`EnableEventValidation` & `EnableViewStateMac`:** Không bị tắt trong `Web.config`, `Admin.Master`, `Users.aspx`, hay `Tags.aspx` (mặc định bật; trên .NET 4.7.2 `EnableViewStateMac` được cưỡng bức luôn bật).
- **`CommandName` & `CommandArgument` (`Users.aspx:120-139`, `Tags.aspx:148-169`):** Dùng `asp:LinkButton` trong `Repeater`; giá trị `CommandName` và `CommandArgument` nằm trong `ViewState` đã ký MAC (không lấy từ `__EVENTARGUMENT` hay `HiddenField` client). Với nút tự khóa/tự đổi role của chính Admin (`isSelf`), server đặt `button.Enabled = false` (`Users.aspx.cs:207`) nên ASP.NET không đăng ký `EventValidation` và từ chối xử lý nếu giả mạo `__EVENTTARGET`; phía `AdminUserService` vẫn kiểm tra lại độc lập.
- **`EditingTagId` & `EditingTagName` (`Tags.aspx.cs:41-51`):** Lưu trong `ViewState` đã ký MAC gắn `ViewStateUserKey`, client không thể sửa `EditingTagId` thành ID tag khác. Nếu tag đang sửa bị xóa từ tab khác trước khi bấm lưu, `AdminTagService.RenameAsync` trả `NotFound` và `Tags.aspx.cs` ném `HttpException(404)`.

### 4.4. XSS & An toàn hiển thị / client script
- **Markup `.aspx` (`Admin/Users.aspx`, `Admin/Tags.aspx`, `Admin/Admin.Master`):**
  - Mọi dữ liệu người dùng/Admin (`Item.UserName`, `Item.Email`, `Item.Name`, `Item.Id`, `data-username`, `data-email`, `data-name`, `CommandArgument`) đều dùng `<%#: %>` (HTML-encoded).
  - `litError`, `litFormTitle`, `litSaveBtnText`, `litBreadcrumbCurrent` đều dùng `<asp:Literal Mode="Encode" />`.
  - `lblNameError` (`Admin/Tags.aspx:62`) là `<asp:Label>`, nhưng `ShowFieldError` (`Tags.aspx.cs:331`) gọi `HttpUtility.HtmlEncode(...)` tường minh (và message lấy từ hằng của `AdminTagService`).
- **Thuộc tính `data-adm-confirm` & `Scripts/admin.js`:**
  - `Users.aspx.cs:170, 197` và `Tags.aspx.cs:114-123` gán `button.Attributes["data-adm-confirm"]` chứa `UserName` / `Tag.Name`. `WebControl.Attributes` render qua `HtmlTextWriter.AddAttribute(..., fEncode: true)` (`HttpUtility.HtmlAttributeEncode`), mã hóa `"`, `&`, `<` trong attribute nháy kép `"..."`, nên không thể thoát attribute kể cả khi tên chứa `'`, `"`, `<`, `>`.
  - `Scripts/admin.js:536-537` đọc bằng `confirmBtn.getAttribute('data-adm-confirm')` và truyền vào `window.confirm(message)` (hộp thoại văn bản thuần của trình duyệt, không parse HTML/JS).
  - Toàn bộ `Scripts/admin.js` (`createPager`, `initUsersPage`, `initTagsPage`, `initConfirmActions`, `initRefreshButtons`) không dùng `innerHTML`, `insertAdjacentHTML`, `document.write`, `eval` hay `RegExp(userInput)`; các node DOM tạo mới đều dùng `document.createTextNode` và `.textContent`.
- **Flash toast (`Admin/Tags.aspx.cs:207, 258`, `Admin/Users.aspx.cs:307`, `Common/Flash.cs`, `Controls/FlashMessage.ascx:5`, `Scripts/site.js:369, 447`):**
  - Dù tên tag có chứa `'`, `"`, `&` hoặc chuỗi dạng `a < b` (chuỗi `<script>` bị ASP.NET Request Validation chặn 400 ngay từ đầu vì `txtTagName` không tắt `ValidateRequestMode`), `FlashMessage.ascx:5` render `<%: NoticeText %>` (HTML-encoded), sau đó `Scripts/site.js:447` đọc `textEl.textContent` và `buildToast` (`Scripts/site.js:369`) gán vào `text.textContent = message` (DOM text node, không qua `innerHTML`). Khi tắt JS, alert fallback vẫn được `<%: NoticeText %>` mã hóa an toàn.
- **Hiển thị Tag ở các trang khác (`Admin/ProblemEdit.aspx.cs:291`, `Problems/Default.aspx:35-36, 207`, `Problems/Default.aspx.cs:296, 578`, `Problems/Detail.aspx:34`):** Đều đã mã hóa (`HttpUtility.HtmlEncode`, `<%#: %>`, `Uri.EscapeDataString`).

---

## 5. Chi tiết các lỗ hổng phát hiện

### [Medium] M-01 — Race condition (TOCTOU) ở cơ chế bảo vệ Admin cuối cùng có thể làm mất toàn bộ Admin

- **Vị trí:**
  - `BRIK.Application/Admin/AdminUserService.cs:68-75` (`SetLockAsync`)
  - `BRIK.Application/Admin/AdminUserService.cs:123-130` (`ChangeRoleAsync`)
  - `BRIK.Application/Admin/AdminUserService.cs:145-156` (`EnsureNotLastActiveAdminAsync`)
  - `BRIK.Infrastructure/Persistence/Repositories/UserRepository.cs:50-53` (`CountActiveAdminsAsync`)
  - `BRIK.Infrastructure/Persistence/Configurations/UserConfiguration.cs` (không có khóa/concurrency control đa dòng)
- **Nguyên nhân:** `EnsureNotLastActiveAdminAsync` đếm số Admin đang hoạt động bằng `SELECT COUNT(*) FROM dbo.Users WHERE Role = 2 AND IsLocked = 0` trong mức cô lập mặc định `READ COMMITTED`, rồi mới sửa entity `User` và gọi `_unitOfWork.SaveChangesAsync()`. Không có giao dịch mức `Serializable` hoặc khóa cập nhật (`UPDLOCK`/`HOLDLOCK`) bao trọn cả bước đếm và bước ghi. (Lưu ý: chỉ thêm `RowVersion` trên `User` cũng **không** ngăn được trường hợp này vì hai request sửa hai dòng `User` khác nhau).
- **Kịch bản khai thác:**
  1. Hệ thống hiện có 2 tài khoản Admin đang hoạt động: `admin1` (`Id = 1`) và `admin2` (`Id = 2`).
  2. Hai phiên Admin (ví dụ 2 Admin thao tác đồng thời hoặc kẻ tấn công chiếm được phiên `admin2` gửi song song với thao tác của `admin1`) cùng gửi `POST /Admin/Users.aspx` tại cùng thời điểm:
     - Request 1 (phiên `admin1`): `CommandName = LockUser` (hoặc `DemoteToUser`) nhắm vào `admin2` (`Id = 2`).
     - Request 2 (phiên `admin2`): `CommandName = LockUser` (hoặc `DemoteToUser`) nhắm vào `admin1` (`Id = 1`).
  3. Cả 2 request đều qua kiểm tra tự khóa/tự hạ quyền (vì mỗi request nhắm vào người kia), và đều gọi `CountActiveAdminsAsync()` trước khi request còn lại kịp commit → cả hai cùng nhận kết quả `2 > 1`.
  4. Cả 2 request gọi `SaveChangesAsync()` và commit thành công.
  5. **Hậu quả:** Cả `admin1` và `admin2` đều bị khóa (`IsLocked = true`) hoặc bị hạ xuống `Role.User`, hệ thống còn **0 Admin hoạt động**, vô hiệu hóa hoàn toàn quyền truy cập `/Admin/*` cho tới khi can thiệp trực tiếp vào CSDL.
- **Đề xuất sửa:**
  Thực thi khóa/hạ quyền Admin trong giao dịch mức `IsolationLevel.Serializable` (hoặc dùng `sp_getapplock` / truy vấn khóa hàng `WITH (UPDLOCK, HOLDLOCK)` ở tầng `Infrastructure` qua một method chuyên biệt của repository/UoW), đảm bảo tại một thời điểm chỉ một giao dịch kiểm tra số Admin hoạt động và cập nhật trạng thái Admin.
  ```csharp
  // Ý tưởng ở Infrastructure (ví dụ trong IUserRepository / AdminUserWriteStore):
  // BEGIN TRAN với IsolationLevel.Serializable (hoặc UPDLOCK + HOLDLOCK trên tập Admin)
  // 1) Đọc target User và COUNT(*) WHERE Role = Admin AND IsLocked = 0
  // 2) Nếu làm giảm số Admin hoạt động và count <= 1 -> rollback, trả Conflict(LastActiveAdmin)
  // 3) Cập nhật target User -> Commit
  ```
- **Kiểm chứng:** Viết test tích hợp `Category=Database` chạy 2 tác vụ đồng thời (`Task.WhenAll`) từ 2 `DbContext`/scope khác nhau (Admin 1 khóa Admin 2, Admin 2 khóa Admin 1): khẳng định đúng 1 tác vụ thành công và 1 tác vụ trả `LastActiveAdmin` (hoặc thất bại giao dịch an toàn), luôn còn `>= 1` Admin hoạt động trong DB.

---

### [Medium] M-02 — Tải toàn bộ danh sách User kèm `ViewState` của `rptUsers` gây DoS vượt ngưỡng 1 MB trên `/Admin/Users.aspx`

- **Vị trí:**
  - `Admin/Users.aspx:61-66` (`<asp:Repeater ID="rptUsers" ...>` giữ `EnableViewState="true"` mặc định)
  - `BRIK.Infrastructure/Persistence/ReadStores/EfAdminUserReadStore.cs:35-110` (`GetUsersAsync` tải toàn bộ `Users` không phân trang)
  - `Web.config:18` (`maxRequestLength="1024"`) và `Web.config:64` (`maxAllowedContentLength="1048576"`)
  - Điểm khuếch đại: `BRIK.Application/Accounts/AccountService.cs:70-151` (`/Account/Register.aspx` không có rate limit hay CAPTCHA)
- **Nguyên nhân:** `EfAdminUserReadStore.GetUsersAsync` đọc toàn bộ bảng `Users` vào bộ nhớ (kèm 2 truy vấn `GroupBy` trên toàn bảng `Submissions`), sau đó `Admin/Users.aspx` bind toàn bộ vào `rptUsers` để phân trang ở client (`Scripts/admin.js:570-597`). Vì `rptUsers` bật `ViewState` (để phục vụ `ItemCommand`), mỗi dòng user sinh thêm trạng thái của `PlaceHolder` và 2 `LinkButton` (bao gồm `CommandName`, `CommandArgument`, `CssClass`, `ToolTip`, thuộc tính `data-adm-confirm`) vào trường ẩn `__VIEWSTATE` gửi đi gửi lại trên mỗi postback.
- **Kịch bản khai thác:**
  1. Kẻ tấn công chưa đăng nhập chạy script đăng ký hàng loạt ~2.500–3.000 tài khoản rác qua `/Account/Register.aspx` (không bị rate limit ở `AccountService.RegisterAsync`).
  2. Admin mở `GET /Admin/Users.aspx`: server truy vấn toàn bộ user, render hàng nghìn dòng HTML và đóng gói toàn bộ trạng thái control của `rptUsers` vào `__VIEWSTATE`, khiến `__VIEWSTATE` vượt quá 1 MB (đồng thời vi phạm mục tiêu NF-09 `ViewState <= 10 KB` trong `SRS.md`).
  3. Khi Admin bấm bất kỳ nút thao tác nào (`Khóa`, `Mở khóa`, `Nâng Admin`, `Hạ User`), trình duyệt gửi POST mang theo `__VIEWSTATE` > 1.048.576 byte → vượt `maxRequestLength="1024"` / `maxAllowedContentLength="1048576"` ở `Web.config` và bị IIS/ASP.NET từ chối (HTTP 404.13/413/500).
  4. **Hậu quả:** Toàn bộ thao tác quản trị người dùng trên `/Admin/Users.aspx` bị tê liệt; Admin không thể khóa các tài khoản spam hoặc quản lý quyền qua giao diện web.
- **Đề xuất sửa:**
  1. Chuyển lọc/tìm kiếm/phân trang của `/Admin/Users.aspx` sang **server-side** (`Skip`/`Take`, `pageSize <= 50` hoặc `<= 100` trong `IAdminUserReadStore` và `AdminUserQueries`) thay vì nạp toàn bộ bảng vào DOM + ViewState.
  2. Giới hạn tần suất đăng ký theo IP ở `AccountService.RegisterAsync` (như đã khuyến nghị ở `docs/audits/audit-auth-fixes-t18-t21.md`).
- **Kiểm chứng:** Test `EfAdminUserReadStore` trả đúng `PagedResult<AdminUserListItemDto>` với `pageSize` tối đa 100; đo kích thước `__VIEWSTATE` của `/Admin/Users.aspx` khi DB có > 3.000 user vẫn duy trì `< 10 KB` và postback khóa user hoạt động bình thường.

---

### [Low] L-01 — `AdminUserService` không fail-closed nếu `ICurrentUser.UserId` null

- **Vị trí:** `BRIK.Application/Admin/AdminUserService.cs:61-66` (`SetLockAsync`), `109-114` (`ChangeRoleAsync`)
- **Nguyên nhân:** Điều kiện chặn tự thao tác dùng:
  ```csharp
  if (_currentUser.UserId.HasValue && targetUserId == _currentUser.UserId.Value)
  ```
  Trong khi `AdminAuthorization.RequireAdmin(_currentUser)` (`AdminAuthorization.cs:11-19`) chỉ kiểm tra `IsAuthenticated && IsAdmin`, không kiểm tra `UserId.HasValue`. Hiện tại ở web runtime `FormsAuthHelper.RestoreAndValidatePrincipalAsync` luôn gắn `NameIdentifier > 0`, nên trong vận hành bình thường `UserId` luôn có giá trị. Tuy nhiên xét riêng lớp Application (defense-in-depth), nếu `UserId` bị thiếu (`null`), kiểm tra tự khóa/tự hạ quyền bị bỏ qua âm thầm thay vì từ chối.
- **Kịch bản khai thác:** Nếu một caller nội bộ, bộ test, hoặc middleware xác thực mới trong tương lai khởi tạo `ICurrentUser` với `IsAuthenticated = true, IsAdmin = true, UserId = null` (ví dụ khi hệ thống có `>= 2` Admin), Admin gọi `SetLockAsync(ownId, true)` hoặc `ChangeRoleAsync(ownId, Role.User)` sẽ tự khóa/tự hạ quyền chính mình thành công, vượt qua luật nghiệp vụ GĐ-18.
- **Đề xuất sửa:** Fail-closed ngay sau `AdminAuthorization.RequireAdmin(_currentUser)`:
  ```csharp
  if (!_currentUser.UserId.HasValue || _currentUser.UserId.Value <= 0)
  {
      return Result.Failure(Error.Forbidden());
  }
  ```
- **Kiểm chứng:** Thêm unit test trong `AdminUserServiceTests` với `ICurrentUser { IsAuthenticated = true, IsAdmin = true, UserId = null }` gọi `SetLockAsync` và `ChangeRoleAsync` → khẳng định trả về `ErrorType.Forbidden` và `uow.SaveCount == 0`.

---

### [Low] L-02 — Thiếu ghi nhận nhật ký (trace log) cho các thao tác đặc quyền Admin (OWASP A09)

- **Vị trí:** `BRIK.Application/Admin/AdminUserService.cs:42-143`, `BRIK.Application/Admin/AdminTagService.cs:45-152`
- **Nguyên nhân:** Mặc dù bảng CSDL `AuditLog` (`F-45`) đã được chốt là **Won't** trong `SRS.md:527-528` (chấp nhận rủi ro Repudiation ở mức DB), ứng dụng vẫn có cơ chế `Trace` (`Common/ErrorLogger.cs`, `SubmissionJudgedLogHandler.cs`). Hiện tại khi Admin nâng quyền User lên Admin, hạ quyền Admin, khóa/mở khóa tài khoản hoặc xóa Tag, service không phát sinh log `Trace.TraceInformation` nào ghi nhận ai đã thực hiện thao tác nào, lên đối tượng nào, vào lúc nào.
- **Kịch bản khai thác:** Nếu một tài khoản Admin bị lộ phiên (hoặc một Admin lạm quyền) nâng quyền cho một tài khoản phụ (`PromoteToAdmin`) hoặc khóa tài khoản Admin khác rồi xóa dấu vết trên giao diện, quản trị viên hệ thống không có bất kỳ log server nào để truy vết thời điểm và tác nhân thực hiện thay đổi đặc quyền.
- **Đề xuất sửa:** Sau khi `_unitOfWork.SaveChangesAsync` thành công trong `AdminUserService` (và có thể thêm ở `AdminTagService`), ghi `Trace.TraceInformation` với `actorUserId`, `targetUserId` (hoặc `tagId`), hành động (`PromoteToAdmin`/`DemoteToUser`/`Lock`/`Unlock`) và không ghi mật khẩu/cookie/dữ liệu nhạy cảm. Đồng thời giữ phần giải thích giới hạn `F-45 Won't` trong báo cáo đồ án.
- **Kiểm chứng:** Kiểm tra thủ công/unit test `TraceListener` thấy dòng log khi `ChangeRoleAsync` / `SetLockAsync` thành công và không log nếu thao tác thất bại hoặc không đủ quyền.

---

### [Low] L-03 — `Content-Security-Policy` còn `'unsafe-inline'` và `'unsafe-eval'` (vấn đề nền toàn dự án)

- **Vị trí:** `Web.config:77`
- **Nguyên nhân:** Header `Content-Security-Policy` cấu hình `script-src 'self' 'unsafe-inline' 'unsafe-eval'`. Lý do kỹ thuật là Web Forms (`__doPostBack`, Validation Controls) sinh inline script và `eval`, nhưng điều này làm vô hiệu hóa lớp phòng thủ thứ hai của CSP nếu có lỗi XSS.
- **Kịch bản khai thác:** Nếu một lỗ hổng XSS xuất hiện trên bất kỳ trang nào cùng origin (hoặc trang Admin), CSP hiện tại vẫn cho phép kịch bản inline thực thi lệnh `javascript:__doPostBack(...)` trên `/Admin/Users.aspx` để nâng quyền kẻ tấn công lên Admin dưới quyền phiên của nạn nhân Admin.
- **Đề xuất sửa:** Giữ nguyên nhận định như các đợt audit trước: cân nhắc áp dụng CSP nonce cho script nội tuyến của Web Forms nếu có thời gian; nếu giữ nguyên để tương thích Web Forms Validation/PostBack, ghi rõ đánh đổi này vào phần hạn chế của báo cáo bảo mật.

---

### [Low] L-04 — Thiếu header `Strict-Transport-Security` (HSTS) và cookie `__AntiXsrfToken` không ép `Secure` tuyệt đối

- **Vị trí:** `Web.config:72-78` (`customHeaders`), `Site.Master.cs:89-95` (`Secure = Request.IsSecureConnection`)
- **Nguyên nhân:** `Web.config` chưa khai báo `Strict-Transport-Security`, và `Site.Master.cs:92` gán `Secure = Request.IsSecureConnection` cho cookie `__AntiXsrfToken` (nếu request đi qua HTTP thuần, thuộc tính này trở thành `false`, ghi đè `<httpCookies requireSSL="true" />` ở `Web.config:29`).
- **Kịch bản khai thác:** Nếu trình duyệt của Admin truy cập nhầm liên kết `http://` trước khi chuyển sang `https://` trong kịch bản tấn công mạng trung gian (SSL stripping), việc thiếu HSTS cho phép chặn request HTTP và đọc/gán cookie `__AntiXsrfToken` ở dạng cleartext (lưu ý cookie `.BRIKAUTH` vẫn an toàn hơn nhờ `requireSSL="true"` ở `Web.config:27`).
- **Đề xuất sửa:** Thêm `<add name="Strict-Transport-Security" value="max-age=31536000" />` vào `Web.config` (khi deploy HTTPS thật / `Web.Release.config`), và cân nhắc đặt `Secure = FormsAuthentication.RequireSSL && Request.IsSecureConnection` nhất quán với `FormsAuthHelper.cs:62` hoặc `true` trên môi trường HTTPS bắt buộc.

---

## 6. Khuyến nghị (không có kịch bản khai thác)

1. **`K-01` — Thống nhất dùng `<asp:Literal Mode="Encode" />` thay cho `<asp:Label>` ở `Admin/Tags.aspx:62`:** Hiện `ShowFieldError` (`Admin/Tags.aspx.cs:331`) đã gọi `HttpUtility.HtmlEncode` đúng cách, nhưng đổi sang `Literal Mode="Encode"` giúp tuân thủ đúng quy ước ở `CLAUDE.md` và loại bỏ cảnh báo giả ở `security-scan.ps1` (`Admin/Tags.aspx.cs:311`).
2. **`K-02` — Cân nhắc phân trang server-side cho `/Admin/Tags.aspx` (`EfAdminTagReadStore.cs:27-38`):** Tương tự `Users.aspx`, dù chỉ Admin mới tạo được tag nên rủi ro DoS thấp hơn nhiều, việc tắt ViewState hoặc phân trang server-side giúp giữ kích thước ViewState gọn nhẹ (NF-09).
3. **`K-03` — Rà soát NuGet trong `packages.config` của project web `BRIK`:** Vì `BRIK.csproj` dùng `packages.config`, công cụ `dotnet list package --vulnerable` không quét được các package riêng của project web (`Markdig`, `HtmlSanitizer`, `Microsoft.CodeDom.Providers.DotNetCompilerPlatform`, v.v.); cần kiểm tra thủ công trong Visual Studio → *Manage NuGet Packages*.

---

## 7. Hạng mục chưa kiểm tra được trong đợt audit này

- Chưa chạy ứng dụng web thực tế trên IIS Express / LocalDB để kiểm chứng HTML render (`view-source`), hành vi runtime của `HttpRequestValidationException` với `Tag.Name`, và test concurrency thực tế với SQL Server.
- Chưa chạy `dotnet test` trong phiên audit này (chỉ đọc code và các test hiện có trong `BRIK.Tests`).
- Chưa quét tự động lỗ hổng cho các package khai báo trong `packages.config` của `BRIK.csproj`.

---

## 8. Audit bổ sung Vòng 2 (Delta Security Audit — 2026-12-06)

### 8.1. Phạm vi thay đổi đã kiểm tra
- `BRIK.Domain/Entities/User.cs:119-129` (`TemporaryLock`) & `BRIK.Domain/Interfaces/IUserRepository.cs:27-28` (`CountActiveAdminsAsync(DateTime nowUtc, CancellationToken)`)
- `BRIK.Infrastructure/Persistence/ReadStores/EfAccountProfileReadStore.cs:156-181` (`GetActiveUserStateAsync`), `EfAdminUserReadStore.cs:103-104`, `UserRepository.cs:50-57`
- `BRIK.Application/Admin/AdminUserService.cs:20, 52-255` (`TemporaryLockAsync`, `RequireAdminActor`, `EnsureNotLastActiveAdminAsync(nowUtc, ct)`, `CanSignIn(now)`, `Trace.TraceInformation`) & `AdminTagService.cs:84-87, 134-137, 165-168, 205-208` (`Trace.TraceInformation`)
- `Admin/Users.aspx:27-71, 154, 177-209` & `Admin/Users.aspx.cs:60-70, 86-89, 120-207, 249-264, 352-458, 511-533` (`pnlTempLockCard`, `TempLockUserId`/`TempLockUserName`, `ddlTempLockDuration`, `BeginTempLockAsync`, `BtnConfirmTempLock_Click`, `btnClearTempLock`, `GetStatusTooltip`)
- `Admin/Tags.aspx:33` & `Admin/Tags.aspx.cs:160, 198-205, 227, 233-243, 261-268, 297, 319-328, 387-393` (`pnlTagFormPanel` + `DefaultButton`, `ThrowIfForbidden`)
- `Scripts/admin.js:652-685, 698` (`initEditingFormFocus`)

Kết quả chạy lại `security-scan.ps1 -SkipPackages` trên mã nguồn mới: **High = 11, Medium = 12, Low = 8**. Không phát sinh cảnh báo thật nào trong phần delta (`Admin/Tags.aspx.cs:343` chỉ là `lblNameError.Text = string.Empty;` tương ứng dòng `311` ở vòng 1).

### 8.2. Đánh giá các điểm kiểm tra đặc biệt Vòng 2

1. **Thu hồi phiên F-09 khi bị Admin tạm khóa (hiệu lực ở request kế tiếp):** **Đạt.**
   - Khi Admin xác nhận tạm khóa (`AdminUserService.TemporaryLockAsync` → `User.TemporaryLock`), `User.LockedUntil` được lưu bằng `now + durationMinutes` (`AdminUserService.cs:151`, `User.cs:128`).
   - Ở **ngay request động kế tiếp** của người dùng bị khóa, `Global.OnPostAuthenticateRequestAsync` (`Global.asax.cs:33-42`) gọi `FormsAuthHelper.RestoreAndValidatePrincipalAsync` (`FormsAuthHelper.cs:128-136`) → `EfAccountProfileReadStore.GetActiveUserStateAsync` (`EfAccountProfileReadStore.cs:158-168`):
     ```csharp
     IsLocked = u.IsLocked || (u.LockedUntil.HasValue && u.LockedUntil.Value > utcNow)
     ```
   - Khi `state.IsLocked == true`, `FormsAuthHelper` gọi `StreakContext.Clear(context)` và `ClearPrincipal(context)` (`SignOut` + `Session.Abandon()` + xóa cookie `.BRIKAUTH` và `ASP.NET_SessionId` + gán `GenericPrincipal` ẩn danh) **trước** `AuthorizeRequest` (`UrlAuthorizationModule`), nên người dùng/Admin bị khóa lập tức mất phiên trên cả `/Admin/*`, `/Submissions/*`, `/Account/Profile.aspx` lẫn các thao tác yêu cầu đăng nhập (nộp bài, bình luận).
   - *Lưu ý:* Static asset (`.css`, `.js`, ảnh…) bỏ qua kiểm tra DB (`FormsAuthHelper.IsStaticAssetRequest`), không ảnh hưởng dữ liệu bảo mật; tuy nhiên việc dùng chung cột `LockedUntil` với BR-20 làm phát sinh phát hiện `L-05`.

2. **Chống tampering `TempLockUserId` & `ddlTempLockDuration`, `EventValidation`, self-lock, Admin cuối cùng và XSS:** **Đạt (trừ `M-01` & `M-02` còn mở từ Vòng 1).**
   - **`TempLockUserId` / `TempLockUserName` trong ViewState (`Users.aspx.cs:60-70, 398-403, 415-422`):** Bảo vệ bởi `EnableViewStateMac` (bắt buộc bật trên .NET 4.7.2) kết hợp `ViewStateUserKey` (`Site.Master.cs:98` gắn `__AntiXsrfToken` + `UserName`). Client không thể sửa `TempLockUserId` sang ID tài khoản khác nếu không có `machineKey`. `BeginTempLockAsync` (`Users.aspx.cs:352-406`) cũng kiểm tra lại tồn tại user, không phải self và `!target.IsLocked` từ DB trước khi gán ViewState.
   - **`ddlTempLockDuration` & `EventValidation` (`Users.aspx:41-46`, `Users.aspx.cs:424-430`, `AdminUserService.cs:20, 126-131`):** `EnableEventValidation` giữ bật nên ASP.NET từ chối mọi giá trị ngoài `{60, 1440, 10080, 43200}` ngay ở tầng Web Forms; ngay cả khi gọi trực tiếp service, `TemporaryLockAsync` vẫn giới hạn `0 < durationMinutes <= MaxTemporaryLockMinutes` (`525600` phút = 1 năm) và `User.TemporaryLock` kiểm tra `lockedUntilUtc > now`, tránh tràn `DateTime` hoặc khóa âm.
   - **Self-lock & Last active Admin tuần tự (`AdminUserService.cs:119-147`, `UserRepository.cs:50-57`):** `TemporaryLockAsync` chặn `targetUserId == _currentUser.UserId.Value` (`CannotLockSelf`), đồng thời `CountActiveAdminsAsync(nowUtc)` loại trừ cả Admin đang bị `IsLocked` lẫn Admin đang bị tạm khóa (`LockedUntil > nowUtc`) và gọi `EnsureNotLastActiveAdminAsync(now, ct)` khi `user.Role == Role.Admin && user.CanSignIn(now)`. Nút `btnBeginTempLock` và `btnClearTempLock` cho chính mình trên `Users.aspx.cs:135, 257-260` đều bị vô hiệu hóa (`Enabled = false` / `Visible = false`).
   - **XSS & Client DOM (`Users.aspx:30, 154`, `Users.aspx.cs:199-207, 452-455, 517-521`, `Tags.aspx:33`, `Tags.aspx.cs:319-328`, `Scripts/admin.js:652-685`):**
     - Tiêu đề `"Tạm khóa tài khoản: {0} (#{1})"` gán vào `<asp:Literal ID="litTempLockTitle" runat="server" Mode="Encode" />` (`Users.aspx:30`), nên tự động HTML-encode mọi ký tự `'`, `"`, `<`, `>`, `&`.
     - Tooltip trạng thái `title="<%#: GetStatusTooltip(Item) %>"` (`Users.aspx:154`) dùng `<%#: %>` và chỉ chứa timestamp.
     - Thông báo `Flash.Set` (`Users.aspx.cs:452-455`) dùng `ListItem.Text` tĩnh + số nguyên `targetUserId`, qua `FlashMessage.ascx:5` (`<%: %>`) và `Scripts/site.js:369` (`.textContent`).
     - `Scripts/admin.js:652-685` (`initEditingFormFocus`) chỉ gọi `scrollIntoView` / `focus` / `select` trên selector cố định `.adm-form-card[data-adm-editing="true"]`, không dùng `innerHTML`, `eval` hay đọc dữ liệu người dùng.
   - **Thay đổi `ThrowIfForbidden` ở `Tags.aspx.cs` (`:160, 198-205, 227, 233-243, 261-268, 387-393`):** Khi không phải Admin (`ErrorType.Forbidden`) vẫn ném `HttpException(404)`; riêng `ErrorType.NotFound` (tag bị Admin khác xóa đồng thời) reset form và hiển thị thông báo nội tuyến qua `litError` (`Mode="Encode"`) — an toàn vì chỉ Admin đã xác thực mới vào được trang và đã có quyền xem danh sách tag.

### 8.3. Trạng thái các phát hiện Vòng 1 & Phát hiện mới Vòng 2

- **Đã đóng ở Vòng 2:**
  - **`L-01` (Đã sửa):** `AdminUserService.RequireAdminActor()` (`AdminUserService.cs:228-242`) đã fail-closed khi `!_currentUser.UserId.HasValue || _currentUser.UserId.Value <= 0`, áp dụng cho cả `SetLockAsync`, `TemporaryLockAsync` và `ChangeRoleAsync`.
  - **`L-02` (Đã sửa):** `AdminUserService.cs:98-102, 159-163, 220-224` và `AdminTagService.cs:84-87, 134-137, 165-168` đều đã ghi `Trace.TraceInformation` với `actorUserId`, hành động và `targetUserId`/`targetTagId` dạng số nguyên (không chứa PII/mật khẩu/tên tag gây log injection).
- **Vẫn còn mở từ Vòng 1:**
  - **`M-01` (Vẫn mở — mở rộng thêm nhánh `TemporaryLockAsync`):** Nếu 2 Admin đang hoạt động gửi đồng thời request khóa, tạm khóa (`AdminUserService.cs:140-158`) hoặc hạ quyền chéo lẫn nhau, `CountActiveAdminsAsync(nowUtc)` (`UserRepository.cs:50-57`) ở mức cô lập `READ COMMITTED` vẫn có thể cùng trả `2 > 1` trước khi commit, làm còn 0 Admin hoạt động.
  - **`M-02` (Vẫn mở):** `Admin/Users.aspx:108-113` vẫn tải toàn bộ user và bật ViewState mặc định trên `rptUsers` (nay mỗi dòng có thêm `btnBeginTempLock` và `btnClearTempLock`), nên rủi ro vượt `maxRequestLength="1024"` khi bị spam đăng ký vẫn giữ nguyên.
  - **`L-03`, `L-04` (Vẫn mở — cấu hình nền toàn dự án):** `Web.config:77`, `Web.config:72-78`, `Site.Master.cs:89-95`.

#### [Low] L-05 — Dùng chung `LockedUntil` cho khóa đăng nhập sai (BR-20) và khóa tạm Admin cho phép kẻ tấn công ép hủy phiên đang hoạt động của user/Admin

- **Vị trí:**
  - `BRIK.Domain/Entities/User.cs:38, 87-91, 119-129` (`RegisterFailedLogin` và `TemporaryLock` cùng ghi vào `LockedUntil`)
  - `BRIK.Infrastructure/Persistence/ReadStores/EfAccountProfileReadStore.cs:167` (`IsLocked = u.IsLocked || (u.LockedUntil.HasValue && u.LockedUntil.Value > utcNow)`)
  - `Security/FormsAuthHelper.cs:131-136` (`ClearPrincipal` khi `state.IsLocked == true`)
  - `BRIK.Application/Accounts/AccountService.cs:161, 199-207` (IP rate limit 20 lần / 15 phút; 5 lần sai khóa tài khoản 15 phút)
- **Nguyên nhân:** `EfAccountProfileReadStore.GetActiveUserStateAsync` không phân biệt được `LockedUntil` do **Admin tạm khóa** (`TemporaryLockAsync`) với `LockedUntil` do **người ngoài nhập sai mật khẩu 5 lần** (`RegisterFailedLogin`). Do đó cơ chế thu hồi phiên tức thì (F-09) cũng kích hoạt mỗi khi ai đó cố tình nhập sai mật khẩu 5 lần cho một tài khoản đang đăng nhập.
- **Kịch bản khai thác:**
  1. Kẻ tấn công chưa đăng nhập lấy `UserName` công khai (ví dụ của một người dùng hoặc Admin `admin1` từ Bảng xếp hạng / Bình luận).
  2. Khi nạn nhân đang đăng nhập và sử dụng hệ thống (chẳng hạn Admin đang thao tác trên `/Admin/Users.aspx` hoặc thí sinh đang chuẩn bị nộp bài), kẻ tấn công gửi 5 request `POST /Account/Login.aspx` với `txtUserName = <nạn nhân>` và mật khẩu sai bất kỳ (dưới ngưỡng 20 lần/15 phút theo IP của `MemoryRateLimiter`).
  3. `AccountService.LoginAsync` gọi `user.RegisterFailedLogin(now)` đặt `LockedUntil = now + 15 phút`.
  4. Ngay ở request động kế tiếp của nạn nhân, `EfAccountProfileReadStore.GetActiveUserStateAsync` trả về `IsLocked = true`, khiến `FormsAuthHelper.RestoreAndValidatePrincipalAsync` lập tức hủy `.BRIKAUTH` và `Session` của nạn nhân và chặn đăng nhập lại trong 15 phút. Kẻ tấn công có thể lặp lại chu kỳ này sau mỗi 15 phút (hoặc từ các IP khác nhau).
- **Đề xuất sửa:**
  - **Phương án triệt để (cần migration):** Tách riêng cột/cờ cho khóa Admin (ví dụ `AdminLockedUntil` hoặc `SessionRevokedAt` / `SecurityStamp`) khỏi `FailedLoginLockedUntil` của BR-20; chỉ thu hồi phiên đang hoạt động khi Admin khóa (`IsLocked` hoặc `AdminLockedUntil > utcNow`), còn BR-20 chỉ chặn đăng nhập mới (`CanSignIn`).
  - **Phương án chấp nhận rủi ro (nếu không đổi schema):** Ghi nhận rõ đây là hành vi chấp nhận được (bảo vệ tài khoản khi có dấu hiệu brute-force bằng cách chấm dứt phiên hiện hữu trong 15 phút) vào phần hạn chế của báo cáo đồ án.
- **Kiểm chứng:** Test tích hợp xác minh Admin `TemporaryLockAsync` thu hồi phiên ở request kế tiếp trong khi 5 lần sai mật khẩu trên `/Account/Login.aspx` chỉ chặn đăng nhập mới mà không hủy phiên hợp lệ đang hoạt động (nếu tách cột), hoặc ghi nhận trong tài liệu nếu chấp nhận trade-off.
