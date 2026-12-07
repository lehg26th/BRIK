# T42 - Tổng hợp phát hiện judge còn mở

Ngày: 2026-12-07. Nhánh main. Chỉ đọc code, không sửa, không khởi động JudgeWorker.
Nguồn: audit T17, T20, T23, T26, T29 + rà mới (C++ T35 `75bde54` chưa có audit riêng, lỗi quan sát #30).

## 0. Smoke test (không kèm `-RunnerUser`)

Dòng tổng kết nguyên văn: `2 check(s) failed. Do NOT expose the judge to other people until fixed (see setup-local-judge.ps1).`

PASS: toolchain g++/csc, firewall 5 rule, baseline, TLE kill, memory limit, không tạo process con, crash không treo (WER), không mạng. FAIL dự kiến (không có tài khoản runner/ACL): "Cannot read project files", "Cannot write outside workspace". Phần ACL/firewall theo tài khoản `brik-runner` CHƯA kiểm được (cần người dùng chạy với `-RunnerUser`).

## 1. Lỗi quan sát #30 (RE oan) - phát hiện mới

**N1 [High] Exit code hệ thống (NTSTATUS) bị coi là RuntimeError, và compile fail do lỗi khởi tạo bị coi là CE**

(a) Giả thuyết hợp lý. `ProcessRunner.CreateStartInfo` (`ProcessRunner.cs:195-202`) dùng `UserName/Password` nên .NET Framework gọi `CreateProcessWithLogonW`. Không đặt `lpDesktop`, nên process con kế thừa window station/desktop của cha. Worker chạy từ shell nền không tương tác (không phải `WinSta0\Default`) thì process con của tài khoản khác thường chết lúc nạp DLL (user32/kernel) với `0xC0000142` (STATUS_DLL_INIT_FAILED, exit code -1073741502). `Process.Start` vẫn trả về thành công (không ném exception), nên không thành `InternalError`. Số liệu khớp: lỗi ở test mẫu #1, 385 ms (gồm secondary logon), Python không có bước compile. Ưu tiên thứ hai nên loại trừ: ACL `C:\brik-judge\python` thiếu RX cho runner (DLL bị từ chối: `0xC0000022`/`0xC0000135`), runner hết hạn mật khẩu (nhưng lỗi này ném Win32Exception 1326 nên thành IE, KHÔNG khớp RE). Không tự xác minh được vì không có exit code trong log/DB (xem dưới).

(b) Code KHÔNG phân biệt. Bằng chứng:
- `JudgeTemplate.cs:139`: `if (run.ExitCode != 0) return Verdict.RuntimeError;` (mọi exit khác 0, sau TLE/MLE, đều là RE).
- `LocalSandboxSession.cs:116-122` chuyển thẳng `ExitCode`; `RunResult` không mang stderr.
- `LocalSandboxSession.cs:94`: `success = result.ExitCode == 0` nên compiler (csc/g++) không khởi động được cũng ra `CompilationError` với message rỗng (null). Bài đúng C#/C++ bị CE.
- `JudgeWorkerHost.cs:219,227` chỉ log "Judging/Finished submission N", không log verdict, exit code, hay stderr. Không có dấu vết nào để chẩn đoán RE oan.

Kịch bản: bất kỳ lúc nào runner không khởi tạo được (worker chạy từ shell/service/SSH, ACL sai, thiếu DLL, antivirus chặn), mọi bài đúng trong thời gian đó bị RE/CE trong DB, user bị trừ thống kê, không IE, không retry.

Đề xuất sửa (nhỏ, KISS):
1. Thêm `LaunchFailure` (hoặc hàm `IsLaunchFailure(int exitCode)`) trong Infrastructure, đặt cạnh `ProcessResult`. Tập exit code coi là lỗi hạ tầng: `0xC0000142` (DLL_INIT_FAILED), `0xC0000135` (DLL_NOT_FOUND), `0xC0000139` (ENTRYPOINT_NOT_FOUND), `0xC000007B` (INVALID_IMAGE_FORMAT), `0xC0000143` (MISSING_SYSTEM_FILE), `0xC0000022` (ACCESS_DENIED). KHÔNG đưa `0xC0000005/0xC00000FD/0xC0000094/0xC0000409` vào (đó là crash thật của code user). Điều kiện bổ sung để không nuốt MLE: chỉ coi là hạ tầng khi `PeakMemory < 90% giới hạn` (tận dụng `IsOutOfMemory`).
2. `RunResult` thêm cờ `LaunchFailed`; `JudgeTemplate.RunTestsAsync` gặp cờ thì `return JudgeOutcome.InternalError("Runner failed to start the process, exit code 0x" + code.ToString("X8"))` trước `Classify`. `CompileAsync`: nếu `IsLaunchFailure` thì ném `InvalidOperationException` (JudgeService đã đổi thành IE, `JudgeService.cs:121-124`) thay vì CE.
3. Log: `JudgeService` ghi `Trace.TraceInformation` verdict + passed/total + exit code của test fail (không ghi stdin/expected/code). Với RE và IE, ghi thêm 300 ký tự đầu của stderr đã bỏ xuống dòng (cần `RunResult.Stderr` hoặc ghi ở `LocalSandboxSession`; chỉ ra log worker). `JudgeWorkerHost.cs:227` ghi kèm verdict.
4. Phòng ngừa gốc (tùy chọn, sau khi xác nhận bằng exit code): `ProcessStartInfo` không có thuộc tính desktop; nếu xác nhận `0xC0000142` do desktop thì phải khởi động worker từ phiên tương tác (Visual Studio/console của user đăng nhập), hoặc đổi sang `CreateProcessAsUser`/`CreateProcessWithLogonW` thủ công với `lpDesktop = "WinSta0\Default"` (thay đổi lớn, chỉ ghi hạn chế: "worker phải chạy trong phiên đăng nhập tương tác").
5. Thêm test `Category=Judge` cho lớp phân loại (runner giả trả exit `unchecked((int)0xC0000142)` mong đợi IE, và `0xC0000005` mong đợi RE).
6. Kiểm tra khởi động: worker nên chạy một "canary" (chạy `python -c pass` qua runner) khi start; fail thì in lỗi rõ và thoát `ExitConfigurationError`, thay vì chấm sai im lặng.

Việc chưa kiểm tra được: exit code thật của #30 (không đọc DB, không có log). Người dùng/agent chính có thể xác minh bằng cách chạy cùng `python.exe -I -B -X utf8` dưới `brik-runner` từ shell nền, hoặc in `result.ExitCode` ở bước 3. `dotnet test Category=Judge` (73 test) PASS vì chạy không có runner account (demo mode), nên không bao phủ đường `CreateProcessWithLogonW`; cũng cần người dùng chạy smoke test có `-RunnerUser` từ chính shell nền đó.

## 2. Bảng đối chiếu phát hiện cũ

| ID | Mức | Nguồn | Trạng thái | Bằng chứng (file:dòng) | Đề xuất |
|---|---|---|---|---|---|
| T17-M1 env kế thừa | Medium | T17 | CÒN MỞ | `ProcessRunner.cs:176-193`: chỉ thêm PYTHONIOENCODING/TEMP/TMP, vẫn copy toàn bộ env của worker | Xóa/whitelist `psi.EnvironmentVariables` (giữ SystemRoot, PATH tối thiểu, TEMP, TMP). Nên sửa T42 (rẻ) |
| T17-M2 demo fail-open | Medium | T17 | ĐÃ SỬA | `JudgingServiceCollectionExtensions.cs:52-55` (fail-closed, cờ `Judge:AllowDemoMode`), `Program.cs:94` banner, `App.config` mặc định `false` | - |
| T17-M3 thiếu UI restrictions | Medium | T17 | CÒN MỞ | `JobObject.cs:45-57` chỉ set ExtendedLimit; không có `JOBOBJECT_BASIC_UI_RESTRICTIONS` | Thêm UILimit (DESKTOP, EXITWINDOWS, GLOBALATOMS, HANDLES, READCLIPBOARD, SYSTEMPARAMETERS, WRITECLIPBOARD). Lưu ý: kiểm tra không phá việc khởi tạo (liên quan N1), thử với canary |
| T17-M4 await output không timeout | Medium | T17 | CÒN MỞ, giảm nhẹ | `ProcessRunner.cs:153-154` vẫn `await` không timeout. Giảm nhẹ: job bị Terminate trước (`134`), ActiveProcesses=1 khi run | Thêm `Task.WhenAny(stdoutTask, Task.Delay(grace))`; hạ xuống Low |
| T17-L1 cửa sổ Start-Assign | Low | T17 | CHẤP NHẬN | `ProcessRunner.cs:90-96` | Ghi hạn chế (CREATE_SUSPENDED không khả thi với `Process.Start`) |
| T17-L2 KillQuietly nuốt lỗi | Low | T17 | CÒN MỞ (nhỏ) | `ProcessRunner.cs:98-101,274-289` | Nếu Assign lỗi nên chờ `WaitForExit` rồi ném; tùy chọn |
| T17-L3 NUL trong args | Low | T17 | CHẤP NHẬN | `CommandLine.cs` không chặn NUL, args do hệ thống sinh | Ghi hạn chế |
| T17-L4 exe tuyệt đối | Low | T17 | CÒN MỞ (nhỏ) | `ProcessRunner.cs:54-62` chỉ kiểm tra rỗng | `Path.IsPathRooted` check; tùy chọn |
| T17-L5 phụ thuộc CreateProcessWithLogonW | Low | T17 | CÒN MỞ, liên quan N1 | xem mục 1 | Canary + ghi hạn chế phiên tương tác |
| T20-H1 demo im lặng | High | T20 | ĐÃ SỬA | `JudgingServiceCollectionExtensions.cs:52-55` throw nếu thiếu credentials trừ khi AllowDemoMode; `Program.cs:94` | - |
| T20-M1 slot bị đầu độc | Medium | T20 | ĐÃ SỬA | `LocalSandboxSession.cs:142-151`, `LocalProcessCodeRunner.cs:76-82,101-107` quarantine + chọn slot khác; `JudgeWorkerHost.cs:71-78` dừng khi hết slot | - |
| T20-M2 mật khẩu plaintext ở output | Medium | T20 | CHẤP NHẬN | file chỉ có `*.example.config` trong git (`git ls-files`), `.gitignore:489-490`; file copy ra bin/ | Ghi hạn chế (mật khẩu runner ở file cục bộ, quyền thấp). Tùy chọn: ACL file secrets |
| T20-L1 trạng thái giữa các test | Low | T20 | CHẤP NHẬN | `LocalSandboxSession.cs:99-123` | Ghi hạn chế |
| T20-L2 web tham chiếu Infrastructure | Low | T20 | CHẤP NHẬN | Infrastructure phải được web tham chiếu vì EF/DI | Ghi hạn chế |
| T20-L3 csc.rsp quá rộng | Low | T20 | CHẤP NHẬN | - | Ghi hạn chế |
| T20-L4 UNC root | Low | T20 | CÒN MỞ (nhỏ) | `JudgeOptions.cs:106-109` vẫn nhận `\\server\share` | Chỉ nhận `X:\`; tùy chọn |
| T23-L1 giả mạo stdout | Low | T23 | CHẤP NHẬN | driver cùng process với code user | Ghi hạn chế (không biết expected của test ẩn) |
| T23-L2 lỗi driver lộ dòng | Low | T23 | CÒN MỞ (UX) | `CSharpJudgeDriverStrategy.cs` | Tùy chọn |
| T23-L3 `from __future__`/`#define` đầu file | Low | T23 | CHẤP NHẬN | Prefix | Ghi chú hướng dẫn |
| T23-L4 BOM | Low | T23 | ĐÃ SỬA | `JudgeProgramBuilder.cs:63-66` | - |
| T23-L5 Regex timeout | Low | T23 | CÒN MỞ (rất nhỏ) | `OutputComparer.cs:26-27`; regex tuyến tính, không backtracking nguy hiểm | Thêm `matchTimeout`; tùy chọn |
| T26-M-1 problem null kẹt Running | Medium | T26 | ĐÃ SỬA | `JudgeService.cs:67-71` hoàn tất bằng IE | - |
| T26-L-1 Trace `ex.ToString()` | Low | T26 | CHẤP NHẬN | `JudgeService.cs:79,124` chỉ log worker | Ghi hạn chế |
| T26-L-2 compile output echo mã driver | Low | T26 | CHẤP NHẬN | `LocalSandboxSession.cs:190-207` bỏ đường dẫn, cắt 4096 | Ghi hạn chế |
| T26-L-3 Dispose ném | Low | T26 | CHẤP NHẬN | `JudgeTemplate.cs:71-103` | Ghi hạn chế |
| T29-L-1 banner demo chỉ console | Low | T29 | CHẤP NHẬN | `Program.cs:94`; mặc định `false` (`App.config`), fail-closed | Ghi hạn chế |
| T29-L-2 job crash lặp | Low | T29 | CHẤP NHẬN | `JudgeWorkerHost.cs:234-241` (quyết định người dùng, không attempts) | Ghi hạn chế |
| T29-L-3 log exception đầy đủ | Low | T29 | CHẤP NHẬN | `JudgeWorkerHost.cs:236`, `Program.cs:107` | Ghi hạn chế |
| T29-L-4 mutex `Global\` | Low | T29 | CHẤP NHẬN | `Program.cs:25,139` | Ghi hạn chế |
| T29-L-5 DB tạm thời gây IE | Low | T29 | CÒN MỞ | `JudgeWorkerHost.cs:234-241` | Retry lưu một lần trước IE (hỏi người dùng nếu đổi thiết kế); hoặc ghi hạn chế |

## 3. Phát hiện mới

| ID | Mức | Trạng thái | file:dòng | Mô tả và đề xuất |
|---|---|---|---|---|
| N1 | High | Mới, còn mở | xem mục 1 | Exit code khởi tạo process bị phân loại RE/CE; thiếu log verdict/exit code |
| N2 | Medium | Mới, còn mở | `setup-local-judge.ps1:73-75` (Modify cho runner trên MỌI slot) | Các slot dùng chung một tài khoản `brik-runner`, nên code user ở slot A có thể đọc/ghi `slots\B\main.*` của bài đang chấm song song. Kịch bản: user A nộp code liệt kê `C:\brik-judge\slots\*` và in/đọc mã nguồn bài của user B (lộ bài), hoặc ghi đè `slots\B\main.exe` giữa compile và run (làm hỏng/giả kết quả bài B; làm B bị RE oan). Không đọc được đáp án test (không nằm trong slot). Sửa nhỏ: ghi hạn chế + dùng `Judge:Slots=1` khi demo công khai; sửa đúng cần tài khoản runner riêng mỗi slot (quá phức tạp, YAGNI) |
| N3 | Low | Mới (C++ T35) | `CppProfile.cs:19-31`, `CppJudgeDriverStrategy.cs:49-56` | `#include <bits/stdc++.h>` + g++ chạy dưới runner: tài nguyên compile bị chặn bởi Job (1 GB, 8 process, CPU/wall 20 s, `LocalSandboxSession.cs:22-29,85`). `#include "..."` file ngoài bị ACL Deny khi dùng runner; ở demo mode thì lộ (đã fail-closed). `#line`/macro cho phép user tự chế driver (cùng loại T23-L1). Không còn phát hiện cao riêng cho C++; PASS smoke "không tạo process con" chưa bao phủ `g++` vì Compile cho phép 8 process |
| N4 | Low | Mới | `LocalSandboxSession.cs:90` | Compile timeout trả CE "Compilation timed out." Nếu máy chậm/AV quét `csc`/`g++` (cold start), bài đúng thành CE. Đề xuất: timeout 20 s đủ; ghi hạn chế hoặc coi timeout compile là IE nếu dùng canary |
| N5 | Low | Mới | `ProcessRunner.cs:139`, `JobObject.cs:23` | Process bị kill bởi job có exit `0xC0DE`; user cố tình `exit(0xC0DE)` chỉ thành RE, không ảnh hưởng. Info |

## 4. Tóm tắt

Còn mở (đã trừ Đã sửa và Chấp nhận): Critical 0, High 1 (N1), Medium 4 (T17-M1, T17-M3, T17-M4 hạ xuống Low nếu sửa, N2), Low 7 (T17-L2, L4, L5; T20-L4; T23-L2, L5; T29-L5; N3, N4).

Nên sửa trong T42, theo thứ tự ưu tiên (bảo mật rồi KISS):
1. N1 (bắt buộc, High): phân loại exit code hệ thống thành InternalError cho cả compile và run; log verdict/exit code/stderr ngắn ở worker; canary khi khởi động; test phân loại.
2. T17-M1: whitelist biến môi trường của process con (vài dòng ở `CreateStartInfo`).
3. T17-M3: UI restrictions (thử cùng canary để chắc không phá khởi tạo process).
4. T17-M4: timeout cho `await stdoutTask/stderrTask`.
5. N2: không sửa code; ghi hạn chế và khuyến nghị `Judge:Slots=1` khi demo công khai (hoặc quyết định thêm tài khoản riêng, hỏi người dùng).
6. Tùy chọn rẻ: T29-L5 retry lưu 1 lần, T20-L4 chỉ nhận ổ đĩa cục bộ, T17-L4 kiểm tra `IsPathRooted`, T23-L5 `matchTimeout`.

Ghi vào hạn chế báo cáo: T17-L1, L3; T20-M2, L1, L2, L3; T23-L1, L3; T26-L-1, L-2, L-3; T29-L-1, L-2, L-3, L-4; N2 (slot dùng chung tài khoản), N3, N4; "worker phải chạy trong phiên đăng nhập tương tác vì `CreateProcessWithLogonW` kế thừa window station"; "MLE chỉ là heuristic"; "driver cùng process với code user"; "chỉ để demo local".

## 5. Chưa kiểm tra được

- Smoke test có `-RunnerUser brik-runner`: ACL Deny trên project, ghi ngoài workspace, firewall theo tài khoản (người dùng tự chạy; nên chạy từ chính shell nền đã gây lỗi #30 để tái hiện N1).
- Exit code thật của submission #30; không truy vấn DB, không khởi động worker.
- Chưa chạy các test `Category=Judge` có runner thật cho C++ (T35) dưới `brik-runner`.

## 6. Audit bản sửa N1 (nhánh feature/t42-judge-fixes, chưa commit)

Phạm vi: `InfrastructureExitCodes.cs` (mới), `JudgeTemplate.cs:109-116,137-142`, `JudgeService.cs:86-89`, `LocalSandboxSession.cs:96-103,129-133,193-210`. Không chạy smoke test có `-RunnerUser`, không chạy worker thật.

### 6.1 Kiểm (1): user cố ý thoát bằng mã trong danh sách

Kịch bản: user nộp Python `os._exit(-1073741502)` hoặc C `ExitProcess(0xC0000142)` ở test đầu. Trường hợp `TimedOut`/MLE không áp dụng nên `IsInfrastructureFailure` trả true và bài ra InternalError 0/0 thay vì WA/RE.

Hệ quả (đã xác minh bằng code):
- IE không được chấm lại: `Complete` chuyển Running thành Completed, không có đường rejudge tự động.
- IE bị loại khỏi thống kê profile, streak, số liệu admin (`EfAccountProfileReadStore.cs:94-107,191`, `EfAdminUserReadStore.cs:78`). Lợi cho kẻ gian: giấu lần nộp sai khỏi tỉ lệ AC/phân bố verdict của chính mình. Không thể biến thành AC, không tăng điểm/bảng xếp hạng.
- Không lộ thêm thông tin test ẩn: IE ghi 0/0 và `CompileOutput` null, ít thông tin hơn WA/RE (Failed còn trả số test đã qua). Việc rẽ nhánh theo input rồi chọn thoát mã nào đã làm được với RE/WA, không mới.
- DoS: không khuếch đại. Mỗi lần nộp vẫn tốn một slot và một lần chạy như trước, bị `IRateLimiter` giới hạn. Không có circuit breaker/quarantine dựa trên IE nên không thể làm worker dừng. Chỉ thêm tối đa 300 ký tự log mỗi lần.
- Lỗi thật phía host vẫn được phân loại đúng, TLE/MLE giữ ưu tiên (kiểm ở `JudgeTemplate.cs:139-142`). Không thấy false positive dễ gặp: 0xC0000005/FD/094/409 cố ý không nằm trong danh sách. Compile: g++/csc trả 0/1 khi lỗi, nên không thể ép compile ra IE bằng mã nguồn thông thường.

Mức: Low (N6). Đề xuất: chấp nhận và ghi hạn chế "user có thể tự gây InternalError (không ảnh hưởng điểm, chỉ ẩn lần nộp khỏi thống kê)". Giảm thiểu "chỉ coi là hạ tầng khi runtime rất ngắn/không output" không đáng làm: kẻ gian thoát ngay đầu chương trình thỏa mọi điều kiện đó, trong khi lỗi hạ tầng thật cũng vậy; chỉ tốn code. Nếu cần chặt hơn: đếm IE theo user trong cửa sổ thời gian và cảnh báo admin (YAGNI cho đồ án).

### 6.2 Kiểm (2): log stderr

- Nội dung log chỉ có: loại process, slot, mã hex, ms, 300 ký tự đầu của stderr đã bỏ đường dẫn slot/judge root. `JudgeService` chỉ log SubmissionId, verdict, số test, ms (enum/số), không có mã nguồn, test hay output compile.
- Xuống dòng: `StderrHead` thay `\r` và `\n` bằng khoảng trắng, dấu cắt "\n... (truncated)" cũng được thay, nên không giả được dòng log mới bằng CR/LF.
- Rò rỉ: stderr là output của chính chương trình user, nên user có thể cố ý in ra stderr thứ mà chương trình thấy được (input của test đang chạy, kể cả test ẩn, hay biến môi trường của worker do T17-M1 chưa sửa) rồi thoát bằng mã hạ tầng để chúng vào log worker. Log chỉ nằm trên máy chạy worker (người dùng không đọc được), cắt 300 ký tự, nên đây chỉ là rò rỉ vào log cục bộ. Mật khẩu runner nằm ở file cấu hình, không ở env, không có trong đường dẫn, nên stderr không tự chứa nó.
- Còn thiếu: ký tự điều khiển khác (`\u0085`, ` `, ESC/ANSI, NUL, tab) không bị loại, có thể làm bẩn log/console. Mức: Low (N7). Sửa nhỏ: thay mọi `char.IsControl` bằng khoảng trắng trong `StderrHead`; hoặc ghi hạn chế khi log chỉ xem bằng file/console cục bộ.

### 6.3 Kiểm (3): slot khi compile ném

`JudgeTemplate.cs:79` đặt `CompileAsync` trong `using (session)`, nên `InvalidOperationException` làm `Dispose` chạy (dọn/trả slot hoặc quarantine) trước khi ngoại lệ lan lên. `JudgeService` bắt ngoại lệ và hoàn tất bằng InternalError (`JudgeService.cs:129`), nên submission không kẹt Running. Đạt. Lưu ý nhỏ: do đi qua nhánh `ex.ToString()`, log có thêm stack trace; thông điệp chỉ chứa mã hex (T26-L-1 đã chấp nhận).

### 6.4 Kiểm (4): N1 đã đóng chưa

N1 (High): ĐÃ SỬA ở mức mã nguồn. Đã có phân loại IE cho compile và run, ưu tiên TLE/MLE đúng, log verdict + exit code + stderr ngắn, có test mới (`JudgeInfrastructureExitCodeTests`, `LocalSandboxSessionCompileExitCodeTests`; tôi chưa chạy chúng, cần kết quả `dotnet test` của agent chính). Còn lại, hạ thành khuyến nghị: canary khởi động (chạy một chương trình mẫu dưới runner khi worker start để phát hiện sớm) chưa có; chưa kiểm chứng trên máy với `brik-runner` trong phiên đã gây lỗi #30. Cần người dùng xác nhận bằng cách nộp lại bài tương tự.

### 6.5 Số còn mở sau N1

Critical 0, High 0, Medium 4 (T17-M1, T17-M3, T17-M4, N2), Low 11 (T17-L2, L4, L5; T20-L4; T23-L2, L5; T29-L5; N3, N4; mới N6, N7). Ghi chú: mục 4 ghi "Low 7" nhưng danh sách thực có 9 mục Low còn mở, tôi đã tính lại theo danh sách. N5 vẫn là Info.

## 7. Audit bản sửa T17-M1, T17-M3, T17-M4 (nhánh feature/t42-judge-fixes, chưa commit)

Phạm vi: `ProcessRunner.cs` (`ApplySandboxEnvironment`, `CappedCapture`, `CompletesWithinAsync`, `RunAsync`), `JobObject.cs`, `NativeMethods.cs`, `ProcessResult.cs`, `LocalSandboxSession.cs:126-145`, test `SandboxHardeningT17Tests.cs`. Chỉ đọc code; không chạy test, worker hay smoke test có `-RunnerUser`.

### 7.1 T17-M1 (whitelist môi trường): ĐÃ SỬA ở mức mã nguồn

- `env.Clear()` rồi chỉ đặt 11 biến. Không còn biến nhạy cảm (chuỗi kết nối, `Seed:`, `Judge:RunnerPassword` nằm ở file config, không ở env; không còn USERPROFILE/APPDATA/PATH của worker).
- Giá trị lấy từ worker: `SystemRoot`, `SystemDrive`, `PROCESSOR_ARCHITECTURE` (từ env của worker), `Environment.SystemDirectory`, `ProcessorCount`. Đây là giá trị do người khởi động worker đặt, code người dùng nộp không điều khiển được. Không có đường input của user (đề bài, test, source) đi vào env. Đạt.
- `exe` và `workDir` đưa vào PATH/TEMP do hệ thống sinh (`judgeRoot`, `slotDir`), không có dữ liệu người dùng.
- PATH = `<thư mục exe>;System32`. Không có thư mục ghi được bởi runner đứng trước System32 trừ khi chạy `main.exe`: lúc đó thư mục exe chính là slot dir (runner có Modify). Đánh giá: KHÔNG tạo ranh giới đặc quyền mới. (1) Thứ tự nạp DLL của Windows luôn tìm thư mục chứa exe trước System32, bất kể PATH; PATH chỉ ảnh hưởng DLL không nằm ở app dir/System32/cwd, nên slot trong PATH không thêm khả năng. (2) Kẻ chiếm DLL chỉ tác động vào chính process của user (đã chạy mã tùy ý dưới runner trong Job). (3) Với compile/Python, thư mục exe là `C:\brik-judge\{mingw\bin,roslyn,python}`, runner chỉ có RX (setup `:72`), nên không ghi được. (4) cwd = slot dir cũng như trước (không đổi do T17-M1). So với trước còn tốt hơn: PATH của worker (có thể chứa thư mục user-writable) đã biến mất. Rủi ro còn lại liên quan N2 (slot khác ghi DLL vào slot đang chạy) vẫn cùng gốc N2, không mới.
- TEMP/TMP = slot dir: ổn. Runner có Modify ở đó, được dọn khi Dispose; g++/csc ghi file tạm vào slot rồi bị `SlotDirectory.Clean`. Nếu dọn lỗi, slot bị quarantine (T20-M1 đã sửa). Không còn dùng %TEMP% của worker.
- Cần người dùng kiểm dưới `brik-runner` thật (không có profile, không env kế thừa): (a) `g++` biên dịch hết chuỗi cc1plus/as/ld với `#include <bits/stdc++.h>` (thiếu `PATHEXT`/`COMSPEC`/`ProgramData` hiếm khi gây lỗi nhưng chưa xác nhận trên máy), (b) `csc` Roslyn (cần `SystemRoot`, TEMP; đôi khi cần `LOCALAPPDATA`/`APPDATA` cho server build; nếu lỗi `CS2012`/`MSB` thì đây là thủ phạm), (c) `python.exe -I -B -X utf8` (embeddable cần SystemRoot), (d) `main.exe` C# và C++.

### 7.2 T17-M3 (UI restrictions): ĐÃ SỬA ở mức mã nguồn, CẦN kiểm dưới runner thật

- Cấu trúc: `JOBOBJECT_BASIC_UI_RESTRICTIONS` là một DWORD (4 byte x86/x64), `LayoutKind.Sequential`, `uint`: đúng. Info class `JobObjectBasicUIRestrictions = 4`: đúng. P/Invoke overload mới `ref JOBOBJECT_BASIC_UI_RESTRICTIONS` + `uint length` (= `Marshal.SizeOf` = 4), `SetLastError = true`, `[return: MarshalAs(Bool)]`: đúng; overload an toàn vì cùng tên nhưng khác kiểu ref.
- Đủ 8 cờ, giá trị đúng bảng Win32: HANDLES 0x01, READCLIPBOARD 0x02, WRITECLIPBOARD 0x04, SYSTEMPARAMETERS 0x08, DISPLAYSETTINGS 0x10, GLOBALATOMS 0x20, DESKTOP 0x40, EXITWINDOWS 0x80 (hợp 0xFF). Có test `UiRestrictions_HasAllEightFlags` và test kiểm OS (`NewJob_HasUiRestrictionsAppliedInTheOs`).
- Fail-closed: nếu `SetInformationJobObject` trả false, `_handle.Dispose()` rồi ném `Win32Exception` trong constructor `JobObject`; xảy ra trước `process.Start()` nên không có process nào chạy không bị ràng buộc, và lỗi lan lên thành InternalError qua `JudgeService`. Đạt. Mỗi lần compile và run đều tạo Job mới nên cả hai đều có cờ.
- Rủi ro khả dụng (cần người dùng kiểm): `CreateProcessWithLogonW` (seclogon) tạo process con rồi `job.Assign` sau; UILIMIT chỉ có hiệu lực từ lúc gán nên process gốc đã khởi tạo user32 trước đó; còn con cháu (cc1plus, as, ld, csc conhost) được tạo SAU trong job. Cờ `HANDLES` + `DESKTOP` có thể gây `0xC0000142` cho tiến trình con nạp user32/khởi tạo desktop nếu không kế thừa đúng. Đã có phân loại IE (N1) cho exit này, nên nếu gặp sẽ thành InternalError chứ không ra RE/CE sai. Danh sách cờ nghi ngờ nhất theo thứ tự: `JOB_OBJECT_UILIMIT_HANDLES` (0x01), `JOB_OBJECT_UILIMIT_DESKTOP` (0x40); các cờ còn lại (clipboard, SPI, display, atoms, ExitWindows) hầu như không gây lỗi khởi tạo console process. Test gợi ý: chạy smoke test `-RunnerUser brik-runner` từ chính shell nền đã gây lỗi #30, nộp 1 bài Python, 1 C#, 1 C++ (đủ `bits/stdc++.h`); nếu lỗi thì thử bỏ lần lượt HANDLES rồi DESKTOP và ghi hạn chế.
- Lưu ý: các test `Category=Judge` hiện chạy không có runner (demo mode) nên không bao phủ đường `CreateProcessWithLogonW`; comment trong `JobObject.cs` ("All flags verified with python, g++...") đúng với chế độ demo, chưa chứng minh với `brik-runner`.

### 7.3 T17-M4 (drain timeout): ĐÃ SỬA ở mức mã nguồn

- Không thể ra AC với output dở: khi `CompletesWithinAsync(Task.WhenAll(stdout, stderr), 2000)` trả false, `ProcessResult.OutputIncomplete = true`; `LocalSandboxSession.RunAsync` đưa vào `RunResult.OutputTruncated = OutputTruncated || OutputIncomplete`; `JudgeTemplate.Classify` thứ tự TLE, MLE, exit != 0 (RE), `OutputTruncated` thành WrongAnswer, rồi mới so sánh. Output dở luôn là WA (hoặc TLE/RE nếu ưu tiên cao hơn), không bao giờ AC. Với compile: cờ không dùng, nhưng compile chỉ dựa exit code (0 là thành công) và output compile chỉ là thông điệp; không ảnh hưởng chấm. Đạt.
- Không treo: `await` sau `WaitForExitAsync` đã có trần 2 s cho stdin và 2 s cho output; stdin ném `IOException` được nuốt trong `WriteStdinAsync`.
- Tài nguyên: `Process`/`JobObject` được `using` dispose; Job dispose = `KILL_ON_JOB_CLOSE` giết mọi process còn trong job. Task đọc bị bỏ rơi quan sát lỗi muộn qua `ContinueWith(OnlyOnFaulted)`; `CappedCapture` có lock nên snapshot an toàn khi reader còn chạy. Slot: `LocalSandboxSession.Dispose` vẫn chạy trong `using` của `JudgeTemplate`, dọn hoặc quarantine như cũ (không phụ thuộc cờ mới).
- Tồn đọng nhỏ (Low, xem N8, N9 bên dưới).

### 7.4 Phát hiện mới (đều Low)

| ID | Mức | file:dòng | Mô tả và đề xuất |
|---|---|---|---|
| N8 | Low | `ProcessRunner.cs` `CompletesWithinAsync` | Trả `true` khi task kết thúc, kể cả khi `Task.WhenAll(stdout, stderr)` đã Faulted (ngoại lệ khác `IOException`/`ObjectDisposedException`/`InvalidOperationException` thoát khỏi `ReadCappedAsync`). Khi đó output dở bị coi là đầy đủ (không đặt `OutputIncomplete`). Hiện chưa thấy đường kích hoạt thực tế, nên không thể khai thác; sửa 1 dòng: `return task.Status == TaskStatus.RanToCompletion`. Nếu chưa sửa, ghi hạn chế |
| N9 | Low | `ProcessRunner.cs` đọc bị bỏ rơi | `process.StandardOutput.BaseStream` trên .NET Framework là pipe đồng bộ; đóng handle bằng `Process.Dispose` có thể KHÔNG hủy `ReadFile` đang chặn trên thread pool, nên comment "Disposing ... ends the pending reads" chưa đúng chắc chắn. Chỉ xảy ra khi có process giữ đầu ghi mà job không giết được (cửa sổ T17-L1 giữa `Start` và `Assign`, con cháu sinh ra trước khi gán). Hệ quả: 1 thread pool bị giữ đến khi holder thoát, kèm slot quarantine nếu file bị khóa (đã xử lý). Không thể dùng để ra AC hay lọt sandbox; chỉ là rò thread cục bộ, giới hạn bởi số lần nộp và `IRateLimiter`. Ghi hạn chế hoặc dùng `ReadFile` overlapped/`CancelIoEx` nếu cần |
| N10 | Info | `SandboxHardeningT17Tests.cs` | Chưa có test cho đường `OutputIncomplete = true` thật (cần process giữ pipe); hiện chỉ test mặc định, getter, hằng số 2 s và đường bình thường |

### 7.5 Kết luận và số còn mở sau T42

- T17-M1: ĐÃ SỬA (kiểm lại với runner thật: g++, csc, python, main.exe).
- T17-M3: ĐÃ SỬA (CẦN người dùng kiểm `UILIMIT_HANDLES`/`UILIMIT_DESKTOP` với `CreateProcessWithLogonW` từ shell nền vì rủi ro `0xC0000142`).
- T17-M4: ĐÃ SỬA (N8, N9 là phần dư Low).

Số còn mở (đã trừ Đã sửa và Chấp nhận; chưa tính test dưới runner thật): Critical 0, High 0, Medium 1 (N2), Low 13 (T17-L2, L4, L5; T20-L4; T23-L2, L5; T29-L5; N3, N4, N6, N7; mới N8, N9). N5 và N10 là Info. Chưa chạy: `dotnet test` các test mới, smoke test `-RunnerUser`, worker thật.

## 8. Kết quả smoke test dưới `brik-runner` (người dùng chạy, 2026-12-07)

Chạy từ cửa sổ PowerShell tương tác của người dùng với `-RunnerUser brik-runner` (mật khẩu nhập bằng `Read-Host -AsSecureString`). Dòng tổng kết nguyên văn: `All local sandbox checks passed.` — 13/13 PASS, gồm cả "Cannot read project files" và "Cannot write outside workspace" (ACL Deny có hiệu lực), firewall 5 rule, TLE, giới hạn bộ nhớ, chặn process con, không ra mạng.

Smoke test dùng harness PowerShell riêng, không đi qua `ProcessRunner`/`JobObject` C#. Việc xác nhận env whitelist (T17-M1) và UI restrictions (T17-M3) dưới `CreateProcessWithLogonW` còn chờ người dùng chạy JudgeWorker từ Visual Studio và nộp 3 bài đúng (Python, C#, C++ `bits/stdc++.h`).

## 9. Audit bản sửa "BOM UTF-8 trong stdin process con" (nhánh fix/judge-stdin-bom, chưa commit)

Phạm vi: `ProcessRunner.cs` (`StartWithoutStdinPreamble`, `EnsureConsoleInputEncodingHasNoPreamble`, `WithoutPreamble`), `LocalSandboxSession.cs:131-137`, test `ProcessRunnerStdinEncodingTests.cs`. Chỉ đọc code. Không chạy test hay worker; bằng chứng chạy thật (#33 Python, #34 C++, #35 C#, đều Accepted 5/5 dưới brik-runner; 75/75 test Judge) là do người dùng báo lại, chưa được tôi tái kiểm.

### 9.1 Kiểm (1): tác dụng phụ toàn cục của `Console.InputEncoding`

- Nội dung thay đổi: cùng code page (65001), chỉ bỏ preamble. `SetConsoleCP` nhận lại đúng giá trị cũ nên không đổi hành vi nhập của console; setter còn reset `Console.In` (nếu đã tạo). Worker không đọc `Console.In` (grep chỉ có ProcessRunner đụng `Console.InputEncoding`), nên không ảnh hưởng. Chấp nhận. Giữ lại thay vì khôi phục là hợp lý (khôi phục sẽ tái kích hoạt lỗi ở lần start sau).
- Thread-safety: check-then-set và `Process.Start` nằm chung `lock (StdinEncodingGate)`, không có `await` bên trong; đủ để hai slot không đua nhau. Không có lock nào khác lấy theo thứ tự ngược, nên không có nguy cơ deadlock. `Console` tự có lock nội bộ cho getter/setter. Đạt.
- Chi phí: mọi lần start (compile, run, mọi slot) bị tuần tự hóa qua lock, kể cả thời gian `CreateProcessWithLogonW`/seclogon (có thể hàng chục đến vài trăm ms). Chỉ ảnh hưởng thông lượng khi chấm song song nhiều slot, không ảnh hưởng đúng đắn. Info (N12): nếu cần, chỉ giữ lock quanh phần chuẩn hóa, nhưng khi đó phải đảm bảo không ai set lại encoding, nên giữ nguyên là đơn giản nhất.
- Đường không có console (worker chạy như service/redirect, hoặc test host): getter trả encoding mặc định (ANSI, thường không preamble) nên thoát sớm, không đụng setter. Nếu rơi vào nhánh có preamble mà không có console thật thì `SetConsoleCP` ném `IOException`, bị bắt và đổi thành `InvalidOperationException` (fail-closed). Không tạo lỗ hổng.
- Test chạy dưới host của xUnit thay đổi `Console.InputEncoding` của process test (global, không khôi phục): vô hại nhưng nên có chú thích trong test nếu chưa có.
- Lưu ý đúng đắn (không phải bảo mật): với console code page không phải Unicode (ví dụ 437/1252), stdin của process con vẫn đi qua encoding đó nên ký tự không ASCII trong test có thể bị thay bằng `?`. Chỉ ảnh hưởng test có Unicode; ghi hạn chế.

### 9.2 Kiểm (2): fail-closed

Đúng. Ba nhánh đều ném `InvalidOperationException` trước `process.Start()` (encoding lạ có preamble như UTF-7/BOM-ful lạ, setter lỗi, hoặc kiểm tra lại sau khi set vẫn còn preamble), nên không bao giờ chạy với stdin có thể bị chèn byte. Ngoại lệ đi qua cùng đường như N1 (6.3): `using (session)` dọn/quarantine slot, `JudgeService` đánh InternalError, không kẹt Running. Thông điệp chỉ chứa `WebName`, không có dữ liệu user. Đạt.

### 9.3 Kiểm (3): log stderr cho mọi exit khác 0

| ID | Mức | file:dòng | Mô tả và đề xuất |
|---|---|---|---|
| N11 | Low | `LocalSandboxSession.cs:134-137` | Trước đây stderr chỉ được log khi exit là mã hạ tầng (N1). Nay log cho MỌI exit khác 0 không timeout, ở mức Information. Kịch bản: user nộp code đọc stdin (là input test đang chạy, kể cả test ẩn), in ra stderr rồi `exit(1)`; 300 ký tự đầu vào dòng log console của worker. Mỗi lần chạy lộ tối đa 300 ký tự của test đó. Phạm vi: log chỉ ở máy chạy worker, user web không đọc được, người đọc log là chủ máy vốn có sẵn DB chứa test ẩn; còn user không có kênh nào lấy lại được log. Vì vậy chỉ là rò rỉ cục bộ, Low (không còn là bí mật so với người vận hành). Log injection đã chặn: `StderrHead` thay mọi ký tự điều khiển và U+2028/2029 bằng khoảng trắng, cắt 300, bỏ đường dẫn slot/judge root, nên không tạo được dòng log giả |

Đề xuất (chọn một, theo KISS): (a) giữ nguyên và ghi vào phần hạn chế của báo cáo (đủ cho demo cục bộ, đang rất hữu ích để chẩn đoán RE kiểu #30-#32); hoặc (b) chỉ log hex exit code + slot + thời gian ở mức Information, còn stderr chỉ log khi `TraceSwitch`/cấu hình `Judge:LogStderr` bật (hoặc chỉ cho compile và mã hạ tầng như trước). Nếu worker sau này chạy cho người khác và log được đẩy đi nơi khác (file chia sẻ, dịch vụ log) thì bắt buộc chuyển sang (b). Mật khẩu runner không ở env hay đường dẫn nên không lọt qua stderr.

### 9.4 Kiểm (4): cập nhật trạng thái T17-M1 và T17-M3

Theo kết quả người dùng báo: worker thật có credentials `brik-runner` (CreateProcessWithLogonW) chấm Python #33, C++ #34 (`bits/stdc++.h`, qua chuỗi cc1plus/as/ld) và C# #35 (csc) đều Accepted 5/5. Điều này là bằng chứng chạy thật cho cả hai mục, đúng các điểm mà 7.1 và 7.2 yêu cầu kiểm.

- T17-M1 (env whitelist): ĐÃ SỬA và ĐÃ KIỂM dưới runner thật (g++, csc, python, main.exe đều chạy được với env tối thiểu).
- T17-M3 (UI restrictions): ĐÃ SỬA và ĐÃ KIỂM dưới runner thật; không gặp `0xC0000142` với `HANDLES`/`DESKTOP`, rủi ro khả dụng đã nêu ở 7.2 không xảy ra cho cả ba ngôn ngữ.
- Giới hạn của bằng chứng: chỉ từ một shell cp65001, một máy, 3 bài mẫu; mọi con số do người dùng báo, tôi chưa tái kiểm. Chưa có canary khởi động tự động (khuyến nghị ở 6.4 còn mở).

### 9.5 Số còn mở sau bản sửa này

Critical 0, High 0, Medium 1 (N2), Low 14 (T17-L2, L4, L5; T20-L4; T23-L2, L5; T29-L5; N3, N4, N6, N7, N8, N9, N11; đã đếm lại theo danh sách). T17-M1 và T17-M3 chuyển sang ĐÃ SỬA và ĐÃ KIỂM. N5, N10, N12 là Info.
