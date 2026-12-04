# Checklist kiểm thử thủ công: T22 Trang chi tiết bài (`/Problems/Detail.aspx?slug=`) + `Controls/CodeEditor.ascx`

Môi trường: IIS Express `https://localhost:44391/`, DB `BRIK` đã seed (có `two-sum`, `longest-valid-parentheses` ở trạng thái Draft).
Tài khoản: 1 user thường, 1 Admin (xem README / seed).

## 1. Hiển thị bài two-sum
- [ ] Mở `/Problems/Detail.aspx?slug=two-sum`: có tiêu đề "Two Sum".
- [ ] Badge độ khó "Easy" đúng màu.
- [ ] Hiện các tag (vd. Array, Hash Table).
- [ ] Phần đề bài hiển thị đủ, xuống dòng/định dạng đúng.
- [ ] Phần ví dụ (test mẫu) hiển thị Input/Output theo thứ tự.
- [ ] Giới hạn hiển thị "2000 ms" và "256 MB".
- [ ] Editor hiện hàm mẫu C# (`public class Solution { public int[] TwoSum(...) ...`).
- [ ] Dòng trạng thái "Dòng x, Cột y" nằm trong khung editor, cập nhật khi di chuyển con trỏ.

## 2. Đổi ngôn ngữ trong editor
- [ ] Chưa sửa code: đổi C# -> Python -> C++ không hiện hộp xác nhận, code mẫu đổi đúng ngôn ngữ.
- [ ] Sửa code rồi đổi ngôn ngữ: hiện `confirm`.
  - [ ] Bấm Hủy: giữ nguyên code đã sửa và dropdown quay về ngôn ngữ cũ.
  - [ ] Bấm OK: code đổi sang hàm mẫu của ngôn ngữ mới.
- [ ] Nút "Khôi phục": đưa code về hàm mẫu của ngôn ngữ hiện tại (có xác nhận nếu đã sửa).
- [ ] Dark theme (nếu có nút/tùy chọn): editor, đề bài, badge vẫn đọc được, không chữ trùng màu nền.

## 3. Đăng nhập / nộp bài
- [ ] Guest: thấy link "Đăng nhập để nộp bài" (không có nút Nộp), link trỏ `/Account/Login.aspx?ReturnUrl=...` (ReturnUrl là chính trang Detail, đã mã hóa). Bấm vào mở modal đăng nhập.
- [ ] Đăng nhập từ modal xong quay lại đúng trang `Detail.aspx?slug=two-sum` (không về trang chủ).
- [ ] User đăng nhập, bài Published: thấy nút "Nộp bài" ở trạng thái disabled (chưa có chức năng nộp ở T22), không lỗi JS ở console.
- [ ] Admin xem bài Draft: KHÔNG thấy nút "Nộp bài" (Draft/Archived không nộp được).

## 4. 404 và phân quyền
- [ ] `/Problems/Detail.aspx` (thiếu slug) -> 404.
- [ ] `?slug=khong-ton-tai` -> 404.
- [ ] `?slug=<script>` -> 404, không có script chạy, không lộ stack trace.
- [ ] `?slug=two--sum`, `?slug=%20` -> 404.
- [ ] Guest/user thường mở `?slug=longest-valid-parentheses` (Draft) -> 404 (giống bài không tồn tại).
- [ ] Admin mở cùng URL -> xem được.

## 5. XSS / không lộ test ẩn
- [ ] Tạo (qua Admin hoặc SQL) bài có tiêu đề, đề, input/output test mẫu chứa `<script>alert(1)</script>` và `<img src=x onerror=alert(1)>`: hiển thị dạng text, không có alert.
- [ ] View-source trang two-sum: không có input/output của test ẩn (so với dữ liệu test ẩn trong DB).
- [ ] Không có JSON/hidden field chứa toàn bộ test case.
- [ ] Hàm mẫu trong editor/`data-*`/script được mã hóa đúng (ký tự `<`, `>`, `&`, `"` trong chữ ký hiển thị đúng, không vỡ trang).

## 6. Bài có chữ ký hỏng
- [ ] Bài có `FunctionSignature` sai (sửa tạm trong DB): trang vẫn hiển thị đề; editor hiện đúng câu "Bài chưa có hàm mẫu." (do web control hiển thị); không crash.

## 7. Responsive và hồi quy
- [ ] Viewport 375px: không cuộn ngang, đề và editor xếp dọc, nút bấm được.
- [ ] `/Problems/Default.aspx` hoạt động bình thường sau thay đổi DI (danh sách, lọc, phân trang, link sang Detail).
- [ ] Back/Refresh trên trang Detail không lỗi.
