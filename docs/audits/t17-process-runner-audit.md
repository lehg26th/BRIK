# Audit bảo mật T17 — Job Object + ProcessRunner

Phạm vi: `BRIK.Infrastructure/Judging/Sandbox/` (NativeMethods, JobLimits, JobObject, CommandLine, ProcessResult, RunnerCredentials, ProcessRunner). Ngày: 2026-12-03. Chỉ đọc code, không sửa.
Đối chiếu: `.claude/skills/code-execution-sandbox/SKILL.md`, `references/judge-implementation.md` mục 4-5.

## 1. Tóm tắt

| Mức | Số |
|---|---|
| Critical | 0 |
| High | 0 |
| Medium | 4 |
| Low | 5 |
| Info | 6 |

Nền tảng T17 chắc: đủ 5 LimitFlags, struct P/Invoke đúng layout, SafeHandle, fail-closed khi Assign lỗi, không `cmd /c`, quoting đúng CommandLineToArgvW, đọc output có giới hạn. Điểm yếu chính là (M1) môi trường kế thừa, (M2) DEMO MODE fail-open khi cấu hình sai, (M3) thiếu UI restrictions, (M4) đọc output không có timeout (treo worker).

## 2. Bề mặt tấn công (T17)

| Thành phần | Dữ liệu không tin cậy | Ghi chú |
|---|---|---|
| `ProcessRunner.RunAsync` | `args`, `stdin`, stdout/stderr của process con, hành vi của code người dùng | `exe`/`workDir` do T20+ cấp |
| `CommandLine.Quote` | từng phần tử `args` | an toàn nếu `args` do hệ thống sinh |
| `RunnerCredentials.FromAppSettings` | file secrets | nguồn tin cậy, nhưng cấu hình sai thì fail-open |
| `JobObject` | process con | giới hạn tài nguyên |

Không có trang `.aspx`/`.ashx`/postback trong phạm vi T17 (`BRIK.csproj` không tham chiếu `Judging`, web không tham chiếu runner: đạt).

## 3. Phát hiện

### M1 [Medium] Process con kế thừa toàn bộ biến môi trường của worker — `ProcessRunner.cs:176-193`
`new ProcessStartInfo` tự copy environment của worker; code chỉ thêm `PYTHONIOENCODING/TEMP/TMP`. Với `CreateProcessWithLogonW`, .NET truyền nguyên block này cho process chạy dưới `brik-runner`.
Kịch bản: máy dev đặt `ConnectionStrings__...`, token (GitHub/API key), `Judge__RunnerPassword` qua biến môi trường hoặc VS launch profile. Thí sinh nộp `import os; print(os.environ)` (stdout trả về trang kết quả) và đọc được secret, vượt qua cả ACL Deny (vì secret nằm trong RAM của process, không nằm trên file). Cũng lộ `USERNAME/USERPROFILE/COMPUTERNAME` của worker.
Khuyến nghị: `psi.EnvironmentVariables.Clear()` rồi chỉ đặt whitelist: `SystemRoot`, `windir`, `PATH` (chỉ thư mục toolchain + `System32`), `TEMP`, `TMP`, `PYTHONIOENCODING`, `PYTHONNOUSERSITE=1`. Thêm unit test chạy `python -c "import os;print(os.environ)"` và khẳng định không có biến lạ.

### M2 [Medium] DEMO MODE là fail-open khi cấu hình thiếu/sai, và không có cảnh báo trong T17 — `RunnerCredentials.cs:48-53`, `ProcessRunner.cs:38-42`
Chỉ cần `Judge:RunnerPassword` rỗng/gõ sai tên key, `FromAppSettings` trả `null` và code người dùng chạy bằng tài khoản dev (đọc được toàn bộ source, `Web.config`, secrets, ghi file tùy ý; smoke test không tài khoản đã chứng minh READ/WROTE). `IsDemoMode` có sẵn nhưng T17 không ghi log/banner.
Kịch bản: người demo đổi mật khẩu runner rồi xóa nhầm dòng cấu hình; worker chạy im lặng như bình thường; thí sinh `open('Web.config').read()` đọc được mọi thứ.
Khuyến nghị: (a) nếu chỉ có một trong hai key thì ném `InvalidOperationException` thay vì trả `null`; (b) chỉ cho DEMO MODE khi có cờ tường minh (ví dụ `Judge:AllowDemoMode=true`), mặc định từ chối chạy; (c) worker T20 in banner đỏ lúc khởi động và mỗi N submission, đồng thời ghi `IsDemoMode` vào log/kết quả chấm. Phần (c) thuộc T20, ghi nhận là khuyến nghị.

