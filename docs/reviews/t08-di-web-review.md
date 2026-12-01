# Review OOP/kiến trúc: T08, DI cho web (chế độ A)

- **Phạm vi:** thay đổi chưa commit của T08: `App_Start/DependencyConfig.cs`, `App_Start/ScopedWebObjectActivator.cs`, `Security/HttpCurrentUser.cs`, `Global.asax(.cs)`, `Default.aspx.cs`, `BRIK.csproj`, `Web.config`, `packages.config`. Tôi đọc thêm để có ngữ cảnh: `BRIK.Application/DependencyInjection.cs`, `BRIK.Infrastructure/DependencyInjection.cs`, `BRIK.Infrastructure/Events/DomainEventDispatcher.cs`, `BRIK.Infrastructure/Persistence/UnitOfWork.cs`, `Site.Master.cs`, `.claude/skills/webforms-feature/references/code-templates.md` §8.
- **Không chấm:** `Problems/Detail.aspx` (mockup T07). Xem phần ghi chú ở cuối.
- **Đối chiếu:** DC-10 (`docs/specs/SRS.md:852`), CLAUDE.md mục *Quy ước code*.

## 1. Kết quả check-architecture

```
Architecture check PASSED (0 warning(s)).
```

## 2. Tổng quan

| Mức | Số lượng |
|---|---|
| Cao | 0 |
| Trung bình | 1 |
| Thấp | 4 |
| Ghi chú (không trừ điểm) | 3 |

Thiết kế T08 đúng hướng và gọn. Composition root nằm đúng chỗ (`App_Start` + `Global.asax`), không có Service Locator trong page, không có captive dependency, và lifetime khớp với quyết định đã chốt. Bản cài đặt còn **tốt hơn template §8** ở vài điểm (xem mục 4). Phát hiện đáng kể duy nhất là `HttpCurrentUser` đọc `HttpContext.Current` mỗi lần truy cập property. Cách này đẩy một ràng buộc của web ("không được dùng `ConfigureAwait(false)`") xuống tận Infrastructure.

## 3. Lifetime và captive dependency

| Đăng ký | Lifetime | Phụ thuộc | Đánh giá |
|---|---|---|---|
| `AppDbContext` (factory) | Scoped | connection string | Đúng: mỗi request một context, dispose ở `EndRequest` |
| `IUnitOfWork`, 5 repository | Scoped | `AppDbContext`, dispatcher | Đúng: dùng chung context trong request |
| `IDomainEventDispatcher` | Scoped | `IServiceProvider` (scope hiện tại) | Đúng: handler được resolve từ scope, nên cùng DbContext |
| `IDomainEventHandler<SubmissionJudgedEvent>` | Transient | (stateless) | Đúng |
| `IClock` → `SystemClock` | Singleton | không có | Đúng: không giữ service scoped nào, nên không có captive dependency |
| `ICurrentUser` → `HttpCurrentUser` | Scoped | `HttpContext.Current` (static) | Đúng lifetime, nhưng xem mục TB-1 |

`ValidateScopes = true` cùng `ValidateOnBuild = true` (`App_Start/DependencyConfig.cs:37`) giúp mọi captive dependency do đăng ký sai báo lỗi **ngay lúc khởi động**, không phải lúc runtime. Đây là lý lẽ mạnh để bảo vệ đồ án trước hội đồng.

## 4. Điểm làm tốt (điểm cộng)

1. **Composition root đúng chỗ, mỏng và có ranh giới rõ.** `Global.asax.cs:12-30` chỉ gồm 4 dòng ủy quyền cho `DependencyConfig`. Web chỉ gọi hai extension `AddApplication()`/`AddInfrastructure()` (`App_Start/DependencyConfig.cs:32-33`), không tự đăng ký từng repository. Nhờ vậy web không cần biết lớp cài đặt cụ thể nào của Infrastructure (`SystemClock`, `UserRepository`... đều `internal`). Đúng DIP. JudgeWorker cũng tái dùng được cùng hai extension này.
2. **Không có Service Locator.** `_root` là `private static` (`App_Start/DependencyConfig.cs:27`). Template §8 để `public static ServiceProvider Root`, mở cửa cho page gọi `DependencyConfig.Root.GetService(...)`, còn bản này đã bịt lại. Page nhận phụ thuộc qua constructor (`Default.aspx.cs:17-21`) có guard null. Việc tra `HttpContext.Items` chỉ diễn ra trong activator, tức là bên trong composition root, nên không bị coi là Service Locator.
3. **Vòng đời scope an toàn và chắc chắn hơn template.**
   - `EndRequest` xóa key rồi mới `Dispose` (`App_Start/DependencyConfig.cs:54-55`), tránh để lại scope đã dispose trong `Items`.
   - Các guard `context == null || _root == null` (`:43`, `:49`).
   - `Shutdown()` dispose root khi `Application_End` (`:58-63`), nên singleton `IDisposable` sau này cũng được giải phóng.
   - Thiếu connection string thì báo `ConfigurationErrorsException` với hướng dẫn cụ thể (`:65-76`), thay vì `NullReferenceException` như template.
