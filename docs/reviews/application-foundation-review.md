# Review thiết kế: Application nền + Repository/UoW/Dispatcher (Infrastructure)

- **Chế độ:** A (review code), chỉ các file mới/đổi trên nhánh `feature/foundation` (chưa commit).
- **Ngày:** 2026-11-29. **Người review:** oop-reviewer.
- **Phạm vi đã đọc:**
  - `BRIK.Application/Common/{Result,Error,DomainErrorMessages}.cs`, `Abstractions/*.cs`, `Abstractions/Repositories/*.cs`, `DependencyInjection.cs`, `BRIK.Application.csproj`.
  - `BRIK.Infrastructure/DependencyInjection.cs`, `Events/DomainEventDispatcher.cs`, `Persistence/UnitOfWork.cs`, `Persistence/Repositories/*.cs`, `Time/SystemClock.cs`, `BRIK.Infrastructure.csproj`, diff `AppDbContext.cs`.
  - Đối chiếu: `.claude/skills/webforms-feature/references/code-templates.md` mục 3–9, `docs/reviews/ef6-persistence-review.md` mục 5, `docs/specs/SRS.md` (BR-07, BR-14, BR-16, BR-19, BR-21, F-08, F-35, NF-24, Q-30, 3.5.2), Domain (`BaseEntity`, `DomainException`, `DomainErrorCodes`, `Problem.RemoveTestCase`, `Submission.Complete`).
- **Không sửa code.** Mọi đoạn code dưới đây là **(đề xuất)**, viết bằng C# 7.3.

## 0. Kiểm tra tự động

| Kiểm tra | Kết quả |
|---|---|
| `check-architecture.ps1` | **PASSED, 0 warning** |
| Application tham chiếu `System.Web` / `System.Data.Entity` / `Process` | Không (chỉ `Microsoft.Extensions.DependencyInjection.Abstractions`) |
| Repository trả `IQueryable` ra Application | Không. `WholeAggregate()` là `private` (`ProblemRepository.cs:74`) |
| Repository generic `IRepository<T>` | Không. Mỗi aggregate root một interface |
| LINQ dùng property bị `Ignore` (`Slug`, `IsPublished`, `IsAccepted`...) | Không. Dùng `SlugValue`, `Status`, `Kind`, `Verdict` (`ProblemRepository.cs:37,56`, `SubmissionRepository.cs:42-43`) |
| Index DB cho các truy vấn mới | Có: `Submissions(UserId, CreatedAt)` cho BR-07, `Submissions(ProblemId, Verdict)` cho BR-14, unique `Slug`/`Name`/`UserName`/`Email` (`InitialCreate.cs:44,55,96-97,115-116`) |

Chưa chạy MSBuild/`dotnet test` trong lượt review này (ngoài phạm vi agent review).

## 1. Tổng hợp phát hiện

| # | Mức | Vấn đề | Vị trí |
|---|---|---|---|
| H1 | **Cao** | `GetBySlugAsync` nạp cả test ẩn, mà slug chính là đường vào của trang công khai → mời gọi lộ test ẩn (BR-19); không use case ghi nào cần tra theo slug | `IProblemRepository.cs:19-21`, `ProblemRepository.cs:32-38` |
| M1 | Trung bình | Handler lỗi/bị hủy **sau khi đã commit** vẫn làm `SaveChangesAsync` ném exception → caller không phân biệt được "chưa lưu" và "đã lưu, handler hỏng" | `UnitOfWork.cs:39-46` |
| M2 | Trung bình | Web project (packages.config) chưa có gói `Microsoft.Extensions.DependencyInjection*` và các binding redirect đi kèm → lỗi `FileNotFoundException`/`FileLoadException` lúc chạy khi thêm `DependencyConfig` | `BRIK.Infrastructure.csproj:27`, `BRIK.Application.csproj:12`, `packages.config`, `Web.config` (không có `<runtime>`) |
| M3 | Trung bình | `HttpCurrentUser` (template) đọc `HttpContext.Current` lúc gọi; chỉ cần một `ConfigureAwait(false)` ở bất kỳ đâu trong chuỗi service là `ICurrentUser` trả anonymous → kiểm tra quyền sai âm thầm | `UnitOfWork.cs:38` (giả định), `code-templates.md:482-498` |
| L1 | Thấp | `DomainEventDispatcher` dùng reflection + cache `ConcurrentDictionary` trong khi **chưa có handler nào** và Q-30 còn mở; cache là tối ưu sớm | `DomainEventDispatcher.cs:20-24,41,47-52` |
| L2 | Thấp | Xóa TestCase là hợp đồng 2 bước (`Problem.RemoveTestCase` + `DeleteTestCase`), quên bước 2 chỉ lộ ra lúc `SaveChanges` | `IProblemRepository.cs:31-35`, `ProblemRepository.cs:65-71` |
| L3 | Thấp | `ITagRepository.GetAllAsync` trả entity **tracked** cho trang danh sách → trộn đọc/ghi, dễ dẫn tới bind entity lên control | `ITagRepository.cs:23-24`, `TagRepository.cs:39-42` |
| L4 | Thấp | `DomainErrorMessages.ToError` biến cả lỗi lập trình (`Submission.InvalidTransition`...) thành `Validation` + thông báo chung → nếu service `catch (DomainException)` quá rộng sẽ che bug | `DomainErrorMessages.cs:37-38,63-76` |
| L5 | Thấp | Tài liệu mẫu lệch với code thật (`TooManyRequests`, `IsInRole`, UoW = DbContext, `GetByIdAsync`...) → người viết service copy mẫu sẽ không biên dịch được | `code-templates.md:172,218,232-234,303,314,326,339,376,381` |
| L6 | Thấp | Gói `Microsoft.Extensions.*` 8.x đã hết hỗ trợ (theo vòng đời .NET 8, 10/11/2026) và Application/Infrastructure lệch bản (8.0.2 vs 8.0.1) | `BRIK.Application.csproj:12`, `BRIK.Infrastructure.csproj:27` |

