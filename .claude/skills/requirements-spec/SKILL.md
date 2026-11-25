---
name: requirements-spec
description: Đọc tài liệu/đề bài (PDF, docx, ghi chú, rubric giảng viên) và viết đặc tả cho BRIK (Mini LeetCode trên ASP.NET Web Forms) — SRS, user story, use case, acceptance criteria, sơ đồ trang (site map), domain model, ma trận truy vết. Dùng khi người dùng nói "viết đặc tả", "phân tích yêu cầu", "use case", "user story", "SRS", "đọc tài liệu này rồi...", "lên backlog", "sơ đồ trang".
---

# Phân tích yêu cầu & viết đặc tả

Tài liệu tham khảo:
- `references/srs-template.md` – khung SRS đầy đủ (copy rồi điền).
- `references/minileetcode-catalog.md` – danh mục yêu cầu chuẩn của một hệ thống online judge, dùng để đối chiếu và phát hiện thiếu sót.

## Bước 1 — Thu thập & trích xuất

1. Đọc **toàn bộ** nguồn được cung cấp (PDF dùng skill `pdf`, docx dùng skill `docx`). Không tóm tắt chỉ dựa trên tên file.
2. Trích từng câu yêu cầu thành bảng thô, giữ nguyên nguồn:

| # | Trích dẫn nguyên văn | Nguồn (file/trang) | Loại (F/NF/Ràng buộc) |
|---|---|---|---|

3. Phân loại:
   - **F** (Functional): hệ thống *làm gì*, thường có động từ hành động ("cho phép nộp bài").
   - **NF** (Non-functional): *làm tốt đến mức nào*, như hiệu năng, bảo mật, khả dụng.
   - **Ràng buộc**: công nghệ (Web Forms, .NET Framework 4.7.2, SQL Server), deadline, quy định môn học (Master Page, server control, Validation Controls, Session, có UML, có test...).

Hành vi luôn được mô tả bằng "trang .aspx + hành động (nút/postback/query string) + thông báo/trạng thái trên giao diện", không mô tả bằng endpoint/mã HTTP.

## Bước 2 — Phát hiện mơ hồ (bắt buộc)

Đánh dấu một yêu cầu là **mơ hồ** khi gặp một trong các dấu hiệu sau, và đưa nó vào mục *Câu hỏi mở* thay vì tự đoán:

| Dấu hiệu | Ví dụ | Câu hỏi cần đặt |
|---|---|---|
| Tính từ không đo được | "nhanh", "thân thiện", "bảo mật" | Ngưỡng cụ thể là bao nhiêu? |
| Thiếu actor | "có thể xóa bài" | Ai được xóa? |
| Thiếu số lượng/giới hạn | "hỗ trợ nhiều ngôn ngữ" | Những ngôn ngữ nào, tối thiểu mấy? |
| Có "v.v." hoặc "và các chức năng khác" | | Liệt kê đầy đủ được không? |
| Mâu thuẫn giữa 2 nguồn | Đề bài yêu cầu SQL Server, slide môn học dùng Access | Ưu tiên nguồn nào? |

Nếu người dùng muốn đi tiếp ngay, ghi **giả định** rõ ràng (`GĐ-01: Giả định chỉ hỗ trợ C#, Python 3, C++`) và đánh dấu để xác nhận sau.

## Bước 3 — Actor, phạm vi & sơ đồ trang

Actor mặc định: `Guest`, `User`, `Admin`, `System/Judge` (actor hệ thống = `BRIK.JudgeWorker`). Vẽ use case diagram bằng Mermaid `flowchart LR`.

Xác định **phạm vi**: liệt kê rõ *In scope* / *Out of scope* (ví dụ contest thời gian thực, thanh toán, chat realtime là Out of scope).

Lập **sơ đồ trang** (đặc thù Web Forms) để mỗi use case gắn với một trang:

| Trang | Actor | Hành động chính (nút/postback) | Use case |
|---|---|---|---|
| `/Problems/Detail.aspx?slug=` | Guest/User | Chạy thử, Nộp bài, Bình luận | UC-03, UC-04 |

## Bước 4 — Viết User Story & kiểm tra INVEST