4. **Activator rõ ràng, có cache.** Quy tắc chọn đường được viết thành một hàm thuần `NeedsInjection` (`App_Start/ScopedWebObjectActivator.cs:58-64`). Kết quả cache theo `Type` (`:25`, `:42`), nên reflection chỉ chạy một lần cho mỗi kiểu. Nhánh fallback cho kiểu nội bộ của ASP.NET dùng đúng các flag non-public (`:19-20`, `:48`), giống cài đặt tham chiếu của Microsoft.
5. **Web không đăng ký runner chấm bài.** Điều này được ghi rõ trong remark (`App_Start/DependencyConfig.cs:20-22`), khớp nguyên tắc "code người dùng không chạy trong IIS".
6. **`HttpCurrentUser` an toàn khi gặp input lạ.** `UserId` parse bằng `NumberStyles.None` + `InvariantCulture` và yêu cầu `id > 0` (`Security/HttpCurrentUser.cs:53-58`). Người dùng ẩn danh là trạng thái hợp lệ, không ném exception. Class là `internal sealed`.

## 5. Phát hiện

### [Trung bình] TB-1: `Security/HttpCurrentUser.cs:23-30` (dùng ở `:32-72`)

**Vi phạm:** DIP và rò rỉ ràng buộc giữa các layer (temporal coupling với `HttpContext.Current`).

Mỗi property gọi lại `HttpContext.Current` (`:27`). `HttpContext.Current` chỉ có giá trị khi code đang chạy trên `AspNetSynchronizationContext`. Nếu một service Application/Infrastructure có `await ... .ConfigureAwait(false)` rồi đọc `ICurrentUser` sau đó, `HttpContext.Current == null`. Khi đó `IsAuthenticated` trả `false` và `UserId` trả `null`: người dùng đã đăng nhập bị coi là ẩn danh **mà không có lỗi nào được báo**.

**Bằng chứng hậu quả đã xảy ra:** Infrastructure đã phải ghi chú để né lỗi này: `BRIK.Infrastructure/Persistence/UnitOfWork.cs:40` *"No ConfigureAwait(false): handlers may need the ASP.NET context (e.g. ICurrentUser)"*. Một chi tiết cài đặt của web đang áp quy tắc lên lớp dưới. Một thành viên trong nhóm sau này thêm `ConfigureAwait(false)` (một thói quen phổ biến trong thư viện) có thể làm hỏng kiểm tra quyền sở hữu. Thường đó là lỗi "fail-closed" (báo 403/404 sai), nhưng rất khó debug.

**Đề xuất (KISS):** chụp context **một lần** trong constructor. Vì `ICurrentUser` là scoped theo request và page được tạo sau `PostAuthenticateRequest`, giá trị chụp được là đúng. Cách này không thêm package và không đổi lifetime. Principal vẫn đọc lười từ context đã chụp, nên vẫn thấy principal do T21 gán.

```csharp
// (đề xuất) Security/HttpCurrentUser.cs, C# 7.3
internal sealed class HttpCurrentUser : ICurrentUser
{
    private readonly HttpContextBase _context;

    // Resolved inside the request scope -> HttpContext.Current is available here.
    public HttpCurrentUser() : this(new HttpContextWrapper(HttpContext.Current)) { }

    internal HttpCurrentUser(HttpContextBase context)
    {
        if (context == null) throw new ArgumentNullException("context");
        _context = context;
    }

    private IPrincipal Principal { get { return _context.User; } }
    // ... IsAuthenticated / UserId / UserName / IsAdmin unchanged
}
```