Tổng: **Critical 0 · Cao 1 · Trung bình 3 · Thấp 6.**

## 2. Điểm thiết kế tốt (điểm cộng khi bảo vệ)

1. **Repository đúng nghĩa DDD, không rò EF.** Mỗi aggregate root một interface nhỏ (≤ 6 method, đạt ISP), class `internal sealed`, không `IQueryable`, không generic repo. TestCase không có repo riêng; xóa đi qua `IProblemRepository` (`IProblemRepository.cs:35`) và `Set<TestCase>()` chỉ nằm trong Infrastructure (`ProblemRepository.cs:70`). Đây là câu trả lời rất rõ khi hội đồng hỏi "Repository khác DAO chỗ nào".
2. **Đã thực hiện đầy đủ các lưu ý ở `ef6-persistence-review.md` mục 5**: load đủ aggregate (`WholeAggregate`, 5.1), xóa orphan TestCase (5.2), Tag luôn tracked cùng context và nhận theo id (`TagRepository.cs:12-15,31-37`, 5.3), LINQ chỉ dùng cột map (5.4), UoW gom → lưu → xóa → dispatch (5.5), một context mỗi scope (5.6), không có `Remove(Problem)`/`Remove(User)` → ép dùng `Archive()`/`Lock()` (5.8).
3. **`Result`/`Error` có bất biến.** Constructor chặn "success kèm error" và "failure không error" (`Result.cs:13-14`), `Error` bắt buộc code + message (`Error.cs:26-27`), `Result<T>.Value` ném khi failure. `Error.NotFound` dùng chung một thông điệp để không lộ sự tồn tại (NF-24). `DomainErrorMessages` gom toàn bộ tiếng Việt về một chỗ (Domain không chứa chuỗi hiển thị), có `IsMapped` để test giữ bảng mã đủ.
4. **`ICurrentUser.IsAdmin` thay cho `IsInRole(string)`** (`ICurrentUser.cs:17`): SRS chỉ có 2 vai trò `User`/`Admin` (`Role.cs`, SRS 3.5 bảng enum), nên một bool là đủ, an toàn kiểu, không có "magic string" `"Admin"` rải trong service. Khớp luôn với chữ ký Domain `Comment.Delete(int actorId, bool actorIsAdmin)`. YAGNI đúng chỗ.
5. **UoW xóa event trước khi dispatch** (`UnitOfWork.cs:41`), nên handler gọi lại `SaveChangesAsync` không dispatch lặp. Ghi chú đánh đổi được viết thẳng trong XML doc (`IDomainEventDispatcher.cs:9-11`, `UnitOfWork.cs:12-14`), sẵn để đưa vào phần hạn chế của báo cáo.
6. **DI chia theo layer** (`AddApplication`, `AddInfrastructure`) với guard tham số; `AppDbContext` tạo bằng factory nên vẫn được scope dispose (`DependencyInjection.cs:24`). `IClock` singleton là đúng vì không có trạng thái.

## 3. Phát hiện chi tiết