### M3 [Medium] Thiếu `JOBOBJECT_BASIC_UI_RESTRICTIONS` — `JobObject.cs:45-57`
Job chỉ đặt Extended Limit. Process con có thể dùng USER objects/clipboard/desktop/`SystemParametersInfo`/`ExitWindowsEx` (hạn chế sau do quyền thấp).
Kịch bản: code C++/Python dùng ctypes gọi `OpenClipboard`/`GetClipboardData` khi worker và browser cùng interactive window station, đọc clipboard (mật khẩu runner vừa copy khi demo) của người dùng đang ngồi máy. Không thể xác nhận trong phiên không tài khoản, cần người dùng chạy thử với `-RunnerUser`.
Khuyến nghị: thêm `SetInformationJobObject(JobObjectBasicUIRestrictions=4)` với `HANDLES | READCLIPBOARD | WRITECLIPBOARD | SYSTEMPARAMETERS | DISPLAYSETTINGS | GLOBALATOMS | DESKTOP | EXITWINDOWS`. Cân nhắc `lpDesktop` riêng (xem L5).

### M4 [Medium] `await stdoutTask/stderrTask` không có timeout, có thể treo worker — `ProcessRunner.cs:153-154`
Pipe chỉ đóng khi mọi bản giữ write-handle thoát. `Terminate()` giết mọi thứ trong Job, nhưng process nằm ngoài Job (xem L1: con sinh ra trong cửa sổ trước `Assign`, hoặc `Terminate()` trả false rồi chỉ `Process.Kill` cha) vẫn giữ pipe, `ReadAsync` không bao giờ trả về, slot treo vĩnh viễn (DoS worker).
Kịch bản: code người dùng spawn con trong khoảng micro-giây trước `Assign`, con giữ stdout; sau TLE cha bị kill nhưng con sống, worker chờ mãi.
Khuyến nghị: sau `WaitForExitAsync`, chờ `Task.WhenAny(stdoutTask, Task.Delay(grace))`; hết hạn thì dùng kết quả thu được (đọc vào buffer dùng chung thay vì trả giá trị khi task xong), đóng stream để hủy read. Cũng bọc `ExitGraceMs` và ném lỗi rõ ràng.

### L1 [Low] Cửa sổ giữa `Process.Start` và `Assign` — `ProcessRunner.cs:90-102`
Process chạy không bị giới hạn trong khoảng ngắn (SKILL.md đã ghi nhận). Con sinh trong cửa sổ đó nằm ngoài Job. Dùng `CREATE_SUSPENDED` không khả thi với `Process.Start` + `CreateProcessWithLogonW`. Nhẹ hóa: interpreter (python/exe đã biên dịch) cần hàng chục ms khởi tạo, nên khai thác thực tế khó. Giữ nguyên, ghi vào phần hạn chế của báo cáo. Giảm thiểu: M4 + ACL/firewall của `brik-runner`.

### L2 [Low] Assign lỗi: `KillQuietly` nuốt lỗi, không xác nhận process đã chết — `ProcessRunner.cs:98-101, 274-289`
Fail-closed về luồng (ném lỗi, không chạy tiếp, `using` giải phóng) nhưng nếu `Process.Kill` thất bại (Win32Exception bị nuốt) thì process không giới hạn vẫn sống, không ai biết.
Kịch bản: Assign lỗi `ACCESS_DENIED` (ví dụ máy không hỗ trợ job lồng nhau hoặc quyền handle thiếu), `Kill` cũng lỗi, vòng lặp worker retry mỗi lần sinh thêm process mồ côi chạy dưới `brik-runner`.
Khuyến nghị: sau `Kill` gọi `process.WaitForExit(ExitGraceMs)`; nếu vẫn chưa thoát thì ném ngoại lệ có thông điệp "unconstrained process may be alive" và log mức Error.

