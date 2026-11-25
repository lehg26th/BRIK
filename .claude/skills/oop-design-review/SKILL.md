---
name: oop-design-review
description: Rà soát và cải thiện thiết kế hướng đối tượng (4 tính chất OOP, SOLID, code smell — kể cả "fat code-behind" của Web Forms, design pattern, sơ đồ lớp UML) cho code C# 7.3 của BRIK, và viết phần thiết kế cho báo cáo đồ án. Dùng khi người dùng hỏi "review OOP", "áp dụng SOLID", "design pattern nào", "refactor", "code-behind dài quá", "vẽ class diagram", "sequence diagram", "viết phần thiết kế trong báo cáo".
---

# Review thiết kế OOP

Tài nguyên:
- `references/smell-catalog.md` – bảng smell → nguyên tắc bị vi phạm → refactoring, có ví dụ C# 7.3 trước/sau, gồm cả các smell riêng của Web Forms.
- `references/patterns-minileetcode.md` – cài đặt mẫu các pattern dùng trong BRIK (Strategy, Factory, Template Method, Domain Event, Specification, Repository, Decorator), viết bằng C# 7.3.

## Chế độ hoạt động

| Yêu cầu | Chế độ |
|---|---|
| "review", "code này ổn chưa", "refactor" | **A. Review code** |
| "nên dùng pattern gì", "thiết kế phần X thế nào" | **B. Tư vấn thiết kế** |
| "vẽ sơ đồ", "viết báo cáo phần thiết kế" | **C. Tài liệu cho báo cáo** |

## A. Review code

1. **Xác định phạm vi**: file/thư mục người dùng chỉ định, mặc định là code thay đổi gần nhất. Đọc cả interface, class gọi tới, và cặp `.aspx` + `.aspx.cs` để hiểu ngữ cảnh.
2. **Quét theo thứ tự** (heuristic chi tiết trong `references/smell-catalog.md`):
   1. Ranh giới layer & Web Forms: code-behind chứa nghiệp vụ/truy vấn EF, entity bind thẳng lên control, `Session` dùng như biến toàn cục, `static` field trong page.
   2. Đóng gói: public setter, collection mutable lộ ra, logic trạng thái nằm ngoài entity.
   3. Trừu tượng: class phụ thuộc trực tiếp vào lớp hạ tầng cụ thể (`new AppDbContext()`, `new LocalProcessCodeRunner()` trong service/page).
   4. Kế thừa: kế thừa chỉ để tái dùng code (`BasePage` phình to thành God class), override ném `NotSupportedException`, cây kế thừa > 2 tầng (không tính `System.Web.UI.Page`).
   5. Đa hình: `switch`/`if-else` theo kiểu/enum lặp lại ở ≥ 2 nơi.
   6. SOLID: kiểm tra từng chữ theo bảng đo dưới.
3. **Đo nhanh** (dùng làm bằng chứng, không phải luật cứng):

| Chỉ số | Ngưỡng cảnh báo | Gợi ý nguyên tắc |
|---|---|---|
| Số dependency inject vào constructor | > 5 | SRP |
| Độ dài method | > 30 dòng | SRP / Extract Method |
| Độ dài event handler trong code-behind | > 20 dòng | Tách layer → Application service |
| Số method public của interface | > 7 | ISP |
| Số nhánh `switch` theo cùng enum ở nhiều file | ≥ 2 nơi | OCP → Strategy |
| Độ sâu kế thừa (không tính Page/UserControl) | > 2 | Composition over inheritance |
| Tham số method | > 4 | Introduce Parameter Object |

4. **Phân loại mức độ**:
   - **Cao**: phá vỡ invariant (dữ liệu sai được), vi phạm ranh giới layer, lỗ hổng bảo mật do thiết kế (ví dụ kiểm tra quyền chỉ nằm ở code-behind).
   - **Trung bình**: vi phạm SOLID gây khó mở rộng/kiểm thử.
   - **Thấp**: đặt tên, trùng lặp nhỏ.
5. **Báo cáo** theo mẫu, sắp xếp Cao → Thấp, tối đa khoảng 10 mục quan trọng nhất:
   ```
   [Cao] BRIK/Problems/Detail.aspx.cs:58
   Vi phạm: SRP + ranh giới layer — btnSubmit_Click tự kiểm tra độ dài code, tạo Submission và gọi db.SaveChanges()
   Hậu quả: không unit test được, luật 64KB bị lặp lại ở trang Chạy thử
   Đề xuất: chuyển xuống SubmissionService.SubmitAsync, trang chỉ gọi service và hiển thị Result
   <đoạn code sau khi sửa, ngắn gọn, C# 7.3>
   ```
