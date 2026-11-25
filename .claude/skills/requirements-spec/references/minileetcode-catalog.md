# Danh mục yêu cầu tham chiếu — hệ thống online judge (bản Web Forms)

Dùng để đối chiếu, **không** tự động thêm vào đặc tả nếu tài liệu nguồn không yêu cầu. Mục nào không có trong nguồn thì đưa vào "Câu hỏi mở" hoặc "Out of scope".

## Account & User (Must)
- Đăng ký: email và username là duy nhất, mật khẩu tối thiểu 8 ký tự.
- Đăng nhập: Forms Authentication cookie, có tùy chọn "Ghi nhớ đăng nhập" (persistent cookie, thời hạn giới hạn).
- Đăng xuất (`FormsAuthentication.SignOut()` + `Session.Abandon()`).
- Phân quyền User / Admin. Thư mục `/Admin` chặn bằng `Web.config`.
- Xem hồ sơ: số bài đã AC theo độ khó, tỉ lệ AC. Đổi mật khẩu.
- Khóa tài khoản: user bị khóa không đăng nhập được, phiên đang mở bị hủy ở request kế tiếp.

## Problem (Must)
- Danh sách bài: phân trang (DataPager), lọc theo độ khó, tag, trạng thái (đã giải/chưa), tìm theo tiêu đề. Bộ lọc nằm trên query string để chia sẻ link được.
- Chi tiết bài: tiêu đề, slug, mô tả (Markdown), ràng buộc, ví dụ, giới hạn thời gian/bộ nhớ, tag, hàm mẫu theo ngôn ngữ.
- Admin: tạo/sửa/xóa mềm bài, vòng đời Draft → Published → Archived.
- Invariant: chỉ Published được khi có ≥ 1 test mẫu và ≥ 1 test ẩn.

## Test case (Must)
- Admin CRUD test case (input, expected output, IsHidden, thứ tự).
- Test mẫu hiển thị trong đề. Test ẩn không bao giờ hiện ra ở trang/DTO của user.
- Giới hạn kích thước input/output (ví dụ 1MB), cấu hình `maxRequestLength` tương ứng.

## Submission & Judge (Must)
- Nộp code: chọn ngôn ngữ trong danh sách hỗ trợ, giới hạn độ dài code (64KB).
- Chấm bất đồng bộ: Pending → Running → kết quả cuối. Trang kết quả tự làm mới (UpdatePanel + Timer) cho tới khi xong.
- Verdict: Accepted, Wrong Answer, Time Limit Exceeded, Memory Limit Exceeded, Runtime Error, Compilation Error, Internal Error.
- Lưu: thời gian chạy lớn nhất, số test qua / tổng.
- Xem lịch sử submission của mình, xem chi tiết (code, verdict, test sai đầu tiên nếu là test mẫu).
- "Chạy thử" với test mẫu, không tính vào thống kê — Should.

## Thống kê & Leaderboard (Should)
- Bảng xếp hạng theo điểm (Easy 1 · Medium 2 · Hard 3). Hòa điểm thì xếp theo thời điểm đạt điểm sớm hơn.
- Tỉ lệ AC của mỗi bài (acceptance rate). % nhanh hơn các bài nộp AC cùng ngôn ngữ.

## Cộng đồng (Could)
- Bình luận theo bài: ai cũng xem được, chỉ người đã AC mới được viết. Trả lời 1 cấp, sửa/xóa bình luận của mình, like.
- Editorial/lời giải mẫu, chỉ xem được sau khi AC.

## Out of scope thường gặp
- Contest có thời gian, rating Elo, premium/thanh toán, chat realtime (SignalR), phát hiện đạo code, đăng nhập mạng xã hội.

## NFR gợi ý (đã định lượng)
| Loại | Gợi ý |
|---|---|
| Bảo mật judge | Job Object: RAM 256MB, 1 process khi chạy, timeout mặc định 2s/test; chạy dưới tài khoản quyền thấp, không đọc được thư mục project, không có mạng |
| Rate limit | Nộp bài ≤ 5 lần/phút/user; đăng nhập sai ≤ 5 lần/15 phút/tài khoản và ≤ 20 lần/phút/IP |
| Hiệu năng | Trang danh sách bài p95 ≤ 500ms; verdict có trong ≤ 10s với ≤ 20 test; ViewState ≤ 10KB/trang |
| Độ tin cậy | Lỗi khi chấm một submission → `InternalError`, worker không dừng; restart worker thì job dở được chấm lại |
| Khả dụng | Giao diện responsive (Bootstrap), hoạt động trên Chrome/Edge/Firefox mới nhất |
| Kiểm thử | Coverage Domain + Application ≥ 70%; có checklist kiểm thử thủ công cho mỗi trang |

## Domain model tham chiếu
```mermaid
classDiagram
  class BaseEntity { <<abstract>> +int Id +DateTime CreatedAt }
  class User { +string UserName +string Email -string PasswordHash +Role Role +bool IsLocked }
  class Problem { +string Title +string Slug +Difficulty Difficulty +int TimeLimitMs +int MemoryLimitMb +ProblemStatus Status +Publish() +AddTestCase() }
  class TestCase { +string Input +string ExpectedOutput +bool IsHidden +int Order }
  class Tag { +string Name }
  class Submission { +Language Language +string SourceCode +SubmissionKind Kind +SubmissionStatus Status +Verdict? Verdict +StartJudging() +Complete() }
  class Comment { +string Body +int? ParentId +Edit() +Delete() }
  class ICodeRunner { <<interface>> +StartAsync() }
  BaseEntity <|-- User
  BaseEntity <|-- Problem
  BaseEntity <|-- TestCase
  BaseEntity <|-- Submission
  BaseEntity <|-- Comment
  Problem "1" *-- "many" TestCase
  Problem "many" -- "many" Tag
  User "1" --> "many" Submission
  Problem "1" --> "many" Submission
  Problem "1" --> "many" Comment
```