### [Cao] H1. `GetBySlugAsync` nạp test ẩn qua đúng con đường của trang công khai

```
[Cao] BRIK.Application/Abstractions/Repositories/IProblemRepository.cs:19-21
      BRIK.Infrastructure/Persistence/Repositories/ProblemRepository.cs:32-38
Vi phạm: Bảo mật theo thiết kế (BR-19, F-17 AC1) + YAGNI.
```

- **Hiện trạng.** `GetBySlugAsync` trả *"Same as GetForUpdateAsync"*: aggregate tracked kèm **mọi** TestCase, gồm test ẩn. XML doc của interface có cảnh báo (`IProblemRepository.cs:10-11`), nhưng cảnh báo không phải là rào chắn.
- **Vì sao nguy hiểm.** Theo SRS, slug chỉ xuất hiện ở `/Problems/Detail.aspx?slug=` (trang công khai, F-14/F-17). Các use case ghi của Admin dùng `?id=` (`/Admin/ProblemEdit.aspx[?id=]`, F-24). Nghĩa là **người gọi tự nhiên duy nhất** của `GetBySlugAsync` là trang công khai. Người viết `ProblemQueries.GetDetailAsync(slug)` thấy method có sẵn sẽ dùng nó, rồi map `problem.TestCases` (hoặc chỉ là để entity sống trong ViewState/`Session`). Kết quả: `HIDDEN_MARKER_123` lọt ra HTML, trượt AC1 của F-17, và tạo đúng lỗ hổng "lộ test ẩn" mà hội đồng hay hỏi. Ngoài ra trang đọc phải trả giá load tracked + Include 2 collection trong khi chỉ cần projection (NF-08).
- **Câu hỏi đầu bài "GetForUpdate vs GetBySlug đều Include đủ — ổn cho trang đọc?"**: **Không ổn.** `GetForUpdateAsync` đúng tên, đúng mục đích (ghi). `GetBySlugAsync` là repository ghi nhưng mang ngữ nghĩa đọc.
- **Đề xuất (KISS, xóa bớt code):** bỏ `GetBySlugAsync` khỏi `IProblemRepository`. Trang công khai dùng một read query riêng (đúng như mẫu `ISubmissionReadStore` trong `code-templates.md` mục 7), project `AsNoTracking` chỉ test mẫu:

```csharp
// (đề xuất) BRIK.Application/Problems/IProblemReadStore.cs
public interface IProblemReadStore
{
    /// <summary>Published problem (or any status when includeUnpublished) with SAMPLE tests only (BR-19).</summary>
    Task<ProblemDetailDto> GetDetailBySlugAsync(string slug, bool includeUnpublished, CancellationToken cancellationToken);
}

// (đề xuất) BRIK.Infrastructure/Persistence/ReadStores/ProblemReadStore.cs
public Task<ProblemDetailDto> GetDetailBySlugAsync(string slug, bool includeUnpublished, CancellationToken ct)
{
    var query = _db.Problems.AsNoTracking().Where(p => p.SlugValue == slug);
    if (!includeUnpublished) query = query.Where(p => p.Status == ProblemStatus.Published);

    return query.Select(p => new ProblemDetailDto
    {
        Id = p.Id,
        Title = p.Title,
        // ...
        SampleTests = p.TestCaseSet.Where(t => !t.IsHidden)
                                   .OrderBy(t => t.Order)
                                   .Select(t => new SampleTestDto { Input = t.Input, ExpectedOutput = t.ExpectedOutput })
    }).FirstOrDefaultAsync(ct);
}
```

  Nếu sau này thật sự có use case ghi theo slug thì thêm lại với tên `GetForUpdateBySlugAsync` để tên đã nói rõ "chứa test ẩn, chỉ cho ghi". Kèm theo: test `Category=Database` kiểm tra DTO trang công khai không chứa input của test ẩn.

### [Trung bình] M1. Lỗi sau commit bị trả về như lỗi lưu

```
[Trung bình] BRIK.Infrastructure/Persistence/UnitOfWork.cs:39-46
Vi phạm: Nguyên tắc ít bất ngờ của hợp đồng IUnitOfWork (LSP ở mức hợp đồng) — "ném exception" mang hai nghĩa.
```

