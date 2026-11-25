---
name: ef6-data
description: Làm việc với Entity Framework 6 trong BRIK.Infrastructure (.NET Framework 4.7.2) — DbContext, mapping Fluent API (EntityTypeConfiguration), Code First Migrations an toàn (Package Manager Console / ef6.exe), seed dữ liệu, concurrency RowVersion, tối ưu truy vấn (N+1, phân trang, projection), cấu hình connection string trong Web.config. Dùng khi người dùng nói "migration", "DbContext", "database", "EF", "Entity Framework", "seed", "query chậm", "lỗi Update-Database", "LocalDB", "SQL Server".
---

# EF6 trong BRIK

Tài nguyên:
- `references/ef6-templates.md` – `AppDbContext` (UoW + audit + domain events), configuration cho từng entity, migrations `Configuration`, seeder, concurrency, truy vấn mẫu.
- `references/troubleshooting.md` – lỗi thường gặp và cách xử lý.

## Vị trí

```
BRIK.Infrastructure/
  Persistence/
    AppDbContext.cs
    Configurations/<Entity>Configuration.cs
    Migrations/            # Configuration.cs + <timestamp>_<Name>.cs/.Designer.cs/.resx
    Seed/DbSeeder.cs
  Repositories/
```
Connection string tên `Default` nằm trong `BRIK/ConnectionStrings.config` (được tham chiếu qua `configSource`, đã gitignore). Worker đọc từ `BRIK.JudgeWorker/App.config` (hoặc file `configSource` tương tự).

## Bước 0 — Thiết lập (một lần)

- Package `EntityFramework` 6.5.x cho `BRIK.Infrastructure` (PackageReference) và cho project web (vì `Web.config` cần section `entityFramework` + provider `System.Data.SqlClient`).
- Provider: SQL Server / LocalDB (`(localdb)\MSSQLLocalDB`). EF6 cũng có SQLite (System.Data.SQLite) nhưng **không hỗ trợ migrations**, nên không dùng.
- Tạo `AppDbContext` với constructor nhận connection string (hoặc tên `"name=Default"`) và constructor không tham số dành cho design-time/migrations.
- Bật migrations: `Enable-Migrations -ProjectName BRIK.Infrastructure -StartUpProjectName BRIK -MigrationsDirectory Persistence\Migrations`.
- Tắt lazy loading và proxy (`LazyLoadingEnabled = false`, `ProxyCreationEnabled = false`) để tránh N+1 ngầm và lỗi serialize. Load tường minh bằng `Include`.
- **Không** dùng initializer tự tạo DB (`CreateDatabaseIfNotExists`) ở production. Gọi `Database.SetInitializer<AppDbContext>(null)` và chỉ dùng migrations.

## Bước 1 — Thêm/sửa entity

1. Entity nằm ở Domain (skill `webforms-feature`), không có attribute EF.
2. Tạo `<Entity>Configuration : EntityTypeConfiguration<Entity>` theo quy tắc:

| Khía cạnh | Quy tắc |
|---|---|
| Khóa | `HasKey(x => x.Id)`, `int` identity (`DatabaseGeneratedOption.Identity`) |
| Chuỗi | Luôn `HasMaxLength` (Title 200, Slug 100, Email 256, UserName 50). `SourceCode`, `Description`, `Input`, `ExpectedOutput` dùng `IsMaxLength()` và validate độ dài ở Domain |
| Enum | EF6 lưu enum dạng `int`. Giữ giá trị số cố định trong enum, không đổi thứ tự |
| DateTime | `HasColumnType("datetime2")`, luôn lưu UTC |
| Bắt buộc | `IsRequired()` cho mọi string bắt buộc |
| Thuộc tính không map | `Ignore(x => x.DomainEvents)`, các property tính toán (`TestCases` dạng read-only) |
| Collection trong aggregate | Map property `internal` (`TestCaseSet`) bằng `HasMany(p => p.TestCaseSet).WithRequired().HasForeignKey(t => t.ProblemId).WillCascadeOnDelete(true)`, nhờ `InternalsVisibleTo("BRIK.Infrastructure")` |
| Quan hệ giữa aggregate | Chỉ lưu Id (`ProblemId`), FK với `WillCascadeOnDelete(false)`, không có navigation ngược |
| Index | `HasIndex(x => x.Slug).IsUnique()` (EF 6.2+). Unique: `Problem.Slug`, `User.Email`, `User.UserName`. Composite: `Submission(UserId, CreatedAt)`, `Submission(ProblemId, Verdict)`, `Submission(Status, Id)` cho worker |
| Xóa mềm | `IsDeleted` + lọc trong repository/queries (EF6 không có global query filter) |
| Concurrency | `Submission.RowVersion` → `Property(x => x.RowVersion).IsRowVersion()` |
| Nhiều-nhiều | `Problem` ↔ `Tag`: `HasMany(p => p.TagSet).WithMany().Map(m => m.ToTable("ProblemTags").MapLeftKey("ProblemId").MapRightKey("TagId"))` |

3. Đăng ký configuration: `modelBuilder.Configurations.AddFromAssembly(typeof(AppDbContext).Assembly)`.
4. Thêm `DbSet<T>` nếu entity là aggregate root.

## Bước 2 — Migration (quy trình an toàn)

