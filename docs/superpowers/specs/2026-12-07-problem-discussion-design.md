# Thiết kế chức năng Bình luận (Discussion) cho từng bài tập

**Ngày:** 2026-12-07  
**Phạm vi:** Thêm mới khu vực bình luận (Discussion) cho `Problems/Detail.aspx` theo giao diện tham khảo MiniLeetCode, tuân thủ BR-14, BR-15, BR-16.

---

## 1. Mục tiêu & Ràng buộc

- **Mục tiêu:**
  - Mỗi bài tập (`ProblemId`) có danh sách bình luận riêng biệt; chuyển bài tập khác chỉ hiển thị bình luận của bài tập đó.
  - Chỉ người dùng đã đăng nhập và có ít nhất 1 bài nộp `Submit` đạt `Accepted` (AC) cho chính bài tập đó mới được viết bình luận, trả lời, sửa hoặc xóa (BR-14). Người chưa AC chỉ được xem.
  - Hỗ trợ tạo bình luận gốc, trả lời tối đa 1 cấp (BR-15), sửa bình luận của chính mình và xóa mềm bình luận của chính mình (hoặc Admin xóa) (BR-16). Bình luận gốc đã xóa nhưng còn trả lời sẽ hiển thị `"[đã xóa]"`.
  - Bổ sung thanh điều hướng nhanh trên `Problems/Detail.aspx`: `Trang chủ › Bài tập › <Tên bài> › Bình luận` (nhấn `Bình luận` cuộn xuống `#discussion` bên dưới phần đề bài & editor).
  - Giao diện tương đồng ảnh tham khảo: hiển thị tổng số bình luận, khung nhập bình luận (2.000 ký tự, văn bản thuần), avatar chữ cái đầu, tên người dùng, huy hiệu `(Bạn)`, thời gian đăng (kèm `đã sửa` nếu có), nút `Trả lời`, `Sửa`, `Xóa`.
- **Không nằm trong phạm vi (Non-goals):**
  - Không làm nút Like / sắp xếp theo nhiều like nhất (không thay đổi schema DB).
  - Không sửa đổi logic gốc của `Comment`, `User`, `ProblemWorkspaceQueries`, `SubmissionService`, v.v. — chỉ **thêm mới** file/class/control và **khai báo kết nối** tối thiểu tại DI, `BRIK.csproj`, và `Problems/Detail.aspx(.cs)`.
- **Ràng buộc kỹ thuật:**
  - .NET Framework 4.7.2, **C# 7.3**, ASP.NET Web Forms (`CodeBehind` mỏng, `<%#: %>` / `Literal Mode="Encode"`).
  - Mọi file mới trong `BRIK` phải khai báo trong `BRIK.csproj`.

---

## 2. Lựa chọn hướng tiếp cận (Approaches)

- **Hướng 1 — Web Forms User Control (`Controls/ProblemDiscussion.ascx`) + `CommentService` (Đã chọn):**
  - Tách UI thảo luận thành User Control đặt dưới `.brik-split-layout` trong `Problems/Detail.aspx`, dùng `Repeater` lồng (gốc → trả lời 1 cấp), Validation Controls và postback xử lý qua `CommentService`.
  - Phù hợp hoàn toàn với chuẩn đồ án Web Forms, tận dụng sẵn HTML encoding và Anti-CSRF của Web Forms.
- **Hướng 2 — `.ashx` / `[WebMethod]` + JavaScript render DOM (Loại):**
  - Trái với quy ước Web Forms của BRIK, phải tự xử lý HTML escaping (rủi ro XSS) và CSRF thủ công.

---

## 3. Thiết kế chi tiết các lớp (chỉ thêm mới + khai báo chạy)

### 3.1. `BRIK.Application` (thêm thư mục `Comments/` + `Abstractions/ICommentReadStore.cs`)
- `ICommentReadStore`:
  - `Task<CommentThreadDto> GetThreadAsync(int problemId, int? currentUserId, CancellationToken cancellationToken)`
- DTOs:
  - `CommentThreadDto`: `ProblemId`, `TotalCount` (số bình luận chưa xóa), `RootComments` (`IReadOnlyList<CommentItemDto>`).
  - `CommentItemDto`: `Id`, `ProblemId`, `AuthorId`, `AuthorName`, `AuthorInitials`, `ParentId`, `Body`, `IsDeleted`, `CreatedAt`, `EditedAt`, `IsOwnComment`, `CanEdit`, `CanDelete`, `Replies` (`IReadOnlyList<CommentReplyDto>`).
  - `CommentReplyDto`: tương tự cho trả lời cấp 1 (`Id`, `ParentId`, `AuthorId`, `AuthorName`, `AuthorInitials`, `Body`, `CreatedAt`, `EditedAt`, `IsOwnComment`, `CanEdit`, `CanDelete`).