- **Thứ tự hiện tại** gom event → `SaveChangesAsync` → `ClearDomainEvents` → `DispatchAsync` là **đúng**, đúng mẫu đề ra. Vấn đề chỉ ở cách lỗi của bước cuối thoát ra.
- **Hậu quả cụ thể:**
  - Event duy nhất hiện có (`SubmissionJudgedEvent`) được phát ở **JudgeWorker** (`Submission.Complete`). Nếu handler lỗi, `SaveChangesAsync` ném exception dù verdict **đã lưu**. Vòng lặp job của worker rất dễ hiểu nhầm là chấm thất bại rồi gọi `Requeue()`/đánh dấu lỗi trên một submission đã `Completed` → `DomainException(Submission.InvalidTransition)` hoặc log sai, thậm chí chấm lại.
  - Ở web, người dùng thấy trang lỗi chung dù dữ liệu đã được ghi; bấm lại thì tạo bản ghi thứ hai (ví dụ bình luận đôi, nộp bài đôi tính vào BR-07).
  - `cancellationToken` của request được truyền vào dispatch (`UnitOfWork.cs:44`): client ngắt kết nối ngay sau commit thì handler bị bỏ qua và caller nhận `OperationCanceledException` cho một thao tác đã thành công.
- **Đề xuất (đơn giản, không thêm dependency):** sau commit, lỗi của handler chỉ được ghi log, không lan ra; dispatch không dùng token của request.

```csharp
// (đề xuất) UnitOfWork.SaveChangesAsync, phần sau commit
var written = await _db.SaveChangesAsync(cancellationToken);

foreach (var entity in entitiesWithEvents) entity.ClearDomainEvents();

if (domainEvents.Count > 0)
{
    try
    {
        // The change is committed: a handler must not turn success into failure, nor be cancelled by the request.
        await _dispatcher.DispatchAsync(domainEvents, CancellationToken.None);
    }
    catch (Exception ex)
    {
        System.Diagnostics.Trace.TraceError("Domain event handler failed after commit: " + ex);
    }
}
return written;
```

  Cập nhật XML doc của `IUnitOfWork`: *"Throws only when nothing was committed."* Đây là câu dễ bảo vệ: "Handler là phản ứng phụ (best-effort); nguồn sự thật là bảng Submissions". Nếu nhóm muốn giữ hành vi hiện tại thì ít nhất phải ghi rõ trong `IUnitOfWork` và bắt riêng trong JudgeWorker.

### [Trung bình] M2. Gói DI chưa tới được web project kiểu cũ

```
[Trung bình] BRIK.Infrastructure/BRIK.Infrastructure.csproj:27, BRIK.Application/BRIK.Application.csproj:12,
             packages.config (chỉ có bootstrap, EntityFramework, CodeDom), Web.config (không có <runtime>/<assemblyBinding>)
Vi phạm: không phải SOLID — rủi ro tích hợp/triển khai.
```

- Application/Infrastructure là SDK-style dùng `PackageReference`; `BRIK.csproj` là web project kiểu cũ dùng `packages.config`. Gói NuGet của project được tham chiếu **không** tự chảy sang `bin` của web project kiểu cũ (thư viện SDK-style không copy DLL NuGet vào output của nó). Đồ thị gói thực tế (`obj/project.assets.json`) gồm: `Microsoft.Extensions.DependencyInjection 8.0.1`, `...Abstractions 8.0.2`, `Microsoft.Bcl.AsyncInterfaces 8.0.0`, `System.Threading.Tasks.Extensions 4.5.4`, `System.Runtime.CompilerServices.Unsafe 4.5.3`.
- **Hậu quả:** ngay khi `Global.asax` gọi `AddInfrastructure`, lỗi `FileNotFoundException: Microsoft.Extensions.DependencyInjection.Abstractions` hoặc `FileLoadException` (lệch phiên bản `Unsafe`/`AsyncInterfaces`) lúc chạy, build vẫn xanh. Đây là loại lỗi tốn nửa buổi trước hạn 15/12.
- **Đề xuất:** khi `feature-developer` làm `DependencyConfig` (mục 8 template): cài cùng bản các gói trên vào `BRIK` qua `packages.config`, để VS thêm `<assemblyBinding>` vào `Web.config`, rồi chạy thử F5 một trang bất kỳ. JudgeWorker là SDK exe nên tự sinh binding redirect, không bị.

### [Trung bình] M3. Không `ConfigureAwait(false)` là đúng, nhưng đang dựa vào một quy ước ngầm

```
[Trung bình] BRIK.Infrastructure/Persistence/UnitOfWork.cs:38 (comment), code-templates.md:482-498 (HttpCurrentUser đọc HttpContext.Current mỗi lần gọi)
Vi phạm: đóng gói — tính đúng của kiểm tra quyền phụ thuộc vào thread mà code chạy tiếp.
```

