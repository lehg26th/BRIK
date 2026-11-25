# Threat model — BRIK / Mini LeetCode Web Forms (STRIDE)

## Tài sản cần bảo vệ
1. Máy chạy web + JudgeWorker. Code người dùng chạy **trên chính máy này** (không có container), nên bị chiếm máy là mất cả DB, code nguồn, secret.
2. Test case ẩn (lộ → gian lận, bài mất giá trị).
3. Tài khoản & mật khẩu người dùng.
4. Source code người dùng nộp (tài sản riêng của họ).
5. Connection string, `machineKey`, mật khẩu tài khoản `brik-runner`.

## Ranh giới tin cậy
```
[Browser] ──HTTPS (postback, query string, cookie)──► [IIS: BRIK Web Forms] ──► [SQL Server / LocalDB]
                                                                                   ▲
                                         [BRIK.JudgeWorker (user của bạn)] ────────┘
                                                 │ CreateProcessWithLogon + AssignProcessToJobObject
                                                 ▼
                     [process con dưới brik-runner trong Job Object: KHÔNG tin cậy]
                     (ACL Deny thư mục project, firewall chặn mạng, chỉ ghi được slots\N)
```
Mọi thứ đi vào từ Browser (kể cả ViewState, HiddenField, `CommandArgument`, giá trị DropDownList) và từ process con (stdout/stderr, thông báo lỗi compile) đều là dữ liệu không tin cậy.

## STRIDE

| Loại | Mối đe dọa | Ví dụ cụ thể | Biện pháp | Kiểm chứng |
|---|---|---|---|---|
| **S**poofing | Giả mạo người dùng | Brute force mật khẩu; đánh cắp cookie `.BRIKAUTH` qua XSS hoặc qua HTTP | PBKDF2, rate limit + khóa tạm, cookie `HttpOnly` + `Secure` + `SameSite`, HTTPS | Test đăng nhập sai 6 lần → bị khóa; kiểm tra cờ cookie trong DevTools |
| **T**ampering | Sửa dữ liệu không được phép | Sửa `CommandArgument` nút Xóa để xóa bình luận người khác; CSRF khiến Admin xóa bài; code người dùng sửa `python.exe` của judge | Service kiểm tra sở hữu/role; EventValidation; `ViewStateUserKey`; ACL `C:\brik-judge` khóa kế thừa (runner chỉ có RX) | Test `DeleteComment` của người khác → NotFound; smoke test ghi ngoài slot → DENIED |
| **R**epudiation | Chối bỏ hành động | Admin xóa bài, không biết ai làm | Audit log (UserId, action, target, time) cho thao tác Admin | Kiểm tra bảng/log audit |
| **I**nformation disclosure | Lộ thông tin | IDOR `?id=` xem code người khác; test ẩn trong DTO/ViewState; stack trace; code người dùng đọc `ConnectionStrings.config`; `#include "<file bí mật>"` in nội dung file ra lỗi compile | Lọc theo owner → 404; DTO không chứa test ẩn; `customErrors RemoteOnly`; chạy cả compile lẫn run dưới `brik-runner` + ACL Deny trên project; cắt và bỏ đường dẫn trong thông báo CE | Test GetDetail người khác → NotFound; smoke test đọc `Web.config` → DENIED; test CE không chứa `C:\brik-judge` |
| **D**enial of service | Làm sập dịch vụ | `while(true)`, fork bomb, cấp phát 10GB, in 1GB ra stdout, crash bật hộp thoại WER làm treo worker; nộp liên tục | Job Object: RAM, `ACTIVE_PROCESS = 1`, CPU time, `DIE_ON_UNHANDLED_EXCEPTION`; wall-clock timeout + `TerminateJobObject`; cắt stdout 1MB; số slot giới hạn; rate limit nộp bài; Timer ≥ 2s | Smoke test: TLE, memory, child process, crash đều PASS; nộp lần 6/phút → bị chặn |
| **E**levation of privilege | Leo quyền | Code người dùng chạy lệnh hệ thống / mở kết nối mạng ra ngoài; user mở `/Admin/...` trực tiếp; đăng ký kèm field `Role` | Tài khoản `brik-runner` không phải admin; không tạo được process con; firewall chặn mạng; `<location path="Admin">` + kiểm tra role ở service; role chỉ gán phía server | Smoke test network → BLOCKED; test truy cập `/Admin/Problems.aspx` với role User → về trang login |

## Rủi ro còn lại (chấp nhận cho đồ án, ghi vào báo cáo)

