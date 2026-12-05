# Checklist kiểm thử thủ công — Kho bài tập trên Trang chủ (`/Default.aspx`)

- **Môi trường:** F5 trong Visual Studio (IIS Express, `https://localhost:44391/`), LocalDB đã `Update-Database` với dữ liệu seed mặc định (`DbSeeder`), tài khoản `Admin` (để thử thay đổi trạng thái bài / payload XSS) và tài khoản `User` thường (vd `coder_01`). Trình duyệt Chrome/Edge, mở DevTools khi cần.
- **Phạm vi:** Phần **Kho bài tập** (`section[aria-labelledby="tiers-title"]`) trên `/Default.aspx` (và `/`): `Default.aspx`, `Default.aspx.cs` (`LoadAsync`, `rptTiers`, `rptTierProblems`, `ProblemUrl`, `DifficultyUrl`, `FormatAcceptanceRate`, `FormatNumber`), `ViewModels/TierItem.cs`, `Content/css/landing.css` (`.tiers`, `.tier`, `.tier__head`, `.tier__summary`, `.tier__list`, `.tier__problem`, `.tier__problem-title`, `.tier__rate`, `.tier__all`), dữ liệu từ `IStatsService` (`EfStatsReadStore`) và `IProblemQueries` (`ProblemQueries` / `ProblemReadStore`).
- **Ghi chú tự động hóa:** `ProblemQueries.SearchAsync` với `ProblemFilter(difficulty)` (`Easy`/`Medium`/`Hard`), `skip = 0, take = 3` đã có unit test trong `BRIK.Tests/Application/Problems/ProblemQueriesTests.cs`; truy vấn DB thực tế nằm trong `BRIK.Tests` nhóm `Category=Database`. `BRIK.Tests` không tham chiếu project web `BRIK`, nên phần markup `.aspx`, CSS lưới 3 card và tương tác trình duyệt được kiểm chứng qua checklist này.
- **Quy ước:** Cột `Pass/Fail` ghi `Pass` hoặc `Fail` kèm ghi chú thực tế.

## T1 — Đủ 3 card Easy / Medium / Hard & tổng số bài từ DB

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| T1.1 | Chưa đăng nhập, mở `/` (hoặc `/Default.aspx`), cuộn tới phần **Kho bài tập** ("Thử sức từ Easy đến Hard") | Hiển thị đúng 3 card theo thứ tự `Easy` (`1 điểm / bài`), `Medium` (`2 điểm / bài`), `Hard` (`3 điểm / bài`); màu tiêu đề phân biệt theo độ khó (`.tier--easy`, `.tier--medium`, `.tier--hard`) | |
| T1.2 | Quan sát dòng `.tier__summary` trên từng card và đối chiếu với thanh `.stats` phía trên | Hiển thị `<N> bài · <mô tả>` đúng số lượng bài `Published` trong DB (với seed mặc định: `13 bài · Làm quen mảng, chuỗi, hash table`, `10 bài · Quy hoạch động, hai con trỏ, ngăn xếp`, `3 bài · Cấu trúc dữ liệu & thuật toán nâng cao`) và khớp với thống kê `13 Easy · 10 Medium · 3 Hard` | |
| T1.3 | Kiểm tra dữ liệu bài `Draft` trong seed (`Longest Valid Parentheses`, độ khó `Hard`, `Publish = false`) | Bài `Draft` KHÔNG được cộng vào tổng số bài `Hard` (vẫn là `3 bài`, không phải `4`) và KHÔNG xuất hiện trong danh sách 3 bài của card `Hard` | |
| T1.4 | Đăng nhập bằng tài khoản `User` thường, rồi tài khoản `Admin`, mở lại `/Default.aspx` | Kho bài tập vẫn chỉ đếm và hiển thị các bài `Published`; không lộ bài `Draft` hay `Archived` kể cả khi đang đăng nhập `Admin` | |
| T1.5 | Dùng tài khoản `Admin` tạo/publish thêm 1 bài `Hard` (hoặc chuyển 1 bài `Published` sang `Archived` trong `/Admin/Problems.aspx`), quay lại `/` và tải lại trang | Tổng số bài ở `.tier__summary` và danh sách tối đa 3 bài đầu cập nhật đúng theo dữ liệu mới trong DB (nhớ khôi phục dữ liệu sau khi test) | |

