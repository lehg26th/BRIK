# Audit bảo mật T26 — JudgeService (BRIK.Application/Judging)

Ngày: 2026-12-04. Phạm vi: IJudgeService, JudgeService, JudgeTemplate, SubmitJudge, RunJudge, JudgeOutcome, JudgeServiceCollectionExtensions; đối chiếu ICodeRunner, LocalSandboxSession (sanitize), Submission.Complete, ProblemRepository.GetForUpdateAsync. Không sửa code.
Đặc tả: UC-07, BR-09/11/12/19, NF-14, BR-22.

## Tổng kết

| Mức | Số |
|---|---|
| Critical | 0 |
| High | 0 |
| Medium | 1 |
| Low | 3 |
| Khuyến nghị | 3 |

## Bảng đối chiếu điểm cần kiểm

| Điểm kiểm | Kết quả |
|---|---|
| Lộ test ẩn vào Submission | Đạt. `JudgeOutcome` không có field input/expected; `FailedSampleOrder = test.IsHidden ? null : test.Order` (JudgeTemplate:95). Test ẩn chỉ đi qua `session.RunAsync(test.Input)` (stdin) và `Classify`. |
| Lộ test ẩn vào log Trace | Đạt. Trace chỉ ghi Id, Status, Verdict, Passed/Total, `ex.Code/Message` của DomainException, `Diagnostic`. Diagnostic gồm mã lỗi signature/builder hoặc `"Unexpected exception: " + ex` (xem L-1). Không ghi source, test data, compile output. |
| Lộ test ẩn vào CompileOutput | Đạt. Compile chạy trước mọi test, stdin test không tới compiler. Test không nằm trong chương trình build (`Build(signature, sourceCode, language)`). |
| CompileOutput lộ đường dẫn/stack trace | Đạt, kèm L-2. `SanitizeCompilerMessage` loại slotDir + judgeRoot (cả hai kiểu dấu `/` `\`, không phân biệt hoa thường), cắt 4096; Domain cắt tiếp 4000. IE luôn `compileOutput = null`. |
| Mọi đường lỗi kết thúc IE | Đạt. Signature lỗi, không có test, builder lỗi → IE trả về trực tiếp; runner ném / NotSupported / session null / compile null / run null → catch (Exception) → IE; `Complete` ném DomainException → `Complete(IE,0,0,null,null,null)` (Complete kiểm tra trước khi gán nên không bị hỏng trạng thái dở dang). Ngoại lệ còn lại xem M-1, L-3. |
| Cancellation | Đạt. `catch (OperationCanceledException) when (ct.IsCancellationRequested)` rethrow, không Complete/Save; DB vẫn Running để requeue (F-31). OCE không do ct (timeout nội bộ) → IE, đúng. Huỷ trong `SaveChangesAsync` chỉ để lại entity trong bộ nhớ, scope bị bỏ, DB không đổi. |
| Session luôn dispose | Đạt. `using` bao toàn bộ compile + run, kể cả return CE, return failed, ném lỗi, cancel. Dispose idempotent, trả slot hoặc quarantine (LocalSandboxSession:125). |
| Giới hạn | Đạt. `SandboxLimits(TimeLimitMs, MemoryLimitMb, 1 MiB)`; LocalSandboxSession áp memory vào Job Object, 1 process, wall clock; output vượt cap → `OutputTruncated` → WA (BR-11, JudgeTemplate:123). Thứ tự TLE > MLE > RE > WA đúng. |
| Web không đăng ký/tham chiếu JudgeService/runner | Đạt. Grep `JudgeService|ICodeRunner|LocalProcessCodeRunner|AddJudge` trong App_Start, Global.asax, Web.config, BRIK.csproj, .aspx: chỉ có một dòng comment trong `App_Start/DependencyConfig.cs:23` khẳng định web không đăng ký runner. `AddJudgeService` chỉ định nghĩa trong Application, chưa ai gọi (JudgeWorker chưa có composition root, thuộc task sau). |

## Phát hiện

### M-1 [Medium] Problem null hoặc lỗi nạp aggregate → return không Complete, submission kẹt Running — JudgeService.cs:74-79
Kịch bản: submission Running có `ProblemId` mà `GetForUpdateAsync` trả null (problem bị admin xóa cứng sau khi nộp, hoặc ánh xạ lỗi). Hàm Trace warning rồi `return` mà không Complete. Submission vẫn Running; worker khởi động lại sẽ `Requeue()` (F-31) rồi chấm lại, lại gặp null, lặp vô hạn mỗi lần restart và người dùng thấy "Đang chấm" mãi. Vi phạm BR-09/UC-07 E6 và NF-14 (mọi sự cố → IE). Mức Medium vì cần problem bị xóa khi còn submission; kiểm tra FK/cascade của Submission→Problem chưa xác minh (nếu FK Restrict thì không xảy ra, nếu Cascade thì submission bị xóa theo và nhánh "submission null" xử lý). Cùng lớp: các lời gọi trước `RunTemplateAsync` (`GetByIdAsync`, `GetForUpdateAsync`) nằm ngoài try, nên lỗi DB tạm thời sẽ ném lên worker mà không có IE.
Đề xuất: khi problem null, gọi `Complete(InternalError,0,0,...)` rồi Save (log "problem missing"). Với ngoại lệ DB, worker (T27) phải bắt per-job, Requeue có giới hạn số lần (ví dụ attempts counter) để tránh lặp.

### L-1 [Low] Diagnostic ghi `ex.ToString()` vào Trace — JudgeService.cs:119, 84
Kịch bản: runner ném lỗi chứa đường dẫn nội bộ/stack trace; chúng vào log server (không tới người dùng, không persist vào Submission). Nếu một exception nào đó sau này nhúng stdin/stdout (ví dụ ProcessRunner đưa output vào message), dữ liệu test ẩn có thể vào log. Hiện tại `LocalSandboxSession` không làm vậy. Đề xuất: giữ nhưng cấm nhúng input/output vào message exception (ghi vào checklist code review), hoặc ghi `ex.GetType().Name + ex.Message` cắt độ dài.

### L-2 [Low] Compile output có thể echo mã driver — LocalSandboxSession.CompileAsync
Compiler chạy trên chương trình ghép driver + code user; lỗi biên dịch có thể trích dòng driver (mã chấm, không phải test). Không lộ test ẩn. Chấp nhận được; lưu ý nếu driver chứa logic nhạy cảm. Việc `#include`/đọc file cục bộ phụ thuộc vào ACL của `brik-runner` (xem smoke test).

### L-3 [Low] Dispose ném làm đổi kết quả đúng thành IE — JudgeTemplate.cs:71-103
Nếu `session.Dispose()` ném (lỗi dọn slot không thuộc slot fault) sau khi đã có outcome AC/WA, ngoại lệ lan ra `RunTemplateAsync` → IE thay vì kết quả thật. Trạng thái vẫn kết thúc (không kẹt) nên an toàn, chỉ sai độ chính xác; hiếm gặp.

### Khuyến nghị
1. `submission.Status != Running` → skip là đúng (idempotent, tránh chấm hai lần). Cần ràng buộc worker chỉ gọi với job đã claim Running, và RowVersion trên Submission để hai worker không Complete đồng thời (DbUpdateConcurrencyException phải được worker bắt).
2. `PassedTests/TotalTests` và `RuntimeMs` (max) của bài nộp tiết lộ số test đã qua, đây là hành vi đặc tả cho phép; nếu muốn chặt hơn BR-12 có thể ẩn `PassedTests` khi fail ở test ẩn (cần quyết định thiết kế, hỏi người dùng).
3. `problem.TestCases` do `WholeAggregate()` nạp; nếu sau này đổi sang lazy/không Include thì Submit sẽ thành IE "No test case selected" thay vì lỗi rõ. Nên có test tích hợp (Category=Database) cho GetForUpdateAsync.

## Smoke test (không kèm tài khoản)
Máy có C:\brik-judge (mingw, python, roslyn); firewall 5 rule nhóm 'BRIK Judge'.
- PASS: toolchain g++/csc, firewall rule, baseline, TLE kill, memory limit, không spawn child process, crash không treo (WER), không outbound network.
- FAIL (dự kiến vì chạy dưới user hiện tại, không có `brik-runner` và ACL Deny): đọc file project (`READ`), ghi ngoài workspace (`WROTE`).
- Chưa kiểm: ACL Deny và cô lập file dưới `brik-runner`; cần người dùng chạy với `-RunnerUser brik-runner -RunnerPassword` (không nằm trong phạm vi agent). Chưa đối chiếu: mật khẩu runner bị log/commit (JudgeWorker chưa có composition root; chỉ thấy `AppSettings.secrets.example.config`).

## Chưa kiểm tra được
- JudgeWorker (vòng poll, claim, requeue, xử lý exception per-job) chưa thuộc phạm vi T26.
- Hành vi FK Submission→Problem khi xóa problem chưa xác minh.
- Compile/runner thật dưới `brik-runner` chưa chạy.
