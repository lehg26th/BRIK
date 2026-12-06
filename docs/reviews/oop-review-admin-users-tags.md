# Review OOP & Kiến trúc: Admin Users (`/Admin/Users.aspx`) & Admin Tags (`/Admin/Tags.aspx`) (Chế độ A)

- **Ngày:** 2026-12-06
- **Người review:** oop-reviewer (Giảng viên & Kiến trúc sư phần mềm)
- **Phạm vi review trực tiếp:**
  - Domain: `BRIK.Domain/Interfaces/IUserRepository.cs`
  - Application: `BRIK.Application/Abstractions/{IAdminUserReadStore,IAdminTagReadStore}.cs`, `BRIK.Application/Admin/{AdminUserErrorCodes,AdminUserListItemDto,AdminUserQueries,AdminUserService,IAdminUserQueries,IAdminUserService,AdminTagErrorCodes,AdminTagListItemDto,AdminTagQueries,AdminTagService,IAdminTagQueries,IAdminTagService,SaveAdminTagRequest}.cs`, `BRIK.Application/DependencyInjection.cs`
  - Infrastructure: `BRIK.Infrastructure/Persistence/Repositories/UserRepository.cs`, `BRIK.Infrastructure/Persistence/ReadStores/{EfAdminUserReadStore,EfAdminTagReadStore}.cs`, `BRIK.Infrastructure/DependencyInjection.cs`
  - Web UI & Assets: `Admin/{Users.aspx,Users.aspx.cs,Users.aspx.designer.cs,Tags.aspx,Tags.aspx.cs,Tags.aspx.designer.cs,Admin.Master,Admin.Master.cs,Admin.Master.designer.cs}`, `Scripts/admin.js`, `Content/css/admin.css`
- **Đọc thêm để đối chiếu ngữ cảnh (không sửa/không chấm ngoài phạm vi):** `BRIK.Domain/Entities/{User,Tag}.cs`, `BRIK.Domain/Enums/Role.cs`, `BRIK.Domain/Common/{Guard,DomainErrorCodes}.cs`, `BRIK.Application/Common/{AdminAuthorization,DomainErrorMessages,Result,Error}.cs`, `BRIK.Application/Admin/{AdminProblemService,AdminProblemQueries,AdminTestCaseService}.cs`, `BRIK.Application/Accounts/{AccountProfileService,AccountService}.cs`, `BRIK.Application/Submissions/SubmissionService.cs`, `BRIK.Infrastructure/Persistence/{AppDbContext,UnitOfWork}.cs`, `BRIK.Infrastructure/Persistence/Configurations/{UserConfiguration,TagConfiguration,ProblemConfiguration}.cs`, `BRIK.Infrastructure/Persistence/Repositories/TagRepository.cs`, `App_Start/{DependencyConfig,ScopedWebObjectActivator}.cs`, `Security/{FormsAuthHelper,HttpCurrentUser}.cs`, `Common/{Flash,SubmissionDisplay,ValidationDisplay,SubmitButton}.cs`, `Global.asax.cs`, `Web.config`, `BRIK.csproj`, `BRIK.Tests/Application/Admin/{AdminUserServiceTests,AdminUserQueriesTests,AdminTagServiceTests,AdminTagQueriesTests}.cs`, `docs/specs/SRS.md`.

---

## 1. Kết quả `check-architecture.ps1`

```text
WARN  [XSS] Problems\Default.aspx:120 unencoded data-binding <%# %> -> use <%#: %>
Architecture check PASSED (1 warning(s)).
```

- **Trạng thái:** **PASSED** (`0` violation, `1` warning).
- Warning duy nhất nằm ở `Problems\Default.aspx:120` (ngoài phạm vi thay đổi lần này).
- Toàn bộ file thuộc phạm vi Admin Users & Admin Tags đạt **0 violation và 0 warning**: không có `using System.Data.Entity` hay `AppDbContext` trong code-behind, không có `<%= %>` thiếu encode với dữ liệu người dùng, không có `static` mutable field trong Page/MasterPage, và tất cả trang/code-behind/designer mới đều đã khai báo đầy đủ trong `BRIK.csproj`.

---

## 2. Bảng kiểm tra Web Forms, OOP & Ràng buộc kỹ thuật

