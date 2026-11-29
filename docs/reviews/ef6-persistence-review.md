# Review tầng persistence EF6 (BRIK.Infrastructure/Persistence)

- **Chế độ:** A (review code), giới hạn ở các file vừa đổi/thêm.
- **Ngày:** 2026-11-29. **Người review:** oop-reviewer.
- **Phạm vi đọc:** `BRIK.Infrastructure/Persistence/` (AppDbContext, 6 Configurations, `Migrations/Configuration.cs`, `202611290202073_InitialCreate.*`, `Seed/DbSeeder.cs`), `BRIK.Infrastructure/BRIK.Infrastructure.csproj`, `Web.config`, `BRIK.csproj` (mục ConnectionStrings), `BRIK.JudgeWorker/App.config` + csproj, hai file `ConnectionStrings.example.config`. Đối chiếu: `BRIK.Domain/`, `docs/specs/SRS.md` §3.5, `docs/reviews/domain-layer-review.md` (M2, L2), skill `.claude/skills/ef6-data/`.
- **Không sửa code.** Báo cáo chỉ mô tả class đang có; mọi thứ chưa có đều ghi "(đề xuất)".

## 0. Kết quả kiểm tra tự động và kiểm chứng thủ công

| Kiểm tra | Kết quả |
|---|---|
| `check-architecture.ps1` | **PASSED, 0 warning** |
| Tên resource snapshot trong `BRIK.Infrastructure.dll` (bin/Debug) | `BRIK.Infrastructure.Persistence.Migrations.InitialCreate.resources`, khớp `new ResourceManager(typeof(InitialCreate))` ở `202611290202073_InitialCreate.Designer.cs:12` |
| Giải nén snapshot `.resx` (EDMX) | Chỉ có 2 association: `Problem_TestCaseSet`, `Problem_TagSet`. **Không có** 5 FK giữa aggregate, đúng như comment ở `InitialCreate.cs:131-134` |
| `git ls-files` / `git check-ignore` | Không file `ConnectionStrings.config` hay `*secrets*` nào được track; cả `ConnectionStrings.config` và `BRIK.JudgeWorker/ConnectionStrings.config` đều bị `.gitignore:489` bỏ qua |

## 1. Tổng hợp phát hiện

| Mức | Số lượng | Mã |
|---|---|---|
| Critical | 0 | — |
| Cao | 0 | — |
| Trung bình | 2 | M1, M2 |
| Thấp | 4 | L1, L2, L3, L4 |

Không có phát hiện Cao vì: không phá invariant Domain, không vi phạm ranh giới layer, không rò secret. Hai mục Trung bình đều là **rủi ro tương lai** (migration sau, chốt Q-16), xử lý rẻ nếu làm ngay.

## 2. Điểm thiết kế tốt (điểm cộng khi bảo vệ)