- Trong ASP.NET (classic) không có `.Result/.Wait()` thì bỏ `ConfigureAwait(false)` **không** gây deadlock, và giữ `AspNetSynchronizationContext` để `HttpContext.Current` còn dùng được. Vậy quyết định ở `UnitOfWork.cs:38` là **hợp lý**.
- Nhưng lý do ghi trong comment ("handlers may need the ASP.NET context (e.g. ICurrentUser)") cho thấy rủi ro thật: `HttpCurrentUser` theo template đọc `HttpContext.Current.User` **lúc gọi property**. Chỉ cần một người viết service thêm `ConfigureAwait(false)` (thói quen phổ biến, nhiều analyzer còn gợi ý) là sau `await` đó `ICurrentUser.IsAuthenticated == false`, `UserId == null` → service trả `Forbidden/NotFound` ngẫu nhiên, hoặc tệ hơn, code nào dùng `?? 0` sẽ chạy với user 0. Lỗi kiểu này không lộ trong unit test (dùng `FakeCurrentUser`).
- **Đề xuất:** làm `HttpCurrentUser` chụp giá trị một lần khi được tạo (nó là Scoped theo request, tạo ngay ở đầu request trên thread có context). Khi đó chuyện `ConfigureAwait` không còn ảnh hưởng tới bảo mật:

```csharp
// (đề xuất) BRIK/Security/HttpCurrentUser.cs
internal sealed class HttpCurrentUser : ICurrentUser
{
    public HttpCurrentUser()
    {
        var context = HttpContext.Current;
        var principal = context != null ? context.User as BrikPrincipal : null;
        if (principal != null && principal.Identity.IsAuthenticated)
        {
            IsAuthenticated = true;
            UserId = principal.UserId;
            UserName = principal.Identity.Name;
            IsAdmin = principal.IsInRole("Admin");   // the only place the role string appears
        }
    }

    public bool IsAuthenticated { get; private set; }
    public int? UserId { get; private set; }
    public string UserName { get; private set; }
    public bool IsAdmin { get; private set; }
}
```

  Đồng thời thống nhất quy ước trong `CLAUDE.md`/template: "Không dùng `ConfigureAwait(false)` trong Application/Infrastructure" (chọn một, áp dụng mọi nơi).

### [Thấp] L1. `DomainEventDispatcher`: đúng nhưng hơi thừa so với nhu cầu hiện tại

```
[Thấp] BRIK.Infrastructure/Events/DomainEventDispatcher.cs:20-24, 41, 47-52
Vi phạm: KISS/YAGNI (tối ưu sớm), dễ giải thích.
```

- **Đánh giá:** kỹ thuật "generic static method + `MakeGenericMethod` + `Delegate.CreateDelegate`" là cách chuẩn để không dùng `dynamic` (tránh kéo `Microsoft.CSharp`), chạy tuần tự trên cùng DbContext (đúng 5.6). Không sai.
- **Thừa ở đâu:** cache `ConcurrentDictionary` là tối ưu cho trường hợp hàng nghìn event/giây. BRIK phát **tối đa 1 event cho mỗi lần chấm Submit**, và **chưa có handler nào** (`AddApplication` rỗng, Q-30 còn mở). Cache thêm một trường `static` có thể thay đổi + một khái niệm phải giải thích trước hội đồng mà không mang lại gì đo được. Tên method lấy bằng chuỗi `"DispatchOneAsync"` (`:21`): đổi tên là `NullReferenceException` lúc chạy.
- **Đề xuất:**
  1. **Chốt Q-30 trước.** Khuyến nghị phương án (a): một handler ghi log `SubmissionJudgedEvent` (ví dụ `Trace.TraceInformation`), đủ để pattern Domain Event "sống" trong demo (F-35, DC-20) với chi phí ~15 dòng. Nếu chọn (c) "không handler" thì nên cân nhắc bỏ luôn dispatcher, chỉ giữ event trong Domain (YAGNI).
  2. Nếu giữ dispatcher: bỏ cache, dùng `nameof`:

```csharp
// (đề xuất) thay dòng 20-21, 41-42 và xóa CreateInvoker/Invokers
private static readonly MethodInfo DispatchOneDefinition =
    typeof(DomainEventDispatcher).GetMethod(nameof(DispatchOneAsync), BindingFlags.NonPublic | BindingFlags.Static);

// trong DispatchAsync
var method = DispatchOneDefinition.MakeGenericMethod(domainEvent.GetType());
await (Task)method.Invoke(null, new object[] { _serviceProvider, domainEvent, cancellationToken });
```

  Dispatcher còn ~35 dòng, đọc một lượt là hiểu. (Chú ý: `MethodInfo.Invoke` bọc exception trong `TargetInvocationException` chỉ khi method ném **đồng bộ**; `async` method trả Task lỗi nên `await` vẫn ra exception gốc.)

