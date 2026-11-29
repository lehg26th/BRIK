# Review thiết kế OOP/DDD — tầng Domain (`BRIK.Domain`)

- **Chế độ:** A (review code), chỉ trong các file vừa đổi/thêm: `BRIK.Domain/BRIK.Domain.csproj`, `Common/`, `Entities/`, `Enums/`, `Events/`, `ValueObjects/`.
- **Đối chiếu:** `docs/specs/SRS.md` §3.5 (sơ đồ lớp, bảng thực thể, BR-01..BR-23) và §3.6 (DC-01..DC-21).
- **Ngày review:** 29/11/2026. Người review: oop-reviewer.
- **Không sửa code.** Báo cáo chỉ nhận xét. Code minh họa là **(đề xuất)**, viết bằng C# 7.3.

---

## 1. Tóm tắt điều hành

| Hạng mục | Kết quả |
|---|---|
| `check-architecture.ps1` | **PASSED, 0 warning** |
| Domain có tham chiếu `System.Web` / EF / DataAnnotations / NuGet | Không. `BRIK.Domain.csproj` không có `PackageReference` nào |
| Critical | 0 |
| Cao | 0 |
| Trung bình | 3 |
| Thấp | 7 |

Nhìn chung Domain được viết tốt, đủ để trình bày trước hội đồng: entity "giàu hành vi" chứ không anemic, mọi setter là `private`, các luật chuyển trạng thái nằm trong entity, và tính đóng gói của aggregate `Problem` được **compiler bảo đảm** (mutator của `TestCase` là `internal`), không chỉ dựa vào quy ước. Không có vấn đề nào ở mức Cao. Ba vấn đề Trung bình đều là những chỗ invariant hoặc BR-19 đang phụ thuộc vào việc Application/Infrastructure "nhớ làm đúng". Có thể sửa mỗi chỗ bằng vài dòng.

---

## 2. Phát hiện (Trung bình → Thấp)

### [Trung bình] M1. `Problem.TestCases` trả cả test ẩn, nên BR-19 phụ thuộc vào mọi mapper
`BRIK.Domain/Entities/Problem.cs:70-73`

- **Vi phạm:** tạo "pit of failure". Cách dùng dễ nhất (`problem.TestCases`) lại là cách không an toàn với BR-19 ("test ẩn chỉ Admin và JudgeWorker đọc được").
- **Hậu quả:** trang `Problems/Detail.aspx` cần hiển thị ví dụ mẫu. Nếu service viết `problem.TestCases.Select(t => new TestCaseDto {...})` thì input/expected của **test ẩn** sẽ lộ ra HTML. Người dùng có thể in sẵn đáp án cho từng input (hard-code output), làm hỏng toàn bộ ý nghĩa của test ẩn. Hiện chưa có lỗ hổng vì Application chưa được viết, nên mục này là phòng ngừa.
- **Đề xuất:** thêm property chỉ trả test mẫu, đặt tên rõ ràng cho cả hai đường. Ở Application, trang công khai dùng projection chỉ lấy `IsHidden == false` (không load test ẩn lên bộ nhớ web). Thêm unit test "DTO chi tiết bài không chứa test ẩn".

```csharp
// (đề xuất) Problem.cs
/// <summary>Sample tests only; safe to show on public pages (BR-19).</summary>
public IReadOnlyCollection<TestCase> SampleTests
{
    get { return TestCaseSet.Where(t => !t.IsHidden).OrderBy(t => t.Order).ToList().AsReadOnly(); }
}

/// <summary>All tests including hidden ones. Admin and judge only (BR-19).</summary>
public IReadOnlyCollection<TestCase> AllTestCases
{
    get { return TestCaseSet.OrderBy(t => t.Order).ToList().AsReadOnly(); }
}
```
Nếu không muốn đổi tên `TestCases`, ít nhất bổ sung `SampleTests` và ghi trong XML doc của `TestCases` dòng "includes hidden tests — Admin/judge only".

### [Trung bình] M2. Invariant của `Problem` chỉ đúng khi aggregate được load **đầy đủ**
`BRIK.Domain/Entities/Problem.cs:30-34` (constructor khởi tạo list rỗng), `:142-148` (`AddTestCase`), `:118-126` (`Publish`), `:242-246` (`EnsureOrderIsFree`)