Mẫu:
```
US-<số> [<Module>] <tiêu đề>
Là <actor>, tôi muốn <hành động> để <giá trị>.
Acceptance criteria:
  AC1 Given <ngữ cảnh> When <hành động trên trang X> Then <kết quả quan sát được trên giao diện/DB>
  AC2 ...
Ưu tiên: Must | Should | Could | Won't   Ước lượng: 1/2/3/5/8 điểm
Phụ thuộc: US-xx
```

Mỗi story phải qua checklist **INVEST**. Story nào trượt thì xử lý theo bảng:

| Tiêu chí | Kiểm tra | Nếu trượt |
|---|---|---|
| Independent | Có làm được mà không chờ story khác? | Ghi `Phụ thuộc`, hoặc gộp |
| Negotiable | Không mô tả chi tiết control/code | Bỏ chi tiết cài đặt |
| Valuable | Actor nhận được giá trị gì? | Viết lại vế "để ..." |
| Estimable | Ước lượng được? | Tách spike nghiên cứu |
| Small | ≤ 8 điểm | Tách theo luồng (happy path / lỗi) hoặc theo CRUD |
| Testable | Mỗi AC có kết quả quan sát được | Thêm số liệu, thông báo lỗi cụ thể, trạng thái |

**Ưu tiên MoSCoW cho đồ án**: Must = tiêu chí chấm điểm bắt buộc + luồng chính "xem bài → nộp → nhận verdict" + đăng nhập/phân quyền. Should = thống kê, lọc tag, leaderboard. Could = bình luận, editorial. Won't = contest, realtime.

## Bước 5 — Use case chi tiết (cho các US mức Must)

Dùng bảng UC trong `references/srs-template.md` mục 4. Mỗi luồng thay thế/ngoại lệ phải ánh xạ tới **một thông báo/trạng thái cụ thể trên giao diện**. Ví dụ: `E3: code > 64KB → ValidationSummary hiện "Mã nguồn tối đa 64KB", không tạo Submission`, hoặc `E4: không phải chủ submission → trang 404`.

## Bước 6 — Domain model

1. Gạch chân danh từ trong US/UC để tìm ứng viên class, và động từ để tìm ứng viên method.
2. Loại những danh từ chỉ là thuộc tính. Ví dụ "độ khó" là enum `Difficulty`, không phải class.
3. Xác định quan hệ, bội số (1–n, n–n) và aggregate root. Ví dụ `Problem` sở hữu `TestCase`, còn `Submission` là aggregate riêng, chỉ tham chiếu `ProblemId`.
4. Vẽ `classDiagram` Mermaid, thể hiện kế thừa (`BaseEntity`), interface (`ICodeRunner`) và enum.
5. Viết invariant cho từng aggregate, ví dụ "Problem chỉ Publish được khi có ≥ 1 test mẫu và ≥ 1 test ẩn".

## Bước 7 — Ánh xạ sang kiến trúc & truy vết

Lập **ma trận truy vết** để yêu cầu nào cũng có chỗ cài đặt và có test:

| Yêu cầu | US/UC | Domain | Application | Trang .aspx | Test |
|---|---|---|---|---|---|
| F-05 Nộp bài | US-07, UC-03 | `Submission.Create` | `SubmissionService.SubmitAsync` | `/Problems/Detail.aspx` (btnSubmit) | `SubmissionServiceTests` |

Yêu cầu nào còn thiếu cột thì báo người dùng.

## Bước 8 — Tự kiểm tra trước khi giao

- [ ] Đã đối chiếu `references/minileetcode-catalog.md`: các mục *Must* trong catalog đều được nhắc tới (có trong scope, hoặc ghi rõ Out of scope).
- [ ] Không còn tính từ không đo được trong NFR.
- [ ] Mọi US Must có ≥ 2 AC (1 happy path, 1 lỗi).
- [ ] Mọi use case đều gắn với một trang trong sơ đồ trang.
- [ ] Câu hỏi mở và giả định được liệt kê riêng.
- [ ] Ngôn ngữ: tiếng Việt, thuật ngữ kỹ thuật giữ tiếng Anh.

## Đầu ra

Lưu vào `docs/specs/`: `SRS.md` (theo template), `user-stories.md`, `site-map.md`, `domain-model.md`, `traceability.md`.
Cuối câu trả lời: tóm tắt số US theo mức ưu tiên và danh sách câu hỏi mở.
