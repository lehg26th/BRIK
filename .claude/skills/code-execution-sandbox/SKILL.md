---
name: code-execution-sandbox
description: Thiết kế, hiện thực và review phần chấm bài của BRIK chạy CỤC BỘ trên Windows (không Docker) — BRIK.JudgeWorker (console app .NET Framework 4.7.2 poll DB), LocalProcessCodeRunner với Windows Job Object (giới hạn RAM/CPU/số process), tài khoản runner quyền thấp + ACL Deny, Windows Firewall, slot làm việc cố định, toolchain Python/MinGW/Roslyn, sinh driver cho hàm mẫu, so sánh output, phân loại verdict, khôi phục job kẹt; có script setup máy và smoke test. Dùng khi người dùng nói "judge", "chấm bài", "chạy code người dùng", "sandbox", "code runner", "Job Object", "verdict", "TLE/WA/RE/MLE", "JudgeWorker", "brik-runner".
---

# Judge chạy cục bộ (không Docker)

Chạy code tùy ý của người dùng nghĩa là cho người lạ quyền thực thi trên máy. Vì vậy **không bao giờ** chạy code được nộp lên:
- trong IIS/w3wp,
- trong chính process `BRIK.JudgeWorker`,
- bằng `CSharpCodeProvider`/CodeDom/`Assembly.Load`.

Code người dùng **chỉ** chạy thành process con, bị bọc bởi Job Object, dưới tài khoản `brik-runner`, trong một thư mục slot.

Tài nguyên:
- `references/judge-implementation.md` – code C# 7.3 đầy đủ: abstractions, `OutputNormalizer`, `JudgeService`, `JobObject` (P/Invoke), `ProcessRunner` (escape tham số, đọc output có giới hạn, chạy dưới tài khoản runner), toolchain profiles, `SlotPool`, `LocalProcessCodeRunner`, `JudgeWorker`, DI, unit test.
- `scripts/setup-local-judge.ps1` – **chạy một lần, quyền Administrator**: tạo `C:\brik-judge\` (khóa ACL), tài khoản `brik-runner`, ACL Deny trên thư mục project, firewall rule chặn mạng.
- `scripts/local-sandbox-smoke-test.ps1` – chạy các đoạn Python "độc hại" với đúng giới hạn của runner và kiểm tra: TLE, RAM, không tạo được process con, crash không treo, không có mạng, không đọc/ghi được file project.

## Kiến trúc

```
[Problems/Detail.aspx] Nộp bài / Chạy thử
   │ SubmissionService.SubmitAsync: validate → Submission(Pending, Kind=Submit|Run) → SaveChanges
   ▼
[SQL Server] bảng Submissions (chính là hàng đợi; trạng thái bền vững)
   ▲
[BRIK.JudgeWorker] (console app, chạy dưới user của bạn)
   │ khởi động: mọi Submission Running → Requeue()
   │ vòng lặp: ClaimPendingAsync(n) — StartJudging() + RowVersion
   │ mỗi job: DI scope mới + 1 slot (C:\brik-judge\slots\N), số job song song = số slot
   ▼
JudgeService.JudgeAsync (Application, thuần, test được)
   │ ICodeTemplateGenerator: code người dùng + driver (đọc stdin → gọi hàm → in kết quả)
   │ LocalProcessCodeRunner.StartAsync → LocalSandboxSession (dọn slot, ghi main.*)
   │   ├─ CompileAsync: g++ / csc dưới brik-runner, Job: 1GB, 8 process, 20s
   │   └─ RunAsync(input) × test: main.exe / python.exe dưới brik-runner,
   │        Job: RAM bài, 1 process, CPU backstop; wall-clock timeout → TerminateJobObject
   │ so sánh output → verdict (dừng ở test sai đầu tiên)
   ▼