1. **Giữ được đóng gói Domain khi map EF6.** `TestCaseSet`, `TagSet`, `SlugValue` là `internal` (`Problem.cs:39,64,67`), chỉ Infrastructure thấy nhờ `InternalsVisibleTo` (`BRIK.Domain.csproj`). Configuration map trực tiếp các property này (`ProblemConfiguration.cs:18-19,25-33`). Domain không có attribute EF, không public setter nào bị mở ra để chiều EF. Đây là ví dụ cụ thể để trả lời câu hỏi "ORM có làm hỏng đóng gói không?".
2. **`Ignore` đầy đủ và tường minh.** Đã đối chiếu từng entity: `Problem` (Slug, TestCases, SampleTests, Tags, IsPublished, SampleTestCount, HiddenTestCount, HasRequiredTests), `Submission` (IsCompleted, IsAccepted, CountsTowardStatistics), `Comment.IsReply`, `User.IsAdmin`, `TestCase.IsSample`, và `IsTransient`/`DomainEvents` của `BaseEntity` ở cả 6 configuration. Không thiếu property tính toán nào. (EF6 vốn bỏ qua property không có setter, nên các `Ignore` này mang tính tài liệu, nhưng có ích khi ai đó lỡ thêm setter.)
3. **Cấu hình context an toàn, đúng skill.** `Database.SetInitializer<AppDbContext>(null)` (`AppDbContext.cs:20`), tắt lazy loading/proxy (`:33-34`), dùng `"name=Default"` (`:25`) nên thiếu connection string thì **báo lỗi** thay vì EF tự tạo DB theo convention. `datetime2` toàn cục (`:48`), `RowVersion` cho worker claim (`SubmissionConfiguration.cs:25`).
4. **Chọn cascade có lý do.** TestCase cascade theo Problem (composition, `ProblemConfiguration.cs:25-28`); các tham chiếu giữa aggregate không cascade (`InitialCreate.cs:135-139`) nên không thể xóa nhầm lịch sử nộp bài, và tránh lỗi "multiple cascade paths" của SQL Server với FK tự tham chiếu `Comments.ParentId`.
5. **Index khớp SRS §3.5:** unique Slug (BR-01), UserName/Email (BR-02), Tag.Name, `(ProblemId, Order)` (BR-18, lưới an toàn cho M2 của review Domain), `(Status, Id)` cho worker, `(UserId, CreatedAt)`, `(ProblemId, Verdict)`.
6. **Seeder đi qua method Domain**: `Problem.Create` → `AddTestCase` → `AddTag` → `Publish` (`DbSeeder.cs:62-82`), nên dữ liệu mẫu cũng phải thỏa BR-17/BR-18/BR-03. Lưu tag trước rồi mới gắn (`:37-40`) vì `AddTag` từ chối tag transient. Thời gian cố định (`:26`), không `DateTime.Now`. Idempotent theo khóa tự nhiên (Name, Slug).
7. **Quản lý secret đúng cách**: `configSource` + gitignore + item `None` (không publish) + file `.example.config` được commit. IIS mặc định chặn tải file `.config`, nên dù file nằm trong thư mục web cũng không tải về được.
8. **`Down()` đối xứng**, xóa 5 FK viết tay trước khi xóa bảng (`InitialCreate.cs:144-149`).
9. `EmbeddedResourceUseDependentUponConvention` (`BRIK.Infrastructure.csproj:10`) là **cần thiết và đúng**: SDK chỉ bật mặc định cho .NET Core 3.0+/.NET Standard 2.1, không cho net472. Đã kiểm chứng tên resource sinh ra đúng (mục 0). Comment trong csproj giải thích lý do, rất tốt.

## 3. Phát hiện chi tiết

### [Trung bình] M1. 5 FK giữa aggregate nằm ngoài model snapshot

`BRIK.Infrastructure/Persistence/Migrations/202611290202073_InitialCreate.cs:131-139`, `SubmissionConfiguration.cs:7-10`, `CommentConfiguration.cs:7-10`

- **Vấn đề:** `Submissions.UserId/ProblemId`, `Comments.ProblemId/AuthorId/ParentId` có FK trong DB nhưng EF model (và snapshot `.resx`) không biết. Đã kiểm chứng bằng cách giải nén snapshot.
- **Hậu quả cụ thể:**
  1. **Mất FK im lặng khi "reset migration".** Trong đồ án sinh viên, việc xóa thư mục Migrations rồi `Add-Migration InitialCreate` lại (khi chưa áp dụng lên DB dùng chung) rất hay xảy ra. Migration mới sinh ra sẽ **không có** 5 dòng `AddForeignKey`, không có lỗi build hay cảnh báo nào. Hậu quả: có thể tạo Submission/Comment trỏ tới User/Problem không tồn tại, và thống kê/leaderboard (JOIN) lệch số liệu.
  2. **Xung đột tên nếu sau này thêm navigation.** `AddForeignKey` mặc định đặt tên `FK_dbo.Submissions_dbo.Users_UserId`. Nếu sau này thêm navigation, EF sẽ sinh `AddForeignKey` cùng tên, và `Update-Database` lỗi "There is already an object named ...".
  3. **`AlterColumn` trên các cột này** (ví dụ đổi `ParentId`) lỗi vì SQL Server không cho sửa cột đang có FK. Người viết migration phải nhớ drop/re-add bằng tay.
  4. EF không biết thứ tự phụ thuộc giữa bảng, nên khi xóa nhiều entity khác aggregate trong cùng một `SaveChanges`, câu `DELETE` có thể sai thứ tự. Hiện không có use case nào làm vậy, nên rủi ro này thấp.