### L3 [Low] `CommandLine.Quote` không chặn ký tự NUL — `CommandLine.cs:27-66`
Thuật toán quote đúng chuẩn CommandLineToArgvW (đã suy luận: `a"b` thành `"a\"b"`; `a\"` thành `"a\\\""`; kết thúc bằng `\` được nhân đôi; rỗng thành `""`; không ký tự đặc biệt thì giữ nguyên là an toàn vì `\` không đứng trước `"`). Tuy nhiên chuỗi chứa `\0` làm cắt command line ở CreateProcess, các đối số sau bị mất (ví dụ mất cờ `-I` của Python).
Khuyến nghị: `if (arg.IndexOf('\0') >= 0) throw new ArgumentException`. Thêm test: `Quote("a\0b")` ném lỗi.

### L4 [Low] `exe` không bắt buộc đường dẫn tuyệt đối, `workDir` không kiểm tra — `ProcessRunner.cs:54-62`
Tên trần như `python.exe` bị tìm theo quy tắc PATH/thư mục hiện tại của worker (planted binary). Khuyến nghị: `Path.IsPathRooted(exe)` và `File.Exists`, `Directory.Exists(workDir)`; (kiểm tra `workDir` nằm trong `C:\brik-judge\slots` là việc T20).

### L5 [Low] Chưa xác minh được hai điểm phụ thuộc `CreateProcessWithLogonW` — `ProcessRunner.cs:195-202`
(a) `psi.Domain` để trống: tài liệu Win32 yêu cầu UPN hoặc domain; tài khoản cục bộ thường cần `Domain = "."` hoặc tên máy. Nếu sai sẽ lỗi 1326 (fail-closed, không nguy hiểm) nhưng chặn demo. (b) `LoadUserProfile=false`, desktop/window station mặc định của dịch vụ secondary logon, có thể gây lỗi khởi tạo `0xC0000142` hoặc cấp quyền desktop cho `brik-runner` (liên quan M3).
Khuyến nghị: người dùng chạy smoke test `-RunnerUser`; nếu 1326 thì đặt `psi.Domain = "."` khi `UserName` không chứa `\` hoặc `@`.

### I1-I6 [Info]
- I1 Job lồng nhau: process do dịch vụ seclogon tạo nên không thuộc job của worker, `Assign` thường thành công; trên Windows 8+ job lồng cho phép kể cả khi worker chạy trong job khác (VS, Task Scheduler). Trên Windows 7 sẽ ACCESS_DENIED và code fail-closed đúng (L2).
- I2 LimitFlags đủ 5 cờ (`JobObject.cs:15-20`); không đặt `BREAKAWAY_OK`/`SILENT_BREAKAWAY_OK` nên process con không thoát Job: đạt. `KILL_ON_JOB_CLOSE` + SafeHandle (`NativeMethods.cs:90-101`) đảm bảo worker chết thì cây process cũng chết: đạt.
- I3 Struct layout: BASIC 64B/48B, IO_COUNTERS 48B, EXTENDED 144B/112B (x64/x86) khớp WinAPI nhờ `UIntPtr` và sequential tự căn lề; `SizeOf` được dùng thay hằng số. `SetLastError` + `Win32Exception` đã lấy mã lỗi trước khi Dispose: đạt. `(ulong)memoryBytes` ném OverflowException trên x86 nếu >4GB (worker là x64).
- I4 `UseShellExecute=false`, `ErrorDialog=false`, `CreateNoWindow=true`, `LoadUserProfile=false`, không `cmd /c`: đạt. Output: stdout cắt theo `maxOutputBytes`, stderr 64KB, phần dư đọc và bỏ nên không deadlock, stdin ghi đồng thời: đạt. Hạn chế: tiến trình spam output không bị dừng sớm (chỉ tới timeout) và `ProcessResult` không có cờ `StderrTruncated`. Tham số `maxOutputBytes` không có trần, trần do T20.
- I5 `RunnerCredentials`: password không vào `ToString` (`:66-69`), thông điệp ngoại lệ (`:20,25`), `SecureString` đã `MakeReadOnly`. Hạn chế: mật khẩu từng là `string` thường trong RAM của worker; `SecureString` không bị `Dispose`. Chấp nhận được cho demo. Secrets file đã gitignore (`.gitignore:488-490`); không có secret thật trong code. Test dùng mật khẩu giả `S3cret!Pw` (`BRIK.Tests/.../SandboxUnitTests.cs:185`), không phải secret.
- I6 Chưa nằm ngoài phạm vi T17 (ghi nhận để chuyển sang task sau): `@file` response file của csc/g++ và wildcard globbing của MinGW là đường injection nếu tên tệp lấy từ người dùng (T20: chỉ truyền đường dẫn tuyệt đối do hệ thống sinh); `ActiveProcesses` cho biên dịch (T20); phân biệt MLE/CPU-limit bằng exit code (JudgeService).

## 4. Kết quả smoke test (không tài khoản, Windows PowerShell 5.1)

Lệnh: `local-sandbox-smoke-test.ps1` (đã đọc trước khi chạy; script chỉ chạy Python trong Job Object và dọn thư mục tạm).

| Mục | Kết quả |
|---|---|
| Toolchain g++ (MinGW) | PASS |
| Toolchain csc (Roslyn) | PASS |
| Firewall outbound block (5 rule) | PASS |
| Baseline chạy bình thường | PASS |
| Vòng lặp vô hạn bị giết (TLE) | PASS (2023 ms) |
| Giới hạn bộ nhớ | PASS |
| Không sinh process con | PASS |
| Crash không treo / không WER dialog | PASS |
| Không có mạng đi ra | PASS (chạy dưới user hiện tại, rule firewall khớp python.exe) |
| Không đọc được file project | FAIL (dự kiến: `READ 5912`, vì không có tài khoản runner) |
| Không ghi được ngoài workspace | FAIL (dự kiến: `WROTE`) |

2 FAIL là dự kiến ở chế độ không tài khoản và nó đồng thời minh họa rủi ro DEMO MODE (M2). Lưu ý: script smoke test dùng helper C# riêng, không phải `ProcessRunner`, nên nó xác nhận giới hạn Job Object chứ không chứng minh chính `JobObject.cs`/`ProcessRunner.cs`. Việc đó do test của `test-writer` (`BRIK.Tests/Infrastructure/Judging/Sandbox`) đảm nhận.

`security-scan.ps1 -SkipPackages`: 4 "High" (Hard-coded password) trong `RunnerCredentials.cs`/`ProcessRunner.cs` là false positive (khớp từ `password`, không có giá trị); 9 Medium còn lại là Raw SQL trong `BRIK.Tests` và `Common/ErrorPages.cs:106` ngoài phạm vi T17.

## 5. Việc người dùng cần tự chạy
1. Smoke test đầy đủ với tài khoản (cần mật khẩu, tự nhập), trong cùng phiên PowerShell:
   `$pw = Read-Host -AsSecureString "brik-runner password"`
   `& .\.claude\skills\code-execution-sandbox\scripts\local-sandbox-smoke-test.ps1 -RunnerUser brik-runner -RunnerPassword $pw`
   Kỳ vọng: 2 mục đọc/ghi file chuyển sang PASS; dán kết quả lại để đánh giá L5, M3.
2. Sau khi T20 có LocalProcessCodeRunner: chạy một bài `print(os.environ)` dưới `brik-runner` để xác nhận M1 đã được xử lý.
3. Không chạy `setup-local-judge.ps1` lại nếu máy đã có `C:\brik-judge` (đã PASS toolchain/firewall).

## 6. Checklist judge, mục thuộc T17

| Mục | Đánh giá |
|---|---|
| Job Object đủ 5 cờ, ActiveProcess=1 cho code người dùng | Đạt (tham số do T20 chọn) |
| Assign ngay sau Start, lỗi thì kill và dừng | Đạt, có L1, L2 |
| Terminate cả cây khi timeout/cancel, cleanup khi worker chết | Đạt |
| Không `cmd /c`, quoting đúng | Đạt (L3) |
| Output/stderr có trần, không deadlock | Đạt (M4 treo khi pipe bị giữ) |
| Mật khẩu runner không log/commit/ToString | Đạt |
| DEMO MODE báo rõ | Chưa (M2, cảnh báo khởi động thuộc T20) |
| Environment sạch | Chưa (M1) |
| Compile chạy dưới `brik-runner` / SlotPool / profiles / JudgeService / worker loop / trang kết quả | Ngoài phạm vi T17 (T20+) |