Submission.Complete(...) → SaveChanges → SubmissionJudgedEvent (chỉ Kind=Submit)
```
Vị trí code: interface, `JudgeService`, `OutputNormalizer` ở **Application**. `JobObject`, `ProcessRunner`, profiles, `SlotPool`, `LocalProcessCodeRunner` ở **Infrastructure**. Vòng lặp poll ở **BRIK.JudgeWorker**.

## Các lớp bảo vệ (defense in depth)

| Lớp | Chặn được | Cài ở đâu |
|---|---|---|
| Worker tách khỏi IIS | Code người dùng không chạy trong web, app pool không cần quyền đặc biệt | Kiến trúc |
| Job Object `PROCESS_MEMORY` | Ăn hết RAM máy | `JobObject` |
| Job Object `ACTIVE_PROCESS = 1` (lúc chạy) | Fork bomb, gọi `cmd.exe`/`powershell` | `JobObject` |
| Wall-clock timeout + `TerminateJobObject`; `PROCESS_TIME` làm chốt chặn CPU | Vòng lặp vô hạn, treo chờ stdin | `ProcessRunner` |
| `DIE_ON_UNHANDLED_EXCEPTION` | Hộp thoại "app has stopped working" làm treo worker | `JobObject` |
| `KILL_ON_JOB_CLOSE` | Process mồ côi khi worker crash | `JobObject` |
| Tài khoản `brik-runner` (không admin) + ACL Deny trên project | Đọc `Web.config`/`ConnectionStrings.config`/code nguồn; ghi đè file | `setup-local-judge.ps1` |
| ACL `C:\brik-judge` khóa kế thừa | Code người dùng sửa `python.exe`/`g++` để lần sau chạy mã độc | `setup-local-judge.ps1` |
| Firewall chặn `python.exe` và `slots\N\main.exe` | Gửi dữ liệu ra ngoài, tấn công mạng nội bộ | `setup-local-judge.ps1` |
| LocalDB là instance riêng của từng user | `brik-runner` không kết nối được DB của bạn | Có sẵn |
| Giới hạn output 1MB, cắt CE ≤ 4KB | Làm worker hết RAM, lộ đường dẫn | `ProcessRunner`, session |

## Hạn chế (BẮT BUỘC ghi trong báo cáo và README)

- **Không có cô lập ở mức kernel như container/VM.** `brik-runner` vẫn đọc được những gì nhóm Users đọc được (`C:\Windows`, `C:\Program Files`, `C:\Users\Public`), vẫn liệt kê được process, vẫn ghi được vào thư mục tạm của mình. Chỉ dùng để **demo trên máy cá nhân**, không mở cho người lạ trên internet.
- Process được gán vào job **ngay sau** `Process.Start`, nên có một khoảng hở cỡ micro giây trước khi giới hạn có hiệu lực. Muốn kín hoàn toàn phải `CreateProcess` với `CREATE_SUSPENDED`, đánh đổi bằng việc tự quản lý pipe; đồ án chấp nhận khoảng hở này. Thực tế, interpreter/runtime còn phải khởi động lâu hơn khoảng hở đó rất nhiều trước khi chạy tới code người dùng.
- MLE được suy ra bằng heuristic: exit ≠ 0 và đỉnh RAM ≥ 90% giới hạn.
- Thời gian đo bằng wall-clock, gồm cả thời gian khởi động interpreter.
- Không có quota đĩa trong slot. Có thể bật NTFS quota cho `brik-runner` (`fsutil quota`) nếu cần.
- Nếu chưa chạy setup (không có `Judge:RunnerUser`), worker chạy ở **DEMO MODE**: chỉ còn giới hạn của Job Object, code chạy dưới user của bạn. Khi khởi động, worker phải in cảnh báo này.

## Cài đặt toolchain (một lần)

Hướng dẫn từng bước cho người dùng (link tải, kiểm tra chữ ký, xử lý sự cố, gỡ bỏ): `docs/setup/local-judge-setup.md`.

1. Chạy `setup-local-judge.ps1` trong **Windows PowerShell 5.1 Administrator**, đứng ở thư mục gốc repo:
   ```powershell
   Set-ExecutionPolicy -Scope Process Bypass -Force
   $pw = Read-Host -AsSecureString "Password for brik-runner"
   & .\.claude\skills\code-execution-sandbox\scripts\setup-local-judge.ps1 -ProjectRoot (Get-Location).Path -RunnerPassword $pw
   ```
   - Phải gọi bằng `&` trong cùng phiên. Gọi `powershell -File ... -RunnerPassword $pw` sẽ lỗi, vì SecureString bị đổi thành chuỗi khi truyền sang process mới.
   - Luôn truyền `-ProjectRoot`. Cửa sổ Admin mở ở `C:\Windows\System32`; script từ chối chạy nếu `-ProjectRoot` không chứa `BRIK.slnx`.
2. Copy toolchain vào đúng chỗ bằng `Expand-Archive`/`Copy-Item` (không kéo thả hay move, vì file bị move giữ ACL cũ và `brik-runner` không chạy được). Mỗi cái là một bản riêng cho judge, không dùng bản bạn đang lập trình:
   - `C:\brik-judge\python\`: **Python embeddable** 3.13 x64 (zip từ python.org), giải nén, có `python.exe`. Python 3.12 không còn bản embeddable từ 3.12.11 trở đi. Không dùng `python` của Microsoft Store hay của venv, vì đó là launcher sẽ tạo process con và bị Job chặn.
   - `C:\brik-judge\mingw\`: **MinGW-w64** (ví dụ bản WinLibs UCRT), có `bin\g++.exe`.
   - `C:\brik-judge\roslyn\`: nội dung thư mục `tasks\net472\` của NuGet package `Microsoft.Net.Compilers.Toolset`, có `csc.exe`.
3. Ghi `Judge:RunnerUser` và `Judge:RunnerPassword` vào file bí mật của worker (`BRIK.JudgeWorker/AppSettings.secrets.config`, đã gitignore).
4. Kiểm tra:
   ```powershell
   Set-ExecutionPolicy -Scope Process Bypass -Force
   $pw = Read-Host -AsSecureString "brik-runner password"
   & .\.claude\skills\code-execution-sandbox\scripts\local-sandbox-smoke-test.ps1 -RunnerUser brik-runner -RunnerPassword $pw
   ```
   Tất cả phải PASS. Khi chạy không có `-RunnerUser`, các mục mạng và file sẽ FAIL; đó là bằng chứng DEMO MODE không an toàn.

## Quyết định thiết kế (và lý do, đưa vào báo cáo)

| Quyết định | Lý do |
|---|---|
| Không dùng Docker; dùng Job Object + tài khoản quyền thấp + firewall | Máy Windows của sinh viên không cần cài thêm Docker/WSL, chấm nhanh (không tốn thời gian khởi động container). Đánh đổi là độ cô lập thấp hơn (xem *Hạn chế*) |
| Worker là **process riêng**, không dùng `HostingEnvironment.QueueBackgroundWorkItem` | App pool recycle/idle sẽ giết job. Web không bao giờ đụng tới code người dùng. Worker giữ mật khẩu `brik-runner`, còn web thì không |
| Bảng `Submissions` làm hàng đợi (poll 1s) | Đơn giản, restart không mất job. Đánh đổi: độ trễ ≤ 1s |
| RowVersion khi claim job | Nhiều worker không chấm trùng |
| Slot cố định `slots\N`, file chạy luôn là `main.exe` | Firewall chặn theo đường dẫn chương trình (không hỗ trợ wildcard). Số slot = số job song song |
| Compile cũng chạy dưới `brik-runner` + Job | Code nguồn không tin cậy: `#include "<file bí mật>"` sẽ in nội dung file trong thông báo lỗi compile |
| `ACTIVE_PROCESS = 1` khi chạy, 8 khi compile | Chặn process con; riêng g++ cần gọi `cc1plus`, `as`, `ld` |
| Dừng ở test sai đầu tiên; không trả input/expected của test ẩn | Giảm tải; chống lộ test |
| "Chạy thử" dùng chung pipeline với `Kind = Run` | Không viết luồng thứ hai. Kết quả Run không tính vào thống kê |