## T2 — Top 3 bài đầu mỗi độ khó, `AC x.x%`, cắt gọn tiêu đề dài & chiều cao card

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| T2.1 | Đếm số bài hiển thị trong mỗi card trên DB seed mặc định | Mỗi card hiển thị đúng 3 bài đầu (sắp xếp theo `Id` tăng dần): `Easy` (`Two Sum`, `Valid Parentheses`, `Climbing Stairs`); `Medium` (`Coin Change`, `Longest Substring Without Repeating Characters`, `Maximum Subarray`); `Hard` (`Median of Two Sorted Arrays`, `Trapping Rain Water`, `Edit Distance`) | |
| T2.2 | Kiểm tra cột tỉ lệ AC bên phải mỗi bài | Định dạng `AC <x.x>%` với 1 chữ số thập phân (vd `AC 0.0%` khi chưa có `Submit`, `AC 66.7%` khi có 2/3 lượt `Submit` AC; dấu `.` hoặc `,` theo `CultureInfo.CurrentCulture`); lượt `Run` thử KHÔNG làm thay đổi tỉ lệ AC | |
| T2.3 | Quan sát dòng `"Longest Substring Without Repeating Characters"` ở card `Medium` (và thử thêm 1 bài top 3 có tiêu đề dài > 80 ký tự nếu cần) trên desktop `1366px` | Tên bài hiển thị trên đúng **1 dòng**, phần dư cắt gọn bằng `...` (`text-overflow: ellipsis; white-space: nowrap`), KHÔNG xuống 2 dòng, KHÔNG che hay đẩy `AC x.x%` (`flex-shrink: 0`) lệch ra ngoài; rê chuột lên tiêu đề hiện tooltip `title="..."` đầy đủ tên bài | |
| T2.4 | Kiểm tra độ đều của 3 card như thiết kế `BRIK-git` ở viewport `1366px` (dùng DevTools Console: `[...document.querySelectorAll('.tiers .tier')].map(el => el.getBoundingClientRect().height)`) | Cả 3 `<article class="tier">` có chiều cao bằng nhau tuyệt đối; khoảng cách đều (`gap: 20px`); 3 link footer (`Xem bài Easy`, `Xem bài Medium`, `Xem bài Hard`) thẳng hàng sát đáy card (`margin-top: auto`) | |
| T2.5 | Kiểm tra trường hợp biên một độ khó có < 3 bài `Published` (vd tạm thời để `Hard` còn 1 bài `Published`, hoặc 0 bài) ở viewport `1366px` | Trang trả HTTP 200, không lỗi; card có ít hơn 3 bài vẫn kéo dãn **cao bằng** 2 card còn lại và link `Xem bài Hard` vẫn nằm sát đáy card; khi 0 bài hiển thị `0 bài · ...` và danh sách `<ul class="tier__list">` rỗng gọn gàng | |

## T3 — Điều hướng liên kết

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| T3.1 | Bấm vào 1 bài trong mỗi card (vd `Two Sum`, `Longest Substring Without Repeating Characters`, `Edit Distance`) | Mở đúng URL `/Problems/Detail.aspx?slug=<slug>` (vd `/Problems/Detail.aspx?slug=longest-substring-without-repeating-characters`), HTTP 200, hiển thị đúng đề bài tương ứng | |
| T3.2 | Lần lượt bấm `Xem bài Easy`, `Xem bài Medium`, `Xem bài Hard` ở đáy 3 card | Chuyển sang `/Problems/?difficulty=Easy`, `/Problems/?difficulty=Medium`, `/Problems/?difficulty=Hard`; trang danh sách chỉ hiển thị bài thuộc độ khó đã chọn và dropdown độ khó khớp đúng giá trị | |
| T3.3 | Bấm link `Toàn bộ bài tập` ở góc phải tiêu đề section Kho bài tập | Chuyển sang `/Problems/` không kèm bộ lọc độ khó | |

## T4 — Responsive (`1366px` & `375px`)

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| T4.1 | Đặt viewport `1366×768` (desktop), cuộn tới Kho bài tập | `.tiers` xếp 3 cột ngang đều nhau (`repeat(3, minmax(0, 1fr))`) trong khung `max-width: 1240px`; không có thanh cuộn ngang (`document.documentElement.scrollWidth <= window.innerWidth`) | |
| T4.2 | Đặt viewport `768×1024` (breakpoint tablet trong `landing.css`) | `.tiers` chuyển sang 1 cột (`minmax(0, 1fr)`), padding ngang `16px`, không tràn ngang | |
| T4.3 | Đặt viewport `375×812` (mobile trong DevTools Device Toolbar) | 3 card xếp chồng 1 cột dọc gọn gàng, không cuộn ngang; `"Longest Substring Without Repeating Characters"` vẫn cắt gọn 1 dòng có `...` và không đẩy `AC x.x%` tràn khung; header card (`Easy` + `1 điểm / bài`) không đè chữ; chiều cao vùng chạm mỗi `.tier__problem` và `.tier__all` đạt `>= 44px` | |

