# Manual Test Checklist — Header Streak Badge (`Site.Master`, `Controls/StreakBadge.ascx`)

| # | Kịch bản kiểm thử | Đường dẫn / Hành động | Kết quả mong đợi | Trạng thái |
|---|---|---|---|---|
| 1 | Ẩn với khách chưa đăng nhập | Mở `/`, `/Problems/`, `/Problems/Detail.aspx?slug=two-sum` khi chưa đăng nhập | Không hiện nút `[🔥 0]`, chỉ thấy nút `Đăng nhập hoặc Đăng ký`. | |
| 2 | Tài khoản mới chưa có bài nộp (`Broken`) | Đăng ký hoặc đăng nhập user mới chưa từng `Submit` bài hoàn tất | Hiện icon xám `[🔥 0]`. Bấm vào hiện `"Chưa có chuỗi hiện tại"`, nút `"Làm bài giữ chuỗi"` trỏ tới `/Problems/?pick=1` và chuyển thẳng tới 1 bài ngẫu nhiên. | |
| 3 | Chạy thử (`Run`) không kích hoạt chuỗi | Dùng user ở mục 2 bấm **Chạy thử** (`Run`) bài Two Sum cho tới khi có kết quả | Header vẫn giữ `[🔥 0]` (chỉ tính `Submit` thật đã chấm xong). | |
| 4 | Nộp bài thật (`Submit`) cập nhật thành `Active` | Bấm **Nộp bài** (`Submit`, kể cả WA hoặc AC), đợi `JudgeWorker` chấm xong rồi chuyển trang hoặc tải lại | Header đổi sang icon cam sáng `[🔥 1]`. Bấm vào hiện `"Đã giữ hôm nay"`, nút chuyển sang `"Xem hồ sơ cá nhân"`. | |
| 5 | Trạng thái ân hạn trong ngày (`GracePeriod`) | Với user đã có `Submit` hợp lệ ngày hôm qua (giờ VN `UTC+7`) nhưng hôm nay chưa nộp | Header vẫn giữ nguyên số chuỗi `[🔥 N]` màu trung tính kèm chấm cam nhỏ ở góc pill; popover ghi `"Chờ hôm nay"`, nhắc nộp `trước cuối ngày`, nút `"Làm bài giữ chuỗi"` mở 1 bài ngẫu nhiên. | |
| 6 | Mất chuỗi sau khi bỏ qua 1 ngày (`Broken`) | User chỉ có bài nộp cách đây ≥ 2 ngày theo giờ VN | Header hiển thị `[🔥 0]` xám mờ; chuỗi ở đây reset về 0, còn kỷ lục cũ vẫn giữ trên `/Account/Profile.aspx`. | |
| 7 | Không hiển thị ở khu Admin & trang lỗi vẫn an toàn | Đăng nhập Admin mở `/Admin/Problems.aspx`; thử mở URL 404 `/khong-ton-tai` khi đang đăng nhập | `/Admin/*` không render header công khai; `/NotFound.aspx` vẫn hiển thị badge streak trên header không văng exception. | |
| 8 | Theme & Responsive (`Light`, `Dark`, `Landing`, `≤ 480px`) | Kiểm tra ở chế độ Sáng, Tối, trang chủ `/` nền tối và thu nhỏ cửa sổ trình duyệt xuống ~375px | Màu cam/xám tương phản rõ ở cả 3 nền; nút không bị rớt dòng, dropdown căn mép phải không tràn khỏi màn hình. | |
