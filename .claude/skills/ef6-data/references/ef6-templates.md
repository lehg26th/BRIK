# EF6 templates (C# 7.3)

## AppDbContext (UoW + audit + domain events)

```csharp
using System.Data.Entity;
using System.Data.Entity.Infrastructure;

namespace BRIK.Infrastructure.Persistence
{
    public class AppDbContext : DbContext, IUnitOfWork
    {
        private readonly IDomainEventDispatcher _dispatcher;   // có thể null (design-time, test)

        static AppDbContext() { Database.SetInitializer<AppDbContext>(null); }   // chỉ dùng migrations

        public AppDbContext() : this("name=Default", null) { }   // design-time / migrations

        public AppDbContext(string nameOrConnectionString, IDomainEventDispatcher dispatcher = null)
            : base(nameOrConnectionString)
        {
            _dispatcher = dispatcher;
            Configuration.LazyLoadingEnabled = false;
            Configuration.ProxyCreationEnabled = false;
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Problem> Problems { get; set; }
        public DbSet<Tag> Tags { get; set; }
        public DbSet<Submission> Submissions { get; set; }
        public DbSet<Comment> Comments { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            modelBuilder.Conventions.Remove<System.Data.Entity.ModelConfiguration.Conventions.PluralizingTableNameConvention>();
            modelBuilder.Properties<DateTime>().Configure(c => c.HasColumnType("datetime2"));
            modelBuilder.Properties<string>().Configure(c => c.IsUnicode(true));
            modelBuilder.Configurations.AddFromAssembly(typeof(AppDbContext).Assembly);
        }

        public async Task<int> SaveChangesAsync(CancellationToken ct)   // IUnitOfWork
        {
            var entities = ChangeTracker.Entries<BaseEntity>().Select(e => e.Entity)
                                        .Where(e => e.DomainEvents.Count > 0).ToList();
            var events = entities.SelectMany(e => e.DomainEvents).ToList();

            var result = await base.SaveChangesAsync(ct);   // ném DbUpdateConcurrencyException nếu RowVersion lệch

            entities.ForEach(e => e.ClearDomainEvents());
            if (_dispatcher != null && events.Count > 0) await _dispatcher.DispatchAsync(events, ct);
            return result;
        }
    }
}
```
Khi đăng ký DI kèm dispatcher: `services.AddScoped(sp => new AppDbContext(cs, sp.GetRequiredService<IDomainEventDispatcher>()));`.
Lưu ý: event được dispatch **sau** khi commit, nên handler cập nhật thống kê phải tự gọi `SaveChangesAsync`, và lỗi trong handler không rollback submission. Ghi điều này trong báo cáo như một đánh đổi.

## Configurations

```csharp
using System.Data.Entity.ModelConfiguration;
using System.ComponentModel.DataAnnotations.Schema;   // DatabaseGeneratedOption (chỉ ở Infrastructure)

internal sealed class ProblemConfiguration : EntityTypeConfiguration<Problem>
{
    public ProblemConfiguration()
    {
        ToTable("Problems");
        HasKey(p => p.Id);
        Property(p => p.Id).HasDatabaseGeneratedOption(DatabaseGeneratedOption.Identity);
        Property(p => p.Title).IsRequired().HasMaxLength(200);
        Property(p => p.SlugValue).HasColumnName("Slug").IsRequired().HasMaxLength(100);
        HasIndex(p => p.SlugValue).IsUnique();
        Property(p => p.Description).IsRequired().IsMaxLength();
        Property(p => p.FunctionSignature).IsRequired().HasMaxLength(2000);   // JSON chữ ký hàm
        Ignore(p => p.Slug);
        Ignore(p => p.TestCases);
        Ignore(p => p.DomainEvents);

        HasMany(p => p.TestCaseSet).WithRequired().HasForeignKey(t => t.ProblemId).WillCascadeOnDelete(true);
        HasMany(p => p.TagSet).WithMany().Map(m => m.ToTable("ProblemTags").MapLeftKey("ProblemId").MapRightKey("TagId"));
    }
}

internal sealed class TestCaseConfiguration : EntityTypeConfiguration<TestCase>
{
    public TestCaseConfiguration()
    {
        ToTable("TestCases");
        Property(t => t.Input).IsRequired().IsMaxLength();
        Property(t => t.ExpectedOutput).IsRequired().IsMaxLength();
        HasIndex(t => new { t.ProblemId, t.Order }).IsUnique();
        Ignore(t => t.DomainEvents);
    }
}

internal sealed class SubmissionConfiguration : EntityTypeConfiguration<Submission>
{
    public SubmissionConfiguration()
    {
        ToTable("Submissions");
        Property(s => s.SourceCode).IsRequired().IsMaxLength();
        Property(s => s.CompileOutput).HasMaxLength(4000);
        Property(s => s.RowVersion).IsRowVersion();
        HasIndex(s => new { s.UserId, s.CreatedAt });
        HasIndex(s => new { s.ProblemId, s.Verdict });
        HasIndex(s => new { s.Status, s.Id });
        Ignore(s => s.DomainEvents);
    }
}
```
EF6 không cấu hình được FK tới aggregate khác khi không có navigation. Có hai cách:
1. **Đơn giản (khuyến nghị):** để FK `UserId`/`ProblemId` là cột `int` có index, rồi thêm ràng buộc FK bằng tay trong migration: `AddForeignKey("dbo.Submissions", "ProblemId", "dbo.Problems", "Id", cascadeDelete: false);`.
2. Thêm navigation `internal virtual Problem Problem { get; private set; }` vào entity để EF tự sinh FK. Cách này đánh đổi bằng một tham chiếu chéo aggregate.

