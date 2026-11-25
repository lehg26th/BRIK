# Test templates (xUnit 2, net472, C# 7.3)

## 0. BRIK.Tests.csproj

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net472</TargetFramework>
    <LangVersion>7.3</LangVersion>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.*" />
    <PackageReference Include="xunit" Version="2.9.*" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.8.*" />
    <PackageReference Include="NSubstitute" Version="5.*" />
    <PackageReference Include="coverlet.collector" Version="6.*" />
  </ItemGroup>
  <ItemGroup>
    <ProjectReference Include="..\BRIK.Domain\BRIK.Domain.csproj" />
    <ProjectReference Include="..\BRIK.Application\BRIK.Application.csproj" />
    <ProjectReference Include="..\BRIK.Infrastructure\BRIK.Infrastructure.csproj" />
  </ItemGroup>
  <ItemGroup>
    <None Update="App.config" CopyToOutputDirectory="PreserveNewest" />   <!-- connection string LocalDB cho test Database -->
  </ItemGroup>
</Project>
```
Khi đã ổn định, nên thay `*` bằng phiên bản cố định để build lặp lại được.

## 1. Test data builder

```csharp
namespace BRIK.Tests.TestUtilities
{
    public sealed class SubmissionBuilder
    {
        private int _userId = 1, _problemId = 1;
        private Language _language = Language.Python;
        private SubmissionKind _kind = SubmissionKind.Submit;
        private string _source = "print(1)";
        private bool _running;
        public static readonly DateTime Now = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        public SubmissionBuilder ByUser(int id) { _userId = id; return this; }
        public SubmissionBuilder ForProblem(int id) { _problemId = id; return this; }
        public SubmissionBuilder WithSource(string s) { _source = s; return this; }
        public SubmissionBuilder AsRun() { _kind = SubmissionKind.Run; return this; }
        public SubmissionBuilder Running() { _running = true; return this; }

        public Submission Build()
        {
            var s = Submission.Create(_userId, _problemId, _language, _kind, _source, Now);
            if (_running) s.StartJudging();
            return s;
        }
    }
}
```
Cần gán `Id` cho entity khi test (EF thường tự sinh)? Nhờ `InternalsVisibleTo("BRIK.Tests")`, thêm vào `BaseEntity` một method `internal void SetIdForTest(int id)`, hoặc dùng reflection trong builder.

## 2. Domain — invariant, biên, chuyển trạng thái

```csharp
public class SubmissionTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(65536)]
    public void Create_WithSourceWithinLimit_IsPending(int length)
    {
        var s = new SubmissionBuilder().WithSource(new string('a', length)).Build();
        Assert.Equal(SubmissionStatus.Pending, s.Status);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_WithBlankSource_Throws(string source)
    {
        Assert.Throws<DomainException>(() => new SubmissionBuilder().WithSource(source).Build());
    }

    [Fact]
    public void Create_WithSourceOverLimit_Throws()
    {
        Assert.Throws<DomainException>(() => new SubmissionBuilder().WithSource(new string('a', 65537)).Build());
    }

    [Fact]
    public void StartJudging_WhenRunning_Throws()
    {
        var s = new SubmissionBuilder().Running().Build();
        Assert.Throws<DomainException>(() => s.StartJudging());
    }

    [Fact]
    public void Complete_WhenAcceptedButNotAllPassed_Throws()
    {
        var s = new SubmissionBuilder().Running().Build();
        Assert.Throws<DomainException>(() =>
            s.Complete(Verdict.Accepted, 2, 3, 10, null, null, SubmissionBuilder.Now));
    }

    [Fact]
    public void Complete_SubmitKind_RaisesJudgedEvent()
    {
        var s = new SubmissionBuilder().Running().Build();
        s.Complete(Verdict.Accepted, 3, 3, 10, null, null, SubmissionBuilder.Now);
        Assert.Single(s.DomainEvents.OfType<SubmissionJudgedEvent>());
    }

    [Fact]
    public void Complete_RunKind_DoesNotRaiseEvent()
    {
        var s = new SubmissionBuilder().AsRun().Running().Build();
        s.Complete(Verdict.Accepted, 1, 1, 10, null, null, SubmissionBuilder.Now);
        Assert.Empty(s.DomainEvents);
    }
}
```

## 3. Application — fake + phân quyền

```csharp
namespace BRIK.Tests.TestUtilities
{
    public sealed class FakeClock : IClock
    {
        public FakeClock(DateTime now) { UtcNow = now; }
        public DateTime UtcNow { get; set; }
    }

