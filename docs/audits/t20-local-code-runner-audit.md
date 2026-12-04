# Audit bảo mật T20 — LocalProcessCodeRunner

Nhánh `feature/t20-local-code-runner` (chưa commit). Ngày: 2026-12-04. Chỉ đọc code, không sửa.
Phạm vi: `BRIK.Application/Judging/*`, `BRIK.Infrastructure/Judging/{SlotPool,JudgeOptions,SlotDirectory,LocalProcessCodeRunner,LocalSandboxSession,JudgingServiceCollectionExtensions}.cs`, `Profiles/*`, `BRIK.JudgeWorker/{App.config,AppSettings.secrets.example.config,BRIK.JudgeWorker.csproj}`. Sandbox T17 chỉ xét cách T20 dùng.

## Tổng hợp

| Mức | Số |
|---|---|
| Critical | 0 |
| High | 1 |
| Medium | 2 |
| Low | 4 |

## Bề mặt tấn công

| Điểm vào | Dữ liệu không tin cậy | Kiểm soát |
|---|---|---|
| `ICodeRunner.StartAsync(language, sourceCode, ...)` | mã nguồn người dùng | ghi vào `slots\N\main.py|main.cs` bằng tên cố định; tên file không lấy từ input |
| csc (compile C#) | mã nguồn | chạy qua `ProcessRunner` (brik-runner, Job 1GB / 8 process / CompileTimeout), đối số do hệ thống sinh |
| python / main.exe (run) | mã nguồn, stdin | Job 1 process, RAM theo bài, CPU backstop, wall-clock, giới hạn output |
| `SlotDirectory.Clean` | file/thư mục do code người dùng tạo trong slot | xem H/M bên dưới |
| `AppSettings.secrets.config` | mật khẩu `brik-runner` | gitignore (dòng 490), example để trống |
| Web `BRIK` | không có | không gọi `AddJudging`/runner (grep sạch); chỉ có ProjectReference tới Infrastructure |

Không có postback/`?id=` mới trong T20 (không có trang web).

## Phát hiện

### [High] H1 — Demo mode im lặng khi thiếu credentials (M2 của audit T17 chưa xử lý)
- `JudgingServiceCollectionExtensions.cs:133-147,157` (`RunnerCredentials.FromAppSettings` trả null thì `new ProcessRunner(null)`); `App.config:12-13`; `BRIK.JudgeWorker.csproj:25-27`.
- Kịch bản: clone mới hoặc deploy quên tạo `AppSettings.secrets.config` (file là `None Update` + `appSettings file=` chấp nhận thiếu file nên không có lỗi nào). Worker chạy bình thường, code người dùng chạy dưới tài khoản của chính worker. Smoke test xác nhận: `READ 5912` (đọc được file dự án) và `WROTE` (ghi ra ngoài workspace). Người nộp bài Python `open(r"D:\...\BRIK.JudgeWorker\ConnectionStrings.config").read()` rồi in ra stdout hoặc dùng làm kênh output, lấy connection string, hoặc ghi đè file dự án.
- Hiện trạng: `Program.cs` của JudgeWorker chưa gọi `AddJudging` (grep không thấy) nên chưa khai thác được. Mức High là cho thời điểm nối vào Program.cs. `IsDemoMode` có sẵn nhưng chưa ai dùng và chưa có cờ tường minh.
- Đề xuất: mặc định fail-closed. Thiếu credentials thì `AddJudging` ném lỗi cấu hình, trừ khi `Judge:AllowDemoMode=true` (cờ tường minh trong App.config, không nằm trong secrets). Khi bật demo, log WARN lớn lúc khởi động. Tùy chọn: demo mode chỉ chạy khi chạy dưới Debugger/`DEBUG`.

### [Medium] M1 — Slot bị "đầu độc" vĩnh viễn (DoS) bởi file code người dùng tạo mà worker không xóa được
- `SlotDirectory.cs:21-45`, `LocalProcessCodeRunner.cs:67,82-101`, `LocalSandboxSession.cs:129-143`.
- `Clean` đã xử lý đúng junction/symlink (xem mục "Đã kiểm, ổn") nhưng chỉ thử 3 lần rồi ném `IOException`/`UnauthorizedAccessException`. Runner có Modify trên slot nên có thể tạo thứ mà API .NET Framework không xóa được: cây thư mục sâu vượt MAX_PATH (`PathTooLongException`, kế thừa IOException), tên dành riêng (`\\?\C:\...\nul`, tên có dấu chấm/space cuối) hoặc DACL Deny trên thư mục con do chính runner tạo (runner là owner, có thể đổi DACL).
- Kịch bản: kẻ tấn công nộp 4 bài (hoặc lặp lại) mà mỗi lần tạo cấu trúc không xóa được trong slot. `Dispose` nuốt lỗi và trả slot (đúng), nhưng lần rent kế tiếp `StartAsync` ném lỗi vĩnh viễn trên slot đó. Sau tối đa 4 lần (số slot), cả worker không chấm được bài nào cho tới khi quản trị viên dọn tay. Đây là DoS cho toàn hệ thống, không cần quyền gì ngoài việc nộp bài.
- Đề xuất: khi `Clean` thất bại sau retry thì đánh dấu slot "quarantined" (không trả lại pool, log ERROR), hoặc dùng slot thay thế; thêm bước dọn dự phòng (`cmd /c rd /s /q "\\?\path"`, tiền tố `\\?\`). Job trên slot bị hỏng phải trả verdict hệ thống (SE) rồi được retry trên slot khác, không treo hay mất bài. Thêm test với thư mục lồng sâu.

### [Medium] M2 — Mật khẩu runner nằm plaintext trong file copy ra thư mục output; không có kiểm tra ngăn commit/publish
- `BRIK.JudgeWorker.csproj:25-27` (`CopyToOutputDirectory=PreserveNewest`), `AppSettings.secrets.example.config:4`.
- Tích cực: file thật được gitignore (`.gitignore:490`, đã xác nhận bằng `git check-ignore`), example để mật khẩu rỗng, `RunnerCredentials` giữ SecureString và `ToString` không in mật khẩu.
- Rủi ro: `bin\Debug\AppSettings.secrets.config` nằm trong `bin/` (đã gitignore chung) nhưng nếu chạy `dotnet publish`/zip thư mục bin để nộp đồ án thì mật khẩu theo đi. Mật khẩu `brik-runner` là mật khẩu tài khoản Windows thật. Kịch bản: sinh viên nén thư mục `bin` hoặc cả repo (kể cả file bị ignore) nộp cho giảng viên/đăng lên Drive.
- Đề xuất: ghi vào README/báo cáo "không nén `bin/`, `*.secrets.config`"; cân nhắc đọc secret từ vị trí ngoài repo (`%ProgramData%\BRIK\` hoặc user-secrets/DPAPI) thay vì copy ra output; giới hạn ACL file output chỉ cho worker. Tài khoản `brik-runner` cũng nên có quyền Deny đọc thư mục chứa file này (đã có theo thiết kế ACL Deny của project, chỉ hiệu lực khi KHÔNG ở demo mode).

### [Low] L1 — Trạng thái sống sót giữa các lần chạy test trong cùng một session
- `LocalSandboxSession.cs:98-122`: compile 1 lần, chạy N test trong cùng slot, slot chỉ được dọn ở `Dispose`. Code người dùng ghi file vào slot ở test công khai và đọc lại ở test ẩn (hoặc thay `main.exe`/`main.py`). Hệ quả: gian lận kiểu "ghi nhớ" giữa test, nhưng không vượt khỏi slot, không có quyền mới (cùng runner), và không có đáp án test nằm trong slot. Chấp nhận được; ghi vào phần hạn chế. Giảm nhẹ nếu cần: đặt `main.exe`/`main.py` read-only cho runner (ACL), hoặc dọn trừ file chính giữa các test.

### [Low] L2 — Web tham chiếu assembly Infrastructure chứa runner
- `BRIK.csproj:307`: web được phép tham chiếu `BRIK.Infrastructure` (cần cho repository/EF), nên `AddJudging` (public) và code runner nằm trong bin của web. Chỉ là lỗi nếu có ai gọi; hiện không gọi. Quy tắc kiến trúc "web không tham chiếu runner" đúng ở mức mã nguồn gọi, chưa đúng ở mức assembly. Nếu muốn chặt: `check-architecture.ps1` thêm luật cấm `AddJudging`/`LocalProcessCodeRunner` trong project web, hoặc tách `BRIK.Infrastructure.Judging` thành assembly riêng (chỉ nếu cần, YAGNI).

### [Low] L3 — csc.rsp tham chiếu nhiều assembly mạnh
- `C:\brik-judge\roslyn\csc.rsp` (bản gốc của toolset) nạp `System.Web`, `System.Management`, `System.Runtime.Remoting`, `System.ServiceProcess`, `System.DirectoryServices`. Không nâng quyền (cùng tài khoản runner, Job chặn tạo process, firewall chặn mạng), nhưng làm rộng bề mặt (WMI, remoting). Đề xuất: dùng `-noconfig` và rsp riêng liệt kê tối thiểu (`mscorlib`, `System`, `System.Core`, `System.Numerics`, `System.Linq`...). Lưu ý đổi hành vi biên dịch, cần test. Không bắt buộc.

### [Low] L4 — `JudgeOptions.Root` chấp nhận UNC
- `JudgeOptions.cs:104-110`: `\\server\share` được coi là tuyệt đối. Firewall rule chặn theo path `slots\N\main.exe` không áp dụng cho UNC đúng nghĩa, và slot trên share có ACL khác. Chỉ do admin cấu hình nên rủi ro rất thấp; đề xuất chỉ chấp nhận ổ đĩa cục bộ `X:\`.

## Đối chiếu các điểm được yêu cầu

**csc đọc file ngoài / lộ qua thông báo lỗi**: C# không có `#include`. `#load`/`#r` chỉ hợp lệ trong script `.csx` (với `.cs` csc báo lỗi CS7011/ignored). `#line` và `#pragma checksum` chỉ đổi tên/giá trị hiển thị, không đọc file. `/resource`, `/analyzer`, `/addmodule`, `@rsp` chỉ là đối số dòng lệnh, mà `CSharpProfile.Compile` chỉ truyền đối số cố định (`CSharpProfile.cs:227-234`), nên mã nguồn không chèn được. Không dùng source generator/analyzer (không có `-analyzer`; csc không tự tìm `.editorconfig`/`.globalconfig` khi không truyền `-analyzerconfig`). Thông báo lỗi csc chỉ in tên file và lỗi, không in nội dung file khác. Vẫn giữ `SanitizeCompilerMessage` (xóa slotDir/judgeRoot, cắt 4096 ký tự, `LocalSandboxSession.cs:162-192`) và compile chạy dưới runner + Job nên kể cả có lỗ hổng csc thì bị ACL Deny khi không ở demo mode (xem H1). Đúng trường hợp g++ `#include "D:\..."` mà comment ở dòng 82-83 nhắc tới: không áp dụng cho csc.
- Lưu ý: `SanitizeCompilerMessage` chạy Regex trên tối đa ~128KB (hai luồng 64KB); pattern là literal đã escape, không có backtracking nguy hiểm.
- csc chạy với `TEMP/TMP=workDir` (`ProcessRunner.cs:192-193`), nên file tạm cũng nằm trong slot và bị dọn.

**Chạy**: 1 process (`JobLimits(memoryBytes, 1, ...)`, `LocalSandboxSession.cs:108`), RAM theo bài (`MemoryLimitMb`), CPU backstop = TimeLimit + 1000ms, wall-clock = TimeLimit + ExecOverheadMs (tối đa 5000ms nhờ validate), output cắt theo `MaxOutputBytes`, stderr không trả về RunResult (không rò đường dẫn traceback). Ổn.

**Slot**: dọn trước khi rent (`LocalProcessCodeRunner.cs:67`) và sau (`Dispose`), trả slot trong `finally`, `Dispose` idempotent bằng `Interlocked.Exchange` (`LocalSandboxSession.cs:127`), nhánh `catch` của `StartAsync` trả slot khi lỗi (`LocalProcessCodeRunner.cs:72-76`), `ObjectDisposedException` sau Dispose. Tên `main.exe` cố định để firewall chặn theo path. Đúng. Điểm yếu: M1.
- `SlotDirectory.Clean` không đi theo reparse point: `GetFiles`/`GetDirectories` liệt kê link, thư mục có `ReparsePoint` bị `Directory.Delete(dir,false)` (chỉ gỡ link, không đệ quy), file symlink bị `File.Delete` (gỡ link). Junction `slots\0\x -> D:\project` an toàn. Chấp nhận được vì `ProcessRunner` đã kill Job (KillOnJobClose) trước khi Clean nên không có race với process người dùng. Điều kiện: phải đảm bảo mọi process trong Job đã chết khi `RunAsync` trả về (đã audit ở T17).
- `SlotPool` đúng: semaphore + bag, `Return` kiểm tra phạm vi. Rủi ro gọi `Return` hai lần chỉ có thể xảy ra nếu ai gọi trực tiếp; `LocalSandboxSession` chặn bằng cờ.

**Python**: `-I -B -X utf8` + đường dẫn tuyệt đối tới `main.py` (`PythonProfile.cs:191-193`). `-I` bỏ qua `PYTHON*`, user-site và không thêm thư mục script vào `sys.path`. Embeddable `python313._pth` hiện chỉ có `.` (thư mục python) và `python313.zip`, không bật `import site`, nên module do người dùng thả vào slot không được import mặc định (người dùng vẫn có thể `sys.path.insert` trong chính code của họ, không vượt quyền). Ổn.

**JudgeOptions**: Root bắt buộc tuyệt đối + `Path.GetFullPath` (chặn `C:x`, đường dẫn tương đối), kiểm tra khoảng của Slots/CompileTimeout/ExecOverhead, giá trị sai thì ném `ConfigurationErrorsException`. Ổn (L4 nhỏ).

**Secret**: xem M2. `App.config` không chứa mật khẩu, `AppSettings.secrets.example.config` không chứa mật khẩu. Không phát hiện secret bị commit (quét `git status`: file thật không có trong danh sách).

**Demo mode**: xem H1. Đánh giá lại: High (nâng từ khuyến nghị M2 của T17) vì thiếu file secret không báo lỗi và smoke test chứng minh hậu quả cụ thể.

**Web không tham chiếu runner**: đạt ở mức mã (L2 ở mức assembly).

## Kết quả smoke test (không kèm `-RunnerUser`)

Lệnh: `local-sandbox-smoke-test.ps1` (không tài khoản). Tóm tắt nguyên văn:
```
PASS  Toolchain: g++ (MinGW)  C:\brik-judge\mingw\bin\g++.exe
PASS  Toolchain: csc (Roslyn)  C:\brik-judge\roslyn\csc.exe
PASS  Firewall: outbound block rules (group 'BRIK Judge')  5 rule(s)
WARN  -RunnerUser not given: code runs as the CURRENT user, so file-access tests are expected to FAIL.
PASS  Baseline: normal program runs  (79 ms, exit 0, peak 5 MB)
PASS  Infinite loop is killed (TLE)  (2017 ms, exit 49374, peak 5 MB)
PASS  Memory limit enforced  (148 ms, exit 1, peak 8 MB)
PASS  Cannot start child processes  (125 ms, exit 0, peak 7 MB)
PASS  Crash terminates without hanging (no WER dialog)  (248 ms, exit 1, peak 9 MB)
PASS  No outbound network (needs firewall rule)  (262 ms, exit 0, peak 7 MB)
FAIL  Cannot read project files (needs runner account + deny ACL)  stdout: READ 5912
FAIL  Cannot write outside workspace (needs runner account + deny ACL)  stdout: WROTE
2 check(s) failed.
```
Các mục Job Object (TLE, RAM, không tạo process, crash, mạng/firewall) PASS. 2 FAIL (đọc/ghi file) là dự kiến ở demo mode vì chạy bằng user hiện tại. Chúng chứng minh hậu quả của H1.

## Chưa kiểm tra được
- Kiểm tra đầy đủ với `-RunnerUser brik-runner -RunnerPassword ...` (ACL Deny, đọc/ghi file bị chặn): cần mật khẩu, người dùng tự chạy.
- Tài khoản `brik-runner` tồn tại (`net user`), `C:\brik-judge\{roslyn,python,slots}` có ACL RX cho runner. Nhưng `C:\brik-judge\slots` hiện chưa thấy thư mục con `0..3` (`ls` rỗng) nên `StartAsync` sẽ ném `DirectoryNotFoundException` cho tới khi chạy `setup-local-judge.ps1 -Slots 4` (người dùng tự chạy). ACL Modify của runner trên từng slot chưa xác minh. Ngoài ra ACL ở cấp `slots` chỉ cho runner RX, chưa phải Modify (kế thừa xuống slot sau khi setup).
- `Program.cs` của JudgeWorker chưa nối `AddJudging`, nên cách xử lý demo mode lúc khởi động, xử lý ngoại lệ khi `StartAsync` thất bại (M1) và việc trả verdict hệ thống chưa audit được.
- Chưa chạy thử code độc hại (junction, đường dẫn dài) vào `SlotDirectory`; kết luận M1 dựa trên đọc code và hành vi API .NET Framework, nên xác minh bằng test thủ công khi có runner account.
