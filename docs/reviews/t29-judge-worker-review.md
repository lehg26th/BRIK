# Review thiết kế T29: JudgeWorker poll / claim / requeue (chế độ A)

- **Nhánh:** `feature/t29-judge-worker` (chưa commit), so với `main`.
- **Phạm vi:**
  - Sửa: `BRIK.Application/Judging/IJudgeService.cs`, `JudgeService.cs` (`MarkInternalErrorAsync`); `BRIK.Infrastructure/Judging/JudgingServiceCollectionExtensions.cs`, `SlotPool.cs`; `BRIK.JudgeWorker/Program.cs`, `App.config`, `BRIK.JudgeWorker.csproj`.
  - Mới: `BRIK.Application/Judging/IJudgeQueue.cs`, `IJudgeCapacity.cs`; `BRIK.Infrastructure/Judging/JudgeWorkerOptions.cs`; `BRIK.Infrastructure/Persistence/EfJudgeQueue.cs`; `BRIK.JudgeWorker/JudgeWorkerHost.cs`, `WorkerConsole.cs`, `WorkerStopReason.cs`.
- **Đọc thêm để hiểu ngữ cảnh:** `Submission` (`StartJudging`/`Requeue`/`Complete`), `SubmissionConfiguration` (RowVersion, index `(Status, Id)`), `UnitOfWork`, `InfrastructureServiceCollectionExtensions`, `JobObject` (KILL_ON_JOB_CLOSE), SRS F-24, F-31, F-32, NF-06, NF-14, NF-15, NF-18, NF-19.
- **Quyết định đã chốt (không chấm lại):** vòng lặp nằm ở JudgeWorker; không có attempts counter/migration cho job độc; Ctrl+C → requeue best-effort + khôi phục khi khởi động làm lưới an toàn; named Mutex 1 instance; `EfJudgeQueue` commit qua `IUnitOfWork` nhưng query/Detach qua `AppDbContext`; `SlotPool` implement thẳng `IJudgeCapacity`; `JudgeWorkerOptions` public ở Infrastructure; `IJudgeQueue` chỉ đăng ký trong `AddJudging`.
- **Kiểm tra ranh giới layer:** `check-architecture.ps1` → **PASSED (1 warning)**. Warning duy nhất là `Problems\Default.aspx:120` (`<%# %>` chưa encode), **không thuộc T29** (đã tồn tại từ trước).
- **Mục Web Forms (code-behind, bind entity, Session, static field trong page):** không áp dụng, T29 không đụng tới project web. Đã xác nhận `IJudgeQueue` không được đăng ký trong `AddInfrastructure` (`BRIK.Infrastructure/DependencyInjection.cs:20-44`), nên web không thể claim job.

## 1. Kết luận nhanh

Thiết kế **đạt và bảo vệ tốt trước hội đồng**. Không có phát hiện **Critical/High**.

- Host **đủ mỏng về nghiệp vụ**: `JudgeWorkerHost` không chứa một luật nghiệp vụ nào (không đổi trạng thái, không quyết định verdict). Mọi chuyển trạng thái đi qua entity (`StartJudging`/`Requeue`/`Complete`) bên dưới `IJudgeQueue` và `IJudgeService`. Phần host còn lại là **chính sách vận hành** (đếm slot, back-off, chờ, drain, requeue khi dừng). Phần này đúng chỗ ở host, nhưng `RunAsync` dài và là đoạn code đồng thời phức tạp nhất mà lại không unit test được (xem M1).
- Điểm mạnh nhất: RowVersion + chuyển trạng thái qua entity + `RequeueAsync` chỉ đụng submission còn `Running`. Nhờ vậy mọi race có thể xảy ra (drain quá hạn, 2 worker trên 2 máy dùng chung DB, lưu kết quả sau khi đã requeue) đều kết thúc **an toàn**: hoặc lỗi concurrency, hoặc no-op, không bao giờ ghi đè kết quả.
- Có 2 mục **Medium**, đều là khả năng kiểm thử hoặc tính "không mất job" trong lúc worker đang chạy. Còn lại là **Low**.

## 2. Sơ đồ lớp (chỉ class thật sự tồn tại)