- **Về phương án "HasRequired không navigation":** EF6 **không hỗ trợ**. `HasRequired`/`HasOptional`/`HasMany` đều cần biểu thức navigation ở ít nhất một đầu. Cấu hình kiểu `HasOne<User>().WithMany().HasForeignKey(...)` chỉ có ở EF Core. Vậy thực tế chỉ có 2 phương án:

| | A. Giữ FK viết tay + chốt chặn (hiện tại + bổ sung) | C. Thêm navigation `internal` (ví dụ `internal User User { get; private set; }`) |
|---|---|---|
| Domain | Không đổi. Aggregate chỉ tham chiếu nhau bằng Id (quy tắc của Vernon) | Thêm 5 navigation chéo aggregate vào Domain (dù `internal`) |
| Snapshot | Không biết FK → cần test và quy tắc để bù | EF tự quản FK, migration sau an toàn |
| Chi phí bây giờ | 1 test `Category=Database` + 1 dòng quy tắc | Sửa 2 entity + 2 configuration, sinh lại InitialCreate (`Update-Database -TargetMigration:0` ở LocalDB rồi xóa và `Add-Migration`) |
| Rủi ro riêng | Quên quy tắc (được test chặn) | Ai đó gán navigation thì EF có thể **INSERT User mới**; Application không thấy (internal) nhưng Infrastructure thì có |
| Dễ giải thích | "Aggregate tham chiếu bằng Id; DB vẫn bảo đảm toàn vẹn bằng FK; EF6 hạn chế nên FK viết tay, có test canh" | "Navigation chỉ để EF hiểu FK, Domain không dùng" |

- **Khuyến nghị: giữ A (đúng với skill `ef6-data` mục "Quan hệ giữa aggregate") và bổ sung 2 chốt chặn rẻ:**
  1. Test `Category=Database` khẳng định 5 FK tồn tại và **không** cascade. Test chạy trên DB tạo bằng migration thật (`TestDatabase.Migrate` đã dùng `DbMigrator`, rất tốt). Như vậy hậu quả 1 bị phát hiện ngay (giao cho `test-writer`):
     ```csharp
     [Fact]
     [Trait("Category", "Database")]
     public void Cross_aggregate_foreign_keys_exist_without_cascade()
     {
         using (var db = _fixture.CreateContext())
         {
             var fks = db.Database.SqlQuery<string>(
                 "SELECT OBJECT_NAME(fk.parent_object_id) + '.' + COL_NAME(fkc.parent_object_id, fkc.parent_column_id) " +
                 "FROM sys.foreign_keys fk " +
                 "JOIN sys.foreign_key_columns fkc ON fk.object_id = fkc.constraint_object_id " +
                 "WHERE fk.delete_referential_action = 0").ToList();

             Assert.Contains("Submissions.UserId", fks);
             Assert.Contains("Submissions.ProblemId", fks);
             Assert.Contains("Comments.ProblemId", fks);
             Assert.Contains("Comments.AuthorId", fks);
             Assert.Contains("Comments.ParentId", fks);
         }
     }
     ```
  2. Thêm một dòng vào checklist migration của skill (hoặc README mục migration): *"Nếu sinh lại InitialCreate hoặc sửa cột UserId/ProblemId/AuthorId/ParentId: chép lại khối AddForeignKey viết tay (xem comment trong InitialCreate)."* Phần này `feature-developer` hoặc agent chính cập nhật.
  - Chỉ chuyển sang C nếu sau 15/12 thật sự cần `AlterColumn` trên các cột này. Trước deadline thì YAGNI.

