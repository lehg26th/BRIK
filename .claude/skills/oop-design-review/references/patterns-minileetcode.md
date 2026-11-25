# Design patterns trong BRIK (C# 7.3)

## 1. Strategy — cấu hình theo ngôn ngữ

Vấn đề: mỗi ngôn ngữ có toolchain (python.exe, g++.exe, csc.exe), tên file, lệnh compile/run và cách sinh hàm mẫu khác nhau. Thêm ngôn ngữ không được phải sửa code judge.

```csharp
// BRIK.Application/Judging/ILanguageProfile.cs
public interface ILanguageProfile
{
    Language Language { get; }
    string SourceFileName { get; }                       // "main.py"
    ToolCommand Compile(string judgeRoot, string slotDir); // null nếu thông dịch
    ToolCommand Run(string judgeRoot, string slotDir);
}

// BRIK.Infrastructure/Judging/Languages/PythonProfile.cs
internal sealed class PythonProfile : ILanguageProfile
{
    public Language Language { get { return Language.Python; } }
    public string SourceFileName { get { return "main.py"; } }
    public ToolCommand Compile(string root, string slot) { return null; }
    public ToolCommand Run(string root, string slot)
    {
        return new ToolCommand(Path.Combine(root, @"python\python.exe"), "-I", "-B", Path.Combine(slot, "main.py"));
    }
}

internal sealed class CppProfile : ILanguageProfile
{
    public Language Language { get { return Language.Cpp; } }
    public string SourceFileName { get { return "main.cpp"; } }
    public ToolCommand Compile(string root, string slot)
    {
        return new ToolCommand(Path.Combine(root, @"mingw\bin\g++.exe"),
            "-O2", "-std=c++17", "-static", "-o", Path.Combine(slot, "main.exe"), Path.Combine(slot, "main.cpp"));
    }
    public ToolCommand Run(string root, string slot) { return new ToolCommand(Path.Combine(slot, "main.exe")); }
}
```
Strategy thứ hai cùng trục là `ICodeTemplateGenerator`: sinh **hàm mẫu** (stub) và **driver** (đọc stdin → gọi hàm của người dùng → in kết quả) từ chữ ký hàm của bài. Mỗi ngôn ngữ có một implementation riêng.
Bản đầy đủ: `code-execution-sandbox/references/judge-implementation.md`.

## 2. Factory — chọn strategy

```csharp
public interface ILanguageProfileFactory { ILanguageProfile Get(Language language); }

internal sealed class LanguageProfileFactory : ILanguageProfileFactory
{
    private readonly Dictionary<Language, ILanguageProfile> _map;

    public LanguageProfileFactory(IEnumerable<ILanguageProfile> profiles)
    {
        _map = profiles.ToDictionary(p => p.Language);
    }

    public ILanguageProfile Get(Language language)
    {
        ILanguageProfile p;
        if (_map.TryGetValue(language, out p)) return p;
        throw new NotSupportedException("Language " + language + " is not supported.");
    }
}

// DI (Microsoft.Extensions.DependencyInjection)
services.AddSingleton<ILanguageProfile, PythonProfile>();
services.AddSingleton<ILanguageProfile, CppProfile>();
services.AddSingleton<ILanguageProfileFactory, LanguageProfileFactory>();
```
Thêm Java chỉ cần tạo `JavaProfile` và thêm 1 dòng `AddSingleton`, đúng tinh thần **OCP**.

## 3. Template Method — quy trình chấm

Quy trình cố định gồm: chuẩn bị → compile → chạy từng test → so sánh → tổng hợp. Riêng bước so sánh có thể khác nhau (so chính xác, so số thực có sai số).