- **Vi phạm:** invariant của aggregate (BR-17, BR-18) dựa trên một điều kiện ngầm: Infrastructure phải `Include(TestCaseSet)` khi load. Navigation không `virtual`, nên không có lazy loading (đây là điều tốt, vì tránh được N+1), nhưng nếu quên `Include` thì collection là **list rỗng hợp lệ** chứ không báo lỗi.
- **Hậu quả cụ thể khi repository quên `Include`:**
  - `AddTestCase(order: 1)` vượt qua `EnsureOrderIsFree`, dù bài đã có test Order 1. BR-18 chỉ còn được unique index `(ProblemId, Order)` dưới DB chặn, và lỗi khi đó là `DbUpdateException` khó hiểu thay vì thông báo "Thứ tự đã tồn tại".
  - `Publish()` báo sai "cần ít nhất 1 test mẫu và 1 test ẩn" dù bài đã có đủ test. Lỗi này an toàn (từ chối nhầm) nhưng khó debug.
- **Đề xuất (không đổi Domain):**
  1. Trong `IProblemRepository`, tách rõ `GetForUpdateAsync(id, ct)`: luôn `Include(p => p.TestCaseSet).Include(p => p.TagSet)` và chỉ dùng cho use case ghi. Các trang đọc dùng projection DTO riêng.
  2. Giữ unique index `(ProblemId, Order)` làm lưới an toàn (SRS §3.5.2 đã có).
  3. Viết test `Category=Database`: load qua `GetForUpdateAsync`, thêm test trùng Order, kỳ vọng `DomainException(TestCaseOrderDuplicate)` chứ không phải `DbUpdateException`.

### [Trung bình] M3. `AddTag`/`SetTags` nhận `Tag` transient
`BRIK.Domain/Entities/Problem.cs:192-197`, `:207-217`, `:255-259` (`IsSameTag`)

- **Vi phạm:** ranh giới aggregate. `Problem` không phải nơi tạo `Tag`, nhưng hiện cho phép `problem.AddTag(Tag.Create("Array", now))`.
- **Hậu quả:**
  - EF6 sẽ **INSERT một Tag mới** thông qua `Problem`, bỏ qua bước kiểm tra trùng tên của Tag ở Application (Tag.Name unique). Nếu DB có unique index thì nhận `DbUpdateException`; nếu không thì sinh tag trùng.
  - `IsSameTag` so hai tag transient bằng tham chiếu, nên `SetTags(new[] { Tag.Create("Array", now), Tag.Create("Array", now) })` thêm **cả hai**.
- **Đề xuất:** chỉ nhận tag đã lưu. Như vậy Application buộc phải lấy tag từ `ITagRepository` theo Id người dùng chọn, và `IsSameTag` chỉ còn cần so Id.

```csharp
// (đề xuất) Problem.cs
public void AddTag(Tag tag)
{
    if (tag == null) throw new DomainException(DomainErrorCodes.Required, "Tag is required.");
    if (tag.IsTransient)
        throw new DomainException(DomainErrorCodes.InvalidValue, "Only saved tags can be attached to a problem.");
    if (HasTag(tag.Id)) return;
    TagSet.Add(tag);
}
```

### [Thấp] L1. `Problem` giữ tham chiếu `Tag` (aggregate khác) thay vì chỉ Id
`BRIK.Domain/Entities/Problem.cs:67`, `:75-78`; mâu thuẫn với câu ghi chú trong `docs/specs/SRS.md:719` ("quan hệ giữa các aggregate chỉ bằng Id")

- **Đánh giá:** về lý thuyết DDD thì đây là vi phạm nhẹ. Hai rủi ro thực tế:
  1. `problem.Tags.First().Rename("x")` sửa một aggregate khác trong transaction của `Problem` (`Tag.Rename` là `public`, `Tag.cs:24`).
  2. Đã xử lý ở M3: thêm tag transient qua Problem.
- **Phương án thuần DDD:** tạo entity nối `ProblemTag { ProblemId, TagId }` do `Problem` sở hữu, `Problem` chỉ giữ `TagId`. Chi phí: thêm 1 entity + configuration, truy vấn tên tag phải join, cập nhật sơ đồ lớp. Lợi ích với đồ án này gần như bằng 0, vì `Tag` chỉ là dữ liệu tham chiếu (lookup) có một thuộc tính `Name`.
- **Khuyến nghị: giữ nguyên.** Đây là ngoại lệ có chủ đích. Khi bảo vệ có thể giải thích: "Tag là dữ liệu tham chiếu, Problem chỉ *gắn* tag, không bao giờ sửa tag; EF6 many-to-many không có entity nối cần navigation collection; quy mô đồ án không cần entity `ProblemTag`." Cần làm thêm:
  - Áp dụng M3 (chặn tag transient).
  - Sửa câu ở `SRS.md:719` thành "chỉ bằng Id, **trừ Problem–Tag** (many-to-many tham chiếu, Problem không sửa Tag)".
  - Quy ước Application: chỉ gọi `Tag.Rename` qua `TagService`.