### [Trung bình] M2. Định dạng `FunctionSignature` và input test tạm thời đã thành hợp đồng ngầm (Q-16 chưa chốt)

`DbSeeder.cs:15-18` (định dạng), `:69`, `:98`, `:126` (chuỗi JSON viết tay), `:74-78`, `:103-108`, `:131-137` (input mỗi dòng một giá trị JSON); `Problem.cs:56-57,245` (Domain chỉ kiểm độ dài ≤ 2000)

- **Vấn đề:** Hiện chưa có parser hay validator nào cho định dạng này (Application còn rỗng), nhưng dữ liệu theo định dạng đó đã nằm trong DB. Bộ sinh driver/JudgeService sau này sẽ phải đọc đúng định dạng này.
- **Hậu quả:**
  1. Nếu Q-16 chốt khác đi (ví dụ đổi `"returns"` thành `"returnType"`, thêm `int[][]`), seeder **không cập nhật** các bài đã có vì nó bỏ qua khi slug đã tồn tại (`DbSeeder.cs:60,88,118`). DB của từng thành viên sẽ giữ định dạng cũ. Khi đó bộ sinh driver lỗi, và mọi bài nộp ra `InternalError`, có thể ngay trong buổi demo.
  2. Chuỗi JSON viết tay bằng escape `\"` dễ sai một ký tự mà không có gì phát hiện cho tới lúc chấm bài.
  3. Input "mỗi dòng một giá trị JSON" phải khớp số `params`. Hiện không có gì kiểm tra điều này (ví dụ Two Sum có 2 param và 2 dòng; nếu thiếu một dòng thì chỉ phát hiện khi chấm).
- **Đề xuất (KISS):**
  1. **Chốt Q-16 theo đúng định dạng đang dùng**. Định dạng này hợp lý: JSON, tập kiểu nhỏ `int, long, double, bool, string, int[], string[]`, đủ cho 5–10 bài demo. Chốt rồi thì ghi vào SRS, `spec-analyst` cập nhật.
  2. Đặt **một** parser duy nhất (đề xuất) `FunctionSignature.Parse(string json)` trong `BRIK.Application`. Admin form, bộ sinh driver và test đều dùng chung parser này, không parse ở nhiều nơi.
  3. Unit test (đề xuất): với mỗi bài seed, parse được signature, và mỗi test case có số dòng input bằng số `params`. Test này chạy không cần DB nếu tách dữ liệu seed ra thành hằng/hàm (ví dụ `internal static Problem BuildTwoSum(DateTime now)`) mà seeder và test cùng gọi.
  4. Nếu buộc phải đổi định dạng sau khi đã seed thì xóa DB LocalDB rồi `Update-Database` lại (DB demo, không có dữ liệu thật). Không cần viết data migration, nhưng ghi rõ bước này vào README.

### [Thấp] L1. Ngữ nghĩa idempotent của seeder: "hồi sinh" dữ liệu và lệch phân biệt hoa/thường

`DbSeeder.cs:40` (`StringComparer.Ordinal`), `:52` (`Any` chạy bằng SQL, collation không phân biệt hoa/thường), `:154-155` (throw)

- **Hậu quả:**
  - Admin đổi tên tag "Array" thành "array": lần `Update-Database` sau, `Any` (chạy trên SQL, CI) báo đã có nên không thêm. Nhưng dictionary `Ordinal` không tìm thấy "Array" nên ném `InvalidOperationException`. Migration đã áp dụng nhưng Seed lỗi, thông báo khó hiểu.
  - Admin đổi tên "Hash Table" thành "Hashing", hoặc xóa bài `two-sum` (Draft, chưa có submission): lần `Update-Database` sau seeder **tạo lại** tag/bài đó.