```csharp
public abstract class JudgeTemplate
{
    private readonly ICodeRunner _runner;
    protected JudgeTemplate(ICodeRunner runner) { _runner = runner; }

    public async Task<JudgeOutcome> JudgeAsync(JudgeRequest req, CancellationToken ct)
    {
        using (var session = await _runner.StartAsync(req.Language, req.SourceCode, req.Limits, ct))
        {
            var compile = await session.CompileAsync(ct);
            if (!compile.Success) return JudgeOutcome.CompilationError(compile.Message);

            int passed = 0, maxTime = 0;
            foreach (var test in req.TestCases.OrderBy(t => t.Order))
            {
                var run = await session.RunAsync(test.Input, ct);
                maxTime = Math.Max(maxTime, run.TimeMs);

                var verdict = ClassifyRun(run);
                if (verdict == null && !IsCorrect(run.Stdout, test.ExpectedOutput)) verdict = Verdict.WrongAnswer;
                if (verdict != null)
                    return JudgeOutcome.Failed(verdict.Value, passed, req.TestCases.Count, maxTime,
                                               test.IsHidden ? (int?)null : test.Order);
                passed++;
            }
            return JudgeOutcome.Accepted(passed, maxTime);
        }
    }

    protected virtual Verdict? ClassifyRun(RunResult r)
    {
        if (r.TimedOut) return Verdict.TimeLimitExceeded;
        if (r.OutOfMemory) return Verdict.MemoryLimitExceeded;
        if (r.ExitCode != 0) return Verdict.RuntimeError;
        if (r.OutputTruncated) return Verdict.WrongAnswer;
        return null;
    }

    // Hook: lớp con quyết định cách so sánh
    protected abstract bool IsCorrect(string actual, string expected);
}

public sealed class ExactMatchJudge : JudgeTemplate
{
    public ExactMatchJudge(ICodeRunner r) : base(r) { }
    protected override bool IsCorrect(string actual, string expected)
    {
        return OutputNormalizer.Normalize(actual) == OutputNormalizer.Normalize(expected);
    }
}

public sealed class FloatToleranceJudge : JudgeTemplate
{
    private readonly double _eps;
    public FloatToleranceJudge(ICodeRunner r, double epsilon = 1e-6) : base(r) { _eps = epsilon; }

    protected override bool IsCorrect(string actual, string expected)
    {
        var a = OutputNormalizer.Tokens(actual); var e = OutputNormalizer.Tokens(expected);
        if (a.Length != e.Length) return false;
        for (var i = 0; i < a.Length; i++)
        {
            double x, y;
            if (double.TryParse(a[i], NumberStyles.Float, CultureInfo.InvariantCulture, out x) &&
                double.TryParse(e[i], NumberStyles.Float, CultureInfo.InvariantCulture, out y))
            { if (Math.Abs(x - y) > _eps * Math.Max(1, Math.Abs(y))) return false; }
            else if (a[i] != e[i]) return false;
        }
        return true;
    }
}
```
Template Method có thể thay bằng Strategy `IOutputComparer`. Nên nêu cả hai trong báo cáo như một quyết định thiết kế: Template Method thể hiện **kế thừa + đa hình**, còn Strategy thể hiện **composition**.

## 4. Domain Event / Observer — phản ứng sau khi chấm

```csharp
// Domain
public interface IDomainEvent { DateTime OccurredAt { get; } }
public sealed class SubmissionJudgedEvent : IDomainEvent
{
    public SubmissionJudgedEvent(int submissionId, int userId, int problemId, Verdict verdict, DateTime at)
    { SubmissionId = submissionId; UserId = userId; ProblemId = problemId; Verdict = verdict; OccurredAt = at; }
    public int SubmissionId { get; private set; }
    public int UserId { get; private set; }
    public int ProblemId { get; private set; }
    public Verdict Verdict { get; private set; }
    public DateTime OccurredAt { get; private set; }
}

// Application
public interface IDomainEventHandler<in TEvent> where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent e, CancellationToken ct);
}

public sealed class UpdateUserStatsOnJudged : IDomainEventHandler<SubmissionJudgedEvent>
{
    private readonly IUserStatsRepository _stats;
    public UpdateUserStatsOnJudged(IUserStatsRepository stats) { _stats = stats; }

    public Task HandleAsync(SubmissionJudgedEvent e, CancellationToken ct)
    {
        return e.Verdict == Verdict.Accepted ? _stats.MarkSolvedAsync(e.UserId, e.ProblemId, ct) : Task.CompletedTask;
    }
}

// Infrastructure: dispatch sau SaveChanges
public sealed class DomainEventDispatcher : IDomainEventDispatcher
{
    private readonly IServiceProvider _sp;
    public DomainEventDispatcher(IServiceProvider sp) { _sp = sp; }

    public async Task DispatchAsync(IEnumerable<IDomainEvent> events, CancellationToken ct)
    {
        foreach (var e in events)
        {
            var handlerType = typeof(IDomainEventHandler<>).MakeGenericType(e.GetType());
            foreach (dynamic handler in _sp.GetServices(handlerType))   // GetServices: Microsoft.Extensions.DependencyInjection
                await handler.HandleAsync((dynamic)e, ct);
        }
    }
}
```
Trong `AppDbContext.SaveChangesAsync`: lấy event từ `ChangeTracker.Entries<BaseEntity>()`, gọi `base.SaveChangesAsync`, rồi dispatch và `ClearDomainEvents()`. Lưu ý: `dynamic` cần reference `Microsoft.CSharp`.