### [Thấp] L2. Hợp đồng ngầm của `RemoveTestCase` (trả `TestCase` để repository xóa)
`BRIK.Domain/Entities/Problem.cs:168-184`

- **Đánh giá quyết định:** **hợp lý**. Với quan hệ required không phải identifying, EF6 sẽ cố set `ProblemId = null` khi phần tử bị gỡ khỏi collection, rồi ném `InvalidOperationException` ("The relationship could not be changed because one or more of the foreign-key properties is non-nullable") khi `SaveChanges`. Nghĩa là nếu Application quên xóa thì lỗi **xuất hiện ngay (fail fast)**, không âm thầm hỏng dữ liệu. XML doc đã ghi rõ lý do.
- **Rủi ro còn lại:** hợp đồng "phải gọi xóa" chỉ nằm trong comment.
- **Đề xuất:** đặt tên rõ trong Application/Infrastructure (ví dụ `IProblemRepository.DeleteTestCase(TestCase testCase)`, bên trong là `context.Set<TestCase>().Remove(testCase)`), và viết 1 test `Category=Database` xóa test case rồi kiểm tra row đã mất.
- **Phương án khác (không khuyến nghị trước 15/12):** dùng identifying relationship (khóa `(ProblemId, Id)`). EF6 khi đó tự xóa orphan và `RemoveTestCase` có thể trả `void`. Đổi lại phải đổi khóa và migration, và giải thích phức tạp hơn.

### [Thấp] L3. Danh sách tham số dài, có hai `int?` đứng cạnh nhau
`BRIK.Domain/Entities/Submission.cs:97-98` (`Complete`, 7 tham số); `BRIK.Domain/Entities/Problem.cs:102-103`, `:111-112`, `:219-220` (8/7/7 tham số)

- **Vi phạm:** vượt ngưỡng 4 tham số của skill (smell 11).
- **Hậu quả:** trong `Complete(..., int? runtimeMs, int? failedSampleOrder, ...)`, nếu JudgeService truyền đảo hai giá trị này thì validation **không bắt được**, vì cả hai chỉ cần ≥ 0 hoặc ≥ 1. Kết quả là trang kết quả hiện "sai ở test 37" với runtime 1 ms. `timeLimitMs`/`memoryLimitMb` của `Problem` cũng đứng cạnh nhau, và `Guard.InRange` chỉ bắt được một phần trường hợp đảo (ví dụ 256 ms vẫn hợp lệ).
- **Đề xuất (rẻ nhất):** quy ước gọi bằng **named arguments** ở Application cho hai method này. Hướng này không đổi Domain.
  ```csharp
  submission.Complete(verdict, passedTests: passed, totalTests: total,
                      runtimeMs: maxRuntime, failedSampleOrder: failedOrder,
                      compileOutput: output, now: _clock.UtcNow);
  ```
  Parameter Object (ví dụ `JudgeOutcome`) **không cần** lúc này (YAGNI). Chỉ nên cân nhắc nếu sau này `Complete` thêm tham số.

### [Thấp] L4. `Complete` kiểm chặt hơn BR-09: đánh giá và một lưu ý cho JudgeService
`BRIK.Domain/Entities/Submission.cs:125-157`

- **Đánh giá quyết định:** **đúng và nên giữ.** Luật "WA/TLE/MLE/RE ⇒ passed < total" và "CE ⇒ passed = 0, không có FailedSampleOrder" là hệ quả trực tiếp của BR-11/BR-12 (dừng ở test sai đầu tiên, CE xảy ra trước khi chạy test). Vì vậy kiểm chặt không loại bỏ kết quả hợp lệ nào. Nó còn biến bug của JudgeService (ví dụ WA mà passed = total) thành lỗi rõ ràng thay vì dữ liệu thống kê sai. Đây là "invariant phải đúng mọi lúc", rất đáng trình bày trước hội đồng. Nên cập nhật BR-09 trong SRS cho khớp.
- **Lưu ý (cho Application, không phải lỗi Domain):** nếu `Complete` ném `DomainException`, submission sẽ **kẹt ở Running**. Khi worker khởi động lại, nó `Requeue`, chấm lại, rồi lại ném lỗi, và vòng lặp không dừng. JudgeService nên bắt lỗi này và hoàn tất bằng phương án luôn hợp lệ:
  ```csharp
  // (đề xuất) trong JudgeService
  catch (DomainException ex)
  {
      _logger.Error(ex, "Inconsistent judge result for submission {0}", submission.Id);
      submission.Complete(Verdict.InternalError, passedTests: 0, totalTests: 0, runtimeMs: null,
                          failedSampleOrder: null, compileOutput: null, now: _clock.UtcNow);
  }
  ```
  (`InternalError` với 0/0 luôn thỏa `EnsureResultIsConsistent`, `Submission.cs:153-155`.)
