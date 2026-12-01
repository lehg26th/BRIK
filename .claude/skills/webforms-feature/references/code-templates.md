# Code templates — BRIK (Web Forms, .NET Framework 4.7.2, C# 7.3)

Toàn bộ code dưới đây là **C# 7.3**: không `record`, không primary constructor, không `[]`, không switch expression, không `using var`.

## 0. Tạo project SDK-style (giai đoạn 0)

`BRIK.Domain/BRIK.Domain.csproj` (Application/Infrastructure tương tự, chỉ đổi `ProjectReference` và package):
```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net472</TargetFramework>
    <LangVersion>7.3</LangVersion>
    <RootNamespace>BRIK.Domain</RootNamespace>
    <TreatWarningsAsErrors>false</TreatWarningsAsErrors>
  </PropertyGroup>
  <ItemGroup>
    <InternalsVisibleTo Include="BRIK.Infrastructure" />
    <InternalsVisibleTo Include="BRIK.Tests" />
  </ItemGroup>
</Project>
```
- `BRIK.Application.csproj`: `<ProjectReference Include="..\BRIK.Domain\BRIK.Domain.csproj" />` + package `Microsoft.Extensions.DependencyInjection.Abstractions` 8.0.x.
- `BRIK.Infrastructure.csproj`: tham chiếu Application + Domain. Package `EntityFramework` 6.5.x, `Microsoft.Extensions.DependencyInjection` 8.0.x. Thêm `<Reference Include="System.Runtime.Caching" />` nếu dùng MemoryCache.
- `BRIK.JudgeWorker.csproj`: `<OutputType>Exe</OutputType>`, `<PlatformTarget>x64</PlatformTarget>` (struct P/Invoke của Job Object), tham chiếu Application + Infrastructure, có `App.config` chứa connection string và cấu hình `Judge:*` (xem skill `code-execution-sandbox`).
- Nếu một project SDK-style dùng `InternalsVisibleTo` item, cần SDK ≥ 5.0. Với SDK cũ hơn, dùng `[assembly: InternalsVisibleTo(...)]` trong `Properties/AssemblyInfo.cs`.

Trong `BRIK.csproj` (kiểu cũ), thêm tham chiếu:
```xml
<ItemGroup>
  <ProjectReference Include="BRIK.Application\BRIK.Application.csproj">
    <Name>BRIK.Application</Name>
  </ProjectReference>
  <ProjectReference Include="BRIK.Infrastructure\BRIK.Infrastructure.csproj">
    <Name>BRIK.Infrastructure</Name>
  </ProjectReference>
  <ProjectReference Include="BRIK.Domain\BRIK.Domain.csproj">
    <Name>BRIK.Domain</Name>
  </ProjectReference>
</ItemGroup>
```
`BRIK.csproj` nằm ở thư mục gốc, nên các project con ở thư mục con. Thêm vào `BRIK.slnx`:
```xml
<Solution>
  <Project Path="BRIK.csproj" />
  <Project Path="BRIK.Domain/BRIK.Domain.csproj" />
  <Project Path="BRIK.Application/BRIK.Application.csproj" />
  <Project Path="BRIK.Infrastructure/BRIK.Infrastructure.csproj" />
  <Project Path="BRIK.JudgeWorker/BRIK.JudgeWorker.csproj" />
  <Project Path="BRIK.Tests/BRIK.Tests.csproj" />
</Solution>
```
**Lưu ý:** project web kiểu cũ tự quét file theo `Compile Include` nên không lấy nhầm file của project con. Tuy vậy, cần thêm `<Compile Remove>`/không include thư mục `BRIK.*\**` nếu dùng wildcard.

## 1. Domain — nền tảng dùng chung

```csharp
// BRIK.Domain/Common/BaseEntity.cs
namespace BRIK.Domain.Common
{
    public abstract class BaseEntity
    {
        private readonly List<IDomainEvent> _domainEvents = new List<IDomainEvent>();

        public int Id { get; protected set; }
        public DateTime CreatedAt { get; protected set; }

        public IReadOnlyCollection<IDomainEvent> DomainEvents { get { return _domainEvents.AsReadOnly(); } }
        protected void Raise(IDomainEvent e) { _domainEvents.Add(e); }
        public void ClearDomainEvents() { _domainEvents.Clear(); }
    }

    public interface IDomainEvent { DateTime OccurredAt { get; } }

    public class DomainException : Exception
    {
        public DomainException(string message) : base(message) { }
    }
}
```
EF6 sẽ cố map `DomainEvents`, nên phải gọi `Ignore(x => x.DomainEvents)` trong mọi configuration (xem skill `ef6-data`).