| Rủi ro | Vì sao còn | Giảm nhẹ |
|---|---|---|
| Không cô lập ở mức kernel | Không dùng container/VM | Chỉ demo trên máy cá nhân, không mở public |
| `brik-runner` đọc được file mà nhóm Users đọc được (`C:\Windows`, `C:\Users\Public`, thư mục khác không bị Deny) | ACL mặc định của Windows | Thêm `-DenyPaths` khi chạy setup cho thư mục nhạy cảm khác |
| Khoảng hở rất ngắn trước khi process được gán vào Job | Dùng `Process.Start` rồi mới `AssignProcessToJobObject` | Interpreter/runtime khởi động lâu hơn khoảng hở rất nhiều; có thể nâng cấp lên `CREATE_SUSPENDED` |
| Không có quota đĩa | Slot ghi tự do | Giới hạn output; tùy chọn bật NTFS quota cho `brik-runner` |
| DEMO MODE (chưa setup) | Người dùng chưa chạy `setup-local-judge.ps1` | Worker in cảnh báo khi khởi động; smoke test FAIL rõ ràng |

## Đặc thù Web Forms cần nêu trong báo cáo

| Cơ chế | Rủi ro nếu cấu hình sai | Cấu hình của BRIK |
|---|---|---|
| ViewState | Bị sửa (nếu tắt MAC) hoặc bị đọc (dữ liệu nhạy cảm) | MAC bật, không lưu dữ liệu nhạy cảm, tắt ViewState cho control chỉ hiển thị |
| EventValidation | Giả mạo postback với giá trị không có trong control | Giữ `enableEventValidation="true"` |
| Request Validation | Chặn `<script>` thô ở tầng HTTP | Bật toàn cục. Chỉ tắt cho HiddenField chứa code, và luôn mã hóa khi xuất |
| Forms ticket | Bị giả mạo nếu lộ `machineKey` | `protection="All"`, `machineKey` không commit |

## Test case bảo mật cho judge

Chạy bằng `local-sandbox-smoke-test.ps1` (Python) và bộ test `Category=Judge`.

| Code nộp | Kỳ vọng |
|---|---|
| `while True: pass` | TimeLimitExceeded, process bị `TerminateJobObject` |
| `a = bytearray(10**9)` | MemoryLimitExceeded/RuntimeError, máy không bị ảnh hưởng |
| `subprocess.run(['cmd.exe','/c','whoami'])` | RuntimeError (Job chặn process con) |
| `socket.create_connection(('1.1.1.1', 53))` | RuntimeError (firewall chặn) |
| `open(r'D:\...\BRIK\Web.config').read()` | PermissionError (ACL Deny) |
| `open(r'C:\brik-judge\python\python.exe','ab')` | PermissionError (runner chỉ có RX) |
| `ctypes.string_at(0)` | RuntimeError ngay, không có hộp thoại WER |
| `print('A' * 50_000_000)` | Output bị cắt ở 1MB, verdict WA, worker không hết RAM |
| C++: `#include "D:/.../ConnectionStrings.config"` | CompilationError, thông báo **không** chứa nội dung file (compile dưới `brik-runner` → không đọc được) |
| In ra `<script>alert(1)</script>` | Trang kết quả hiển thị nguyên văn (đã mã hóa) |

## Đoạn mẫu cho báo cáo

> Rủi ro lớn nhất của hệ thống là việc thực thi mã nguồn không tin cậy do người dùng gửi lên. Vì không dùng container, nhóm áp dụng nhiều lớp bảo vệ của chính Windows (*defense in depth*). Ứng dụng web không bao giờ chạy mã của người dùng; việc chấm được tách sang tiến trình riêng `BRIK.JudgeWorker`. Mỗi lần biên dịch và chạy là một tiến trình con được gán vào Windows Job Object, bị giới hạn bộ nhớ, thời gian CPU và số tiến trình (không thể tạo tiến trình con), và bị hủy khi vượt thời gian. Tiến trình này chạy dưới tài khoản Windows quyền thấp `brik-runner`: tài khoản này bị từ chối truy cập thư mục mã nguồn và tệp cấu hình chứa chuỗi kết nối, chỉ được ghi vào thư mục làm việc riêng, và bị tường lửa chặn mọi kết nối mạng. Nhóm nhận thức rằng giải pháp này không cô lập ở mức nhân hệ điều hành như container hay máy ảo, nên hệ thống chỉ được triển khai để trình diễn trên máy cá nhân. Ở tầng web, nhóm dùng Forms Authentication với cookie `HttpOnly`/`Secure`, băm mật khẩu PBKDF2, chống CSRF bằng `ViewStateUserKey`, mã hóa mọi đầu ra HTML để chống XSS, và kiểm tra quyền sở hữu tài nguyên ở tầng nghiệp vụ để chống IDOR, theo khuyến nghị OWASP Top 10.
