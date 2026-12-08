# Checklist thủ công: Kỹ năng thuật toán trên trang Hồ sơ

Môi trường: IIS Express `https://localhost:44391/`, JudgeWorker đang chạy. Cần một tài khoản chưa có bài AC và một tài khoản đã AC nhiều bài thuộc nhiều tag (tạo bằng cách Nộp bài thật).

Quy tắc tính: tag của các bài mình đã Nộp bài và được Accepted (không tính Chạy thử, bài Nháp, bài chưa chấm xong, bài sai); mỗi bài chỉ tính một lần cho mỗi tag dù AC nhiều lần; bài đã lưu trữ vẫn tính; sắp theo số bài giảm dần, hòa thì theo tên tag tăng dần; tối đa 8 chip.

## 1. Trạng thái rỗng
- [ ] Tài khoản chưa AC bài nào: mục "Kỹ năng thuật toán" hiện câu "Giải bài toán đầu tiên để mở khóa kỹ năng.", không có chip nào.
- [ ] Chỉ Chạy thử AC (chưa Nộp bài): vẫn hiện câu gợi ý.
- [ ] Chỉ Nộp bài sai (WA/TLE/RE): vẫn hiện câu gợi ý.

## 2. Hiển thị chip
- [ ] Sau khi Nộp bài AC một bài có tag, chip xuất hiện dạng "TênTag x<Số>" (ví dụ "Array x1", "Array x2", "Array x3"), số tăng dần theo số bài đã giải thuộc tag.
- [ ] Chữ "x" đứng sát số (không có khoảng trắng giữa "x" và số), không có dấu chấm, "·" hay ký tự ngăn cách khác giữa tên tag và "x<Số>".
- [ ] AC lại cùng một bài nhiều lần: số trên chip không tăng.
- [ ] Bài có nhiều tag: mỗi tag tăng 1.
- [ ] Thứ tự chip: số lớn trước; số bằng nhau thì theo bảng chữ cái của tên tag.
- [ ] Có hơn 8 tag đã giải: chỉ hiện đúng 8 chip (top theo thứ tự trên).
- [ ] Admin lưu trữ một bài đã AC: chip vẫn tính bài đó. Bài đưa về Nháp: không còn tính.
- [ ] Tên tag chứa ký tự HTML (tạo tag `<b>x</b>` ở Admin): hiển thị nguyên văn, không bị render.

## 3. Liên kết
- [ ] Bấm chip: mở `/Problems/?tag=<TênTag>` và danh sách lọc đúng theo tag đó.
- [ ] Tag có dấu cách/ký tự đặc biệt: URL được mã hóa đúng, bộ lọc vẫn khớp.

## 4. Postback
- [ ] Ở Hồ sơ, đổi mật khẩu với mật khẩu hiện tại sai (gây postback có lỗi): các chip kỹ năng vẫn còn nguyên, thứ tự và số không đổi.
- [ ] Tương tự với tài khoản chưa AC: câu gợi ý vẫn hiển thị sau postback.

## 5. Giao diện
- [ ] Dark mode: chip đọc rõ (độ tương phản), viền/hover đúng màu; câu gợi ý đọc rõ.
- [ ] Sidebar hẹp (cửa sổ ~992px) và viewport 375px: chip xuống dòng, không tràn ngang, không bị cắt chữ.
- [ ] Chip lấy được focus bằng Tab, có dấu hiệu focus rõ.
- [ ] DevTools Console không có lỗi JS/CSS khi tải Hồ sơ.

## 6. Cách ly dữ liệu
- [ ] Hai tài khoản khác nhau cùng AC các bài khác nhau: mỗi hồ sơ chỉ hiện kỹ năng của chính chủ.
