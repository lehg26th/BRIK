# Checklist thủ công T17: Job Object + ProcessRunner (sandbox có tài khoản brik-runner)

Điều kiện: đã chạy `setup-local-judge.ps1` (PowerShell Administrator) một lần; biết mật khẩu `brik-runner`.

## Các bước
1. Mở PowerShell tại thư mục gốc repo, chạy:
   ```powershell
   Set-ExecutionPolicy -Scope Process Bypass -Force
   $pw = Read-Host -AsSecureString "brik-runner password"
   & .\.claude\skills\code-execution-sandbox\scripts\local-sandbox-smoke-test.ps1 -RunnerUser brik-runner -RunnerPassword $pw
   ```
2. Đọc kết quả từng mục và đối chiếu bảng dưới.
3. Dán toàn bộ output (không kèm mật khẩu) cho agent chính.

## Kỳ vọng
| Nhóm | Kỳ vọng |
|---|---|
| Giới hạn Job Object (RAM, số process, CPU, kill khi đóng job) | PASS |
| Chạy dưới tài khoản `brik-runner` (whoami) | PASS |
| ACL Deny: đọc thư mục project / `ConnectionStrings.config` | PASS (bị từ chối truy cập) |
| Firewall: kết nối mạng ra ngoài | PASS (bị chặn) |
| Không còn process mồ côi sau khi script kết thúc | PASS |
| Mật khẩu không xuất hiện trong output/log | Đúng |

Có mục FAIL: ghi lại tên mục và thông báo, không tự sửa ACL/firewall; báo lại để xử lý.
Chạy không kèm tài khoản (demo mode) thì các mục mạng/file FAIL là dự kiến.