## 2. Domain — enum & entity có hành vi

```csharp
namespace BRIK.Domain.Enums
{
    public enum Difficulty { Easy = 1, Medium = 2, Hard = 3 }
    public enum Language { CSharp = 1, Python = 2, Cpp = 3 }
    public enum SubmissionKind { Run = 1, Submit = 2 }
    public enum SubmissionStatus { Pending = 0, Running = 1, Completed = 2 }
    public enum Verdict
    {
        Accepted = 1, WrongAnswer = 2, TimeLimitExceeded = 3, MemoryLimitExceeded = 4,
        RuntimeError = 5, CompilationError = 6, InternalError = 7
    }
    public enum Role { User = 1, Admin = 2 }
}

// BRIK.Domain/Entities/Submission.cs
public class Submission : BaseEntity
{
    public const int MaxSourceLength = 65536;

    protected Submission() { }   // EF6

    public int UserId { get; private set; }
    public int ProblemId { get; private set; }
    public Language Language { get; private set; }
    public SubmissionKind Kind { get; private set; }
    public string SourceCode { get; private set; }
    public SubmissionStatus Status { get; private set; }
    public Verdict? Verdict { get; private set; }
    public int PassedTests { get; private set; }
    public int TotalTests { get; private set; }
    public int? RuntimeMs { get; private set; }
    public int? FailedSampleOrder { get; private set; }   // chỉ khi test sai là test mẫu
    public string CompileOutput { get; private set; }
    public DateTime? JudgedAt { get; private set; }
    public byte[] RowVersion { get; private set; }         // concurrency giữa nhiều worker

    public static Submission Create(int userId, int problemId, Language language, SubmissionKind kind,
                                    string sourceCode, DateTime now)
    {
        if (string.IsNullOrWhiteSpace(sourceCode)) throw new DomainException("Source code is required.");
        if (sourceCode.Length > MaxSourceLength) throw new DomainException("Source code exceeds 64KB.");
        if (!Enum.IsDefined(typeof(Language), language)) throw new DomainException("Unsupported language.");

        return new Submission
        {
            UserId = userId, ProblemId = problemId, Language = language, Kind = kind,
            SourceCode = sourceCode, Status = SubmissionStatus.Pending, CreatedAt = now
        };
    }

    public void StartJudging()
    {
        if (Status != SubmissionStatus.Pending) throw new DomainException("Only pending submissions can start judging.");
        Status = SubmissionStatus.Running;
    }

    public void Requeue()   // worker khởi động lại, job đang Running bị kẹt
    {
        if (Status != SubmissionStatus.Running) throw new DomainException("Only running submissions can be requeued.");
        Status = SubmissionStatus.Pending;
    }

    public void Complete(Verdict verdict, int passed, int total, int? runtimeMs, int? failedSampleOrder,
                         string compileOutput, DateTime now)
    {
        if (Status != SubmissionStatus.Running) throw new DomainException("Submission is not running.");
        if (passed < 0 || passed > total) throw new DomainException("Invalid passed count.");
        if (verdict == Enums.Verdict.Accepted && passed != total) throw new DomainException("Accepted requires all tests passed.");

        Verdict = verdict; PassedTests = passed; TotalTests = total; RuntimeMs = runtimeMs;
        FailedSampleOrder = failedSampleOrder; CompileOutput = compileOutput;
        Status = SubmissionStatus.Completed; JudgedAt = now;

        if (Kind == SubmissionKind.Submit)
            Raise(new SubmissionJudgedEvent(Id, UserId, ProblemId, verdict, now));
    }

    public bool IsOwnedBy(int userId) { return UserId == userId; }
}
```
Object initializer có gán được `private set` vì nó chạy trong chính class đó.

## 3. Application — Result pattern