```mermaid
classDiagram
    direction LR
    namespace Application {
        class IJudgeQueue {
            <<interface>>
            +ClaimPendingAsync(max, ct) Task~IReadOnlyList~int~~
            +RequeueRunningAsync(ct) Task~int~
            +RequeueAsync(submissionIds, ct) Task~int~
        }
        class IJudgeCapacity {
            <<interface>>
            +SlotCount int
            +HealthyCount int
        }
        class IJudgeService {
            <<interface>>
            +JudgeAsync(submissionId, ct) Task
            +MarkInternalErrorAsync(submissionId, ct) Task
        }
        class JudgeService {
            <<sealed>>
        }
        class IUnitOfWork {
            <<interface>>
        }
    }
    namespace Infrastructure {
        class EfJudgeQueue {
            <<sealed, internal>>
            -AppDbContext _db
            -IUnitOfWork _unitOfWork
            -RequeueAllAsync(running) Task~int~
            -TrySaveAsync(submission) Task~bool~
        }
        class SlotPool {
            <<sealed, internal>>
            +RentAsync(ct) Task~int~
            +Return(slot)
            +Quarantine(slot)
        }
        class JudgeWorkerOptions {
            <<sealed>>
            +PollIntervalMs int
            +FromAppSettings(settings)$ JudgeWorkerOptions
        }
    }
    namespace JudgeWorker {
        class Program {
            <<static>>
            -Main(args) int
            -Run() int
            -TryAcquireSingleInstance(out mutex) bool
        }
        class JudgeWorkerHost {
            <<sealed, internal>>
            -IServiceProvider _root
            -IJudgeCapacity _capacity
            -ConcurrentDictionary~int,byte~ _inFlight
            +RunAsync(stopping) Task~WorkerStopReason~
            ~ComputeBackoffMs(failures, baseMs)$ int
        }
        class WorkerStopReason {
            <<enumeration>>
            Requested
            NoHealthySlot
        }
        class WorkerConsole {
            <<static>>
        }
    }
    IJudgeQueue <|.. EfJudgeQueue
    IJudgeCapacity <|.. SlotPool
    IJudgeService <|.. JudgeService
    EfJudgeQueue --> IUnitOfWork : commit
    EfJudgeQueue ..> Submission : StartJudging / Requeue
    JudgeService ..> Submission : Complete
    JudgeWorkerHost --> IJudgeCapacity
    JudgeWorkerHost ..> IJudgeQueue : scope per call
    JudgeWorkerHost ..> IJudgeService : scope per job
    JudgeWorkerHost ..> WorkerStopReason
    JudgeWorkerHost ..> WorkerConsole
    Program ..> JudgeWorkerHost : creates
    Program ..> JudgeWorkerOptions
```

## 3. Sơ đồ tuần tự: khởi động → claim → chấm → dừng

```mermaid
sequenceDiagram
    participant P as Program
    participant H as JudgeWorkerHost
    participant Q as IJudgeQueue (EfJudgeQueue)
    participant S as IJudgeService (JudgeService)
    participant DB as SQL Server

    P->>P: Mutex Global\BRIK.JudgeWorker, build DI (ValidateScopes)
    P->>H: RunAsync(stop.Token)
    H->>Q: RequeueRunningAsync (scope riêng, retry + back-off)
    Q->>DB: Running → Requeue() → Pending (mỗi dòng một lần lưu)
    loop mỗi PollIntervalMs hoặc khi một job xong
        H->>H: free = HealthyCount − running.Count
        H->>Q: ClaimPendingAsync(free) (scope ngắn)
        Q->>DB: Pending ORDER BY Id → StartJudging() → Save (RowVersion)
        Q-->>H: ids đã claim (bỏ qua dòng thua concurrency)
        H->>S: Task.Run JudgeAsync(id) (scope riêng cho mỗi job)
        alt exception không lường trước
            H->>S: MarkInternalErrorAsync(id) (scope mới)
        end
    end
    Note over P,H: Ctrl+C → stop.Cancel()
    H->>H: DrainAsync (tối đa 30 s)
    H->>Q: RequeueAsync(_inFlight) (chỉ dòng còn Running)
    H-->>P: WorkerStopReason → exit code
```

## 4. Phát hiện (sắp xếp theo mức độ)

### [Medium] M1. `JudgeWorkerHost.RunAsync` dài và chính sách vận hành không có test tự động

`BRIK.JudgeWorker/JudgeWorkerHost.cs:47-113`, `:116-122`