- Phụ: dòng 115 lặp lại điều kiện của `CountsTowardStatistics` (dòng 56-59). Nên viết `if (CountsTowardStatistics)` để BR-10 chỉ nằm ở một chỗ.

### [Thấp] L5. `Comment.Delete(int actorId, bool actorIsAdmin)`: tham số cờ bool
`BRIK.Domain/Entities/Comment.cs:78`, `:90`

- **Đánh giá:** về bảo mật thì **ổn**. Giá trị `actorIsAdmin` đến từ `ICurrentUser` (role trong Forms Auth ticket do server cấp), không đến từ input. Domain cũng không có cách nào tự biết role nếu không có tham số này. Smell duy nhất là "flag argument": đọc `comment.Delete(5, true)` không hiểu `true` là gì.
- **Khuyến nghị: giữ nguyên**, và gọi bằng named argument `comment.Delete(currentUser.UserId, actorIsAdmin: currentUser.IsAdmin)`. Nếu muốn tường minh hơn thì đổi kiểu thành `Role actorRole` (enum đã có sẵn, `Enums/Role.cs`). Không nên truyền cả entity `User` vào, vì làm Comment phụ thuộc aggregate khác chỉ để đọc một cờ. Cũng không nên tách thành `DeleteByAuthor`/`DeleteByAdmin`, vì làm vậy đẩy quyết định phân quyền lên Application, ngược với mục tiêu để BR-16 nằm trong Domain.
- Ghi nhận tốt: `IsAuthoredBy` từ chối `userId == 0` (`Comment.cs:85-88`). Vì vậy user ẩn danh, với Id mặc định 0, không bao giờ trùng tác giả.

### [Thấp] L6. Getter `Problem.Slug` phức tạp hơn cần thiết
`BRIK.Domain/Entities/Problem.cs:41-49`

- **Đánh giá quyết định `internal string SlugValue` + `Slug` tính toán:** **hợp lý cho EF6.** Phương án complex type của EF6 buộc `Slug` có setter công khai và constructor không tham số, và complex type không được null. Cả hai điều đó phá tính bất biến của value object. Cách hiện tại giữ được `Slug` `sealed`, immutable.
- **Vấn đề nhỏ:** `SlugValue` chỉ được gán ở `ApplyDetails` (dòng 225-226), và dòng đó gán luôn `_slug`. Nhánh so sánh `_slug.Value != SlugValue` chỉ cần cho lần đầu sau khi EF materialize. Ngoài ra getter có thể ném `DomainException` nếu dữ liệu DB không hợp lệ.
- **Đề xuất:** rút gọn thành lazy, và cấu hình rõ `Ignore(p => p.Slug)` ở Infrastructure. Getter-only property thì EF6 đã tự bỏ qua, nhưng ghi rõ sẽ dễ giải thích hơn.
  ```csharp
  // (đề xuất)
  public Slug Slug
  {
      get
      {
          if (_slug == null && SlugValue != null) _slug = ValueObjects.Slug.Create(SlugValue);
          return _slug;
      }
  }
  ```

### [Thấp] L7. Lệch giữa code và sơ đồ SRS §3.5.1; `PasswordHash` công khai
`BRIK.Domain/Entities/User.cs:30`, `:52`; `Comment.cs:66`, `:78`; `Problem.cs:142`; `Tag.cs:15`; so với `docs/specs/SRS.md:586-659`

- Code đi **đúng hơn** sơ đồ ở vài chỗ, nên cập nhật SRS (giao `spec-analyst`) để báo cáo nhất quán:
  - `User.Register(userName, email, hash, now)` **không có `role`**. Đây là lựa chọn tốt (BR-21): đăng ký không thể tự gán Admin. Sơ đồ SRS vẫn ghi tham số `role`.
  - `Comment.Edit(editorId, body, now)`, `Comment.Delete(actorId, actorIsAdmin)`: sơ đồ ghi `Edit(body, now)`, `Delete()`.
  - `Problem.AddTestCase(..., order, now)`, `Tag.Create(name, now)`: sơ đồ thiếu tham số.
  - Sơ đồ có `-PasswordHash` (private), nhưng code là `public get; private set` (`User.cs:30`). Getter công khai là **cần thiết**, vì Application phải đọc hash để gọi `IPasswordHasher.Verify`. Chỉ cần quy ước: **không DTO nào map `PasswordHash`** (security-auditor nên kiểm điểm này khi có Application).