```csharp
namespace BRIK.Application.Common
{
    public enum ErrorType { Validation, NotFound, Conflict, Forbidden, TooManyRequests }

    public sealed class Error
    {
        public Error(ErrorType type, string code, string message) { Type = type; Code = code; Message = message; }
        public ErrorType Type { get; private set; }
        public string Code { get; private set; }
        public string Message { get; private set; }   // thông điệp hiển thị cho người dùng (tiếng Việt)

        public static Error NotFound(string what) { return new Error(ErrorType.NotFound, what + ".NotFound", "Không tìm thấy."); }
        public static Error Validation(string code, string msg) { return new Error(ErrorType.Validation, code, msg); }
        public static Error Forbidden() { return new Error(ErrorType.Forbidden, "Forbidden", "Bạn không có quyền thực hiện thao tác này."); }
    }

    public class Result
    {
        protected Result(bool ok, Error error) { IsSuccess = ok; Error = error; }
        public bool IsSuccess { get; private set; }
        public Error Error { get; private set; }
        public static Result Success() { return new Result(true, null); }
        public static Result Failure(Error e) { return new Result(false, e); }
    }

    public sealed class Result<T> : Result
    {
        private readonly T _value;
        private Result(T value) : base(true, null) { _value = value; }
        private Result(Error e) : base(false, e) { }
        public T Value { get { if (!IsSuccess) throw new InvalidOperationException("No value on failure."); return _value; } }
        public static Result<T> Success(T value) { return new Result<T>(value); }
        public static new Result<T> Failure(Error e) { return new Result<T>(e); }
    }
}
```

## 4. Application — abstractions

```csharp
namespace BRIK.Application.Abstractions
{
    public interface IClock { DateTime UtcNow { get; } }

    public interface ICurrentUser
    {
        bool IsAuthenticated { get; }
        int? UserId { get; }
        string UserName { get; }
        bool IsAdmin { get; }
    }

    public interface IUnitOfWork { Task<int> SaveChangesAsync(CancellationToken ct); }
}

// Repository interface theo aggregate root nằm ở DOMAIN (quyết định 2026-11-29), hiện thực ở Infrastructure.
// Code thật: BRIK.Domain/Interfaces/*.cs — mẫu dưới chỉ minh họa hình dạng.
namespace BRIK.Domain.Interfaces
{
    public interface ISubmissionRepository
    {
        Task<Submission> GetByIdAsync(int id, CancellationToken ct);
        void Add(Submission submission);
        Task<int> CountSinceAsync(int userId, DateTime since, CancellationToken ct);
    }

    public interface IProblemRepository
    {
        Task<Problem> GetByIdAsync(int id, CancellationToken ct);              // kèm TestCases
        Task<bool> IsPublishedAsync(int id, CancellationToken ct);
        Task<bool> SlugExistsAsync(string slug, CancellationToken ct);
        void Add(Problem problem);
    }
}
```

## 5. Application — DTO & service

```csharp
// BRIK.Application/Submissions/Dtos/SubmitSolutionRequest.cs
public sealed class SubmitSolutionRequest
{
    public SubmitSolutionRequest(int problemId, Language language, string sourceCode, SubmissionKind kind)
    { ProblemId = problemId; Language = language; SourceCode = sourceCode; Kind = kind; }
    public int ProblemId { get; private set; }
    public Language Language { get; private set; }
    public string SourceCode { get; private set; }
    public SubmissionKind Kind { get; private set; }
}

public sealed class SubmissionDetailDto
{
    public int Id { get; set; }
    public int OwnerId { get; set; }          // chỉ dùng để kiểm tra quyền, không hiển thị
    public string ProblemTitle { get; set; }
    public string ProblemSlug { get; set; }
    public string Language { get; set; }
    public string Status { get; set; }
    public string Verdict { get; set; }
    public int PassedTests { get; set; }
    public int TotalTests { get; set; }
    public int? RuntimeMs { get; set; }
    public int? FailedSampleOrder { get; set; }
    public string SourceCode { get; set; }
    public bool IsFinal { get; set; }
    public DateTime CreatedAt { get; set; }
}
```
DTO chỉ dùng để hiển thị thì có thể để `{ get; set; }` cho tiện projection EF6 (`Select(x => new Dto { ... })`, vì EF6 không dịch được constructor có tham số). DTO là **lệnh đầu vào** thì để bất biến.