| Tiêu chí | Kết quả | Bằng chứng & Nhận xét |
|---|---|---|
| Code-behind mỏng, không chứa nghiệp vụ/EF | **Đạt** | `Admin/Users.aspx.cs` và `Admin/Tags.aspx.cs` không tham chiếu `System.Data.Entity`, `AppDbContext`, hay `BRIK.Infrastructure`. Mọi thao tác đọc/ghi, kiểm tra quyền Admin, chặn tự khóa/tự đổi quyền, chặn khóa/hạ Admin cuối cùng, và kiểm tra trùng tên tag đều nằm ở `AdminUserQueries`, `AdminUserService`, `AdminTagQueries`, `AdminTagService`. Tuy nhiên `ExecuteUserActionAsync` (47 dòng) và `LoadUsersAsync` (41 dòng) trong `Users.aspx.cs` hơi dài hơn ngưỡng 30 dòng của `SKILL.md` (xem **M-5**). |
| Bind entity trực tiếp lên UI | **Đạt (Không)** | `rptUsers` bind `ItemType="BRIK.Application.Admin.AdminUserListItemDto"` (`Admin/Users.aspx:64`); `rptTags` bind `ItemType="BRIK.Application.Admin.AdminTagListItemDto"` (`Admin/Tags.aspx:112`). Không để lộ `PasswordHash`, `FailedLoginCount`, hay entity Domain ra UI. |
| `static` field nguy hiểm / `Session` làm biến toàn cục | **Đạt (Không)** | `Users.aspx.cs:23-26`, `Tags.aspx.cs:22-23`, `Admin.Master.cs:16` chỉ có `private const string`. Không dùng `Session` để giữ state nghiệp vụ hay identity (chỉ dùng `Flash.Set` qua `Common/Flash.cs` như các trang Admin khác; `EditingTagId`/`EditingTagName` ở `Tags.aspx.cs:41-51` dùng `ViewState` có MAC bảo vệ mặc định). |
| DI & Lifetime | **Đạt** | `Users` (`Users.aspx.cs:36-48`) và `Tags` (`Tags.aspx.cs:32-39`) chỉ có 1 constructor `public` (cùng `protected` ctor cho Web Forms), tương thích `ScopedWebObjectActivator` (`App_Start/ScopedWebObjectActivator.cs:58-64`). `BRIK.Application/DependencyInjection.cs:28-31` và `BRIK.Infrastructure/DependencyInjection.cs:39-40` đăng ký tất cả Query/Service/ReadStore mới là `Scoped` — khớp với `AppDbContext` và `ICurrentUser` (`Scoped`), không có captive dependency. |
| C# 7.3 compliance | **Đạt** | Không dùng `record`, `init`, `using var`, switch expression, target-typed `new()`, collection expression `[]` hay nullable reference types. Toàn bộ cú pháp (`out` var ở `TryParse`, `Array.Empty<T>()`, `switch`/`if-else` truyền thống, `throw new ArgumentNullException("...")`) tương thích C# 7.3 và CodeDom 2.0.1 (`Web.config:146`). |
| Null checks & Defensive coding | **Đạt phần lớn** | Constructor ở mọi Query/Service/ReadStore đều có `ArgumentNullException` guard. `AdminTagService.ValidateAndNormalizeName` xử lý an toàn khi `request == null` hoặc `request.Name == null` (`AdminTagService.cs:156`). Điểm cần vá: `_currentUser.UserId == null` ở `AdminUserService.cs:61,109` (xem **H-1**) và thiếu `if (_queries == null)` trong `Tags.aspx.cs:211-214` (xem **L-2**). |
| N+1 query ở `EfAdminUserReadStore` & `EfAdminTagReadStore` | **Đạt (Không N+1)** | `EfAdminUserReadStore.GetUsersAsync` (`:31-111`) dùng cố định **3 câu SQL** `AsNoTracking()` (`Users`, `SolvedCount` via `Join+Distinct+GroupBy`, `SubmissionCount` via `GroupBy`) chạy tuần tự rồi ghép bằng `Dictionary<int, int>` (`O(1)` roundtrip). `EfAdminTagReadStore.GetTagsAsync` (`:25-41`) chạy **1 câu SQL duy nhất** (correlated `Count` nằm trong `.Select()` trước `.ToListAsync()`). Lưu ý nhỏ về SQL plan xem **L-1**. |
| Mã hóa HTML & Defense-in-depth | **Đạt** | Mọi binding trong `Users.aspx` và `Tags.aspx` dùng `<%#: %>`, `Literal Mode="Encode"`, hoặc `HttpUtility.HtmlEncode` (`Tags.aspx.cs:331`). `Scripts/admin.js:141-325` chỉ dùng `createTextNode`/`textContent`, không dùng `innerHTML`. Phân quyền có 3 lớp: `Web.config:32-39` → `Admin.Master.cs:37-40` → `AdminAuthorization.RequireAdmin` trong từng service/query. |
| Async & EF6 concurrency | **Đạt** | Trang đặt `Async="true"`, dùng `RegisterAsyncTask(new PageAsyncTask(...))`, truyền `CancellationToken`, không gọi `.Result`/`.Wait()`. Các truy vấn EF6 trong cùng request chạy tuần tự với `await` (không dùng `Task.WhenAll` trên cùng scoped `AppDbContext`). |

---

## 3. Điểm thiết kế tốt (Điểm cộng)

1. **Tách Read/Write rõ ràng (CQRS-lite) và ranh giới layer sạch:**
   - Tách riêng `IAdminUserQueries` / `IAdminUserReadStore` (truy vấn thống kê + `AsNoTracking()`) khỏi `IAdminUserService` / `IUserRepository` (thay đổi trạng thái aggregate `User` và `IUnitOfWork`). Tương tự cho `AdminTagQueries` / `AdminTagService`.
   - `IUserRepository.CountActiveAdminsAsync` (`BRIK.Domain/Interfaces/IUserRepository.cs:27`) được đặt đúng chỗ ở interface repository (hỗ trợ invariant tập hợp aggregate trên write-side) thay vì rò truy vấn EF ra Application hay UI.
2. **Đóng gói đúng quy tắc DDD giữa Domain và Application:**
   - `User` giữ `private set` cho `Role`, `IsLocked`, `LockedUntil` và chỉ cho đổi qua `Lock()`, `Unlock()`, `ChangeRole(Role)` (`BRIK.Domain/Entities/User.cs:113-130`).
   - Luật phụ thuộc ngữ cảnh tác nhân ("không tự khóa/tự hạ quyền chính mình") và luật liên-aggregate ("không khóa/hạ Admin hoạt động cuối cùng") được đặt đúng ở `AdminUserService` thay vì nhồi vào `User` entity hoặc code-behind (`BRIK.Application/Admin/AdminUserService.cs:14-16`).
3. **Không bị N+1 query ở ReadStore và đồng bộ quy tắc thống kê `BR-10` / `GĐ-09`:**
   - `EfAdminUserReadStore.GetUsersAsync` (`:57-85`) tách truy vấn tổng hợp `SolvedCount` (loại `ProblemStatus.Draft`, tính distinct `(UserId, ProblemId)` khi `Submit` + `Accepted`) và `SubmissionCount` (loại `Run` và `InternalError`) khớp hoàn toàn với `EfAccountProfileReadStore.cs:60-105`.
   - Dùng `IClock.UtcNow` trong `EfAdminUserReadStore` (`:33,103`) và `AdminTagService` (`:68`) giúp dễ test theo thời gian giả lập.