- **Đề xuất:** đổi sang `StringComparer.OrdinalIgnoreCase` ở `:40`. Với bài demo, có thể chỉ seed khi bảng trống (`if (db.Problems.Any()) return;`), để ý đồ "chỉ dành cho DB mới" rõ ràng hơn. Ghi một câu trong README rằng seeder chạy sau **mọi** `Update-Database`. README hiện ghi "Ở môi trường Debug" (`README.md:231`), không đúng với `Configuration.Seed` (`Migrations/Configuration.cs:18-21`), vốn chạy vô điều kiện.

### [Thấp] L2. Test phải dùng reflection để gọi `DbSeeder`/`Configuration` internal

`BRIK.Tests/Infrastructure/Persistence/TestDatabase.cs:18-19,39-56` (file của `test-writer`, chỉ để đối chiếu), `BRIK.Infrastructure/BRIK.Infrastructure.csproj`

- **Hậu quả:** gọi bằng tên chuỗi (`"BRIK.Infrastructure.Persistence.Seed.DbSeeder"`, `"SeedTimestampUtc"`). Đổi tên class hay namespace thì test chỉ lỗi lúc chạy, không lỗi lúc build.
- **Đề xuất:** thêm `<InternalsVisibleTo Include="BRIK.Tests" />` vào `BRIK.Infrastructure.csproj`, giống cách `BRIK.Domain.csproj` đang làm. Việc này thuộc vùng ghi của `feature-developer`, sau đó `test-writer` bỏ reflection.

### [Thấp] L3. Hai bản connection string (web và worker) có thể trỏ hai DB khác nhau; tài liệu cài đặt chưa khớp

`ConnectionStrings.example.config:8-10`, `BRIK.JudgeWorker/ConnectionStrings.example.config:7-10`, `BRIK.JudgeWorker/BRIK.JudgeWorker.csproj:22-26`, `README.md:216,231`

- **Hậu quả:** nếu một thành viên đổi `Initial Catalog` ở web mà quên worker, bài nộp sẽ **kẹt ở Pending mãi** vì worker poll DB khác. Lỗi này khó đoán khi demo. README bước 1 chưa nhắc tới file của worker. README cũng nhắc `AppSettings.secrets.example.config` (hiện chưa tồn tại) và nói seeder tạo admin (hiện chưa làm, `DbSeeder.cs:20-21`).
- **Đề xuất:** README bước 1 thêm "copy cả `BRIK.JudgeWorker/ConnectionStrings.example.config`, giữ cùng `Initial Catalog`". Khi viết JudgeWorker (đề xuất): log tên server/DB lúc khởi động bằng `SqlConnectionStringBuilder` (chỉ `DataSource` + `InitialCatalog`, **không** log toàn chuỗi). Đánh dấu dòng admin trong README là "sẽ có".

### [Thấp] L4. Publish: không rò secret, nhưng server bắt buộc phải có file riêng

`Web.config:13`, `BRIK.csproj:136-140`

- **Đánh giá rò rỉ:** **Không rò.** Cả hai file là `None`, nên chế độ publish mặc định ("Only files needed to run this application") không đưa lên server. `Condition="Exists(...)"` chỉ để file hiện trong Solution Explorer khi có, không ảnh hưởng build. Nếu ai đó chọn chế độ "All files in this project folder" thì file thật sẽ bị publish. Dù vậy, chuỗi LocalDB `Integrated Security=True` không chứa mật khẩu, và IIS chặn tải `*.config`.
- **Hậu quả còn lại:** publish lên máy khác mà thiếu `ConnectionStrings.config` thì mọi trang lỗi cấu hình "Unable to open configSource file". Đây là hành vi đúng (fail-fast), chỉ cần ghi lại.
- **Đề xuất:** thêm một dòng "Triển khai: tạo `ConnectionStrings.config` trên server từ file example" vào README/báo cáo. Không cần đổi code.