```csharp
// BRIK.Application/Submissions/SubmissionService.cs
public sealed class SubmissionService : ISubmissionService
{
    private const int MaxSubmissionsPerMinute = 5;
    private readonly ISubmissionRepository _submissions;
    private readonly IProblemRepository _problems;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUser _user;
    private readonly IClock _clock;

    public SubmissionService(ISubmissionRepository submissions, IProblemRepository problems,
                             IUnitOfWork uow, ICurrentUser user, IClock clock)
    {
        _submissions = submissions; _problems = problems; _uow = uow; _user = user; _clock = clock;
    }

    public async Task<Result<int>> SubmitAsync(SubmitSolutionRequest req, CancellationToken ct)
    {
        if (!_user.IsAuthenticated || _user.UserId == null) return Result<int>.Failure(Error.Forbidden());
        var userId = _user.UserId.Value;

        if (req.SourceCode == null || req.SourceCode.Length > Submission.MaxSourceLength)
            return Result<int>.Failure(Error.Validation("Submission.SourceTooLong", "Mã nguồn tối đa 64KB."));
        if (!await _problems.IsPublishedAsync(req.ProblemId, ct))
            return Result<int>.Failure(Error.NotFound("Problem"));

        var now = _clock.UtcNow;
        if (await _submissions.CountSinceAsync(userId, now.AddMinutes(-1), ct) >= MaxSubmissionsPerMinute)
            return Result<int>.Failure(new Error(ErrorType.TooManyRequests, "Submission.RateLimited",
                                                 "Bạn nộp quá nhanh, vui lòng thử lại sau 1 phút."));
        try
        {
            var submission = Submission.Create(userId, req.ProblemId, req.Language, req.Kind, req.SourceCode, now);
            _submissions.Add(submission);
            await _uow.SaveChangesAsync(ct);
            return Result<int>.Success(submission.Id);      // worker sẽ tự lấy job Pending
        }
        catch (DomainException ex)
        {
            return Result<int>.Failure(Error.Validation("Submission.Invalid", ex.Message));
        }
    }
}

// BRIK.Application/Submissions/SubmissionQueries.cs — đọc, kiểm tra quyền sở hữu
public async Task<Result<SubmissionDetailDto>> GetDetailAsync(int id, CancellationToken ct)
{
    var dto = await _read.GetSubmissionDetailAsync(id, ct);     // projection, AsNoTracking
    if (dto == null) return Result<SubmissionDetailDto>.Failure(Error.NotFound("Submission"));

    var isOwner = _user.UserId.HasValue && dto.OwnerId == _user.UserId.Value;
    if (!isOwner && !_user.IsInRole("Admin"))
        return Result<SubmissionDetailDto>.Failure(Error.NotFound("Submission"));   // không lộ sự tồn tại
    return Result<SubmissionDetailDto>.Success(dto);
}
```

## 6. Application — DI

```csharp
using Microsoft.Extensions.DependencyInjection;

namespace BRIK.Application
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddApplication(this IServiceCollection services)
        {
            services.AddScoped<ISubmissionService, SubmissionService>();
            services.AddScoped<ISubmissionQueries, SubmissionQueries>();
            services.AddScoped<IProblemQueries, ProblemQueries>();
            services.AddScoped<IAccountService, AccountService>();
            return services;   // OutputNormalizer là static class, không đăng ký DI
        }
    }
}
```

## 7. Infrastructure — repository, UoW, clock

```csharp
internal sealed class SubmissionRepository : ISubmissionRepository
{
    private readonly AppDbContext _db;
    public SubmissionRepository(AppDbContext db) { _db = db; }

    public Task<Submission> GetByIdAsync(int id, CancellationToken ct)
    {
        return _db.Submissions.FirstOrDefaultAsync(s => s.Id == id, ct);   // System.Data.Entity
    }

    public void Add(Submission submission) { _db.Submissions.Add(submission); }

    public Task<int> CountSinceAsync(int userId, DateTime since, CancellationToken ct)
    {
        return _db.Submissions.CountAsync(s => s.UserId == userId && s.CreatedAt >= since, ct);
    }
}

internal sealed class SystemClock : IClock { public DateTime UtcNow { get { return DateTime.UtcNow; } } }

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddScoped(_ => new AppDbContext(connectionString));
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<ISubmissionRepository, SubmissionRepository>();
        services.AddScoped<IProblemRepository, ProblemRepository>();
        services.AddScoped<ISubmissionReadStore, SubmissionReadStore>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        return services;
    }
}
```