    public sealed class FakeCurrentUser : ICurrentUser
    {
        private readonly string[] _roles;
        private FakeCurrentUser(int? id, params string[] roles) { UserId = id; _roles = roles; }
        public static FakeCurrentUser Anonymous() { return new FakeCurrentUser(null); }
        public static FakeCurrentUser User(int id) { return new FakeCurrentUser(id, "User"); }
        public static FakeCurrentUser Admin(int id) { return new FakeCurrentUser(id, "Admin"); }
        public bool IsAuthenticated { get { return UserId.HasValue; } }
        public int? UserId { get; private set; }
        public bool IsInRole(string role) { return _roles.Contains(role); }
    }

    public sealed class InMemorySubmissionRepository : ISubmissionRepository
    {
        public readonly List<Submission> Items = new List<Submission>();
        public Task<Submission> GetByIdAsync(int id, CancellationToken ct) { return Task.FromResult(Items.FirstOrDefault(s => s.Id == id)); }
        public void Add(Submission s) { Items.Add(s); }
        public Task<int> CountSinceAsync(int userId, DateTime since, CancellationToken ct)
        {
            return Task.FromResult(Items.Count(s => s.UserId == userId && s.CreatedAt >= since));
        }
    }
}

public class SubmissionServiceTests
{
    private readonly InMemorySubmissionRepository _repo = new InMemorySubmissionRepository();
    private readonly IProblemRepository _problems = Substitute.For<IProblemRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly FakeClock _clock = new FakeClock(SubmissionBuilder.Now);

    private SubmissionService Sut(ICurrentUser user)
    {
        return new SubmissionService(_repo, _problems, _uow, user, _clock);
    }

    private static SubmitSolutionRequest Req(string source = "print(1)")
    {
        return new SubmitSolutionRequest(7, Language.Python, source, SubmissionKind.Submit);
    }