6. **Không** đề xuất pattern khi không có vấn đề cụ thể đi kèm. YAGNI: một `if` đơn giản không cần Strategy.
7. Nếu người dùng đồng ý sửa: refactor từng bước nhỏ, giữ nguyên hành vi, và sau mỗi bước chạy build (MSBuild) + `dotnet test`.

## B. Tư vấn thiết kế

1. Diễn đạt lại vấn đề thành **lực tác động**: cái gì hay thay đổi, cái gì cần cố định, cần test gì.
2. Chọn pattern theo bảng quyết định:

| Lực tác động | Pattern |
|---|---|
| Nhiều thuật toán thay thế được, chọn lúc chạy (ngôn ngữ, cách so output) | Strategy |
| Tạo object phụ thuộc tham số/cấu hình | Factory |
| Quy trình cố định, một vài bước khác nhau | Template Method |
| Một sự kiện kéo theo nhiều phản ứng độc lập (thống kê, leaderboard) | Domain Event / Observer |
| Điều kiện lọc kết hợp linh hoạt | Specification |
| Tách nghiệp vụ khỏi truy cập dữ liệu | Repository + Unit of Work |
| Thêm hành vi xuyên suốt (log, cache) mà không sửa class gốc | Decorator |
| Trạng thái có luật chuyển phức tạp | State (hoặc method guard trong entity nếu đơn giản) |
| Phần UI lặp lại ở nhiều trang (badge độ khó, editor, danh sách bình luận) | User Control `.ascx` (composition) |

3. Trình bày ≤ 2 phương án, nêu đánh đổi và **chốt một khuyến nghị**.
4. Lấy code khung từ `references/patterns-minileetcode.md`, điều chỉnh theo code hiện có.

## C. Tài liệu cho báo cáo

1. **Sơ đồ lớp**: Mermaid `classDiagram`, chia theo layer hoặc theo aggregate. Thể hiện:
   - `<<interface>>`, `<<abstract>>`, `<<enumeration>>`.
   - Quan hệ: kế thừa `<|--`, hiện thực `<|..`, composition `*--`, aggregation `o--`, association `-->`, dependency `..>`, kèm bội số.
   - Chỉ thuộc tính/method quan trọng, ký hiệu `+` `-` `#`.
2. **Sơ đồ tuần tự** cho luồng chính "Nộp bài → Chấm → Verdict" bằng `sequenceDiagram`: Browser → `Detail.aspx` (postback) → `SubmissionService` → `ISubmissionRepository`/`IUnitOfWork` → DB ← `JudgeWorker` → `JudgeService` → `ICodeRunner` (`LocalProcessCodeRunner` → process con trong Job Object); và `Submissions/Detail.aspx` (UpdatePanel + Timer) đọc lại trạng thái.
3. **Bảng ánh xạ OOP** (phần giảng viên thường chấm):

| Khái niệm | Vị trí trong code | Giải thích |
|---|---|---|
| Đóng gói | `Submission` (setter private, `Complete()`) | Trạng thái chỉ đổi qua method có kiểm tra invariant |
| Trừu tượng | `ICodeRunner`, `IProblemRepository` | Application không biết Job Object/process/EF6 |
| Kế thừa | `BaseEntity` → `Problem`, `Submission`; `BasePage` → các trang | Dùng chung Id/CreatedAt/domain events; dùng chung xử lý lỗi/thông báo |
| Đa hình | `PythonProfile`, `CppProfile` : `ILanguageProfile`; `ExactMatchJudge` : `JudgeTemplate` | Judge gọi cùng interface, hành vi khác nhau |

4. **Bảng pattern**: tên – vấn đề giải quyết – class tham gia – lợi ích – đánh đổi.
5. **Bảng SOLID**: mỗi nguyên tắc một ví dụ cụ thể có đường dẫn file.
6. Viết bằng tiếng Việt, văn phong báo cáo, mỗi khẳng định dẫn chứng bằng class/file thật trong repo. Không mô tả class chưa tồn tại như thể đã có; nếu là đề xuất thì ghi "(đề xuất)".