## 8. Web — DI với WebObjectActivator (scope theo request)

```csharp
// BRIK/App_Start/DependencyConfig.cs
using System.Reflection;
using System.Web;
using Microsoft.Extensions.DependencyInjection;

namespace BRIK
{
    public static class DependencyConfig
    {
        internal const string ScopeKey = "__brik_di_scope";
        public static ServiceProvider Root { get; private set; }

        public static void Register()
        {
            var cs = System.Configuration.ConfigurationManager.ConnectionStrings["Default"].ConnectionString;
            var services = new ServiceCollection();
            services.AddApplication();
            services.AddInfrastructure(cs);
            services.AddCodeTemplates();          // chỉ để hiện hàm mẫu; web KHÔNG gọi AddJudging (không chạy code người dùng)
            services.AddScoped<ICurrentUser, HttpCurrentUser>();

            Root = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true });
            HttpRuntime.WebObjectActivator = new ScopedWebObjectActivator(Root);
        }

        public static void BeginRequest(HttpContext ctx) { ctx.Items[ScopeKey] = Root.CreateScope(); }

        public static void EndRequest(HttpContext ctx)
        {
            var scope = ctx.Items[ScopeKey] as IServiceScope;
            if (scope != null) scope.Dispose();
        }
    }

    internal sealed class ScopedWebObjectActivator : IServiceProvider
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.CreateInstance;
        private readonly IServiceProvider _root;
        public ScopedWebObjectActivator(IServiceProvider root) { _root = root; }

        public object GetService(Type serviceType)
        {
            var ctx = HttpContext.Current;
            var scope = ctx != null ? ctx.Items[DependencyConfig.ScopeKey] as IServiceScope : null;
            var provider = scope != null ? scope.ServiceProvider : _root;

            var registered = provider.GetService(serviceType);
            if (registered != null) return registered;

            // Page/UserControl/Handler: tạo bằng constructor nhiều tham số nhất (constructor injection)
            var hasInjectableCtor = serviceType.GetConstructors().Any(c => c.GetParameters().Length > 0);
            if (hasInjectableCtor) return ActivatorUtilities.CreateInstance(provider, serviceType);

            // Kiểu nội bộ của ASP.NET (có thể có constructor non-public)
            return Activator.CreateInstance(serviceType, Flags, null, null, null);
        }
    }
}

// BRIK/Global.asax.cs
public class Global : HttpApplication
{
    protected void Application_Start(object sender, EventArgs e)
    {
        DependencyConfig.Register();
        RouteConfig.RegisterRoutes(RouteTable.Routes);   // tùy chọn: /problems/{slug}
    }

    protected void Application_BeginRequest(object sender, EventArgs e) { DependencyConfig.BeginRequest(Context); }
    protected void Application_EndRequest(object sender, EventArgs e) { DependencyConfig.EndRequest(Context); }

    protected void Application_PostAuthenticateRequest(object sender, EventArgs e) { FormsAuthSession.RestorePrincipal(Context); }

    protected void Application_Error(object sender, EventArgs e)
    {
        var ex = Server.GetLastError();
        // Ghi log (Trace / NLog / file trong App_Data). KHÔNG log mật khẩu, cookie, SourceCode.
        System.Diagnostics.Trace.TraceError(ex != null ? ex.ToString() : "Unknown error");
        // Phần hiển thị do <customErrors>/<httpErrors> trong Web.config đảm nhận.
    }
}
```
Package cho project web (qua NuGet trong VS để có bindingRedirect): `Microsoft.Extensions.DependencyInjection` 8.0.x.

Quy ước: Page/UserControl dùng DI chỉ có đúng 1 constructor public (có tham số). Lý do: `ScopedWebObjectActivator` tạo bằng `Activator` thường các kiểu có thêm constructor không tham số, khi đó field cần inject sẽ là `null`.

## 9. Web — ICurrentUser & BasePage

