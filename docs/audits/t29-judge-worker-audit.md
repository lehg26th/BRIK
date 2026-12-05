# Audit bảo mật T29 — BRIK.JudgeWorker (poll / claim / requeue)

Ngày: 2026-12-05. Nhánh `feature/t29-judge-worker` (chưa commit). Không sửa code.
Phạm vi: `Program.cs`, `JudgeWorkerHost.cs`, `WorkerConsole.cs`, `WorkerStopReason.cs`, `App.config`, csproj của JudgeWorker; `EfJudgeQueue`, `JudgeWorkerOptions`, `JudgingServiceCollectionExtensions`, `SlotPool : IJudgeCapacity`; `IJudgeQueue`, `IJudgeCapacity`, `IJudgeService.MarkInternalErrorAsync`. Đặc tả: F-24, F-31, F-32, NF-14, NF-15, NF-18, BR-09.

## Tổng kết

| Mức | Số |
|---|---|
| Critical | 0 |
| High | 0 |
| Medium | 0 |
| Low | 5 |
| Khuyến nghị / hạn chế ghi báo cáo | 4 |

Không có lỗ hổng chặn demo. Phần cô lập file/ACL dưới `brik-runner` chưa kiểm được (cần người dùng chạy, xem cuối file).

## Bảng đối chiếu điểm cần kiểm

