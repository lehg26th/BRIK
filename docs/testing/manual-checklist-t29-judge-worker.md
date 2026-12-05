# Checklist kiểm thử thủ công — T29 JudgeWorker (poll / claim / requeue)

`JudgeWorkerHost` nằm trong project `BRIK.JudgeWorker` (console), `BRIK.Tests` không tham chiếu được, nên phần vòng lặp, thoát và log kiểm thử thủ công tại đây. Phần claim/requeue/cấu hình đã có unit test và test `Category=Database` (`EfJudgeQueueTests`, `JudgeWorkerOptionsTests`, `JudgeWorkerRegistrationTests`, `JudgeServiceMarkInternalErrorTests`).

## Điều kiện tiên quyết

- [ ] LocalDB có database BRIK đã migrate; web chạy được (`https://localhost:44391/`), có tài khoản và ít nhất bài `two-sum` published.
- [ ] Đã chạy `setup-local-judge.ps1` bằng PowerShell Administrator (người dùng tự chạy): có `C:\brik-judge\` (Python, csc) và tài khoản `brik-runner`.
- [ ] `BRIK.JudgeWorker\AppSettings.secrets.config` (gitignored) tạo từ `AppSettings.secrets.example.config`, điền `Judge:RunnerUser` + `Judge:RunnerPassword`. Với các mục không cần cô lập có thể đặt `Judge:AllowDemoMode=true` trong `App.config` thay vì mật khẩu.
- [ ] Build Debug thành công; chạy worker: `BRIK.JudgeWorker\bin\Debug\BRIK.JudgeWorker.exe` (hoặc F5 với Multiple startup projects).
- [ ] Công cụ xem DB: `SELECT Id, Status, Verdict FROM Submissions ORDER BY Id DESC`.

## Các trường hợp

| # | Tình huống | Bước | Kết quả mong đợi | Pass? |
|---|---|---|---|---|
| 1 | Nộp bài ra Accepted (Mốc 2) | Bật web + worker. Đăng nhập, mở `two-sum`, chọn Python 3, nộp lời giải đúng | Trong vài giây worker log đã nhận job; trang lịch sử hiện **Accepted**, Passed = Total | [ ] |
| 2 | F-31 AC1: khôi phục job kẹt | Nộp bài, ngay khi DB thấy `Status = Running` thì kill worker (đóng cửa sổ/Task Manager). Khởi động lại worker | Log có đúng dòng `Requeued 1 stuck submission(s).`; sau đó submission được chấm và cuối cùng có verdict (Status Completed) | [ ] |
| 3 | F-31 AC2: không job kẹt | Đảm bảo không có submission `Running`, khởi động worker | **Không** có dòng `Requeued ... stuck ...` | [ ] |
| 4 | F-32: banner DEMO MODE | Bỏ credentials, đặt `Judge:AllowDemoMode=true`, khởi động | Có cảnh báo `DEMO MODE: ...` rõ ràng và dòng `DEMO MODE: submissions run as <user>`. Có credentials thì không có banner | [ ] |
| 5 | Thiếu credentials, không bật demo | Bỏ credentials, `AllowDemoMode` không đặt/false | Worker không chạy, in lỗi cấu hình, exit code **1** (`echo %ERRORLEVEL%`) | [ ] |
| 6 | Hai instance | Giữ worker 1 đang chạy, mở worker 2 | Instance 2 in `Another BRIK.JudgeWorker instance is already running...` và thoát exit code **2**; instance 1 không bị ảnh hưởng | [ ] |
| 7 | Mất kết nối DB | Khi worker chạy, dừng LocalDB (`sqllocaldb stop MSSQLLocalDB`) | Worker log lỗi, **không crash**, retry với backoff (khoảng cách giữa các lần tăng dần). Bật lại LocalDB (`sqllocaldb start`) thì worker tự chạy tiếp và chấm được bài mới | [ ] |
| 8 | Ctrl+C khi đang chấm | Nộp bài có thời gian chạy lâu (ví dụ vòng lặp ngủ vài giây), khi đang `Running` nhấn Ctrl+C một lần | Log `Stop requested: no new submission is claimed; running jobs are cancelled and put back to Pending. Press Ctrl+C again to force exit.`; job dở được trả về `Pending` (log `Requeued 1 unfinished submission(s) on shutdown.`), không còn `Running` trong DB; exit code 0 | [ ] |
| 9 | NF-19: không mất job | Tắt worker. Nộp 3 bài. Bật worker lại | Cả 3 được chấm hết (không bài nào kẹt Pending/Running), theo thứ tự Id tăng dần | [ ] |
| 10 | Cấu hình sai `Judge:PollIntervalMs` | Lần lượt đặt `abc`, `99`, `60001` trong `App.config` | Mỗi lần worker in lỗi cấu hình và thoát exit code **1**, không chạm DB | [ ] |
| 11 | `PollIntervalMs` biên hợp lệ | Đặt `100`, rồi `60000` | Worker khởi động bình thường (với 60000 bài mới có thể chờ tới ~60 giây mới được nhận) | [ ] |
| 13 | Orphan: DB chết khi đang chấm | Nộp bài chạy lâu (vài chục giây). Khi worker đang chấm (`Running`), chạy `sqllocaldb stop MSSQLLocalDB`. Chờ job báo lỗi, rồi `sqllocaldb start MSSQLLocalDB`. **Lưu ý:** LocalDB tự khởi động lại khi có kết nối mới, nên `sqllocaldb stop` không giữ DB chết được (đã thử 05/12: bài vẫn lưu được). Cách tái hiện được: `ALTER DATABASE BRIK SET OFFLINE WITH ROLLBACK IMMEDIATE` khi đang chấm, chờ job xong, rồi `ALTER DATABASE BRIK SET ONLINE`. | Worker không crash; sau khi DB về, log có `Requeued N orphaned submission(s).` hoặc bài được chấm lại; không có submission nào kẹt `Running` / "Đang chấm..." vĩnh viễn | [ ] |
| 12 | Web không claim được | Chạy web một mình (không worker), nộp bài | Submission nằm ở `Pending`, không bao giờ chuyển `Running` | [ ] |

## Đã kiểm thật

Ngày 2026-12-05, do agent chính thực hiện:
- Smoke test với `-RunnerUser`: 13/13 PASS.
- Nộp Python two-sum: Accepted 5/5.
- Kill cứng worker giữa chừng, khởi động lại: log `Requeued 1 stuck submission(s).`, bài được chấm lại và ra TLE.

## Ghi chú khi thực hiện

- Mục 7 và 8 làm trên LocalDB cá nhân, không làm trên DB dùng chung.
- Nếu một mục FAIL, ghi lại log console nguyên văn và `SELECT` trạng thái submission để báo lại.