## 4. Ranh giới aggregate

| Câu hỏi | Kết luận |
|---|---|
| TestCase có `DbSet` không? | **Không** (`AppDbContext.cs:37-41`). Đúng: TestCase chỉ đi qua `Problem`. Repository cần `Set<TestCase>()` nội bộ để xóa (xem mục 5.2) |
| Seeder có đi qua method Domain? | **Có**, toàn bộ (mục 2.6). Không gán property, không `new` entity bằng reflection |
| Idempotent? | **Có**, theo Name/Slug, an toàn khi chạy lại. Có 2 điểm cần lưu ý ở L1 |
| Problem ↔ Tag dùng navigation chéo aggregate | Ngoại lệ đã được ghi trong SRS. Bảng nối `ProblemTags` cascade từ cả hai phía (`InitialCreate.cs:126-127`): xóa Tag thì bỏ gắn khỏi mọi bài. Hợp lý |

```mermaid
classDiagram
  direction LR
  class Problem {
    <<aggregate root>>
    ~SlugValue : string  [col Slug, unique]
    ~TestCaseSet : ICollection~TestCase~
    ~TagSet : ICollection~Tag~
  }
  class TestCase {
    +ProblemId : int
    +Order : int  [unique với ProblemId]
  }
  class Tag { <<aggregate root>> +Name [unique] }
  class User { <<aggregate root>> +UserName [unique] +Email [unique] }
  class Submission { <<aggregate root>> +UserId +ProblemId +RowVersion }
  class Comment { <<aggregate root>> +ProblemId +AuthorId +ParentId }

  Problem "1" *-- "0..*" TestCase : EF model, cascade
  Problem "0..*" o-- "0..*" Tag : EF model, ProblemTags
  Submission ..> User : UserId, FK viết tay, no cascade
  Submission ..> Problem : ProblemId, FK viết tay, no cascade
  Comment ..> Problem : ProblemId, FK viết tay
  Comment ..> User : AuthorId, FK viết tay
  Comment ..> Comment : ParentId, FK viết tay
```
Ghi chú: các mũi tên nét đứt `..>` là FK **chỉ có trong DB**, không có trong EF model/snapshot (M1).

## 5. Repository / UoW sắp làm cần lưu ý gì

