# Checklist thủ công: lịch sử nộp bài chỉ hiển thị Submit (SRS F-29 AC4–AC7)

Môi trường: IIS Express `https://localhost:44391/`, JudgeWorker đang chạy, đăng nhập user thường (có và không có bài nộp).

## 1. Giao diện lịch sử
- [ ] `/Submissions/` không còn cột "Loại" và không còn bộ lọc "Loại".
- [ ] Profile, tab `#submissions`: cũng không còn cột/bộ lọc "Loại".
- [ ] Tìm kiếm theo tên bài hoạt động.
- [ ] Lọc theo kết quả và theo ngôn ngữ hoạt động, kết hợp được với tìm kiếm.
- [ ] Phân trang: chuyển trang, đổi số dòng/trang (nếu có) đúng.
- [ ] Nút làm mới (UpdatePanel) tải lại bảng không full postback, bộ lọc/tìm kiếm vẫn đúng sau khi làm mới.
- [ ] DevTools Console: không có lỗi JS khi tải trang, lọc, phân trang, làm mới (cả `/Submissions/` và Profile).

## 2. Chạy thử không vào lịch sử
- [ ] Ghi lại số dòng lịch sử hiện tại. Ở trang bài, bấm "Chạy thử" và chờ xong: làm mới lịch sử, số dòng KHÔNG tăng.
- [ ] Toast/hộp kết quả của Chạy thử có link chi tiết; bấm mở được `/Submissions/Detail.aspx?id=...` của bản Run (không 404).
- [ ] Bấm "Nộp bài" và chờ xong: lịch sử thêm đúng 1 dòng, loại Submit.

## 3. Khối "Bài nộp gần đây" (Profile, tab Tổng quan)
- [ ] Chỉ chứa bài Submit (sau khi chạy thử thêm vài lần, khối không đổi).
- [ ] Không còn pill "Loại".
- [ ] Link trong khối mở đúng trang chi tiết.

## 4. Admin
- [ ] `/Admin/Submissions.aspx` (đăng nhập admin) vẫn thấy cả bản Run lẫn Submit.

## 5. Trạng thái rỗng (AC7)
- [ ] User mới, chỉ Chạy thử (chưa Nộp bài): `/Submissions/` và Profile tab `#submissions` hiện "Bạn chưa nộp bài nào.".
- [ ] Khối "Bài nộp gần đây" ở tab Tổng quan hiện trạng thái rỗng phù hợp, không lỗi.

## 6. Responsive
- [ ] Viewport 375px: `/Submissions/` và Profile tab `#submissions` không tràn ngang trang (bảng cuộn trong khung nếu cần), bộ lọc xếp gọn.

## 7. Bảo mật nhanh
- [ ] Chưa đăng nhập mở `/Submissions/`: bị chuyển về đăng nhập.
- [ ] Tên bài chứa ký tự HTML (`<b>x</b>`) hiển thị nguyên văn, không bị render.