## T5 — Bàn phím & Trợ năng (a11y)

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| T5.1 | Kiểm tra DOM của phần Kho bài tập trong DevTools Elements | `<section aria-labelledby="tiers-title">` gắn đúng `<h2 id="tiers-title">`; mỗi card dùng `<article class="tier">` với `<h3 class="tier__name">`; danh sách bài dùng `<ul class="tier__list"><li><a>`; toàn bộ `<i data-lucide="arrow-up-right">` có `aria-hidden="true"` | |
| T5.2 | Chỉ dùng bàn phím (`Tab` / `Shift+Tab` / `Enter`) đi qua section Kho bài tập | Focus di chuyển tuần tự từ `Toàn bộ bài tập` → 3 link bài + `Xem bài Easy` → 3 link bài + `Xem bài Medium` → 3 link bài + `Xem bài Hard`; mọi link đều hiện vòng focus rõ ràng (`outline: 2px solid var(--color-focus-ring)`), nhấn `Enter` điều hướng đúng | |
| T5.3 | Phóng to trình duyệt 200% (`Ctrl +`) ở `1366px` | Nội dung card không bị cắt dọc, link không chồng lên nhau, thao tác bình thường | |
| T5.4 | Chạy Lighthouse/axe trên `/` (kiểm tra riêng section Kho bài tập) và bật `prefers-reduced-motion: reduce` | Ghi nhận kết quả tương phản màu (đặc biệt kiểm tra `.tier__summary` và `.tier__rate` màu `#71717A` trên nền `#262626` có đạt chuẩn AA hay không để báo cáo nếu cần chỉnh token); khi bật `prefers-reduced-motion: reduce`, giao diện và điều hướng vẫn ổn định | |

## T6 — Bảo mật XSS Encoding & Bền vững

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| T6.1 | Đăng nhập `Admin`, tạm sửa/tạo 1 bài `Published` nằm trong top 3 của 1 độ khó có tiêu đề `<script>alert('xss')</script>` hoặc `<img src=x onerror=alert(1)>`, mở `/Default.aspx` | KHÔNG có hộp thoại `alert` chạy; tiêu đề hiển thị nguyên văn dạng text thuần (bị cắt gọn theo CSS nếu dài) | |
| T6.2 | Thử payload thoát thuộc tính HTML ở tiêu đề bài top 3: `Two Sum" onmouseover="alert(1)` -> mở `/Default.aspx`, rê chuột lên dòng bài và Inspect DOM | Không chạy `alert(1)` khi rê chuột; trong DOM / View Source (`Ctrl+U`), dấu `"` trong cả thuộc tính `title="..."` lẫn nội dung `<span>` được mã hóa thành `&quot;`, không sinh thuộc tính `onmouseover` mới | |
| T6.3 | Mở View Source (`Ctrl+U`) của `/Default.aspx`, tìm khối `class="tiers"` | Không có HTML thô chưa mã hóa; dữ liệu bind qua `<%#: %>` | |
| T6.4 | Tắt JavaScript (DevTools > Settings > Disable JavaScript), tải lại `/Default.aspx` | 3 card, tổng số bài, top 3 bài kèm `AC x.x%`, cắt gọn tiêu đề 1 dòng và toàn bộ link tới `/Problems/Detail.aspx?slug=...` và `/Problems/?difficulty=...` vẫn hiển thị và điều hướng bình thường | |
| T6.5 | Kiểm tra Console & Network khi mở `/Default.aspx` ở các bước trên | Không có lỗi JS đỏ ở Console; không có request 404 hoặc 500 trên Network | |
| T6.6 | Chưa đăng nhập, mở `/Default.aspx` → bấm `Đăng nhập` / `Tạo tài khoản` mở `AuthModal` → nhập sai mật khẩu (hoặc email trùng) và submit để postback về `/Default.aspx` → đóng modal | Sau postback lỗi, cả `.stats` lẫn 3 card **Kho bài tập** (`Easy`, `Medium`, `Hard`) vẫn giữ nguyên đầy đủ dữ liệu nhờ ViewState, không bị rỗng | |

## Ghi chú kết quả

- Người kiểm thử: ______  Ngày: ______  Trình duyệt/phiên bản: ______  Build/commit: ______
- Tổng số mục: 26 (T1: 5, T2: 5, T3: 3, T4: 3, T5: 4, T6: 6)
- Lỗi / cảnh báo phát hiện (kèm bước tái hiện): ______