- **Vi phạm:** SRP ở mức method (ngưỡng > 30 dòng). `RunAsync` dài khoảng 66 dòng và trộn 4 việc: dọn task, kiểm tra slot, claim kèm back-off, chờ hoặc đánh thức. Đây là đoạn đồng thời phức tạp nhất của T29. Nhưng `BRIK.Tests` không được tham chiếu JudgeWorker, nên kể cả hàm thuần `ComputeBackoffMs` (dịch bit, chặn 30 s) cũng không unit test được.
- **Hậu quả:** lỗi trong công thức back-off, hoặc trong phép tính `free`, chỉ lộ ra khi demo thật (NF-18: chạy 60 phút). Khi bảo vệ, hội đồng hỏi "phần này test thế nào?" thì chỉ có checklist thủ công để trả lời.
- **Đề xuất (nhỏ, không đổi kiến trúc đã chốt):**
  1. Chuyển hàm thuần `ComputeBackoffMs` sang `JudgeWorkerOptions` (đã public ở Infrastructure, `InternalsVisibleTo BRIK.Tests` có sẵn). Hàm này thực chất là chính sách suy ra từ `PollIntervalMs`, nên đặt ở đây hợp lý và test được ngay.
  2. Extract Method `PollOnceAsync` để `RunAsync` còn khoảng 25 dòng, mỗi method chỉ làm một việc.

```csharp
// (đề xuất) BRIK.Infrastructure/Judging/JudgeWorkerOptions.cs
public const int MaxBackoffMs = 30000;

/// <summary>Exponential back-off from the poll interval, capped at MaxBackoffMs.</summary>
public int BackoffFor(int failures)
{
    if (failures <= 0) return PollIntervalMs;
    var shift = Math.Min(failures - 1, 16);
    return (int)Math.Min((long)PollIntervalMs << shift, MaxBackoffMs);
}
```

Nếu không sửa: ghi rõ trong `docs/testing/manual-checklist-t29...` các bước tắt LocalDB khi worker đang chạy, để quan sát back-off 1 s → 2 s → 4 s → … → 30 s rồi phục hồi.

### [Medium] M2. Job mà cả `JudgeAsync` lẫn `MarkInternalErrorAsync` đều lỗi thì kẹt `Running` tới lần khởi động sau

`BRIK.JudgeWorker/JudgeWorkerHost.cs:187-192`, `:207-211`, `:227-248`

- **Vi phạm:** tính sống (liveness) so với NF-19 ("không mất job") và NF-18 (demo liên tục). Khi DB chập chờn đúng lúc một job đang chấm, `JudgeAsync` ném lỗi, và `TryMarkInternalErrorAsync` cũng lỗi (DB vẫn hỏng). Submission đó ở lại `Running` và nằm trong `_inFlight`, nhưng vòng lặp chỉ claim `Pending`. Vì vậy **không có gì thử lại cho tới khi worker dừng hoặc khởi động lại**.
- **Hậu quả:** người dùng thấy "Đang chấm…" vô thời hạn (F-27) dù DB đã hồi phục sau vài giây. Lỗi không phá dữ liệu: dừng worker thì job được requeue, và lưới khôi phục lúc khởi động vẫn còn. Vì vậy chỉ ở mức Medium.
- **Đề xuất (KISS, không cần counter hay migration, đúng quyết định đã chốt):** tái dùng `IJudgeQueue.RequeueAsync` sẵn có. Sau mỗi lần claim thành công (DB đã trả lời), requeue các id "mồ côi": có trong `_inFlight` nhưng task của chúng đã kết thúc. Muốn vậy cần một tập riêng cho các id mà việc đánh dấu IE thất bại.

```csharp
// (đề xuất) JudgeWorkerHost
private readonly ConcurrentDictionary<int, byte> _orphans = new ConcurrentDictionary<int, byte>();

// trong JudgeOneAsync, nhánh catch (Exception):
if (await TryMarkInternalErrorAsync(submissionId).ConfigureAwait(false))
    _inFlight.TryRemove(submissionId, out _);
else
    _orphans.TryAdd(submissionId, 0);

// trong RunAsync, ngay sau failures = 0 (DB vừa trả lời):
await RequeueOrphansAsync().ConfigureAwait(false);   // RequeueAsync(ids) rồi bỏ khỏi _orphans và _inFlight
```

Nếu nhóm chọn không sửa: ghi vào mục **hạn chế** của báo cáo ("job chỉ được thử lại khi worker khởi động lại nếu DB lỗi đúng lúc chấm và lúc đánh dấu IE").