- Ghi chú phụ (không tính là phát hiện): `DomainErrorCodes.Required/TooLong/OutOfRange` (`DomainErrorCodes.cs:12-15`) không mang tên trường, nên Application không gắn được lỗi vào đúng ô nhập. Điều này **chấp nhận được**, vì validation hai lớp (Validation Controls + Application) chạy trước và `DomainException` chỉ là lưới an toàn cuối. Không cần thêm thuộc tính `Field` (YAGNI).

---

## 3. Đánh giá các quyết định của developer

| # | Quyết định | Kết luận | Lý do ngắn |
|---|---|---|---|
| 1 | `internal ICollection<T> TagSet/TestCaseSet` + `InternalsVisibleTo(Infrastructure, Tests)`, bên ngoài lộ `IReadOnlyCollection` | **Giữ** | Application (assembly khác) không chạm được collection, nên compiler bảo đảm đóng gói. Getter trả bản sao `ToList().AsReadOnly()` (`Problem.cs:72`, `:77`), nên không cast ngược về `List` để sửa được. Lưu ý: test chỉ nên đi qua API public, tránh phụ thuộc `TagSet`. |
| 2 | `internal string SlugValue` + `Slug` tính toán | **Giữ**, rút gọn getter (L6) | Giữ `Slug` immutable mà EF6 vẫn map được; truy vấn theo slug ở Infrastructure dùng `p.SlugValue == slug.Value`. |
| 3 | `DomainException.Code` + `DomainErrorCodes`; `Guard` internal | **Giữ** | Tách khóa lỗi ổn định khỏi thông điệp hiển thị: Application dịch sang tiếng Việt, Domain không dính UI. `Guard` internal nên không thành "utility toàn cục" bị lạm dụng ở layer khác. |
| 4 | `RemoveTestCase` trả `TestCase` để repository xóa | **Giữ** (L2) | Giải pháp thực dụng cho giới hạn EF6; nếu quên xóa thì lỗi hiện ngay. Đặt tên method repository rõ ràng + test Database. |
| 5 | `Problem` giữ tham chiếu `Tag` | **Giữ**, thêm chặn tag transient (M3), cập nhật câu SRS (L1) | Tag là lookup data; entity nối `ProblemTag` không đáng chi phí ở quy mô này. |
| 6 | `Complete` kiểm chặt hơn BR-09 | **Giữ**, cập nhật BR-09 trong SRS; JudgeService có fallback IE (L4) | Là hệ quả logic của BR-11/BR-12, không loại kết quả hợp lệ nào. |
| 7 | `Comment.Delete(actorId, actorIsAdmin)` | **Giữ**, gọi bằng named argument (L5) | Giá trị bool lấy từ server; đổi sang `Role` là tùy chọn. |

---

## 4. Điểm làm tốt (điểm cộng)

1. **Domain thuần và độc lập.** `BRIK.Domain.csproj` không có package nào; `check-architecture` PASSED. Thời gian luôn được truyền vào (`DateTime now`), không có `DateTime.Now` (smell 15). Mật khẩu đi vào Domain ở dạng hash có sẵn (`User.cs:52`, `:65`), nên Domain không biết PBKDF2. Đây là DIP ở dạng đơn giản nhất: truyền giá trị thay vì truyền interface.
2. **Đóng gói aggregate do compiler bảo đảm.** `TestCase.Create`/`Update` là `internal` (`TestCase.cs:33`, `:40`). Ngoài assembly Domain, cách duy nhất để thêm/sửa test là gọi qua `Problem`, nên BR-18 và GĐ-08 không thể bị vượt qua từ Application.
3. **Invariant khi đã xuất bản được tính chính xác.** `UpdateTestCase` (`Problem.cs:158-163`) tính lại số test mẫu/ẩn *sau* thay đổi, kể cả trường hợp đổi test ẩn ↔ mẫu. `RemoveTestCase` (`:176-180`) cũng vậy. Đây là chỗ người ta hay viết sai.
4. **Máy trạng thái rõ ràng.** `Submission.StartJudging/Requeue/Complete` (`Submission.cs:78-117`) và `Problem.Publish/Archive` (`Problem.cs:118-134`) mỗi method có một guard, có mã lỗi riêng. Dùng "method guard trong entity" thay vì State pattern là đúng tinh thần YAGNI (bảng quyết định của skill), và dễ giải thích hơn.
5. **Bảo mật ngay trong thiết kế.**
   - `User.Register` luôn gán `Role.User` (BR-21).
   - `IsOwnedBy`/`IsAuthoredBy` từ chối Id 0 (`Submission.cs:120-123`, `Comment.cs:85-88`).
   - `RegisterFailedLogin` bỏ qua khi đang bị khóa, nên kẻ tấn công không kéo dài khóa vô hạn được (`User.cs:77`).
   - `Truncate` không cắt đôi cặp surrogate (`Submission.cs:164-170`).