| Điểm kiểm | Kết quả |
|---|---|
| Fail-closed khi thiếu `Judge:RunnerUser`/`RunnerPassword` | Đạt. `AddJudging` (JudgingServiceCollectionExtensions:43-60) ném `ConfigurationErrorsException` nếu `RunnerCredentials.FromAppSettings` trả null và `IsDemoModeAllowed` false; `Program` bắt và thoát mã 1. Thiếu một trong hai khóa (user rỗng hoặc password rỗng) cũng coi là thiếu. `AllowDemoMode` parse chặt: chỉ `true`/`false`, giá trị lạ như `yes`/`1` ném lỗi, nên gõ sai không bật demo. Khi có credential thì cờ bị bỏ qua. |
| Banner DEMO MODE (F-32) | Đạt. In sau "started", trước khi vòng lặp claim job đầu tiên (Program:88), kèm tên tài khoản; thêm `Trace.TraceWarning`. Xem L-1 về việc banner chỉ ở console. |
| Mật khẩu runner không lộ | Đạt. Giữ dưới dạng `SecureString` read-only (RunnerCredentials), `ToString()` không có password, `ProcessRunner` gán `psi.Password` (SecureString). Không có chỗ nào log credentials. `AppSettings.secrets.config` và `ConnectionStrings.config` bị `.gitignore` (kiểm bằng `git check-ignore`), chỉ `*.example.config` được track; example để `RunnerPassword` rỗng. `App.config` chỉ tham chiếu `file="AppSettings.secrets.config"`. Các cảnh báo "Hard-coded password" của security-scan là false positive (tên biến/SecureString, không có literal). |
| Web không claim/chạy code được | Đạt, kèm K-1. `EfJudgeQueue` là `internal`; `IJudgeQueue` chỉ đăng ký trong `AddJudging(IServiceCollection, JudgeOptions, RunnerCredentials)` (gọi từ worker). `AddInfrastructure` không đăng ký. `App_Start/DependencyConfig.cs` chỉ có một dòng comment nhắc runner, không gọi `AddJudging`/`AddJudgeService`. `BRIK.csproj` tham chiếu Application và Infrastructure, không tham chiếu `BRIK.JudgeWorker`. |
| Chống chấm trùng (NF-15) | Đạt. `Submission.RowVersion` có `IsRowVersion()` (SubmissionConfiguration:25). Mỗi claim/requeue được save riêng; `DbUpdateConcurrencyException` bị bắt, entity bị Detached, bỏ qua dòng đó. Chuyển trạng thái đi qua entity (`StartJudging`/`Requeue`), không dùng SQL thô. |
| Worker chỉ cập nhật submission nó claim | Đạt. `_inFlight` chỉ chứa id mình claim; `RequeueAsync(ids)` lọc thêm `Status == Running`. `JudgeAsync` và `MarkInternalErrorAsync` đều kiểm `Status == Running` trước khi đổi. Hạn chế khi nhiều worker: xem K-2. |
| Requeue khi khởi động an toàn nhờ Mutex | Đạt trong phạm vi một máy. `Global\BRIK.JudgeWorker`: `createdNew == false` thoát mã 2; `UnauthorizedAccessException` (mutex thuộc tài khoản khác) cũng coi là đã có instance. `RecoverAsync` chạy trước vòng claim và retry với back-off tới khi DB trả lời. Mutex được release trong `finally` cùng thread acquire (Main), đúng quy tắc ownership. Xem L-4, K-2. |
| NF-14/NF-18: lỗi một job không làm crash worker | Đạt. `JudgeOneAsync` bắt mọi `Exception`; `OperationCanceledException` chỉ được nhả khi đang dừng. Fallback `MarkInternalErrorAsync` chạy trong scope và DbContext mới, chỉ đổi khi đang Running, gọi hai lần vô hại. `IE 0/0`, `compileOutput = null`, không ghi exception vào submission (JudgeService:112 truyền `null`). Nếu fallback cũng lỗi, job để Running và được requeue lúc dừng hoặc lúc khởi động. `Task.Run` không để lọt exception chưa quan sát. |
| Back-off khi DB lỗi | Đạt. `ComputeBackoffMs` lũy tiến, trần 30 s, tránh tràn (shift tối đa 16, dùng `long`), reset khi thành công; vòng chờ tôn trọng `stopping`. |
| Mọi slot bị quarantine thì ngừng claim | Đạt. `HealthyCount == 0` thì log, `reason = NoHealthySlot`, thoát mã 3; submission Pending giữ nguyên, không IE hàng loạt. `free = min(SlotCount, healthy) - running.Count` nên song song bị chặn bởi slot. Còn cửa sổ race nhỏ giữa kiểm `HealthyCount` và `Rent` (slot bị quarantine ở giữa): job đó thành IE qua `JudgeTemplate` (T26), chấp nhận được và chỉ xảy ra với job đang ở vùng đó. |
| Log worker không về người dùng | Đạt. `WorkerConsole`/`Trace` chỉ ra console. `JudgeOneAsync` ghi `ex` đầy đủ (đường dẫn, stack) ở console worker: chấp nhận được theo yêu cầu. Không có đường ghi exception vào `Submission` hay trang web. Ghi chú L-3. |
| Dừng êm | Đạt. Ctrl+C lần 1 hủy token, không claim thêm, hủy job và chờ tối đa 30 s, rồi requeue các job còn Running thuộc `_inFlight`. Ctrl+C lần 2 để tiến trình bị kill: `KILL_ON_JOB_CLOSE` (JobObject) giết process con của user, submission Running được khôi phục ở lần khởi động sau. Save của claim/requeue dùng `CancellationToken.None`: không có trạng thái "đã commit nhưng worker không biết". |

## Đối chiếu t26-judge-service-audit.md

| Mục T26 | Trạng thái ở T29 |
|---|---|
| M-1 Problem null, submission kẹt Running, lặp mỗi lần restart | Đã xử lý. `JudgeService.JudgeAsync` (dòng 79-83) nay tạo outcome IE khi `problem == null` rồi `Complete` + Save. Lỗi DB tạm thời trước `RunTemplateAsync` giờ đi qua `JudgeOneAsync` rồi `MarkInternalErrorAsync`. |
| Khuyến nghị 1: worker phải bắt `DbUpdateConcurrencyException`, chỉ gọi với job đã claim | Đã xử lý. Claim/requeue bắt trong `TrySaveAsync`. Lỗi concurrency lúc `Complete` rơi vào catch chung của `JudgeOneAsync`, rồi fallback chỉ đổi khi vẫn Running (xem K-2 cho trường hợp nhiều worker). |
| Đề xuất attempts counter | Không làm theo quyết định của người dùng, xem K-1 và L-2. |
| L-1 Trace ghi `ex.ToString()` | Không đổi, chỉ ở log worker, xem L-3. |

## Phát hiện