```csharp
// BRIK/Security/HttpCurrentUser.cs
internal sealed class HttpCurrentUser : ICurrentUser
{
    private static IPrincipal Principal { get { return HttpContext.Current != null ? HttpContext.Current.User : null; } }

    public bool IsAuthenticated { get { return Principal != null && Principal.Identity.IsAuthenticated; } }

    public int? UserId
    {
        get
        {
            var id = Principal as BrikPrincipal;   // tạo trong FormsAuthSession.RestorePrincipal
            return id != null ? id.UserId : (int?)null;
        }
    }

    public bool IsInRole(string role) { return Principal != null && Principal.IsInRole(role); }
}

// BRIK/BasePage.cs: chỉ chứa phần thật sự dùng chung
public abstract class BasePage : System.Web.UI.Page
{
    protected bool IsLoggedIn { get { return User != null && User.Identity.IsAuthenticated; } }

    protected void RequireLogin()
    {
        if (!IsLoggedIn) FormsAuthentication.RedirectToLoginPage();
    }

    protected void NotFound() { throw new HttpException(404, "Not found"); }

    protected void HandleFailure(Error error)
    {
        if (error.Type == ErrorType.NotFound || error.Type == ErrorType.Forbidden) NotFound();
        ShowError(error.Message);
    }

    protected void ShowError(string message)
    {
        var master = Master as SiteMaster;
        if (master != null) master.ShowAlert(message, "danger");   // SiteMaster dùng Literal Mode="Encode"
    }

    protected void RedirectSafe(string url)
    {
        Response.Redirect(url, false);
        Context.ApplicationInstance.CompleteRequest();
    }
}
```

## 10. Web — trang .aspx

### 10a. Trang kết quả có tự làm mới (`Submissions/Detail.aspx`)

```aspx
<%@ Page Title="Kết quả" Language="C#" MasterPageFile="~/Site.Master" Async="true" AutoEventWireup="true"
    CodeBehind="Detail.aspx.cs" Inherits="BRIK.Submissions.Detail" %>
<asp:Content ID="Main" ContentPlaceHolderID="MainContent" runat="server">
  <asp:UpdatePanel ID="upResult" runat="server" UpdateMode="Conditional">
    <ContentTemplate>
      <asp:Timer ID="tmrPoll" runat="server" Interval="2000" OnTick="tmrPoll_Tick" />
      <h2><asp:Literal ID="litProblem" runat="server" Mode="Encode" /></h2>
      <span class="badge bg-secondary"><asp:Literal ID="litVerdict" runat="server" Mode="Encode" /></span>
      <p>Test: <asp:Literal ID="litTests" runat="server" Mode="Encode" /> ·
         Runtime: <asp:Literal ID="litRuntime" runat="server" Mode="Encode" /></p>
    </ContentTemplate>
  </asp:UpdatePanel>
  <pre class="code"><asp:Literal ID="litSource" runat="server" Mode="Encode" EnableViewState="false" /></pre>
</asp:Content>
```

```csharp
// Detail.aspx.cs
namespace BRIK.Submissions
{
    public partial class Detail : BasePage
    {
        private readonly ISubmissionQueries _queries;
        public Detail(ISubmissionQueries queries) { _queries = queries; }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack) RegisterAsyncTask(new PageAsyncTask(ct => LoadAsync(ct, includeSource: true)));
        }

        protected void tmrPoll_Tick(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(ct => LoadAsync(ct, includeSource: false)));
        }

        private async Task LoadAsync(CancellationToken ct, bool includeSource)
        {
            int id;
            if (!int.TryParse(Request.QueryString["id"], out id)) NotFound();

            var result = await _queries.GetDetailAsync(id, ct);   // service kiểm tra chủ sở hữu
            if (!result.IsSuccess) { HandleFailure(result.Error); return; }

            var s = result.Value;
            litProblem.Text = s.ProblemTitle;
            litVerdict.Text = s.IsFinal ? s.Verdict : "Đang chấm…";
            litTests.Text = s.PassedTests + "/" + s.TotalTests;
            litRuntime.Text = s.RuntimeMs.HasValue ? s.RuntimeMs + " ms" : "—";
            if (includeSource) litSource.Text = s.SourceCode;
            tmrPoll.Enabled = !s.IsFinal;                          // ngừng hỏi khi đã có verdict
        }
    }
}
```