1. **Load đủ aggregate cho use case ghi (M2 của review Domain).** Viết (đề xuất) `IProblemRepository.GetForUpdateAsync(int id, CancellationToken ct)` luôn `Include(p => p.TestCaseSet).Include(p => p.TagSet)`. Trang đọc dùng `AsNoTracking()` + projection DTO. Trang công khai chỉ project test `IsHidden == false` (BR-19), không load `TestCaseSet` rồi lọc trên bộ nhớ.
2. **Xóa TestCase (L2 của review Domain).** `Problem.RemoveTestCase` chỉ gỡ khỏi collection. Với quan hệ required, EF6 **không** tự xóa orphan, và `SaveChanges` sẽ ném *"The relationship could not be changed because one or more of the foreign-key properties is non-nullable"*. Repository phải gọi `_db.Set<TestCase>().Remove(removed)` (TestCase không có DbSet public, dùng `Set<T>()` bên trong Infrastructure). Cần test `Category=Database`.
3. **Tag phải được track bởi cùng context.** `Problem.SetTags/AddTag` nhận `Tag`. Nếu Application truyền Tag lấy từ `AsNoTracking` hoặc từ context khác, EF6 sẽ coi đó là Tag **mới** và INSERT, rồi đụng unique index `Tags.Name`. Repository/service nên nhận `IEnumerable<int> tagIds` và tự load `_db.Tags.Where(t => ids.Contains(t.Id)).ToList()` trong cùng context.
4. **Không dùng property tính toán hay value object trong LINQ.** `Slug`, `IsPublished`, `SampleTests`, `IsAccepted`, `CountsTowardStatistics`... đều bị `Ignore`. Viết `Where(p => p.IsPublished)` sẽ ném `NotSupportedException` **lúc chạy** ("The specified type member ... is not supported in LINQ to Entities"). Phải viết `p.Status == ProblemStatus.Published`, `p.SlugValue == slug.Value` (chỉ trong Infrastructure), `s.Kind == SubmissionKind.Submit` (BR-10). Nên có test Database cho mỗi query.
5. **Unit of Work + Domain Event.** `AppDbContext` hiện **chưa** implement `IUnitOfWork` (`AppDbContext.cs:11-12` ghi rõ "later step"). Khi làm: gom `DomainEvents` từ `ChangeTracker` **trước** `SaveChangesAsync`, dispatch **sau** khi commit, rồi `ClearDomainEvents()` (mẫu trong `ef6-templates.md`). Ghi đánh đổi "handler lỗi không rollback submission" vào báo cáo.
6. **Vòng đời context.** Web dùng một context cho mỗi request (scope trong `DependencyConfig`). JudgeWorker dùng một context **cho mỗi job**, không giữ một context sống lâu, vì tracking phình to và dữ liệu cũ. Không chạy `Task.WhenAll` trên cùng context. `MultipleActiveResultSets=True` trong chuỗi kết nối **không** làm việc đó trở nên an toàn với EF6.
7. **Worker claim job:** `Where(Status == Pending).OrderBy(Id).Take(n)` → `StartJudging()` → `SaveChanges`. Bắt `DbUpdateConcurrencyException` rồi bỏ qua job đó (RowVersion đã map). Problem/User không có RowVersion nên admin sửa đồng thời là last-write-wins. Chấp nhận được (YAGNI), ghi vào phần hạn chế.
8. **Không hard delete Problem có submission hoặc User.** FK không cascade nên DB sẽ chặn (SqlException 547). Dùng `Archive()`/`Lock()`. Service kiểm tra trước bằng `AnyAsync`. Lỗi unique (2601/2627) cho Slug/Email cũng kiểm tra trước bằng `ExistsBy...Async` rồi trả `Result` lỗi; index DB chỉ là lưới an toàn. Application **không** bắt `SqlException` (không phụ thuộc `System.Data.SqlClient`).
9. **Repository theo aggregate root, không `IRepository<T>` generic, không trả `IQueryable`** ra Application (lộ IQueryable thì lỗi ở mục 4 sẽ rơi vào Application).
10. **SQL thô** (thống kê, leaderboard nếu cần) luôn có tham số. Cột `Order` là từ khóa SQL nên phải viết `[Order]`.
11. **`AppDbContext` là `public`**, và project web tham chiếu Infrastructure (composition root), nên về kỹ thuật trang `.aspx.cs` vẫn `new AppDbContext()` được. Hiện `check-architecture.ps1` canh việc này (PASSED). Giữ nguyên, không cần thêm lớp bọc.

## 6. Thứ tự xử lý đề xuất (trước 15/12)

1. M2: chốt Q-16 theo định dạng hiện tại (người dùng quyết) → `spec-analyst` cập nhật SRS.
2. M1: `test-writer` thêm test FK (mục 3, M1). Thêm quy tắc "reset migration" vào checklist.
3. L2: `feature-developer` thêm `InternalsVisibleTo("BRIK.Tests")` cho Infrastructure, đổi `Ordinal` → `OrdinalIgnoreCase` ở seeder (L1). Cả hai đều < 5 dòng.
4. L3, L4: cập nhật README (agent chính).
5. Khi làm Repository/UoW: làm theo mục 5, ưu tiên các ý 2, 3, 4 vì chúng gây lỗi lúc chạy mà build không bắt được.