### L-1 [Low] Banner DEMO MODE chỉ ở console; cờ cho phép chạy mã người dùng không cô lập nằm trong `App.config` được track
`App.config:25` (`Judge:AllowDemoMode=false`). Kịch bản: lập trình viên đặt `true` để chạy nhanh rồi commit, hoặc quên khi demo cho nhiều người. Mọi submission chạy với quyền tài khoản worker, kèm chỉ giới hạn Job Object, nên mã người dùng có thể đọc `BRIK.JudgeWorker\ConnectionStrings.config` và `AppSettings.secrets.config` rồi dùng chuỗi kết nối DB. Giảm nhẹ: mặc định `false`, parse chặt, banner và Trace. Đề xuất: ghi rõ trong báo cáo, và đặt override qua `AppSettings.secrets.config` (đã gitignore) thay vì file được track. Có thể tách khóa này khỏi App.config.

### L-2 [Low] Job gây crash/restart lặp (không có attempts counter, theo quyết định của người dùng)
Kịch bản: một job làm chính process worker chết (OOM/StackOverflow/ExecutionEngineException ở phía worker hoặc driver chấm), rồi restart tự động hoặc thủ công: `RequeueRunningAsync` đưa nó về Pending, nó được claim lại và crash lại. Chu kỳ lặp vô hạn, chặn hàng đợi phía sau nó và còn requeue cả các job vô tội đang chạy cùng lúc.
Khả năng xảy ra thấp: mã người dùng chạy ở process con trong Job Object; output bị cap 1 MiB; mọi `Exception` được bắt per-job. Chỉ ngoại lệ không bắt được (StackOverflow, OOM nặng, kill ngoài) mới gây ra.
Đề xuất: ghi vào phần "Hạn chế" của báo cáo: "không có giới hạn số lần thử lại; xử lý thủ công bằng cách đặt Failed/IE cho submission kẹt". Không đổi code.

### L-3 [Low] Log worker ghi exception đầy đủ
`JudgeWorkerHost:189` (`"... failed: " + ex`), `Program:100`, các dòng "Polling failed ...". Chấp nhận ở log worker. Lưu ý: SQL Server 2019+ có thể kèm "Truncated value" của chuỗi bị cắt trong `SqlException`; nếu có thì mẩu mã nguồn bài nộp có thể vào console. Cột `SourceCode`/`CompileOutput` đã được giới hạn 65 536 và 4000, nên khả năng thấp. Cần giữ log console không bị đẩy ra ngoài (không redirect lên web hay đường dẫn chia sẻ). `WorkerConsole` đã có ghi chú "Never log source code or test data" và code tuân thủ (chỉ log id).

### L-4 [Low] Tên Mutex `Global\` dễ bị chiếm trước bởi tiến trình khác
Một tiến trình cục bộ tạo mutex `Global\BRIK.JudgeWorker` trước khi worker thật khởi động sẽ làm worker thoát mã 2 (từ chối dịch vụ cục bộ). Cần quyền chạy mã cục bộ; mã người dùng bị Job Object và `brik-runner` không đạt được điều này lúc worker đang chạy. Chấp nhận cho demo. Cột này cũng nêu việc không có Mutex DACL tường minh.

### L-5 [Low] Lỗi DB tạm thời lúc lưu kết quả có thể biến bài đúng thành IE vĩnh viễn
`JudgeOneAsync` coi mọi exception (kể cả timeout/deadlock khi `SaveChanges` kết quả) là lỗi job và gọi `MarkInternalErrorAsync`. Nếu lần lưu IE thành công trong khi lần lưu kết quả vừa thất bại (lỗi tạm thời chỉ trúng lần đầu), người dùng nhận IE dù bài đúng và không có lần chấm lại. Đây là vấn đề độ chính xác, không phải khai thác bảo mật; NF-14 chấp nhận. Đề xuất: ghi nhận trong báo cáo, hoặc retry lưu một lần trước khi IE (hỏi người dùng nếu muốn đổi thiết kế).

## Khuyến nghị / hạn chế ghi vào báo cáo