- `ICommentService` & `CommentService`:
  - Phụ thuộc: `ICommentRepository`, `ISubmissionRepository`, `IProblemRepository`, `ICommentReadStore`, `IUnitOfWork`, `ICurrentUser`, `IClock`, `IRateLimiter`.
  - `GetThreadAsync(int problemId, CancellationToken ct)`: trả về `CommentThreadViewDto` gồm `Thread`, `IsAuthenticated`, `CanComment` (`IsAuthenticated && HasAcceptedSubmitAsync`), `CurrentUserInitials`.
  - `CreateAsync(int problemId, string body, CancellationToken ct)`: kiểm tra đăng nhập, kiểm tra `Problem` tồn tại & `Published`, kiểm tra `HasAcceptedSubmitAsync` (BR-14), rate limit (`comment:user:{id}`, 5 lần/phút), gọi `Comment.Create`, `Add`, `SaveChangesAsync`.
  - `ReplyAsync(int parentCommentId, string body, CancellationToken ct)`: lấy comment cha, kiểm tra `HasAcceptedSubmitAsync(userId, parent.ProblemId)` (BR-14), rate limit, gọi `parent.Reply(...)` (BR-15), `Add`, `SaveChangesAsync`.
  - `EditAsync(int commentId, string body, CancellationToken ct)`: lấy comment, gọi `comment.Edit(userId, body, now)` (BR-16), `SaveChangesAsync`.
  - `DeleteAsync(int commentId, CancellationToken ct)`: lấy comment, gọi `comment.Delete(userId, _currentUser.IsAdmin)` (BR-16), `SaveChangesAsync`.
- Khai báo trong `BRIK.Application/DependencyInjection.cs`: đăng ký `ICommentService -> CommentService`.

### 3.2. `BRIK.Infrastructure` (thêm `Persistence/ReadStores/EfCommentReadStore.cs`)
- `EfCommentReadStore : ICommentReadStore`:
  - Truy vấn `_db.Comments` (lọc `ProblemId == problemId`) join `_db.Users` để lấy `UserName`.
  - Bình luận gốc (`ParentId == null`) sắp xếp mới nhất trước (`OrderByDescending(c => c.CreatedAt)`).
  - Chỉ giữ bình luận gốc chưa xóa HOẶC đã xóa nhưng còn ít nhất 1 trả lời chưa xóa (hiển thị `"[đã xóa]"`).
  - Trả lời cấp 1 (`ParentId != null && !IsDeleted`) sắp xếp cũ nhất trước (`OrderBy(c => c.CreatedAt)`) để đọc tự nhiên theo mạch hội thoại.
  - `TotalCount`: tổng số bình luận + trả lời có `!IsDeleted`.
- Khai báo trong `BRIK.Infrastructure/DependencyInjection.cs`: đăng ký `ICommentReadStore -> EfCommentReadStore`.

### 3.3. `BRIK` Web Forms UI
- **User Control mới:** `Controls/ProblemDiscussion.ascx` (+ `.ascx.cs`, `.ascx.designer.cs`):
  - Đặt trong `<section id="discussion" class="brik-discussion-section">`.
  - Header: `Thảo luận` + tổng số bình luận + trạng thái quyền bình luận (đã AC / chưa AC / chưa đăng nhập).
  - Khung viết bình luận mới (hiển thị khi `CanComment == true`): avatar chữ cái đầu, `TextBox` multiline (`MaxLength="2000"`), `RequiredFieldValidator` (`ValidationGroup="NewComment"`), bộ đếm ký tự, nút `Đăng bình luận`.
  - Thông báo chỉ xem (khi chưa đăng nhập hoặc chưa AC): nêu rõ cần đạt `Accepted` cho bài tập này để bình luận (BR-14).
  - Danh sách bình luận (`Repeater` lồng): avatar tròn chữ cái đầu, `AuthorName`, huy hiệu `Bạn`, thời gian tương đối + `đã sửa`, nội dung mã hóa an toàn (`<%#: %>`), nút `Trả lời` (khi `CanComment` và là bình luận gốc chưa xóa), `Sửa` (khi `CanEdit`), `Xóa` (khi `CanDelete`, có xác nhận).
  - Form sửa inline / form trả lời inline theo `EditingCommentId` / `ReplyingToCommentId` lưu trong `ViewState`.
- **Stylesheet mới:** `Content/css/problem-discussion.css` (style theo palette hiện tại của BRIK, tương đồng bố cục thẻ thảo luận MiniLeetCode).
- **Khai báo tối thiểu tại `Problems/Detail.aspx` & `Detail.aspx.cs` & `BRIK.csproj`:**
  - Breadcrumb thêm `<li><a href="#discussion">Bình luận</a></li>`.
  - Nhúng `<uc:ProblemDiscussion ID="ucDiscussion" runat="server" />` dưới `.brik-split-layout`.
  - Inject `ICommentService` vào `Detail` constructor và gọi `ucDiscussion.BindAsync(problem.Id, cancellationToken)` khi tải trang.

---

## 4. Kiểm chứng

- Build toàn solution bằng MSBuild (`BRIK.slnx`).
- Chạy unit test (`dotnet test BRIK.Tests --filter "Category!=Judge&Category!=Database"`) gồm các test mới cho `CommentService` (BR-14, BR-15, BR-16, cô lập theo `ProblemId`, rate limit).
- Kiểm tra trực tiếp trên giao diện `Problems/Detail.aspx` với 2 bài tập khác nhau, tài khoản đã AC và tài khoản chưa AC.