4. **Xử lý trùng tên Tag 2 lớp (pre-check + unique index fallback) & PRG Pattern:**
   - `AdminTagService` (`:60,77,112,126,174-185`) vừa kiểm tra `ExistsByNameAsync(name, excludeTagId, ...)` trước khi lưu, vừa bắt `UniqueConstraintViolationException` từ `UnitOfWork` (`SQL 2601/2627`) để trả `Error.Conflict(AdminTagErrorCodes.NameDuplicate, ...)` khi có race condition lúc tạo/đổi tên tag.
   - Cả `Admin/Users.aspx.cs:307-309` và `Admin/Tags.aspx.cs:207-208,255-259,349-353` đều áp dụng mẫu **Post-Redirect-Get (PRG)** kèm `Flash.Set` sau thao tác ghi thành công, tránh lỗi resubmit khi F5 và đồng bộ lại dữ liệu bảng mới nhất.
5. **Tái sử dụng JS/CSS hợp lý theo YAGNI/KISS:**
   - `Scripts/admin.js:133-334,518-542` tái sử dụng `createPager` và nâng `initConfirmActions` dùng chung cho `.adm-content` thay vì viết bộ phân trang và hộp xác nhận riêng cho từng trang.

---

## 4. Phát hiện cần lưu ý (Cao → Thấp)

### [Cao] H-1: `BRIK.Application/Admin/AdminUserService.cs:61-66,109-114` — Self-guard bỏ qua nếu `UserId` null, và `SetLockAsync(..., lockAccount: false)` cho chính mình trả sai mã/thông báo `CannotLockSelf`

```csharp
// BRIK.Application/Admin/AdminUserService.cs:61-66
if (_currentUser.UserId.HasValue && targetUserId == _currentUser.UserId.Value)
{
    return Result.Failure(Error.Validation(
        AdminUserErrorCodes.CannotLockSelf,
        CannotLockSelfMessage));
}
```

- **Vi phạm:** Sai logic điều kiện biên & contract API (`SetLockAsync(targetUserId, bool lockAccount)`), thiếu phòng vệ ở tầng Application.
- **Hậu quả:**
  1. **Sai ngữ nghĩa khi `lockAccount == false`:** Nếu gọi `SetLockAsync(selfId, false)` (mở khóa chính mình, ví dụ trong trường hợp session Admin đang mở nhưng tài khoản bị `TempLocked` ở trình duyệt khác), service vẫn trả về `AdminUserErrorCodes.CannotLockSelf` với thông báo *"Không thể tự khóa tài khoản của chính mình."* dù hành động yêu cầu là **mở khóa**. *(Lưu ý: `BRIK.Tests/Application/Admin/AdminUserServiceTests.cs:91-110` hiện đang assert `CannotLockSelf` cho cả `true` và `false`; cần chốt rõ chính sách: hoặc chỉ cấm tự **khóa** `if (lockAccount && isSelf)`, hoặc tách mã/thông báo riêng nếu muốn cấm cả tự mở khóa tạm).*
  2. **Nguy cơ bỏ qua self-guard khi `_currentUser.UserId` null:** `AdminAuthorization.RequireAdmin(_currentUser)` (`BRIK.Application/Common/AdminAuthorization.cs:11-19`) chỉ kiểm tra `IsAuthenticated && IsAdmin` mà không kiểm tra `UserId.HasValue`. Nếu một caller/principal hợp lệ `IsAdmin == true` nhưng thiếu claim `NameIdentifier` (`UserId == null`), điều kiện `_currentUser.UserId.HasValue && ...` ở cả `:61` và `:109` đánh giá thành `false` — cho phép tự khóa hoặc tự hạ quyền chính mình (khác với `AccountProfileService.cs:46` và `SubmissionService.cs:67` vốn trả `Error.Forbidden()` ngay khi thiếu `UserId`).