## Thuật toán phân loại verdict (theo thứ tự ưu tiên)

```
compile thất bại                               → CompilationError (cắt ≤ 4KB, bỏ đường dẫn slot/judge root)
với mỗi test (theo Order):
    timedOut (wall-clock)                      → TimeLimitExceeded  (dừng)
    exit ≠ 0 && peakMemory ≥ 90% limit         → MemoryLimitExceeded (dừng)
    exit ≠ 0                                   → RuntimeError (dừng)
    outputTruncated                            → WrongAnswer (output quá dài) (dừng)
    Normalize(stdout) != Normalize(expected)   → WrongAnswer (dừng)
    passed++
hết test                                       → Accepted
exception không lường trước                    → InternalError (log, không lộ chi tiết cho user)
```
`Normalize`: đổi `\r\n`/`\r` thành `\n`, bỏ khoảng trắng cuối mỗi dòng, bỏ dòng trống ở cuối, giữ khoảng trắng đầu dòng. Đầu ra Windows dùng `\r\n`, nên bước này là bắt buộc.

## Quy trình khi được yêu cầu hiện thực

1. Chạy `local-sandbox-smoke-test.ps1`. Nếu chưa có toolchain/tài khoản, hướng dẫn người dùng chạy `setup-local-judge.ps1`. **Agent không tự chạy script này**, vì nó cần quyền admin và thay đổi hệ thống.
2. Thêm code theo `references/judge-implementation.md`, gộp với code hiện có theo skill `webforms-feature`. Tạo project `BRIK.JudgeWorker` (SDK-style, `net472`, `OutputType=Exe`, `PlatformTarget=x64` để struct P/Invoke khớp với toolchain x64).
3. Cấu hình `BRIK.JudgeWorker/App.config`:
   ```xml
   <appSettings file="AppSettings.secrets.config">          <!-- Judge:RunnerUser, Judge:RunnerPassword -->
     <add key="Judge:JudgeRoot" value="C:\brik-judge" />
     <add key="Judge:Slots" value="4" />                     <!-- phải khớp -Slots của setup -->
     <add key="Judge:PollIntervalMs" value="1000" />
     <add key="Judge:ExecOverheadMs" value="200" />
     <add key="Judge:CompileTimeoutMs" value="20000" />
     <add key="Judge:MaxOutputBytes" value="1048576" />
   </appSettings>
   ```