## 5. Specification — lọc bài toán

```csharp
public abstract class Specification<T>
{
    public abstract Expression<Func<T, bool>> ToExpression();
    public Specification<T> And(Specification<T> other) { return new AndSpecification<T>(this, other); }
}

internal sealed class AndSpecification<T> : Specification<T>
{
    private readonly Specification<T> _l, _r;
    public AndSpecification(Specification<T> l, Specification<T> r) { _l = l; _r = r; }

    public override Expression<Func<T, bool>> ToExpression()
    {
        var left = _l.ToExpression(); var right = _r.ToExpression();
        var p = Expression.Parameter(typeof(T));
        var body = Expression.AndAlso(
            new ParameterReplacer(left.Parameters[0], p).Visit(left.Body),
            new ParameterReplacer(right.Parameters[0], p).Visit(right.Body));
        return Expression.Lambda<Func<T, bool>>(body, p);
    }
}

internal sealed class ParameterReplacer : ExpressionVisitor
{
    private readonly ParameterExpression _from, _to;
    public ParameterReplacer(ParameterExpression from, ParameterExpression to) { _from = from; _to = to; }
    protected override Expression VisitParameter(ParameterExpression node) { return node == _from ? _to : base.VisitParameter(node); }
}

public sealed class DifficultySpec : Specification<Problem>
{
    private readonly Difficulty _d;
    public DifficultySpec(Difficulty d) { _d = d; }
    public override Expression<Func<Problem, bool>> ToExpression() { var d = _d; return p => p.Difficulty == d; }
}
```
EF6 **không** dịch được `Expression.Invoke`, nên phải dùng `ParameterReplacer` như trên. Với đồ án nhỏ, chỉ dùng Specification khi bộ lọc thật sự cần kết hợp động; nếu không, vài câu `if (...) q = q.Where(...)` trong repository là đủ.

## 6. Repository + Unit of Work

- Repository theo **aggregate root** (`IProblemRepository`, `ISubmissionRepository`). Không làm `IRepository<TestCase>` riêng, vì TestCase thuộc aggregate Problem.
- Truy vấn chỉ để hiển thị (danh sách, bảng xếp hạng) có thể tách thành `IProblemQueries` trả DTO bằng projection, theo kiểu CQRS nhẹ.
- `AppDbContext` hiện thực `IUnitOfWork`. Service gọi `SaveChangesAsync` **một lần** ở cuối use case.
- `AppDbContext` đăng ký **Scoped**, tức một instance mỗi HTTP request (web) hoặc mỗi job (worker).

## 7. Decorator — cache danh sách bài (tùy chọn)

```csharp
internal sealed class CachedProblemQueries : IProblemQueries
{
    private readonly IProblemQueries _inner;
    private readonly ObjectCache _cache = MemoryCache.Default;   // System.Runtime.Caching
    public CachedProblemQueries(IProblemQueries inner) { _inner = inner; }

    public async Task<ProblemDetailDto> GetBySlugAsync(string slug, CancellationToken ct)
    {
        var key = "problem:" + slug;
        var cached = _cache.Get(key) as ProblemDetailDto;
        if (cached != null) return cached;
        var dto = await _inner.GetBySlugAsync(slug, ct);
        if (dto != null) _cache.Set(key, dto, DateTimeOffset.UtcNow.AddMinutes(5));
        return dto;
    }
    // ... các method khác chuyển thẳng cho _inner
}

// DI thủ công (Microsoft.Extensions.DependencyInjection không có Decorate sẵn)
services.AddScoped<ProblemQueries>();
services.AddScoped<IProblemQueries>(sp => new CachedProblemQueries(sp.GetRequiredService<ProblemQueries>()));
```
Nhớ xóa cache khi Admin sửa bài. Nếu không thì nêu rõ thời gian trễ 5 phút trong báo cáo.

## 8. Composition ở UI — User Control

Phần UI lặp lại (badge độ khó, trình soạn code, danh sách bình luận) được tách thành `.ascx` có property public (`Difficulty`, `Language`, `ProblemId`). Đây là composition ở tầng trình bày. Không nên tạo cây `BasePage` nhiều tầng; `BasePage` chỉ chứa phần thật sự chung (hiển thị thông báo, `CurrentUser`).