6. **Value object chuẩn mực.** `Slug` `sealed`, immutable, constructor private, có `Create` (ném lỗi) và `TryCreate` (dùng cho query string), so sánh ordinal, override đủ `Equals/GetHashCode/==/!=` (`Slug.cs`). Đây là ví dụ trực tiếp cho smell 10 "Primitive Obsession" đã được xử lý.
7. **Enum có giá trị mặc định có chủ đích.** Trạng thái khởi đầu = 0 (`ProblemStatus.Draft`, `SubmissionStatus.Pending`). `Verdict`, `Role`, `Language` bắt đầu từ 1, nên giá trị `default` (0) bị `Guard.DefinedEnum` từ chối, không lẻn vào DB được.
8. **Ranh giới trách nhiệm được ghi tường minh.** XML doc nói rõ luật nào để Application xử lý: BR-01/BR-02 (unique), BR-06 (Published), BR-14 (đã AC mới được bình luận), GĐ-18 (Admin không tự khóa) (`Problem.cs:13`, `Submission.cs:11`, `Comment.cs:9-10`, `User.cs:112`, `:126`). Khi bị hỏi "vì sao luật này không nằm trong entity" thì đã có câu trả lời.
9. **Domain Event đúng chỗ.** Chỉ `Kind = Submit` mới phát `SubmissionJudgedEvent` (`Submission.cs:115-116`), nên BR-10 nằm trong Domain thay vì rải `if (kind == Submit)` ở các handler thống kê. Event `sealed` và bất biến.

---

## 5. Bảng 4 tính chất OOP (dùng cho báo cáo)

| Tính chất | Vị trí trong code | Giải thích |
|---|---|---|
| **Đóng gói** | Mọi entity: setter `private`, constructor `protected` (ví dụ `Submission.cs:21-43`); `Problem.TestCaseSet/TagSet` là `internal`, bên ngoài chỉ thấy `IReadOnlyCollection` (`Problem.cs:64-78`); `TestCase.Create/Update` là `internal` (`TestCase.cs:33-43`); `BaseEntity._domainEvents` private, chỉ thêm qua `Raise` (`BaseEntity.cs:11`, `:31-35`) | Trạng thái chỉ đổi qua method có kiểm tra invariant (`Publish`, `Complete`, `RegisterFailedLogin`...). Application không thể gán `submission.Status = Completed` hay thêm test trùng Order. |
| **Trừu tượng** | `BaseEntity` (abstract, `BaseEntity.cs:9`); `IDomainEvent` (`IDomainEvent.cs:6`); value object `Slug` (`Slug.cs:10`); các property suy diễn như `Problem.HasRequiredTests`, `User.CanSignIn(now)`, `Submission.CountsTowardStatistics` | Người gọi làm việc với khái niệm nghiệp vụ ("có thể đăng nhập không", "slug hợp lệ") thay vì chi tiết (so sánh `LockedUntil`, duyệt từng ký tự). Phần trừu tượng hạ tầng (`ICodeRunner`, repository) sẽ nằm ở Application. |
| **Kế thừa** | `BaseEntity` ← `User`, `Problem`, `TestCase`, `Tag`, `Submission`, `Comment`; `DomainException : Exception` (`DomainException.cs:10`) | Dùng chung `Id`, `CreatedAt`, `IsTransient` và cơ chế domain event. Cây kế thừa chỉ 1 tầng: kế thừa vì quan hệ "là một" thật, không phải để tái dùng helper (helper dùng chung nằm ở `Guard`, theo hướng composition). |
| **Đa hình** | `SubmissionJudgedEvent : IDomainEvent` (`SubmissionJudgedEvent.cs:10`), dispatcher xử lý qua kiểu `IDomainEvent`; `Slug` override `Equals/GetHashCode/ToString` (đa hình qua `virtual` của `object`) và nạp chồng `==`/`!=` (`Slug.cs:79-107`) | Đa hình trong Domain ở mức vừa đủ. **Nên dùng ví dụ đa hình chính của báo cáo ở Application/Infrastructure** (ví dụ các language profile cài một interface chung, khi chúng được viết); đừng ép thêm cây kế thừa vào Domain. |