### [Low] L1. Trùng lặp "nạp + kiểm tra Running" và "IE 0/0" trong `JudgeService`

`BRIK.Application/Judging/JudgeService.cs:61-72` và `:103-115`; `:118` và `:167`

- **Vi phạm:** DRY. Hai method có cùng khối nạp submission, kiểm tra `null`, kiểm tra `Status != Running` và ghi log. Lời gọi `Complete(Verdict.InternalError, 0, 0, null, null, null, now)` cũng lặp ở 2 chỗ.
- **Hậu quả:** nếu sau này đổi luật "IE 0/0" (ví dụ thêm `TotalTests` thật), phải nhớ sửa 2 chỗ.
- **Đề xuất:** gom lại thành một helper nhỏ.

```csharp
// (đề xuất)
private static void CompleteAsInternalError(Submission submission, DateTime now)
{
    submission.Complete(Verdict.InternalError, 0, 0, null, null, null, now);
}
```

Khối nạp + guard cũng có thể gom thành `LoadRunningAsync(submissionId, string operation, ct)` trả `null` khi bỏ qua. Mức Low, có thể để nguyên.

### [Low] L2. Host phụ thuộc `IServiceProvider` gốc (Service Locator) thay vì `IServiceScopeFactory`

`BRIK.JudgeWorker/JudgeWorkerHost.cs:29`, `:36`, `:133-135`, `:160-163`, `:173-176`, `:199-202`, `:235-238`

- **Nhận xét:** dùng container để tạo scope cho từng job là cách làm chuẩn của host nền, chấp nhận được ở composition root. Tuy vậy, `IServiceProvider` cho phép resolve **bất cứ thứ gì** ở root, kể cả service scoped nếu quên `CreateScope`. Rủi ro này được giảm nhờ `ValidateScopes = true` ở `Program.cs:63`, đây là điểm tốt.
- **Đề xuất:** nhận `IServiceScopeFactory`. Phụ thuộc hẹp hơn, thể hiện đúng ý định "chỉ tạo scope" (ISP/DIP), và giải thích trước hội đồng dễ hơn. Chỉ thay kiểu field và constructor, phần thân không đổi.

### [Low] L3. Đăng ký `JudgeWorkerOptions` ở 2 chỗ, phụ thuộc thứ tự gọi

`BRIK.Infrastructure/Judging/JudgingServiceCollectionExtensions.cs:58` và `:107`

- **Nhận xét:** `AddJudging(appSettings)` gọi `AddSingleton(workerOptions)` **trước**, còn overload internal thì `TryAddSingleton(default)`. Đúng hiện tại, nhưng nếu ai đó đổi thứ tự 2 dòng thì giá trị trong `App.config` bị bỏ qua mà không có lỗi nào. Ngoài ra, method tên "đăng ký runner" giờ còn đọc cả cấu hình vòng lặp (SRP nhẹ).
- **Đề xuất:** truyền `workerOptions` làm tham số của overload internal (tests truyền `new JudgeWorkerOptions(1000)`), rồi bỏ `TryAdd`. Có thể giữ nguyên và thêm một comment "must be registered before…".
- **Ghi nhận:** đặt `JudgeWorkerOptions` ở Infrastructure (không phải JudgeWorker) là **hợp lý**, vì nhờ vậy phần parse/validate cấu hình test được (Tests không được tham chiếu JudgeWorker).

### [Low] L4. Head-of-line: một dòng `Pending` không lưu được do lỗi xác định sẽ chặn cả hàng đợi

`BRIK.Infrastructure/Persistence/EfJudgeQueue.cs:47-52`, `:65-67`

- **Nhận xét:** ứng viên được lấy theo `Id` tăng dần. Nếu dòng nhỏ nhất luôn lỗi khi lưu, và lỗi không phải lỗi concurrency (ví dụ `DbEntityValidationException` do dữ liệu cũ vi phạm mapping), thì `claimed.Count == 0`, method `throw`, host back-off, và vòng lặp lặp lại mãi. Mọi submission phía sau không bao giờ được chấm.
- **Khả năng xảy ra: rất thấp.** EF dùng chính hằng số của domain (`SubmissionConfiguration.cs:22` dùng `Submission.MaxCompileOutputLength`, `SourceCode` là `IsMaxLength`), và `Submission` chỉ được tạo qua factory có validate. Theo quyết định không có attempts counter, **không đề xuất sửa code**. Chỉ cần (a) một test `Category=Database` khẳng định domain và mapping khớp nhau, (b) ghi vào hạn chế của báo cáo.