Lưu ý: `ActivatorUtilities`/MS.DI chọn constructor public, nên constructor `internal` chỉ phục vụ test hoặc tái dùng. Nếu `HttpContext.Current == null` (bị resolve ngoài request), `HttpContextWrapper` ném `ArgumentNullException` ngay. Đó là fail-fast đúng mong muốn. Sau khi sửa, có thể bỏ ràng buộc ở comment `UnitOfWork.cs:40`, nhưng bỏ hay không là quyết định riêng và không bắt buộc.

### [Thấp] T-1: `App_Start/ScopedWebObjectActivator.cs:58-64`: fallback im lặng khi page có cả hai constructor

**Vi phạm:** Principle of Least Astonishment.

Kiểu có **cả** constructor không tham số **và** constructor có tham số sẽ đi đường `Activator.CreateInstance` (`:48`). Field được inject khi đó là `null` và chỉ lộ ra thành `NullReferenceException` ở `Page_Load`. Nhóm chủ động chọn cách này (khác template) để không đụng tới kiểu nội bộ của ASP.NET, và đó là lựa chọn hợp lý.

**Đề xuất:** không sửa code. Ghi một dòng quy ước vào `code-templates.md` §8 hoặc CLAUDE.md: *"Page/UserControl dùng DI chỉ có đúng một constructor public (có tham số)"*. Guard `ArgumentNullException` trong constructor (`Default.aspx.cs:19`) không bắt được trường hợp này vì constructor đó không được gọi.

### [Thấp] T-2: `Site.Master.cs:29-47` trùng logic định danh với `HttpCurrentUser`

**Vi phạm:** DRY, hai nguồn sự thật cho "đã đăng nhập / là Admin".

`SiteMaster.IsSignedIn`/`IsAdmin` tự đọc `Context.User`, còn `_Default` thì đã chuyển sang `ICurrentUser` (`Default.aspx.cs:32`). Hiện hai bên cho cùng kết quả. Khi T21 đổi cách gán principal/role, có thể chỉ một bên được cập nhật.

**Đề xuất:** khi làm T21, cho `SiteMaster` nhận `ICurrentUser` qua constructor. .NET 4.7.2 tạo cả MasterPage/UserControl qua `WebObjectActivator`, nhưng cần chạy thử để kiểm chứng. Nếu không muốn thì giữ nguyên và ghi chú. Đây chỉ là phần hiển thị.

### [Thấp] T-3: `App_Start/DependencyConfig.cs:7,67`: web tham chiếu `AppDbContext` chỉ để lấy tên connection string

Web phải `using BRIK.Infrastructure.Persistence` để đọc hằng `AppDbContext.DefaultConnectionName`. Việc này không vi phạm quy tắc (check-architecture PASSED, và web được phép tham chiếu Infrastructure để đăng ký). Nhưng nó làm lộ kiểu `DbContext` cụ thể cho composition root, mà composition root chỉ cần một chuỗi.

**Đề xuất (tùy chọn):** chuyển hằng này lên class extension, ví dụ `InfrastructureServiceCollectionExtensions.ConnectionStringName` (đề xuất). Khi đó web chỉ còn `using BRIK.Infrastructure;`. Cách viết hiện tại cũng chấp nhận được.

### [Thấp] T-4: `App_Start/DependencyConfig.cs:25` + `App_Start/ScopedWebObjectActivator.cs:54`: hai class cùng biết khóa `Items`

`ScopeKey` là `internal const` được dùng ở hai nơi, nên cách lưu scope bị chia ra hai class. Phạm vi nhỏ (2 class, cùng thư mục), vì vậy **không cần** tách thêm abstraction (YAGNI).

**Đề xuất (tùy chọn):** thêm `internal static IServiceScope CurrentScope(HttpContext)` vào `DependencyConfig` để activator gọi. Cách này gom kiến thức về `Items` về một chỗ.

## 6. Ghi chú (không trừ điểm)