## 6. Bảng SOLID (phạm vi Domain)

| Nguyên tắc | Ví dụ | Giải thích |
|---|---|---|
| **S** – Single Responsibility | `Slug` chỉ lo định dạng slug (`Slug.cs`); `Guard` chỉ lo kiểm tra đối số (`Guard.cs`); `DomainErrorCodes` chỉ chứa khóa lỗi; `User` gói gọn chính sách khóa đăng nhập BR-20 (`User.cs:75-110`) | Mỗi lớp có một lý do để thay đổi. Chính sách khóa nằm cùng `User` vì nó thao tác trên dữ liệu của `User` (high cohesion). Tách riêng `LoginLockoutPolicy` lúc này là YAGNI. |
| **O** – Open/Closed | Thống kê/điểm phản ứng với `SubmissionJudgedEvent` (`Submission.cs:115-116`) | Thêm phản ứng mới (leaderboard, huy hiệu...) bằng handler mới, không sửa `Submission`. `switch (verdict)` trong `EnsureResultIsConsistent` (`Submission.cs:134-156`) chỉ có **một nơi**, nên chưa cần Strategy. |
| **L** – Liskov Substitution | Các lớp con của `BaseEntity` không override, không làm yếu hành vi lớp cha; `Slug` là `sealed` | Mọi entity dùng thay `BaseEntity` được (UoW duyệt `ChangeTracker.Entries<BaseEntity>()` để gom event). |
| **I** – Interface Segregation | `IDomainEvent` chỉ có 1 thành viên `OccurredAt` (`IDomainEvent.cs:9`) | Event không bị ép cài method không dùng. |
| **D** – Dependency Inversion | Domain không phụ thuộc gì (csproj không có package); thời gian và hash mật khẩu được truyền vào từ ngoài (`IClock`, `IPasswordHasher` ở Application); `InternalsVisibleTo` cho phép Infrastructure phụ thuộc vào Domain chứ không ngược lại | Lõi nghiệp vụ test được thuần bằng xUnit, không cần DB, đồng hồ hay HTTP. |

## 7. Pattern / kỹ thuật DDD đã có trong Domain

| Pattern | Class tham gia | Vấn đề giải quyết | Đánh đổi |
|---|---|---|---|
| Aggregate + Aggregate Root | `Problem` (root) ⟶ `TestCase` | Giữ BR-17/BR-18 trong một ranh giới nhất quán | Phải load đủ aggregate (M2); xóa con cần repository hỗ trợ (L2) |
| Factory Method (static) | `User.Register`, `Problem.Create`, `Submission.Create`, `Comment.Create`, `Comment.Reply`, `Tag.Create`, `Slug.Create/TryCreate` | Không tạo được object ở trạng thái sai; `Reply` bảo đảm cùng `ProblemId` ngay khi tạo (BR-15) | Nhiều tham số (L3) |
| Value Object | `Slug` | Primitive obsession; validate một lần | Cần `SlugValue` cho EF6 (L6) |
| Domain Event | `IDomainEvent`, `SubmissionJudgedEvent`, `BaseEntity.Raise/ClearDomainEvents` | Tách chấm bài khỏi thống kê (OCP) | Cần dispatcher sau `SaveChanges` ở Infrastructure (chưa viết) |
| Guard method (thay State pattern) | `Submission.StartJudging/Requeue/Complete`, `Problem.Publish/Archive` | Máy trạng thái nhỏ, dễ đọc | Nếu sau này thêm nhiều trạng thái thì có thể cân nhắc State (hiện chưa cần) |

## 8. Sơ đồ lớp Domain (theo code hiện có)