## Migrations Configuration + Seed

```csharp
namespace BRIK.Infrastructure.Persistence.Migrations
{
    internal sealed class Configuration : DbMigrationsConfiguration<AppDbContext>
    {
        public Configuration()
        {
            AutomaticMigrationsEnabled = false;
            MigrationsDirectory = @"Persistence\Migrations";
            MigrationsNamespace = "BRIK.Infrastructure.Persistence.Migrations";
        }

        protected override void Seed(AppDbContext db) { DbSeeder.Seed(db, new Pbkdf2PasswordHasher(), DateTime.UtcNow); }
    }
}
```

## DbSeeder (idempotent)

```csharp
internal static class DbSeeder
{
    public static void Seed(AppDbContext db, IPasswordHasher hasher, DateTime now)
    {
        foreach (var name in new[] { "Array", "String", "Hash Table", "Dynamic Programming", "Math", "Two Pointers" })
            if (!db.Tags.Any(t => t.Name == name)) db.Tags.Add(Tag.Create(name));

        var adminPassword = ConfigurationManager.AppSettings["Seed:AdminPassword"];
        if (!string.IsNullOrEmpty(adminPassword) && !db.Users.Any(u => u.UserName == "admin"))
            db.Users.Add(User.Register("admin", "admin@brik.local", hasher.Hash(adminPassword), Role.Admin, now));
        else if (string.IsNullOrEmpty(adminPassword))
            System.Diagnostics.Trace.TraceWarning("Seed:AdminPassword not set; admin user not created.");

        if (!db.Problems.Any(p => p.SlugValue == "two-sum"))
        {
            var p = Problem.Create("Two Sum", "Cho mảng số nguyên ...", Difficulty.Easy, 2000, 256,
                                   "{\"name\":\"twoSum\",\"params\":[{\"name\":\"nums\",\"type\":\"int[]\"},{\"name\":\"target\",\"type\":\"int\"}],\"returns\":\"int[]\"}", now);
            p.AddTestCase("[2,7,11,15]\n9", "[0,1]", isHidden: false, now: now);
            p.AddTestCase("[3,2,4]\n6", "[1,2]", isHidden: true, now: now);
            p.Publish();
            db.Problems.Add(p);
        }
        db.SaveChanges();
    }
}
```
`ConfigurationManager.AppSettings` trong context `Update-Database` đọc config của **startup project** (`BRIK/Web.config` và file `AppSettings.secrets.config` mà nó trỏ tới).

## Worker claim job với concurrency

```csharp
public async Task<IReadOnlyList<int>> ClaimPendingAsync(int max, CancellationToken ct)
{
    var claimed = new List<int>();
    var candidates = await _db.Submissions.Where(s => s.Status == SubmissionStatus.Pending)
                                          .OrderBy(s => s.Id).Take(max).ToListAsync(ct);
    foreach (var s in candidates)
    {
        s.StartJudging();
        try { await _db.SaveChangesAsync(ct); claimed.Add(s.Id); }
        catch (DbUpdateConcurrencyException)
        {
            _db.Entry(s).State = EntityState.Detached;   // worker khác đã lấy
        }
    }
    return claimed;
}
```

## Danh sách bài kèm trạng thái "đã giải" của user (projection 1 câu SQL)

Đây là `ProblemReadStore` (Infrastructure). `IProblemQueries.Search(filter, skip, take)` ở Application lấy `userId` từ `ICurrentUser` rồi gọi method này; trang `.aspx` chỉ gọi `IProblemQueries`.

```csharp
public PagedResult<ProblemListItemDto> Search(ProblemFilter f, int skip, int take, int? userId)
{
    var q = _db.Problems.AsNoTracking().Where(p => p.Status == ProblemStatus.Published && !p.IsDeleted);
    if (f.Difficulty.HasValue) { var d = f.Difficulty.Value; q = q.Where(p => p.Difficulty == d); }
    if (!string.IsNullOrWhiteSpace(f.Search)) { var s = f.Search.Trim(); q = q.Where(p => p.Title.Contains(s)); }   // tham số hóa
    if (!string.IsNullOrWhiteSpace(f.Tag)) { var t = f.Tag; q = q.Where(p => p.TagSet.Any(x => x.Name == t)); }

    var total = q.Count();
    var items = q.OrderBy(p => p.Id).Skip(skip).Take(Math.Min(Math.Max(take, 1), 100))
        .Select(p => new ProblemListItemDto
        {
            Id = p.Id, Title = p.Title, Slug = p.SlugValue, Difficulty = p.Difficulty,
            IsSolved = userId != null && _db.Submissions.Any(s => s.ProblemId == p.Id && s.UserId == userId
                                                              && s.Kind == SubmissionKind.Submit && s.Verdict == Verdict.Accepted),
            AcceptanceRate = _db.Submissions.Count(s => s.ProblemId == p.Id && s.Kind == SubmissionKind.Submit) == 0 ? 0 :
                (double)_db.Submissions.Count(s => s.ProblemId == p.Id && s.Kind == SubmissionKind.Submit && s.Verdict == Verdict.Accepted)
                / _db.Submissions.Count(s => s.ProblemId == p.Id && s.Kind == SubmissionKind.Submit)
        }).ToList();

    return new PagedResult<ProblemListItemDto>(items, total);
}
```
Khi dữ liệu lớn, chuyển `AcceptanceRate` sang cột thống kê được cập nhật bởi handler `SubmissionJudgedEvent`.