### [Thấp] L2. Xóa TestCase là hợp đồng 2 bước

```
[Thấp] BRIK.Application/Abstractions/Repositories/IProblemRepository.cs:31-35, ProblemRepository.cs:65-71, Problem.cs:181-193
```

- Đặt `DeleteTestCase` trên `IProblemRepository` là **đúng aggregate** (không có `ITestCaseRepository`). Nhưng service phải nhớ gọi đủ `var removed = problem.RemoveTestCase(id); _problems.DeleteTestCase(removed);`. Quên dòng 2 thì build xanh, unit test với repo giả vẫn xanh, chỉ hỏng lúc `SaveChanges` thật ("The relationship could not be changed...").
- **Đề xuất (chọn 1, khuyến nghị cách a vì không đổi API):**
  a. Giữ nguyên, bắt buộc có test `Category=Database` "xóa test case của bài Draft rồi SaveChanges thành công" (đã nêu ở `ef6-persistence-review.md` 5.2), và ghi mẫu 2 dòng trên vào mục 5 dưới đây.
  b. Gộp thành `TestCase RemoveTestCase(Problem problem, int testCaseId)` trong repository (gọi `problem.RemoveTestCase` rồi `Set<TestCase>().Remove`) để không thể làm nửa vời.

### [Thấp] L3. `ITagRepository.GetAllAsync` phục vụ trang đọc bằng entity tracked

```
[Thấp] ITagRepository.cs:23-24 ("filter list, admin page"), TagRepository.cs:39-42
```

- Repository ghi đang kiêm truy vấn cho danh sách lọc ở `/Problems/Default.aspx`. Entity được track trong scope (không hại lớn vì Tag nhỏ), nhưng mở đường cho `ddlTag.DataSource = tags` (bind entity lên control, đi ngược quy ước `ItemType = DTO`).
- **Đề xuất:** để nguyên nếu dùng cho trang Admin Tag (cần entity để sửa), nhưng service phải map sang `TagDto { Id, Name }` trước khi trả về web. Trang công khai lấy tag qua read query (`AsNoTracking` + projection) cùng chỗ với danh sách bài.

### [Thấp] L4. `ToError` có thể che lỗi lập trình

```
[Thấp] BRIK.Application/Common/DomainErrorMessages.cs:37-38, 63-76
```

- **Vị trí đặt ở Application là hợp lý:** Domain chỉ biết mã ổn định, Application biết ngôn ngữ hiển thị và quyết định loại lỗi (`TestCase.NotFound` → NotFound, `Comment.NotAuthor` → Forbidden, cả hai thành 404 theo NF-24). Bảng `if` 2 nhánh ở `GetErrorType` đơn giản, chưa cần Strategy.
- **Rủi ro:** các mã "người dùng không tự gây ra" (`Submission.InvalidTransition`, `Submission.InvalidResult`, `Problem.TagNotPersisted`) cũng thành `Validation` + "Dữ liệu không hợp lệ". Nếu service viết `catch (DomainException ex) { return Result.Failure(DomainErrorMessages.ToError(ex)); }` bao quanh cả khối, bug thật (ví dụ worker gọi `Complete` hai lần) bị biến thành thông báo form vô hại, không vào log.
- **Đề xuất:** không đổi code; quy ước ở mục 5: chỉ `try/catch` quanh lời gọi method Domain nhận input người dùng; JudgeWorker **không** dùng `ToError`.

### [Thấp] L5. Tài liệu mẫu lệch với code thật

`code-templates.md` vẫn ghi `ErrorType.TooManyRequests` (`:172`, `:303`), `ICurrentUser.IsInRole(string)` (`:218`, `:326`, `:498`), `IProblemRepository.GetByIdAsync`/`SlugExistsAsync(string)` (`:232-234`), `IUnitOfWork` lấy từ `AppDbContext` (`:381`), tên class `ServiceCollectionExtensions` trùng ở hai layer (`:339`, `:376`), và catch `DomainException` dùng `ex.Message` tiếng Anh (`:314`). **Code thật tốt hơn mẫu ở mọi điểm này** (`RateLimited` khớp tên `IRateLimiter`; `IsAdmin` an toàn kiểu; UoW tách khỏi DbContext để dispatch event; message qua `DomainErrorMessages`). Đề xuất agent chính cập nhật mẫu để người viết service không copy code không biên dịch được hoặc in message tiếng Anh ra UI.