    [Fact]
    public async Task SubmitAsync_PublishedProblem_SavesPendingSubmission()
    {
        _problems.IsPublishedAsync(7, Arg.Any<CancellationToken>()).Returns(true);

        var result = await Sut(FakeCurrentUser.User(1)).SubmitAsync(Req(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(SubmissionStatus.Pending, Assert.Single(_repo.Items).Status);
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SubmitAsync_Anonymous_ReturnsForbidden()
    {
        var result = await Sut(FakeCurrentUser.Anonymous()).SubmitAsync(Req(), CancellationToken.None);
        Assert.Equal(ErrorType.Forbidden, result.Error.Type);
    }

    [Fact]
    public async Task SubmitAsync_DraftProblem_ReturnsNotFound()
    {
        _problems.IsPublishedAsync(7, Arg.Any<CancellationToken>()).Returns(false);
        var result = await Sut(FakeCurrentUser.User(1)).SubmitAsync(Req(), CancellationToken.None);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task SubmitAsync_SixthWithinAMinute_IsRateLimited()
    {
        _problems.IsPublishedAsync(7, Arg.Any<CancellationToken>()).Returns(true);
        for (var i = 0; i < 5; i++) _repo.Add(new SubmissionBuilder().ByUser(1).Build());

        var result = await Sut(FakeCurrentUser.User(1)).SubmitAsync(Req(), CancellationToken.None);

        Assert.Equal(ErrorType.TooManyRequests, result.Error.Type);
    }
}

public class SubmissionQueriesTests
{
    [Fact]
    public async Task GetDetailAsync_OtherUsersSubmission_ReturnsNotFound()
    {
        var read = Substitute.For<ISubmissionReadStore>();
        read.GetSubmissionDetailAsync(5, Arg.Any<CancellationToken>()).Returns(new SubmissionDetailDto { Id = 5, OwnerId = 1 });
        var sut = new SubmissionQueries(read, FakeCurrentUser.User(2));

        var result = await sut.GetDetailAsync(5, CancellationToken.None);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);   // không phải Forbidden: không lộ sự tồn tại
    }
}
```

## 4. Hàm thuần — OutputNormalizer, PBKDF2

```csharp
public class OutputNormalizerTests
{
    [Theory]
    [InlineData("1 2\r\n", "1 2")]
    [InlineData("1 2   \n\n\n", "1 2")]
    [InlineData("a\rb", "a\nb")]
    [InlineData("  x", "  x")]          // giữ khoảng trắng đầu dòng
    public void Normalize_Variants(string input, string expected)
    {
        Assert.Equal(expected, OutputNormalizer.Normalize(input));
    }
}

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _sut = new Pbkdf2PasswordHasher();

    [Fact] public void Verify_CorrectPassword_True() { Assert.True(_sut.Verify("Secret#123", _sut.Hash("Secret#123"))); }
    [Fact] public void Verify_WrongPassword_False() { Assert.False(_sut.Verify("secret#123", _sut.Hash("Secret#123"))); }
    [Fact] public void Hash_SamePassword_DifferentSalt() { Assert.NotEqual(_sut.Hash("x12345678"), _sut.Hash("x12345678")); }
}
```

## 5. Integration EF6 + LocalDB (rollback mỗi test)

```csharp
// BRIK.Tests/App.config
// <connectionStrings>
//   <add name="Test" providerName="System.Data.SqlClient"
//        connectionString="Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BRIK_Test;Integrated Security=True;MultipleActiveResultSets=True" />
// </connectionStrings>

public sealed class DatabaseFixture
{
    public DatabaseFixture()
    {
        // Áp dụng migrations một lần cho DB test (không dùng DropCreate để kiểm tra luôn migrations)
        var cfg = new BRIK.Infrastructure.Persistence.Migrations.Configuration
        {
            TargetDatabase = new DbConnectionInfo("Test")
        };
        new DbMigrator(cfg).Update();
    }
    public AppDbContext NewContext() { return new AppDbContext("name=Test"); }
}

[CollectionDefinition("Database")]
public class DatabaseCollection : ICollectionFixture<DatabaseFixture> { }

[Collection("Database")]
[Trait("Category", "Database")]
public class ProblemRepositoryTests
{
    private readonly DatabaseFixture _fx;
    public ProblemRepositoryTests(DatabaseFixture fx) { _fx = fx; }

    [Fact]
    public async Task Add_DuplicateSlug_ThrowsDbUpdateException()
    {
        using (new TransactionScope(TransactionScopeAsyncFlowOption.Enabled))   // không Complete() → rollback
        using (var db = _fx.NewContext())
        {
            db.Problems.Add(new ProblemBuilder().WithTitle("Two Sum Test").Build());
            db.Problems.Add(new ProblemBuilder().WithTitle("Two Sum Test").Build());
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }
}
```
`Configuration` là `internal`, nên test truy cập được nhờ `InternalsVisibleTo("BRIK.Tests")` trong Infrastructure. `TransactionScopeAsyncFlowOption` cần `System.Transactions`.

## 6. Test judge thật (Job Object + toolchain cục bộ)

```csharp
[Trait("Category", "Judge")]
public class LocalProcessCodeRunnerTests
{
    [Theory]
    [InlineData("while True: pass", Verdict.TimeLimitExceeded)]
    // Cấp phát dần cho tới khi chạm giới hạn → đỉnh RAM ≥ 90% → MLE.
    // (Xin 1 khối 1GB một lần sẽ thất bại ngay khi đỉnh RAM còn thấp → RuntimeError, đúng theo heuristic.)
    [InlineData("a = []\nwhile True: a.append(bytearray(10**6))", Verdict.MemoryLimitExceeded)]
    [InlineData("a = bytearray(1024 * 1024 * 1024)", Verdict.RuntimeError)]
    [InlineData("import subprocess; subprocess.run(['cmd.exe', '/c', 'echo x'], check=True)", Verdict.RuntimeError)]
    [InlineData("def broken(:", Verdict.RuntimeError)]                                 // Python: lỗi cú pháp là RE, không có bước compile
    public async Task Python_HostileOrBrokenCode_IsContained(string code, Verdict expected)
    {
        var judge = TestJudgeFactory.CreateLocal();   // LocalProcessCodeRunner + profiles thật, đọc C:\brik-judge
        var outcome = await judge.JudgeAsync(Language.Python, JudgeFixtures.EchoSignature, code,
                                             JudgeFixtures.OneTest, new SandboxLimits(1000, 256, 1 << 20), CancellationToken.None);
        Assert.Equal(expected, outcome.Verdict);
    }

    [Fact]
    public async Task Cpp_SyntaxError_IsCompilationError()
    {
        var judge = TestJudgeFactory.CreateLocal();
        var outcome = await judge.JudgeAsync(Language.Cpp, JudgeFixtures.EchoSignature, "int main( {",
                                             JudgeFixtures.OneTest, new SandboxLimits(1000, 256, 1 << 20), CancellationToken.None);
        Assert.Equal(Verdict.CompilationError, outcome.Verdict);
        Assert.DoesNotContain(@"C:\brik-judge", outcome.CompileOutput);   // không lộ đường dẫn nội bộ
    }
}
```
`TestJudgeFactory.CreateLocal()` đọc `Judge:JudgeRoot` từ `BRIK.Tests/App.config`. xUnit 2 không hỗ trợ bỏ qua test lúc chạy, nên trên máy chưa setup thì **loại nhóm này** bằng `--filter "Category!=Judge"` (CI/máy bạn cùng nhóm cũng vậy). Chạy riêng khi máy đã setup: `dotnet test BRIK.Tests --filter "Category=Judge"`.

## 7. Mẫu checklist kiểm thử thủ công (`docs/testing/manual-checklist-<feature>.md`)

```markdown
# Checklist — Nộp bài (Problems/Detail.aspx, Submissions/Detail.aspx)
Môi trường: IIS Express https://localhost:44391, DB seed mặc định, JudgeWorker đang chạy (đã setup C:\brik-judge). Ngày: ____ Người test: ____

| # | Bước | Kỳ vọng | Kết quả |
|---|---|---|---|
| 1 | Chưa đăng nhập, mở /Problems/Detail.aspx?slug=two-sum, bấm Nộp bài | Chuyển tới trang đăng nhập, quay lại đúng bài sau khi đăng nhập | |
| 2 | Đăng nhập, để trống editor, bấm Nộp | Validator báo "Vui lòng nhập code", không tạo submission | |
| 3 | Tắt JavaScript, lặp lại bước 2 | Server vẫn chặn (Page.IsValid / service Validation) | |
| 4 | Nộp code đúng | Chuyển tới /Submissions/Detail.aspx?id=…, hiện "Đang chấm…", sau ≤ 10s hiện Accepted, Timer dừng | |
| 5 | F5 trang kết quả sau khi nộp | Không nộp lại (PRG) | |
| 6 | User B mở /Submissions/Detail.aspx?id=<của A> | Trang 404 | |
| 7 | Nộp code in `<script>alert(1)</script>` | Hiện nguyên văn, không chạy script | |
| 8 | Nộp 6 lần trong 1 phút | Lần 6 báo "Bạn nộp quá nhanh…" | |
```