- **SRP của `DependencyConfig`:** class gồm đăng ký, vòng đời scope và đọc cấu hình, tổng cộng 78 dòng, mỗi method dưới 12 dòng. Tách thêm `ScopeManager`/`ConnectionStringProvider` là over-engineering với quy mô đồ án. **Giữ nguyên**, đây là KISS.
- **Cache theo `Type`:** khi `.aspx` được recompile, kiểu `ASP.*_aspx` mới được thêm vào dictionary. AppDomain tự restart sau `numRecompilesBeforeAppRestart` (mặc định 15), nên không có rò rỉ đáng kể.
- **Test:** `BRIK.Tests` không tham chiếu web (đúng quy định), nên chưa có test cho activator. `InfrastructureRegistrationTests` đã kiểm tra `ValidateOnBuild`/scope cho Infrastructure. Nếu muốn, có thể thêm một test (đề xuất) build `AddApplication()+AddInfrastructure()+` một `ICurrentUser` giả với `ValidateOnBuild`, mô phỏng đúng bộ đăng ký của web. Activator nên được kiểm bằng checklist thủ công (mở `/Default.aspx` khi chưa đăng nhập, CTA đăng ký hiện ra).
- **`Problems/Detail.aspx` (mockup T07):** code nằm trong `<script runat="server">` (dòng 3), không có `static` field và không dùng `Session`. Phần này sẽ được chuyển sang code-behind ở T22, lúc đó cần review lại theo DC-12 (code-behind mỏng) và DC-10 (nhận service qua constructor).
- **`Web.config`:** binding redirect cho MS.DI 8.0.x và các dependency net462 đã khớp AssemblyVersion trong `BRIK.csproj`. `globalization` UTF-8 là thay đổi hợp lý, ngoài phạm vi OOP.

## 7. Sơ đồ

### Vòng đời một request

```mermaid
sequenceDiagram
    participant IIS as ASP.NET pipeline
    participant G as Global (Global.asax.cs)
    participant DC as DependencyConfig
    participant A as ScopedWebObjectActivator
    participant S as IServiceScope
    participant P as _Default (page)

    Note over G,DC: Application_Start: Register() builds root (ValidateScopes, ValidateOnBuild)<br/>and sets HttpRuntime.WebObjectActivator
    IIS->>G: Application_BeginRequest
    G->>DC: BeginRequest(Context)
    DC->>S: _root.CreateScope() -> Context.Items[ScopeKey]
    IIS->>A: GetService(typeof(ASP.default_aspx))
    A->>S: GetService(type) -> null (page not registered)
    A->>A: NeedsInjection(type) = true (cached)
    A->>S: ActivatorUtilities.CreateInstance -> resolve ICurrentUser (scoped)
    A-->>IIS: page instance
    IIS->>P: Page_Init / Page_Load (uses _currentUser)
    IIS->>G: Application_EndRequest
    G->>DC: EndRequest(Context)
    DC->>S: Items.Remove + Dispose() (AppDbContext, UoW...)
```

### Các class của T08 (chỉ class có thật)

```mermaid
classDiagram
    class IServiceProvider {
        <<interface>>
        +GetService(Type) object
    }
    class ICurrentUser {
        <<interface>>
        +IsAuthenticated bool
        +UserId int?
        +UserName string
        +IsAdmin bool
    }
    class DependencyConfig {
        <<static>>
        -ServiceProvider _root
        +Register()
        +BeginRequest(HttpContext)
        +EndRequest(HttpContext)
        +Shutdown()
    }
    class ScopedWebObjectActivator {
        -IServiceProvider _root
        -ConcurrentDictionary~Type,bool~ _needsInjection
        +GetService(Type) object
    }
    class HttpCurrentUser
    class Global {
        Application_Start()
        Application_BeginRequest()
        Application_EndRequest()
        Application_End()
    }
    class _Default {
        -ICurrentUser _currentUser
        +_Default(ICurrentUser)
    }
    IServiceProvider <|.. ScopedWebObjectActivator
    ICurrentUser <|.. HttpCurrentUser
    Global ..> DependencyConfig : calls
    DependencyConfig ..> ScopedWebObjectActivator : creates
    _Default --> ICurrentUser : ctor injection
```

## 8. Gợi ý trả lời hội đồng

- **"Vì sao không dùng Service Locator?"** Page không bao giờ gọi container. Container chỉ được dùng ở composition root (`DependencyConfig` + activator), còn page khai báo phụ thuộc qua constructor.
- **"Captive dependency?"** Singleton duy nhất là `SystemClock`, và nó không có phụ thuộc. `ValidateScopes` + `ValidateOnBuild` bắt lỗi đăng ký sai ngay lúc khởi động.
- **"Vì sao web tham chiếu Infrastructure?"** Chỉ để composition root gọi `AddInfrastructure`. Code-behind không truy vấn EF, và check-architecture đã PASSED.