- **K-1** `AddJudging` là `public static` trong Infrastructure, và web tham chiếu Infrastructure. Hiện web không gọi, nhưng chỉ được bảo vệ bằng quy ước. Đề xuất: thêm kiểm tra vào `check-architecture.ps1` (hoặc test) cấm `AddJudging`, `AddJudgeService`, `ICodeRunner` và `IJudgeQueue` trong `App_Start`, `*.aspx.cs` và `Global.asax`.
- **K-2** "Một worker cho mỗi DB". Mutex chỉ có hiệu lực trên một máy. Nếu hai máy dùng chung DB: máy B khởi động sẽ requeue job X đang do máy A chấm; B claim lại X; `Complete` của A vướng RowVersion, rồi fallback của A thấy X đang Running (do B) và đánh dấu IE; kết quả B cũng bị concurrency, nên X thành IE. Không có chấm trùng, nhưng mất kết quả. Ghi vào phần hạn chế: chạy đúng một worker.
- **K-3** Hàng đợi Pending không giới hạn kích thước, FIFO theo Id. Phụ thuộc rate limit BR-07 ở web; một người dùng có thể làm đầy hàng đợi trong giới hạn rate. Có thể bổ sung giới hạn số Pending theo người dùng nếu cần (hỏi người dùng).
- **K-4** Kết nối DB của worker dùng chuỗi kết nối đầy đủ quyền. Nếu có thể, tạo login SQL riêng cho worker chỉ đủ quyền trên bảng Submissions/Problems/TestCases/Users (điểm cộng cho báo cáo, không bắt buộc).

## Kết quả công cụ

Smoke test (không kèm tài khoản), nguyên văn dòng tổng kết:
`2 check(s) failed. Do NOT expose the judge to other people until fixed (see setup-local-judge.ps1).`
- PASS: g++, csc, 5 firewall rule nhóm 'BRIK Judge', baseline, TLE kill, memory limit, không spawn process con, crash không treo, không outbound network.
- FAIL (dự kiến vì không có `-RunnerUser`): "Cannot read project files" (`READ 6726`), "Cannot write outside workspace" (`WROTE`).

Security-scan, nguyên văn dòng tổng kết: `Summary: High=10, Medium=10, Low=1`.
- High (10): đều là false positive của quy tắc "Hard-coded password" (tên biến `Password`, `SecureString`, tham số `password` trong `AccountInputPatterns`, `ChangePasswordRequest`, `ProcessRunner:200`, `RunnerCredentials`, `AccountServiceTests`); không có secret literal.
- Medium (10): 8 mục SQL trong `BRIK.Tests` (tham số hóa, test) và `Common\ErrorPages.cs:145` (`Response.Write`), `Problems\Default.aspx.cs:103` (`TextBox.Text` được mã hóa khi render): ngoài phạm vi T29, không xác minh sâu. Low: `Problems\Default.aspx:154` (Literal PassThrough), ngoài phạm vi T29.
- Package: quét NuGet bị bỏ qua vì dự án web dùng `packages.config`.
- Không có phát hiện nào của scan nằm trong các file T29.

## Chưa kiểm tra được / cần người dùng tự chạy

1. Smoke test đầy đủ dưới `brik-runner` (PowerShell thường, người dùng tự nhập mật khẩu):
   `powershell -ExecutionPolicy Bypass -File .claude/skills/code-execution-sandbox/scripts/local-sandbox-smoke-test.ps1 -RunnerUser brik-runner -RunnerPassword '<mật khẩu>'`
   Mong đợi hai mục READ/WRITE chuyển sang PASS (ACL Deny, firewall).
2. Chạy thật worker với `AppSettings.secrets.config` có credential, kiểm: không có dòng DEMO MODE, compile chạy dưới `brik-runner`, và Ctrl+C requeue đúng. Cũng thử xóa credential: worker phải thoát mã 1 với thông báo thiếu credential.
3. Chưa chạy thật: vòng poll với LocalDB/SQL Server, hai instance cùng lúc (Mutex), mô phỏng DB rớt giữa chừng. Tôi chỉ đọc code, không chạy worker.
4. Chưa đọc toàn bộ test T29 (nếu có). Không xác minh số test pass/fail.