### [Low] L5. Thông điệp Ctrl+C "Finishing..." không khớp hành vi "huỷ rồi requeue"

`BRIK.JudgeWorker/Program.cs:78` so với `JudgeWorkerHost.cs:20-21`, `:182-186`

- Token `stopping` được truyền thẳng vào `JudgeAsync`, nên Ctrl+C **huỷ** job đang chạy rồi requeue (đúng như tóm tắt của class). Người vận hành đọc "Finishing..." dễ hiểu nhầm là chờ chấm xong. Nên đổi thành "Stopping: cancelling running jobs, they will be requeued...". Đây là sửa text, không đổi thiết kế.

### [Low] L6. Truy vết SRS dùng tên class cũ

`docs/specs/SRS.md:1302`, `:1309` nhắc tới `SqlJudgeQueueTests`, nhưng class thật là `EfJudgeQueue`. Đề nghị `spec-analyst`/`test-writer` thống nhất tên (ví dụ `EfJudgeQueueTests`) để ma trận truy vết khớp code.

### Ghi chú (không phải lỗi, nên đưa vào phần hạn chế hoặc phần giải thích)

- **Drain quá 30 s** (`JudgeWorkerHost.cs:222-224` rồi `:227-248`): job còn chạy vẫn bị requeue, sau đó `Program` huỷ root và thoát. Kết quả vẫn an toàn: nếu job đó còn kịp lưu thì entity trong context của nó mang RowVersion cũ, nên lưu thất bại. Khi process thoát, `JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE` (`JobObject.cs:20`) giết toàn bộ process con.
- **2 worker trên 2 máy dùng chung DB:** Mutex chỉ có tác dụng trên một máy. Khi worker B khởi động, `RequeueRunningAsync` cũng requeue cả job mà A đang chấm. A lưu kết quả sẽ gặp lỗi concurrency, `MarkInternalErrorAsync` thấy dòng đã `Pending` nên bỏ qua, rồi B chấm lại. **Kết quả đúng**, chỉ tốn công chấm lại và sinh log lỗi ở A. Chỉ cần ghi chú "mỗi DB một worker".
- **Đừng đổi sang `async Main`:** `Mutex.ReleaseMutex()` (`Program.cs:43`) có thread affinity. Hiện `Run()` chặn đồng bộ bằng `GetAwaiter().GetResult()` nên `finally` chạy đúng thread đã lấy mutex. Nếu dùng `async Task<int> Main`, continuation có thể chạy trên thread khác và `ReleaseMutex` sẽ ném `ApplicationException`. Lựa chọn hiện tại là **đúng**, nên giữ lại và thêm một comment giải thích.

## 5. Điểm thiết kế tốt (có thể đưa vào báo cáo đồ án)