### [Thấp] L6. Phiên bản gói `Microsoft.Extensions.*`

- 8.x hỗ trợ `net462`/`netstandard2.0` nên chạy tốt trên net472; về kỹ thuật không có vấn đề. Tuy nhiên vòng đời hỗ trợ của gói 8.x đi theo .NET 8 (hết 10/11/2026), và hai project đang lệch bản (`Abstractions 8.0.2` ở Application, `DependencyInjection 8.0.1` ở Infrastructure, kéo `Abstractions 8.0.2` theo đường bắc cầu).
- **Đề xuất:** với đồ án demo local thì **giữ nguyên** là chấp nhận được (KISS). Nếu muốn gọn, ghim cùng một bản cho cả 3 nơi (Application, Infrastructure, web `packages.config`) để binding redirect ở M2 chỉ có một phiên bản; nâng lên dòng mới hơn còn hỗ trợ net462 chỉ khi kiểm tra trên nuget.org thấy vẫn có target `net462`.

## 4. Sơ đồ các lớp nền

```mermaid
classDiagram
  direction LR
  namespace Application {
    class Result {
      +IsSuccess bool
      +IsFailure bool
      +Error Error
      +Success()$ Result
      +Failure(error)$ Result
    }
    class Result~T~ {
      +Value T
      +Success(value)$ Result~T~
    }
    class Error {
      +Type ErrorType
      +Code string
      +Message string
      +NotFound(what)$ Error
      +Forbidden()$ Error
    }
    class ErrorType {
      <<enumeration>>
      Validation
      NotFound
      Forbidden
      Conflict
      RateLimited
    }
    class DomainErrorMessages {
      <<static>>
      +GetMessage(code)$ string
      +ToError(DomainException)$ Error
    }
    class IUnitOfWork { <<interface>> +SaveChangesAsync(ct) Task~int~ }
    class IDomainEventDispatcher { <<interface>> +DispatchAsync(events, ct) Task }
    class IDomainEventHandler~TEvent~ { <<interface>> +HandleAsync(e, ct) Task }
    class ICurrentUser { <<interface>> +IsAuthenticated +UserId +UserName +IsAdmin }
    class IClock { <<interface>> +UtcNow DateTime }
    class IProblemRepository { <<interface>> +GetForUpdateAsync() +GetBySlugAsync() +ExistsBySlugAsync() +IsPublishedAsync() +Add() +DeleteTestCase() }
    class ISubmissionRepository { <<interface>> +GetByIdAsync() +Add() +CountSinceAsync() +HasAcceptedSubmitAsync() }
  }
  namespace Infrastructure {
    class UnitOfWork { -AppDbContext _db }
    class DomainEventDispatcher { -IServiceProvider _serviceProvider }
    class ProblemRepository
    class SubmissionRepository
    class SystemClock
    class AppDbContext
  }
  Result <|-- Result~T~
  Result o-- Error
  Error --> ErrorType
  DomainErrorMessages ..> Error : creates
  IUnitOfWork <|.. UnitOfWork
  IDomainEventDispatcher <|.. DomainEventDispatcher
  IProblemRepository <|.. ProblemRepository
  ISubmissionRepository <|.. SubmissionRepository
  IClock <|.. SystemClock
  UnitOfWork --> AppDbContext
  UnitOfWork --> IDomainEventDispatcher
  ProblemRepository --> AppDbContext
  SubmissionRepository --> AppDbContext
  DomainEventDispatcher ..> IDomainEventHandler~TEvent~ : resolves from scope
```

(Không vẽ `IUserRepository`, `ITagRepository`, `ICommentRepository`: cùng dạng với `ISubmissionRepository`.)

## 5. Ghi chú cho người viết feature service

1. **Đọc khác ghi.** Repository chỉ dùng cho use case **ghi** (entity tracked, đủ aggregate). Trang danh sách/chi tiết dùng read store/queries riêng: `AsNoTracking()` + `Select(... new Dto { ... })`. Trang công khai của Problem **chỉ** project test `!IsHidden` (BR-19). Không dùng `GetBySlugAsync` cho trang công khai (H1).
2. **Quyền luôn ở service, lấy từ `ICurrentUser`.** Mẫu:
   ```csharp
   if (!_user.IsAuthenticated || !_user.UserId.HasValue) return Result<int>.Failure(Error.Forbidden());
   var submission = await _submissions.GetByIdAsync(id, ct);
   if (submission == null || (!submission.IsOwnedBy(_user.UserId.Value) && !_user.IsAdmin))
       return Result<SubmissionDetailDto>.Failure(Error.NotFound("Submission"));   // NF-24: same as not found
   ```
   Không bao giờ dùng `_user.UserId ?? 0`. Admin-only service: kiểm `_user.IsAdmin` ngay dòng đầu, dù `<location path="Admin">` đã chặn.