```csharp
// Detail.aspx.designer.cs: field khớp với ID trong markup (VS tự sinh khi lưu .aspx)
namespace BRIK.Submissions
{
    public partial class Detail
    {
        protected global::System.Web.UI.UpdatePanel upResult;
        protected global::System.Web.UI.Timer tmrPoll;
        protected global::System.Web.UI.WebControls.Literal litProblem;
        protected global::System.Web.UI.WebControls.Literal litVerdict;
        protected global::System.Web.UI.WebControls.Literal litTests;
        protected global::System.Web.UI.WebControls.Literal litRuntime;
        protected global::System.Web.UI.WebControls.Literal litSource;
    }
}
```

### 10b. Danh sách có Model Binding + phân trang (`Problems/Default.aspx`)

```aspx
<asp:ListView ID="lvProblems" runat="server" ItemType="BRIK.Application.Problems.ProblemListItemDto"
    SelectMethod="GetProblems" EnableViewState="false">
  <LayoutTemplate>
    <table class="table table-hover"><tbody><tr runat="server" id="itemPlaceholder" /></tbody></table>
  </LayoutTemplate>
  <ItemTemplate>
    <tr>
      <td><a href="<%#: GetRouteUrl("problem", new { slug = Item.Slug }) %>"><%#: Item.Title %></a></td>
      <td><uc:DifficultyBadge runat="server" Difficulty="<%# Item.Difficulty %>" /></td>
      <td><%#: Item.AcceptanceRate.ToString("P0") %></td>
      <td><%#: Item.IsSolved ? "✔" : "" %></td>
    </tr>
  </ItemTemplate>
  <EmptyDataTemplate><p>Không có bài nào.</p></EmptyDataTemplate>
</asp:ListView>
<asp:DataPager ID="pager" runat="server" PagedControlID="lvProblems" PageSize="20" QueryStringField="page">
  <Fields><asp:NumericPagerField /></Fields>
</asp:DataPager>
```

```csharp
public partial class Default : BasePage
{
    private readonly IProblemQueries _problems;
    public Default(IProblemQueries problems) { _problems = problems; }

    // Model Binding: tham số lấy từ query string; startRowIndex/maximumRows/totalRowCount do DataPager cung cấp
    public IEnumerable<ProblemListItemDto> GetProblems([QueryString("difficulty")] Difficulty? difficulty,
        [QueryString("tag")] string tag, [QueryString("q")] string search,
        int startRowIndex, int maximumRows, out int totalRowCount)
    {
        var page = _problems.Search(new ProblemFilter(difficulty, tag, search), startRowIndex, Math.Min(maximumRows, 100));
        totalRowCount = page.Total;
        return page.Items;
    }
}
```
`SelectMethod` của Model Binding là **đồng bộ**, nên `IProblemQueries.Search` có bản sync. Nếu muốn async, bỏ `SelectMethod`, gọi service trong `RegisterAsyncTask` rồi `lvProblems.DataSource = ...; DataBind();`.

### 10c. Khai báo trong `BRIK.csproj`

```xml
<ItemGroup>
  <Content Include="Submissions\Detail.aspx" />
  <Content Include="Controls\DifficultyBadge.ascx" />
</ItemGroup>
<ItemGroup>
  <Compile Include="Submissions\Detail.aspx.cs">
    <DependentUpon>Detail.aspx</DependentUpon>
    <SubType>ASPXCodeBehind</SubType>
  </Compile>
  <Compile Include="Submissions\Detail.aspx.designer.cs">
    <DependentUpon>Detail.aspx</DependentUpon>
  </Compile>
  <Compile Include="App_Start\DependencyConfig.cs" />
  <Compile Include="BasePage.cs" />
</ItemGroup>
```

## 11. Web.config — khung tối thiểu cho tính năng

```xml
<connectionStrings configSource="ConnectionStrings.config" />
<appSettings file="AppSettings.secrets.config">
  <add key="Judge:MaxSourceKb" value="64" />
</appSettings>
<location path="Admin">
  <system.web><authorization><allow roles="Admin" /><deny users="*" /></authorization></system.web>
</location>
<location path="Submissions">
  <system.web><authorization><deny users="?" /></authorization></system.web>
</location>
```
Cấu hình bảo mật đầy đủ (authentication, cookie, customErrors, headers, request limits) xem `webforms-security/references/secure-setup.md`.