```mermaid
classDiagram
  direction LR
  class BaseEntity {
    <<abstract>>
    +int Id
    +DateTime CreatedAt
    +bool IsTransient
    +IReadOnlyCollection~IDomainEvent~ DomainEvents
    #Raise(IDomainEvent e)
    +ClearDomainEvents()
  }
  class IDomainEvent {
    <<interface>>
    +DateTime OccurredAt
  }
  class SubmissionJudgedEvent {
    <<sealed>>
    +int SubmissionId
    +int UserId
    +int ProblemId
    +Verdict Verdict
  }
  class User {
    +string UserName
    +string Email
    +string PasswordHash
    +Role Role
    +bool IsLocked
    +DateTime LockedUntil
    +Register(userName, email, hash, now)$ User
    +RegisterFailedLogin(now)
    +RegisterSuccessfulLogin()
    +CanSignIn(now) bool
    +Lock()
    +Unlock()
    +ChangeRole(role)
  }
  class Problem {
    +string Title
    +Slug Slug
    ~string SlugValue
    +Difficulty Difficulty
    +ProblemStatus Status
    ~ICollection~TestCase~ TestCaseSet
    ~ICollection~Tag~ TagSet
    +IReadOnlyCollection~TestCase~ TestCases
    +IReadOnlyCollection~Tag~ Tags
    +Create(...)$ Problem
    +Update(...)
    +Publish()
    +Archive()
    +AddTestCase(input, expected, isHidden, order, now) TestCase
    +UpdateTestCase(id, input, expected, isHidden, order)
    +RemoveTestCase(id) TestCase
    +AddTag(tag)
    +SetTags(tags)
  }
  class TestCase {
    +int ProblemId
    +string Input
    +string ExpectedOutput
    +bool IsHidden
    +int Order
    ~Create(...)$ TestCase
    ~Update(...)
  }
  class Tag {
    +string Name
    +Create(name, now)$ Tag
    +Rename(name)
  }
  class Submission {
    +int UserId
    +int ProblemId
    +Language Language
    +SubmissionKind Kind
    +SubmissionStatus Status
    +Verdict Verdict
    +int PassedTests
    +int TotalTests
    +byte[] RowVersion
    +Create(...)$ Submission
    +StartJudging()
    +Requeue()
    +Complete(verdict, passed, total, runtimeMs, failedSampleOrder, compileOutput, now)
    +IsOwnedBy(userId) bool
  }
  class Comment {
    +int ProblemId
    +int AuthorId
    +int ParentId
    +string Body
    +bool IsDeleted
    +Create(problemId, authorId, body, now)$ Comment
    +Reply(authorId, body, now) Comment
    +Edit(editorId, body, now)
    +Delete(actorId, actorIsAdmin)
  }
  class Slug {
    <<value object>>
    +string Value
    +Create(raw)$ Slug
    +TryCreate(raw, out slug)$ bool
  }
  class DomainException {
    +string Code
  }
  BaseEntity <|-- User
  BaseEntity <|-- Problem
  BaseEntity <|-- TestCase
  BaseEntity <|-- Tag
  BaseEntity <|-- Submission
  BaseEntity <|-- Comment
  IDomainEvent <|.. SubmissionJudgedEvent
  BaseEntity o-- "0..*" IDomainEvent
  Problem "1" *-- "0..*" TestCase : owns
  Problem *-- Slug
  Problem "0..*" o-- "0..*" Tag : ProblemTags (reference)
  Submission ..> SubmissionJudgedEvent : raises when Kind = Submit
  User "1" <.. "0..*" Submission : UserId
  Problem "1" <.. "0..*" Submission : ProblemId
  Problem "1" <.. "0..*" Comment : ProblemId
  User "1" <.. "0..*" Comment : AuthorId
  Comment "1" <.. "0..*" Comment : ParentId (1 level)
```
Ký hiệu `~` = `internal`. Quan hệ `<..` = chỉ tham chiếu bằng Id (khác aggregate). `Problem o-- Tag` là ngoại lệ có chủ đích (xem L1).

---

## 9. Việc nên làm tiếp (theo thứ tự ưu tiên, đều nhỏ)

1. M3: chặn tag transient trong `Problem.AddTag` (~3 dòng).
2. M1: thêm `Problem.SampleTests` và ghi chú BR-19 trên `TestCases` (~5 dòng).
3. M2 + L2: khi viết Infrastructure, đặt `GetForUpdateAsync` (Include đủ) và `DeleteTestCase`, kèm test `Category=Database`.
4. L4: JudgeService có fallback `InternalError` khi `Complete` ném lỗi.
5. L1, L4, L7: `spec-analyst` cập nhật SRS §3.5.1 (chữ ký method), BR-09 (luật chặt hơn) và ghi chú ngoại lệ Problem–Tag.
6. `test-writer`: hiện `BRIK.Tests` mới có `SmokeTests.cs`. Domain chưa có unit test nào. Nên ưu tiên test: chuyển trạng thái `Submission`/`Problem` (kể cả các đường bị từ chối), `UpdateTestCase` đổi ẩn ↔ mẫu khi đã Published, `RegisterFailedLogin` (lần thứ 5, hết cửa sổ 15 phút, đang bị khóa), `Slug.TryCreate` với `--`, `-a`, chữ hoa, 101 ký tự.

Các mục L3, L5, L6 là tùy chọn, có thể bỏ qua nếu gấp deadline 15/12.