| # | Điểm tốt | Bằng chứng | Vì sao đáng điểm |
|---|---|---|---|
| G1 | **Đóng gói trạng thái + optimistic concurrency** | `EfJudgeQueue.cs:59`, `:112` gọi `StartJudging()`/`Requeue()`. RowVersion ở `SubmissionConfiguration.cs:25`. Lưu từng dòng và detach dòng thua ở `EfJudgeQueue.cs:123-140` | Không có raw SQL `UPDATE`, mọi chuyển trạng thái đều qua guard của entity. NF-15 (chấm đúng 1 lần) được đảm bảo ở tầng dữ liệu, không phụ thuộc vào Mutex |
| G2 | **DIP + ISP qua port ở Application** | `IJudgeQueue.cs`, `IJudgeCapacity.cs`. `SlotPool : IJudgeCapacity` (`SlotPool.cs:20`), đăng ký **cùng instance** (`JudgingServiceCollectionExtensions.cs:97-99`) | Vòng lặp chỉ thấy 2 thuộc tính đọc (`SlotCount`, `HealthyCount`), không gọi được `Rent/Return/Quarantine`. Host không biết EF hay Job Object. Là ví dụ ISP rất dễ trình bày |
| G3 | **Bảo mật bằng composition** | `IJudgeQueue` chỉ đăng ký trong `AddJudging` (`JudgingServiceCollectionExtensions.cs:105-106`), không có trong `AddInfrastructure` | Web không thể claim hay chạy job dù có lỗi lập trình, vì DI không có service đó |
| G4 | **Chính sách lỗi phân tầng, luật nằm đúng layer** | Lỗi dự kiến → IE trong `JudgeService` (`JudgeService.cs:137-152`). Lỗi bất ngờ → host gọi `MarkInternalErrorAsync` trong **scope mới** (`JudgeWorkerHost.cs:195-213`). Luật "chỉ Running → IE 0/0" nằm ở Application (`JudgeService.cs:99-121`) và idempotent | NF-14: một job lỗi không làm dừng worker. Host không tự đổi trạng thái entity, nên vẫn mỏng về nghiệp vụ |
| G5 | **Phòng thủ nhiều lớp cho "không mất job"** | Requeue khi dừng (`JudgeWorkerHost.cs:227-248`) chỉ đụng dòng còn `Running` (`EfJudgeQueue.cs:98-102`). Khôi phục khi khởi động có retry (`JudgeWorkerHost.cs:125-156`). Lưu bằng `CancellationToken.None` (`EfJudgeQueue.cs:127`) | Không bao giờ có job "Running mà worker không biết". Dừng giữa chừng là an toàn. Thỏa F-31 AC2: không in dòng requeue khi không có job kẹt (`JudgeWorkerHost.cs:140`) |
| G6 | **Một DbContext cho mỗi đơn vị công việc** | Scope riêng cho claim, cho mỗi job, cho IE (`JudgeWorkerHost.cs:160`, `:173`, `:199`). `ValidateScopes = true` (`Program.cs:63`) | Lỗi của một job không làm hỏng context của job khác. Container tự bắt lỗi resolve scoped service từ root |
| G7 | **Composition root rõ ràng, fail-closed** | `Program.cs`: Mutex (`:31-35`), cấu hình sai → exit code 1 kèm thông báo hướng dẫn (`:65-69`, `:111-120`), banner DEMO MODE trước job đầu (`:88`, F-32), exit code có tên (`:19-23`), `JudgeWorkerOptions` validate khoảng 100..60000 ms (`JudgeWorkerOptions.cs:19-27`, `:32-52`) | Dễ demo và vận hành. Cấu hình sai không bao giờ âm thầm chạy với giá trị lạ |
| G8 | **Đánh thức sớm khi slot rảnh** | `WaitAsync` chờ `Task.WhenAny(delay, running...)` (`JudgeWorkerHost.cs:254-274`) | Đạt NF-06 (≤ 1 s từ Pending → Running khi còn slot) mà không phải poll dày hơn |

## 6. Bảng SOLID / OOP cho phạm vi T29

| Nguyên tắc | Ví dụ trong T29 |
|---|---|
| SRP | Host chỉ lo vận hành, `EfJudgeQueue` chỉ lo hàng đợi, `JudgeService` lo luật chấm và IE (cần cải thiện độ dài `RunAsync`, xem M1) |
| OCP | Thêm cách lưu hàng đợi khác (ví dụ SQL `READPAST`) chỉ cần một implementation mới của `IJudgeQueue`, host không đổi |
| LSP | `SlotPool` thay cho `IJudgeCapacity` mà không đổi ngữ nghĩa (đọc số liệu, không có side effect) |
| ISP | `IJudgeCapacity` gồm 2 thuộc tính đọc thay vì lộ cả API `SlotPool` |
| DIP | `JudgeWorkerHost` phụ thuộc `IJudgeQueue`/`IJudgeService`/`IJudgeCapacity` (Application), không phụ thuộc EF hay Job Object |
| Đóng gói | `Submission.StartJudging/Requeue/Complete` với guard trạng thái; `JudgeWorkerOptions` bất biến (`private set`) và tự validate |
| Đa hình | `IJudgeQueue` → `EfJudgeQueue`; `IJudgeCapacity` → `SlotPool` |

## 7. Tóm tắt mức độ

| Mức | Số lượng | Mục |
|---|---|---|
| Critical | 0 | |
| High | 0 | |
| Medium | 2 | M1 (`RunAsync` dài, back-off không test được), M2 (job kẹt Running khi DB lỗi 2 lần liên tiếp) |
| Low | 6 | L1 trùng lặp trong `JudgeService`; L2 `IServiceProvider` → `IServiceScopeFactory`; L3 đăng ký options 2 nơi; L4 head-of-line (chỉ ghi hạn chế); L5 text Ctrl+C; L6 tên test trong SRS |