- **Đề xuất (C# 7.3 — phương án chuẩn hóa fail-closed + tách đúng điều kiện `lockAccount`):**
  ```csharp
  // Ở đầu SetLockAsync và ChangeRoleAsync sau AdminAuthorization.RequireAdmin(_currentUser):
  if (!_currentUser.UserId.HasValue || _currentUser.UserId.Value <= 0)
  {
      return Result.Failure(Error.Forbidden());
  }

  // Trong SetLockAsync: chỉ chặn tự khóa khi lockAccount == true
  // (hoặc nếu chủ đích cấm cả tự mở khóa thì dùng error code/message riêng):
  if (lockAccount && targetUserId == _currentUser.UserId.Value)
  {
      return Result.Failure(Error.Validation(
          AdminUserErrorCodes.CannotLockSelf,
          CannotLockSelfMessage));
  }
  ```

---

### [Cao] H-2: `BRIK.Application/Admin/AdminUserService.cs:68-86,123-141` & `BRIK.Infrastructure/Persistence/Configurations/UserConfiguration.cs` — Race condition (TOCTOU) có thể khóa/hạ toàn bộ Admin xuống 0

```csharp
// BRIK.Application/Admin/AdminUserService.cs:68-86
if (lockAccount && user.Role == Role.Admin && !user.IsLocked)
{
    Result guardResult = await EnsureNotLastActiveAdminAsync(cancellationToken).ConfigureAwait(false);
    if (guardResult.IsFailure)
    {
        return guardResult;
    }
}
...
user.Lock();
await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
```

- **Vi phạm:** Kiểm tra invariant tập hợp (`CountActiveAdminsAsync`) tách rời khỏi câu ghi (`SaveChangesAsync`) ở mức cô lập mặc định (`ReadCommitted`), không có transaction serialize hay concurrency token (`RowVersion`).
- **Hậu quả:** Khi có đúng 2 active Admin (`A` và `B`) cùng mở `/Admin/Users.aspx` và gửi request **Khóa** hoặc **Hạ User** nhắm vào nhau gần như đồng thời, cả hai request cùng đếm được `activeAdmins == 2` (`> 1`), cùng vượt qua `EnsureNotLastActiveAdminAsync` (`:145-156`) và cùng commit thành công → **hệ thống còn 0 active Admin**, phá vỡ invariant GĐ-18 / Q-12 và khiến không tài khoản nào vào lại được khu vực `/Admin`.
- **Đề xuất:**
  - Nếu giữ phạm vi KISS cho đồ án (giống các entity khác không dùng `RowVersion` trừ `Submission`): cần ghi nhận rõ giới hạn concurrency này trong tài liệu thiết kế/báo cáo; hoặc
  - Để đảm bảo invariant chặt ở mức DB mà không phải sửa schema/`UserConfiguration`: bọc thao tác đếm + lưu (khi `lockAccount` hoặc `demote` một active Admin) trong transaction `Serializable` (hoặc thực hiện check lại trong scope giao dịch thích hợp qua một abstraction/repository method chuyên biệt như `TryDemoteOrLockAdminAsync`).

---

### [Trung bình] M-1: `Admin/Tags.aspx.cs:222-226,274-287,355-360` & `Admin/Users.aspx.cs:295-305` — Concurrent delete / stale postback trên trang quản lý bị ép thành HTTP 404 và làm "chết" thông báo `TagNotFound` / `UserNotFound`

```csharp
// Admin/Tags.aspx.cs:222-226 (BeginEditAsync)
AdminTagListItemDto target = result.Value.FirstOrDefault(t => t.Id == tagId);
if (target == null)
{
    throw new HttpException(404, "Page not found.");
}

// Admin/Tags.aspx.cs:274-276, 355-360 (HandleServiceFailure -> ThrowIfAccessOrMissing)
if (error != null && (error.Type == ErrorType.Forbidden || error.Type == ErrorType.NotFound))
{
    throw new HttpException(404, "Page not found.");
}
```

- **Vi phạm:** Áp dụng máy móc quy tắc "NotFound → 404" của trang chi tiết (`?id=`) lên trang CRUD danh sách đơn trang, làm mất trải nghiệm xử lý stale UI postback và biến thông báo lỗi ở Application thành dead code.
- **Hậu quả:**
  1. Nếu Admin A đang mở `/Admin/Tags.aspx` (hoặc đang bấm `Sửa tên` giữ `EditingTagId` trong `ViewState`) trong khi Admin B ở tab khác đã xóa tag đó, khi Admin A bấm **Sửa tên**, **Xóa**, hoặc **Lưu cập nhật**, `AdminTagService` trả `TagNotFound` (`"Không tìm thấy tag."`, `AdminTagService.cs:21,192-195`) nhưng UI lập tức ném `HttpException(404)` chuyển hướng sang trang `/NotFound.aspx` thay vì hiển thị banner lỗi và nạp lại danh sách tag hiện hành.
  2. Tương tự, `AdminUserService.UserNotFoundMessage` (`"Không tìm thấy tài khoản."`, `AdminUserService.cs:19`) và `AdminTagService.TagNotFoundMessage` không bao giờ được hiển thị lên giao diện vì cả `Users.aspx.cs:297` và `Tags.aspx.cs:357` đều chặn mọi `ErrorType.NotFound` thành 404.
- **Đề xuất (C# 7.3):** Chỉ ném `HttpException(404)` cho `ErrorType.Forbidden` (và tham số URL không hợp lệ). Với `ErrorType.NotFound` sau postback dòng trên `Tags.aspx` (và `Users.aspx`), hiển thị `ShowError(error.Message)`, thoát chế độ edit nếu `EditingTagId == tagId`, rồi gọi lại `LoadTagsAsync`:
  ```csharp
  // Admin/Tags.aspx.cs — tách rõ Forbidden vs NotFound khi thao tác postback trên bảng
  private static void ThrowIfForbidden(Error error)
  {
      if (error != null && error.Type == ErrorType.Forbidden)
      {
          throw new HttpException(404, "Page not found.");
      }
  }

  // Trong BeginEditAsync khi target == null:
  if (target == null)
  {
      ResetEditMode();
      ShowError("Tag không còn tồn tại hoặc đã bị xóa.");
      BindTags(result.Value);
      return;
  }

  // Trong SaveTagAsync / DeleteTagAsync khi result.Error.Type == ErrorType.NotFound:
  if (error.Type == ErrorType.NotFound)
  {
      ResetEditMode();
      ShowError(error.Message); // "Không tìm thấy tag."
      return;
  }
  ```

---

### [Trung bình] M-2: `Admin/Users.aspx:134-138` & `Admin/Users.aspx.cs:182-203` — Tài khoản đang "Tạm khóa" (`TempLocked`) không thể bị Admin khóa vĩnh viễn trực tiếp

```xml
<%-- Admin/Users.aspx:134-138 --%>
<asp:LinkButton
    ID="btnToggleLock"
    runat="server"
    CausesValidation="false"
    CommandName='<%#: (Item.IsLocked || Item.IsTemporarilyLocked) ? "UnlockUser" : "LockUser" %>'
    ...
    <span><%#: (Item.IsLocked || Item.IsTemporarilyLocked) ? "Mở khóa" : "Khóa" %></span>
</asp:LinkButton>
```

- **Vi phạm:** Đánh đồng hai trạng thái nghiệp vụ khác nhau (`IsLocked` — khóa vĩnh viễn bởi Admin theo F-42, và `IsTemporarilyLocked` — khóa tạm 15 phút theo BR-20) vào một nút toggle duy nhất.
- **Hậu quả:** Khi một tài khoản bị khóa tạm do nhập sai mật khẩu 5 lần (`IsLocked == false && IsTemporarilyLocked == true`), giao diện chỉ hiện nút **"Mở khóa"** (`UnlockUser`), không cho phép Admin bấm **"Khóa"** (`LockUser`). Nếu Admin muốn khóa vĩnh viễn tài khoản đang có dấu hiệu bị tấn công brute-force, Admin buộc phải bấm **"Mở khóa"** trước (xóa `LockedUntil` và `FailedLoginCount`, mở khoảng trống thời gian cho kẻ tấn công đăng nhập trước khi Admin kịp bấm **"Khóa"** ở lượt tiếp theo).
- **Đề xuất:** Khi `!Item.IsLocked && Item.IsTemporarilyLocked`, vẫn giữ nút **"Khóa"** (`LockUser`, nếu muốn giữ tối đa 2 nút/dòng như thiết kế hiện tại thì ưu tiên `Item.IsLocked ? Unlock : Lock`, hoặc hiển thị cả nút **"Mở khóa"** khi đang `TempLocked` nếu cần hỗ trợ mở khóa tạm cho người dùng quên mật khẩu). Cách đơn giản nhất theo KISS nếu muốn vừa hỗ trợ mở khóa tạm vừa cho khóa vĩnh viễn là chỉ ẩn nút **"Khóa"** khi `Item.IsLocked == true`, còn khi `IsTemporarilyLocked && !IsLocked` có thể giữ nút chính theo `IsLocked` hoặc thêm tùy chọn phụ ở cột thao tác.

---

### [Trung bình] M-3: `BRIK.Application/Admin/AdminUserService.cs:103-139` — Validate `Role` không hợp lệ thực hiện sau truy vấn DB và lặp lại với `User.ChangeRole`

```csharp
// BRIK.Application/Admin/AdminUserService.cs:103-139
User user = await _users.GetByIdAsync(targetUserId, cancellationToken).ConfigureAwait(false);
if (user == null)
{
    return UserNotFoundFailure();
}

if (_currentUser.UserId.HasValue && targetUserId == _currentUser.UserId.Value) { ... }

if (!Enum.IsDefined(typeof(Role), newRole))
{
    return Result.Failure(Error.Validation(
        DomainErrorCodes.InvalidValue,
        DomainErrorMessages.GetMessage(DomainErrorCodes.InvalidValue)));
}
...
try
{
    user.ChangeRole(newRole);
}
catch (DomainException ex)
{
    return Result.Failure(DomainErrorMessages.ToError(ex));
}
```

- **Vi phạm:** Thứ tự validation chưa fail-fast (tốn roundtrip DB cho input enum lỗi) và trùng lặp chuyển đổi lỗi `DomainErrorCodes.InvalidValue` giữa nhánh `if` (`:116-121`) với khối `try/catch` (`:132-139`).
- **Hậu quả:** Khi `newRole` không hợp lệ (ví dụ `(Role)99` từ request giả mạo), service vẫn thực hiện `SELECT` tới bảng `Users` rồi mới từ chối; đồng thời nhánh `if` dùng `DomainErrorCodes.InvalidValue` thay vì mã riêng `AdminUserErrorCodes` (không nhất quán với `AdminProblemService.cs:199-204` vốn kiểm tra `Enum.IsDefined(typeof(Difficulty), ...)` ở đầu `ValidateAndPrepareAsync` trước khi gọi repository).
- **Đề xuất (C# 7.3):** Đưa kiểm tra `!Enum.IsDefined(typeof(Role), newRole)` lên trước `_users.GetByIdAsync(targetUserId, ...)` (giữ nguyên error code `DomainErrorCodes.InvalidValue` hoặc chuyển sang mã riêng nếu cập nhật `AdminUserServiceTests.cs:351`).

---

### [Trung bình] M-4: `Content/css/admin.css:1934-1952` vs `:1986-2022` — Rule desktop khai báo sau `@media (max-width: 768px)` ghi đè mất style responsive của `/Admin/Tags.aspx`

```css
/* Content/css/admin.css:1934-1952 (nằm bên trong @media (max-width: 768px)) */
.adm-tag-form-row { flex-direction: column; align-items: stretch; }
.adm-tag-form-actions { justify-content: flex-end; padding-top: 0; }
.adm-tags-search-wrap { width: 100%; max-width: none; }

/* Content/css/admin.css:1986-2022 (khai báo SAU @media với cùng specificity) */
.adm-tag-form-row { display: flex; align-items: flex-start; gap: 14px; }
.adm-tag-form-actions { display: flex; align-items: center; gap: 8px; flex-shrink: 0; padding-top: 24px; }
.adm-tags-search-wrap { display: flex; align-items: center; gap: 8px; flex: 1; max-width: 360px; min-width: 220px; }
```

- **Vi phạm:** Lỗi thứ tự CSS cascade (`@media` không tăng specificity).
- **Hậu quả:** Trên màn hình mobile/tablet (`<= 768px`), các khai báo desktop nằm sau (`:1986-2022`) ghi đè các thuộc tính trùng tên trong `@media`: `.adm-tag-form-actions` vẫn dính `padding-top: 24px` (tạo khoảng hở thừa phía trên nút), `.adm-tag-form-row` bị kéo về `align-items: flex-start` thay vì `stretch`, và `.adm-tags-search-wrap` bị kẹt ở `max-width: 360px` thay vì trải rộng 100%.
- **Đề xuất:** Đưa khối rule desktop của `USERS & TAGS MANAGEMENT` (`:1955-2043`) lên **trước** khối `@media (max-width: 992px)` / `@media (max-width: 768px)` (`:1877`), giữ các override mobile nằm trong `@media (max-width: 768px)` ở cuối file.

---

### [Trung bình] M-5: `Admin/Users.aspx.cs:120-158,214-220,274-293` & `Admin/Users.aspx:134-138` — Trùng lặp logic ánh xạ trạng thái User (DRY) và nhánh `else` mặc định nguy hiểm khi dispatch command

```csharp
// Admin/Users.aspx.cs:274-293
if (string.Equals(commandName, CommandPromoteToAdmin, StringComparison.OrdinalIgnoreCase)) { ... }
else if (string.Equals(commandName, CommandDemoteToUser, StringComparison.OrdinalIgnoreCase)) { ... }
else if (string.Equals(commandName, CommandLockUser, StringComparison.OrdinalIgnoreCase)) { ... }
else
{
    actionResult = await _service.SetLockAsync(targetUserId, false, cancellationToken);
    successMessage = string.Format(CultureInfo.InvariantCulture, "Đã mở khóa tài khoản #{0}.", targetUserId);
}
```

- **Vi phạm:** DRY và defensive coding (OCP).
- **Hậu quả:**
  1. Danh sách command hợp lệ bị nhân đôi giữa `IsSupportedCommand` (`:214-220`) và chuỗi `if/else` ở `ExecuteUserActionAsync` (`:274-293`). Nếu thêm command mới vào `IsSupportedCommand` mà quên thêm nhánh tương ứng, nhánh `else` cuối sẽ **âm thầm gọi `SetLockAsync(targetUserId, false)` (mở khóa tài khoản)** thay vì bỏ qua hoặc báo lỗi! Đồng thời `ExecuteUserActionAsync` dài 47 dòng và `LoadUsersAsync` dài 41 dòng (> ngưỡng 30 dòng).
  2. Bốn helper `GetStatusFilterValue`, `GetStatusCssClass`, `GetStatusIconName`, `GetStatusLabel` (`:120-158`) lặp lại cùng một biểu thức rẽ nhánh 2 boolean (`IsLocked`, `IsTemporarilyLocked`) tới 4 lần, cộng thêm 4 lần lặp `(Item.IsLocked || Item.IsTemporarilyLocked)` trong `Admin/Users.aspx:134-138`.
- **Đề xuất (C# 7.3):** Gom dispatch command về một helper duy nhất (không có nhánh `else` mở khóa ngầm) và dùng một helper `ResolveAccountStatus` / `IsAnyLockActive` cho cả 4 hàm hiển thị trạng thái:
  ```csharp
  // Admin/Users.aspx.cs — kiểm tra tường minh CommandUnlockUser thay cho else mặc định
  if (string.Equals(commandName, CommandUnlockUser, StringComparison.OrdinalIgnoreCase))
  {
      actionResult = await _service.SetLockAsync(targetUserId, false, cancellationToken);
      successMessage = string.Format(CultureInfo.InvariantCulture, "Đã mở khóa tài khoản #{0}.", targetUserId);
  }
  else
  {
      return;
  }
  ```

---

### [Thấp] L-1: `BRIK.Infrastructure/Persistence/ReadStores/EfAdminTagReadStore.cs:30-36` & Khả năng mở rộng phân trang phía client

- **Chi tiết:**
  - `EfAdminTagReadStore.GetTagsAsync` (`:34`) dùng `ProblemCount = _db.Problems.Count(p => p.TagSet.Any(pt => pt.Id == t.Id))`. Đây **không phải N+1 roundtrip** (chỉ 1 câu SQL), nhưng EF6 sinh correlated subquery join `Problems` và `ProblemTags` cho mỗi dòng `Tag`. Có thể viết nhẹ hơn bằng 1 query `_db.Tags` + 1 query `_db.Problems.SelectMany(p => p.TagSet).GroupBy(t => t.Id)` (tương tự `EfAdminUserReadStore`) nếu lượng bài và tag tăng lớn; ở quy mô hiện tại giữ 1 query là chấp nhận được theo KISS.
  - Cả `EfAdminUserReadStore` và `EfAdminTagReadStore` nạp toàn bộ danh sách vào bộ nhớ rồi phân trang ở JS (`Scripts/admin.js:createPager`). Hợp lý theo KISS cho `Tags` và đồng bộ với `Admin/Problems.aspx`, nhưng bảng `Users` khi nhiều dữ liệu sẽ nên chuyển sang server-side paging (`Skip`/`Take` + filter tại SQL).

---

### [Thấp] L-2: Các điểm không đồng nhất nhỏ ở Presentation & JS (`Tags.aspx`, `Tags.aspx.cs`, `Users.aspx`, `Admin.Master.cs`, `Scripts/admin.js`)

- `Admin/Tags.aspx:51` hardcode `MaxLength="50"` trong khi `:38` đã dùng `<%: Tag.MaxNameLength %>`. Nên gán `txtTagName.MaxLength = Tag.MaxNameLength;` trong `Page_Init` (giống cách `ProblemEdit.aspx.cs:52-66` đồng bộ giới hạn từ Entity).
- `Admin/Tags.aspx.cs:211-214` (`BeginEditAsync`) thiếu kiểm tra `if (_queries == null) throw new InvalidOperationException(...)` như ở `LoadTagsAsync` (`:150`).
- `Admin/Tags.aspx.cs:203` tự `.Trim()` `txtTagName.Text` khi tạo thông báo Flash sau `CreateAsync`/`RenameAsync`, lặp lại bước chuẩn hóa của `AdminTagService`.
- `Admin/Users.aspx:116` và `Admin/Tags.aspx:144` gọi `SubmissionDisplay.FormatTimestamp(Item.CreatedAt)` để định dạng thời gian tạo User/Tag — tái sử dụng logic là tốt theo DRY, nhưng đặt hàm định dạng ngày dùng chung bên trong `SubmissionDisplay` chưa thật chuẩn về mặt đặt tên ngữ nghĩa.
- `Admin/Admin.Master.cs:51` kiểm tra `if (IsCurrentUserAdmin())` trong `Page_Load`, trong khi `Page_Init` (`:37-40`) đã ném `HttpException(404)` cho mọi user không phải Admin.
- `Scripts/admin.js:336-388,560-650` lặp lại mẫu gắn event listener (`input`, `keydown` chặn `Enter`, `change` trên `<select>`) giữa `initProblemsPage`, `initUsersPage`, và `initTagsPage` — có thể rút gọn thành một helper nhỏ dùng chung cùng `createPager`.

---

## 5. Kiểm tra bổ sung Vòng 2 (Delta OOP Review)

- **Ngày kiểm tra lại:** 2026-12-06
- **Phạm vi delta:**
  - `BRIK.Domain/Entities/User.cs` (`TemporaryLock`)
  - `BRIK.Domain/Interfaces/IUserRepository.cs` & `BRIK.Infrastructure/Persistence/Repositories/UserRepository.cs` (`CountActiveAdminsAsync(DateTime nowUtc, CancellationToken)`)
  - `BRIK.Application/Admin/{AdminUserService,AdminUserListItemDto,AdminUserErrorCodes,IAdminUserService}.cs`
  - `BRIK.Infrastructure/Persistence/ReadStores/{EfAccountProfileReadStore,EfAdminUserReadStore}.cs`
  - `Admin/{Users.aspx,Users.aspx.cs,Users.aspx.designer.cs}`, `Admin/{Tags.aspx,Tags.aspx.cs,Tags.aspx.designer.cs}`
  - `Scripts/admin.js`, `Content/css/admin.css`

### 5.1. Kết quả `check-architecture.ps1` (Vòng 2)

```text
WARN  [XSS] Problems\Default.aspx:120 unencoded data-binding <%# %> -> use <%#: %>
Architecture check PASSED (1 warning(s)).
```

- **Trạng thái:** **PASSED** (`0` violation, `1` warning cũ ngoài phạm vi). Không phát sinh vi phạm layer, `<%= %>`, `static` mutable field hay thiếu khai báo `BRIK.csproj` (cả `Admin/Users.aspx.designer.cs` và `Admin/Tags.aspx.designer.cs` đều đã khớp `pnlTempLockCard`, `litTempLockTitle`, `ddlTempLockDuration`, `btnConfirmTempLock`, `btnCancelTempLock`, `pnlTagFormPanel`).

### 5.2. Trạng thái xử lý các phát hiện Vòng 1

| Mã Vòng 1 | Trạng thái Vòng 2 | Bằng chứng xác minh |
|---|---|---|
| **H-1** (`UserId` null bypass & `SetLockAsync(..., false)` báo `CannotLockSelf`) | **Đã khắc phục** | `AdminUserService.RequireAdminActor()` (`:228-242`) chặn khi `!_currentUser.UserId.HasValue \|\| _currentUser.UserId.Value <= 0` bằng `Error.Forbidden()`. `SetLockAsync` (`:65-70`) kiểm tra self trước khi truy vấn DB và phân biệt thông báo `CannotLockSelfMessage` vs `CannotUnlockSelfMessage` (tương tự `TemporaryLockAsync` có `CannotTempLockSelfMessage` ở `:119-124`). |
| **H-2** (TOCTOU race condition `EnsureNotLastActiveAdminAsync`) | **Cải thiện logic nghiệp vụ, còn giới hạn concurrency** | `CountActiveAdminsAsync(DateTime nowUtc, ...)` (`UserRepository.cs:50-57`) và `AdminUserService.cs:79,140,201` (`user.CanSignIn(now)`) đã loại đúng Admin đang tạm khóa khỏi số lượng Admin hoạt động, đồng thời `TemporaryLockAsync` cũng chặn tạm khóa Admin cuối cùng. Vẫn giữ trade-off KISS không có `RowVersion`/`Serializable` transaction khi 2 Admin thao tác đồng thời. |
| **M-1** (Concurrent delete / stale postback ép 404) | **Đã khắc phục** | `Tags.aspx.cs` đổi sang `ThrowIfForbidden` (`:387-393`), xử lý `NotFound` bằng `ResetEditMode()` + `ShowError` + nạp lại danh sách (`:198-205,233-243,261-268`). `Users.aspx.cs:433-445,496-503` chỉ ném 404 cho `Forbidden`, hiển thị lỗi + reload bảng khi `NotFound`. |
| **M-2** (Tài khoản `TempLocked` không thể khóa vĩnh viễn trực tiếp) | **Đã khắc phục** | `Admin/Users.aspx:177-208` và `Users.aspx.cs:120-136,249-286` tách rõ: `btnToggleLock` quản lý khóa vĩnh viễn (`Item.IsLocked`), `btnBeginTempLock` mở card tạm khóa theo thời hạn, và `btnClearTempLock` (`Visible = !isSelf && !item.IsLocked && item.IsTemporarilyLocked`) gỡ khóa tạm thời. |
| **M-3** (`Role` không hợp lệ check sau DB) | **Đã khắc phục** | `AdminUserService.ChangeRoleAsync` (`:187-192`) kiểm tra `!Enum.IsDefined(typeof(Role), newRole)` trước `_users.GetByIdAsync` (`:194`). |
| **M-4** (CSS `@media (max-width: 768px)` bị rule desktop ghi đè) | **Đã khắc phục** | `Content/css/admin.css:1943-2082` đã đặt các rule desktop lên trước `@media (max-width: 768px)` (`:2056-2082`), đồng thời thêm `.adm-form-card.is-editing` vào `prefers-reduced-motion` (`:2093`). |
| **M-5** (DRY status helper & nhánh `else` mở khóa ngầm) | **Đã khắc phục phần chính** | `Users.aspx.cs:31-36,209-225,565-579` gom 4 hàm trạng thái về `UserStatusDescriptor` + `GetStatusDescriptor`. `ExecuteUserActionAsync` (`:470-492`) dùng `switch` có `case CommandUnlockUser:` tường minh và `default:` an toàn. |
| **L-2** (`BeginEditAsync` thiếu check `_queries == null`) | **Đã khắc phục một phần** | `Tags.aspx.cs:218-221` đã thêm guard `_queries == null`; các điểm nhỏ còn lại (`MaxLength="50"` hardcode ở `Tags.aspx:51`, `SubmissionDisplay`, trùng lặp listener JS) giữ nguyên mức Thấp. |

### 5.3. Phát hiện mới ở phần bổ sung Vòng 2

#### [Trung bình] M-6: `Scripts/admin.js:674` — `initEditingFormFocus()` focus nhầm vào `<select class="brik-select__native" aria-hidden="true">` thay vì `.brik-select__trigger` trên `/Admin/Users.aspx`

```javascript
// Scripts/admin.js:673-675
var textInput = card.querySelector('input[type="text"]:not(:disabled), input:not([type]):not(:disabled), textarea:not(:disabled)');
var focusTarget = textInput || card.querySelector('.brik-select__trigger:not(:disabled), select:not(:disabled)');
```

- **Vi phạm:** Hiểu nhầm thứ tự trả về của `Element.querySelector(selectorList)` (duyệt theo thứ tự node trong DOM chứ không theo thứ tự trong chuỗi selector) khi kết hợp với custom select ở `Scripts/site.js:1165-1168,1211`.
- **Hậu quả:** Trong `Scripts/site.js:1165-1211`, `BRIK.initSelects` bọc `ddlTempLockDuration` (`<select>`) vào `.brik-select` và chèn `<select class="... brik-select__native" tabindex="-1" aria-hidden="true">` **trước** `<button class="brik-select__trigger">`. Vì `brik-select__native` đứng trước trong DOM (và được ẩn bằng `opacity: 0; pointer-events: none` tại `Content/css/components.css:932-941`), `querySelector('.brik-select__trigger:not(:disabled), select:not(:disabled)')` luôn khớp với `<select>` ẩn thay vì `.brik-select__trigger`. Khi Admin bấm **Tạm khóa** trên `/Admin/Users.aspx`, thẻ `pnlTempLockCard` cuộn vào màn hình nhưng focus lại rơi vào phần tử `aria-hidden="true"`, không hiện focus ring trên dropdown.
- **Đề xuất:** Tách hai lần gọi `querySelector` để ưu tiên `.brik-select__trigger` trước rồi mới fallback sang `<select>` gốc:
  ```javascript
  var focusTarget = textInput
      || card.querySelector('.brik-select__trigger:not(:disabled)')
      || card.querySelector('select:not(:disabled)');
  ```

#### [Thấp] L-3: Các điểm nhỏ ở code delta Vòng 2

- `BRIK.Application/Admin/AdminUserErrorCodes.cs:10`: `InvalidLockDuration = "admin.user.invalid_lock_duration"` dùng kiểu `snake_case` viết thường, lệch quy ước `PascalCase.Dot` của 4 hằng số còn lại (`"AdminUser.UserNotFound"`, `"AdminUser.CannotLockSelf"`, ...).
- `BRIK.Application/Admin/AdminUserService.cs:133-156`: Nếu gọi `IAdminUserService.TemporaryLockAsync` trực tiếp lên user đang bị khóa vĩnh viễn (`user.IsLocked == true`), service vẫn ghi thêm `LockedUntil` (dù `Admin/Users.aspx.cs:251,390` đã chặn trên UI). Không phá invariant (`CanSignIn` vẫn là `false`), nhưng nên cân nhắc trả lỗi hoặc no-op rõ ràng nếu gọi qua API nội bộ.
- `Admin/Users.aspx.cs:352-509`: Ba helper async `BeginTempLockAsync` (55 dòng), `ConfirmTempLockAsync` (51 dòng) và `ExecuteUserActionAsync` (50 dòng) vượt ngưỡng 30 dòng của `SKILL.md`, chủ yếu do các nhánh kiểm tra `Result.IsFailure` lặp lại tương tự nhau (`Forbidden` → 404, `ShowError`, reload bảng). Ngoài ra, trong `ExecuteUserActionAsync`, nếu `pnlTempLockCard` đang mở cho User X mà thao tác dòng trên User X trả về `ErrorType.NotFound`, `TempLockUserId` chưa được reset như ở `ConfirmTempLockAsync:438-441`.
- `BRIK.Infrastructure/Persistence/ReadStores/EfAccountProfileReadStore.cs:158,167,179`: `GetActiveUserStateAsync` đã cập nhật đúng logic `IsLocked = u.IsLocked || (u.LockedUntil.HasValue && u.LockedUntil.Value > utcNow)` giúp thu hồi cookie ngay khi tài khoản bị `TemporaryLock`; dòng `:179` có thể tái sử dụng biến `utcNow` ở `:158` thay vì đọc `_clock.UtcNow` lần hai.
- `BRIK.Domain/Entities/User.cs:123-125`: `TemporaryLock` đặt thông báo tiếng Việt trực tiếp trong `DomainException` (khác các chỗ khác trong `User.cs` dùng tiếng Anh), tuy nhiên `DomainErrorMessages.ToError(ex)` ánh xạ theo `ex.Code` nên không rò message thô ra UI.