4. Test:
   - Unit (không cần toolchain): `OutputNormalizer`, phân loại verdict trong `JudgeService` với `ICodeRunner` giả, `CommandLine.Quote`, `SlotPool`.
   - Integration `[Trait("Category","Judge")]` (cần toolchain): A+B đúng → AC; sai → WA; `while True` → TLE; lỗi cú pháp → CE; cấp phát dần tới giới hạn → MLE, xin một khối 1GB → RE (heuristic, đã kiểm chứng: đỉnh RAM 255/256MB khi cấp phát dần); `subprocess` → RE; C++ và C# mỗi ngôn ngữ ít nhất 1 test AC + 1 test CE.
5. Build, chạy `dotnet test --filter "Category!=Judge&Category!=Database"`, rồi chạy riêng nhóm Judge nếu máy đã setup.

## Checklist review phần judge

- [ ] Web (`BRIK`) không tham chiếu `LocalProcessCodeRunner`/`ProcessRunner`/`JobObject` và không chạy code người dùng.
- [ ] Mọi process của người dùng (compile **và** run) đều được `Assign` vào Job ngay sau `Start`. Gán thất bại thì kill process và báo InternalError.
- [ ] Limit flags gồm đủ `PROCESS_MEMORY`, `ACTIVE_PROCESS`, `PROCESS_TIME`, `DIE_ON_UNHANDLED_EXCEPTION`, `KILL_ON_JOB_CLOSE`.
- [ ] Không có `cmd /c`, không ghép input vào chuỗi lệnh. Mọi tham số đi qua `CommandLine.Escape` và đều do server sinh (slot, đường dẫn cố định).
- [ ] Chạy dưới `brik-runner` khi có cấu hình; DEMO MODE in cảnh báo rõ ràng lúc khởi động.
- [ ] Mật khẩu runner chỉ nằm trong file bí mật đã gitignore, không log, không nằm trong `Web.config`.
- [ ] stdout/stderr đọc **có giới hạn** và song song với việc ghi stdin.
- [ ] Slot được dọn trước và sau mỗi job; slot luôn được trả lại trong `finally`.
- [ ] Worker: mỗi job một DI scope. Exception của một job chuyển thành `InternalError`, worker vẫn tiếp tục; khởi động lại thì `Requeue()` job kẹt.
- [ ] DTO/trang kết quả không chứa input/expected của test ẩn. Thông báo CE đã cắt độ dài, bỏ đường dẫn, mã hóa khi hiển thị.
- [ ] `local-sandbox-smoke-test.ps1 -RunnerUser ...` PASS toàn bộ trước khi demo.