Trong **Package Manager Console** (Default project = `BRIK.Infrastructure`, startup project = `BRIK`):
```powershell
Add-Migration <TenMoTaThayDoi> -ProjectName BRIK.Infrastructure -StartUpProjectName BRIK
```
Khi chạy ngoài Visual Studio (agent/CLI), dùng `ef6.exe` đi kèm package. Phải build trước, và xem cờ chính xác bằng `ef6.exe migrations add --help`:
```powershell
$ef6 = Get-ChildItem "$env:USERPROFILE\.nuget\packages\entityframework\6.5.*\tools\net45\any\ef6.exe" | Select-Object -Last 1
& $ef6 migrations add <Name> --assembly BRIK.Infrastructure\bin\Debug\net472\BRIK.Infrastructure.dll `
    --project-dir BRIK.Infrastructure --root-namespace BRIK.Infrastructure `
    --config Web.config --data-dir App_Data --language C#
```

Sau khi sinh, **đọc file migration** và kiểm tra:
- [ ] Có `DropColumn`/`DropTable`/`AlterColumn` thu hẹp kiểu? Có thể mất dữ liệu: hỏi người dùng, hoặc chia thành 2 bước (thêm cột mới → copy bằng `Sql("UPDATE ...")` → xóa cột cũ).
- [ ] Đổi tên property nhưng EF hiểu thành Drop + Add? Sửa thành `RenameColumn`.
- [ ] Thêm cột NOT NULL vào bảng đã có dữ liệu? Cần `defaultValue` / `defaultValueSql`.
- [ ] Tên migration mô tả được thay đổi (`AddSubmissionRowVersion`), không phải `Update1`.
- [ ] File `.resx` (model snapshot) được sinh kèm và đã nằm trong project.

Áp dụng: `Update-Database -ProjectName BRIK.Infrastructure -StartUpProjectName BRIK` (hoặc `ef6.exe database update ...`).
Hoàn tác migration **chưa áp dụng ở đâu cả**: xóa 3 file của migration đó. Đã áp dụng ở local thì chạy `Update-Database -TargetMigration <TênTrước>` rồi mới xóa. Migration **đã áp dụng trên DB dùng chung**: không xóa, tạo migration mới để sửa.
Xuất script cho báo cáo/triển khai: `Update-Database -Script -SourceMigration $InitialDatabase` rồi lưu vào `docs/db/schema.sql`.

## Bước 3 — Viết truy vấn (quy tắc quyết định)

| Mục đích | Cách viết |
|---|---|
| Đọc để hiển thị (list/detail) | `AsNoTracking()` + `Select(x => new Dto { ... })` (EF6 chỉ dịch được object initializer, không dịch constructor có tham số) |
| Đọc để sửa rồi lưu | Tracking, load đủ aggregate (`Include(p => p.TestCaseSet)`) |
| Danh sách | Luôn phân trang, `pageSize` kẹp trong 1..100, `OrderBy` xác định trước `Skip` |
| Đếm/tồn tại | `AnyAsync` thay vì `CountAsync() > 0` |
| Cập nhật hàng loạt | EF6 không có `ExecuteUpdate`: dùng `Database.ExecuteSqlCommandAsync("UPDATE ... WHERE Id = @p0", id)` có tham số |
| SQL thô | `SqlQuery<T>("... WHERE Slug = @p0", slug)` / `SqlParameter`. **Cấm** nối chuỗi input vào SQL |
| Worker lấy job | `Where(s => s.Status == Pending).OrderBy(s => s.Id).Take(n)`, gọi `StartJudging()` rồi `SaveChanges` với RowVersion. Gặp `DbUpdateConcurrencyException` nghĩa là worker khác đã lấy job, bỏ qua |
| async | `using System.Data.Entity;` để có `ToListAsync`, `FirstOrDefaultAsync`... Mỗi `DbContext` chỉ chạy 1 query tại một thời điểm (không `Task.WhenAll` trên cùng context) |

**Phát hiện N+1**: trong Debug, gán `db.Database.Log = s => System.Diagnostics.Debug.Write(s);`. Nếu số câu SQL tăng theo số dòng hiển thị (thường do gọi service trong `ItemDataBound`), hãy chuyển sang projection một lần.

## Bước 4 — Seed dữ liệu

- Dữ liệu tham chiếu cố định (tag) và dữ liệu demo (admin, 5–10 bài + test case) đặt trong `DbSeeder.Seed(AppDbContext)`, viết **idempotent** (dùng `AddOrUpdate` theo khóa tự nhiên như `Slug`/`Name`, hoặc kiểm tra `Any()` trước khi thêm).
- Gọi từ `Migrations/Configuration.Seed()` (chạy sau mỗi `Update-Database`).
- Mật khẩu admin lấy từ `ConfigurationManager.AppSettings["Seed:AdminPassword"]` (nằm trong `AppSettings.secrets.config`), không hard-code. Thiếu giá trị thì bỏ qua việc tạo admin và ghi cảnh báo.

## Bước 5 — Xác minh

```powershell
& $msbuild BRIK.slnx /restore /p:RestorePackagesConfig=true /v:minimal
# PMC: Get-Migrations -ProjectName BRIK.Infrastructure -StartUpProjectName BRIK
dotnet test BRIK.Tests --filter "Category=Database"     # cần LocalDB
```
Nếu lệnh EF lỗi, xem `references/troubleshooting.md`.
