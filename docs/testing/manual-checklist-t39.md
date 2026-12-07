# Manual checklist - T39 "Nhanh hơn X%" (F-30)

Trang: `/Submissions/Detail.aspx?id=<id>` (IIS Express `https://localhost:44391/`). Cần JudgeWorker đang chạy cho các bước có chấm bài.
Logic đếm/tính % đã có unit test và test Database; checklist này chỉ kiểm phần hiển thị (`SubmissionDisplay.FormatRuntimeComparison`, `Detail.aspx`) mà project test không tham chiếu được.

## Chuẩn bị dữ liệu
Một bài có Language = Python. Các bài nộp AC khác (Submit, Completed) bằng Python của user khác với RuntimeMs lần lượt 120, 130, 150, 80 (tạo bằng SQL/seed). Bài đang xem có RuntimeMs 110.

## 1. Hiển thị theo tình huống
| # | Tình huống | Kỳ vọng | OK |
|---|---|---|---|
| 1 | AC1: khác 120,130,150,80; đang xem 110 | Cạnh ô Runtime hiện `Nhanh hơn 75,0%` (dấu phẩy thập phân vi-VN, 1 chữ số) | [ ] |
| 2 | AC3: khác 100,110,150,80; đang xem 110 | `Nhanh hơn 25,0%` (bài bằng 110 không tính là chậm hơn) | [ ] |
| 3 | AC4: chưa có bài AC nào khác cùng bài + cùng ngôn ngữ | `Bài AC đầu tiên bằng Python` | [ ] |
| 4 | Tỉ lệ 2/3 và 1/3 | `Nhanh hơn 66,7%` và `Nhanh hơn 33,3%` | [ ] |
| 5 | Tất cả bài khác chậm hơn / không bài nào chậm hơn | `Nhanh hơn 100,0%` / `Nhanh hơn 0,0%` | [ ] |
| 6 | Các bài AC khác chỉ khác ngôn ngữ (C++) | Vẫn là `Bài AC đầu tiên bằng Python` | [ ] |
| 7 | Chính user có thêm 1 bài AC Python khác | Bài đó được tính vào tập so sánh | [ ] |
| 8 | Bài đang xem không tự tính chính nó | Không bao giờ thành 100% chỉ vì chính nó | [ ] |
| 9 | Submission kind Run (chạy thử) | Không hiện dòng so sánh (PlaceHolder ẩn) | [ ] |
| 10 | Verdict WA / TLE / RE / CE | Không hiện dòng so sánh | [ ] |
| 11 | Pending / Running | Không hiện dòng so sánh | [ ] |
| 12 | AC nhưng RuntimeMs rỗng (sửa trực tiếp DB) | Không hiện dòng so sánh, Runtime hiện `—` | [ ] |
| 13 | Nội dung dòng so sánh | Là chữ thường, không có thẻ HTML, bị mã hóa (Literal Mode=Encode) | [ ] |

## 2. Phân quyền
| # | Bước | Kỳ vọng | OK |
|---|---|---|---|
| 14 | Chưa đăng nhập, mở `?id=` hợp lệ | Chuyển về đăng nhập / 404 | [ ] |
| 15 | Đăng nhập user B, mở `?id=` của user A | 404, không lộ dòng so sánh | [ ] |
| 16 | Đăng nhập Admin, mở bài của user khác | Xem được, có dòng so sánh | [ ] |

## 3. Pending -> Completed qua UpdatePanel (timer 2 giây)
| # | Bước | Kỳ vọng | OK |
|---|---|---|---|
| 17 | Nộp bài (Submit) đúng, mở ngay trang Detail khi còn Pending | Trạng thái Pending, chưa có ô so sánh | [ ] |
| 18 | Chờ JudgeWorker chấm xong, không reload trang | Trạng thái chuyển Completed/AC; ô `Nhanh hơn X%` tự hiện trong UpdatePanel, không full postback | [ ] |
| 19 | Sau mỗi lần tick (quan sát >= 3 tick) | Khung mã nguồn vẫn còn đầy đủ (tick không đọc lại SourceCode nhưng không làm mất nội dung đã hiển thị) | [ ] |
| 20 | Sau khi Completed | Timer dừng (không còn request định kỳ trong tab Network) | [ ] |
| 21 | Refresh (F5) sau khi Completed | Trang tải lại đúng: mã nguồn + ô so sánh vẫn hiện | [ ] |
| 22 | Bài chấm ra WA | Không bao giờ hiện ô so sánh, mã nguồn vẫn còn | [ ] |

## 4. Responsive 375px (DevTools device toolbar)
| # | Bước | Kỳ vọng | OK |
|---|---|---|---|
| 23 | Chiều rộng 375px, bài có `Nhanh hơn 75,0%` | Dòng phụ không tràn ngang, không che ô Memory/Language | [ ] |
| 24 | Chiều rộng 375px, bài `Bài AC đầu tiên bằng Python` (chuỗi dài hơn) | Xuống dòng gọn, không cuộn ngang trang | [ ] |
| 25 | Thu/phóng 320px - 1280px | Layout ô metadata không vỡ; text đủ tương phản | [ ] |