3. **Kiểm trùng trước, index là lưới an toàn.** `ExistsBySlugAsync(slug, excludeId)`, `ExistsByNameAsync`, `ExistsByUserNameAsync`, `ExistsByEmailAsync` → `Error.Conflict(...)`. Application không bắt `SqlException`. Slug: tạo `Slug` bằng `Slug.TryCreate` trước, lỗi → `Error.Validation`.
4. **Lỗi Domain.** Chỉ `try/catch (DomainException ex)` quanh lời gọi method Domain nhận input người dùng, rồi `Result.Failure(DomainErrorMessages.ToError(ex))`. Không bọc cả method; không in `ex.Message` (tiếng Anh) ra UI. JudgeWorker không dùng `ToError` (L4).
5. **Gọi `IUnitOfWork.SaveChangesAsync` đúng một lần** ở cuối use case. Không gọi trong vòng lặp. Không chạy hai truy vấn song song (`Task.WhenAll`) trên cùng scope.
6. **Thời gian** chỉ lấy từ `IClock.UtcNow`, truyền vào method Domain. BR-07: `CountSinceAsync(userId, now.AddMinutes(-1), ct) >= 5` → `Error.RateLimited("Submission.RateLimited", "...")` (dùng `RateLimited`, **không phải** `TooManyRequests` như template cũ).
7. **Tag cho Problem:** nhận `IEnumerable<int> tagIds` từ form, `GetByIdsAsync`, so `Count` với số id khác nhau để phát hiện id lạ → `Error.Validation`, rồi `problem.SetTags(tags)`. Không tạo `Tag` từ DTO.
8. **Xóa TestCase:** `var removed = problem.RemoveTestCase(testCaseId); _problems.DeleteTestCase(removed); await _uow.SaveChangesAsync(ct);` (L2).
9. **Async:** không `.Result`/`.Wait()`; theo quy ước hiện tại **không** thêm `ConfigureAwait(false)` (M3) cho tới khi `HttpCurrentUser` chụp giá trị trong constructor.
10. **DI lifetimes khi đăng ký thêm:**
    - Feature service, read store, handler event: `Scoped`.
    - `IPasswordHasher` (PBKDF2, không trạng thái): `Singleton`.
    - `IRateLimiter` (bộ đếm trong bộ nhớ cho F-08): **bắt buộc `Singleton`**. Đăng ký `Scoped` thì mỗi request một bộ đếm mới → chống dò mật khẩu **mất tác dụng mà không báo lỗi**. Ghi vào hạn chế: bộ đếm mất khi app pool recycle.
    - Web build provider với `ValidateScopes = true` (template đã có) để bắt lỗi singleton giữ scoped (`captive dependency`).
11. **JudgeWorker:** mỗi job (mỗi slot của `SlotPool`) một `using (var scope = provider.CreateScope())`, resolve `JudgeService`/repo/UoW từ `scope.ServiceProvider`. Không giữ một `AppDbContext` cho cả vòng đời worker; không chia scope giữa các slot chạy song song. Bắt `DbUpdateConcurrencyException` khi claim job rồi bỏ qua job đó (RowVersion).

## 6. Thứ tự xử lý đề xuất (trước 15/12)

1. **H1** — bỏ `GetBySlugAsync`, làm read store cho trang chi tiết bài (cùng lúc với tính năng Problems). ~10 phút + 1 test Database.
2. **M2** — khi làm `DependencyConfig`: thêm gói DI vào `packages.config` + binding redirect, F5 kiểm tra.
3. **M1** — bọc dispatch sau commit (≤ 10 dòng), cập nhật XML doc `IUnitOfWork`.
4. **M3** — `HttpCurrentUser` chụp giá trị trong constructor (làm cùng lúc với Account/Forms Auth).
5. Chốt **Q-30** với người dùng → quyết L1 (giữ + đơn giản hóa hoặc bỏ dispatcher).
6. L2–L6: cập nhật template/quy ước, không chặn tiến độ.
