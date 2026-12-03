# Checklist kiểm thử thủ công — Popup Đăng nhập / Đăng ký (Auth Modal)

- **Môi trường:** F5 trong Visual Studio (IIS Express, `https://localhost:44391/`), LocalDB đã `Update-Database`, có tài khoản mẫu (vd `coder_01`) và một email/username chưa dùng để đăng ký. Trình duyệt Chrome/Edge, mở DevTools khi cần.
- **Phạm vi:** `Controls/AuthModal.ascx`, `LoginForm.ascx`, `RegisterForm.ascx`, `Site.Master`, `Scripts/site.js`, `Content/css/components.css`; các trang host `/`, `/Problems/`, `/Problems/Detail.aspx?...`.
- **Quy ước:** "Chưa đăng nhập" nghĩa là không có cookie `.ASPXAUTH`. Modal = `#brikAuthModal`. Cột Pass/Fail ghi `Pass` hoặc `Fail` kèm ghi chú.
- **Liên quan:** hồi quy trang `Account/Login.aspx`, `Account/Register.aspx` xem thêm `docs/testing/manual-checklist-t18-t21-auth.md`.
- **Dữ liệu thử:** mật khẩu hợp lệ mẫu `Abcd1234x`; mật khẩu có ký tự đặc biệt `abc<def123`.

## AC1 — Mở modal, URL không đổi, đăng nhập đúng thì ở lại trang

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| AC1.1 | Chưa đăng nhập, mở `/`. Bấm link "Đăng nhập" trên header | Modal hiện cùng nền mờ (backdrop); tab "Đăng nhập" đang chọn; URL vẫn là `/`; không tải lại trang | |
| AC1.2 | Ở `/`, bấm link "Đăng ký" trên header | Modal hiện, tab "Đăng ký" đang chọn, tiêu đề đổi thành "Tạo tài khoản" cùng mô tả tương ứng; URL không đổi | |
| AC1.3 | Lặp AC1.1 trên `/Problems/` | Như AC1.1; URL giữ nguyên `/Problems/` | |
| AC1.4 | Lặp AC1.1 trên `/Problems/Detail.aspx?slug=<bài bất kỳ>` | Như AC1.1; URL và query string giữ nguyên | |
| AC1.5 | Mở modal, chuyển qua lại tab bằng nút tab và link "Chưa có tài khoản? Đăng ký" / "Đã có tài khoản? Đăng nhập" | Tab, tiêu đề, mô tả đổi đúng; `aria-selected` của tab đổi theo; chỉ một panel hiển thị | |
| AC1.6 | Mở modal, đăng nhập đúng tại `/Problems/` | Postback ngay trên trang host; sau khi xong người dùng vẫn ở `/Problems/`; header hiện trạng thái đã đăng nhập; modal không còn | |
| AC1.7 | Mở `/Problems/?difficulty=Easy&page=2` (hoặc query hợp lệ khác), đăng nhập đúng qua modal | Về đúng URL kèm đủ query string cũ; bộ lọc và trang giữ nguyên | |
| AC1.8 | Đăng nhập đúng qua modal tại `/Problems/Detail.aspx?slug=...` | Ở lại đúng trang bài, giữ query string; nội dung đề bài hiển thị bình thường | |
| AC1.9 | Sau AC1.6, bấm F5 và nút Back | Không có hộp thoại gửi lại form (PRG); không trang lỗi | |
| AC1.10 | Đăng nhập đúng có tick "Ghi nhớ" / không tick, xem cookie `.ASPXAUTH` | Tick: cookie persistent (có ngày hết hạn). Không tick: cookie session | |
| AC1.11 | Đã đăng nhập, mở `/`, `/Problems/`, `/Problems/Detail.aspx?...` | Không có `#brikAuthModal` trong DOM; header không còn link Đăng nhập/Đăng ký | |
| AC1.12 | Mở `/Account/Login.aspx` và `/Account/Register.aspx` khi chưa đăng nhập | Không có `#brikAuthModal` trong DOM; hiển thị form của trang như trước; không có modal bị lồng | |
| AC1.13 | Gây trang lỗi (vd `/Problems/Detail.aspx` với id/slug không tồn tại, hoặc trang lỗi chung) khi chưa đăng nhập | Trang lỗi không chứa `#brikAuthModal`; link header (nếu có) điều hướng sang trang Login/Register | |
| AC1.14 | Đăng nhập qua modal với mật khẩu `abc<def123` (tài khoản có mật khẩu này) | Đăng nhập thành công, không 500 / `HttpRequestValidationException` | |
| AC1.15 | Sau postback lỗi trong modal, xem lại ô mật khẩu và nguồn trang (View Source) | Ô mật khẩu rỗng; mật khẩu không xuất hiện trong HTML | |

## AC2 — Lỗi thì modal tự mở lại

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| AC2.1 | Mở modal tab Đăng nhập, để trống cả hai ô, bấm Đăng nhập | Modal mở lại (hoặc giữ mở) đúng tab Đăng nhập; `ValidationSummary` liệt kê đủ mọi lỗi; ô sai có viền đỏ và `aria-invalid="true"` | |
| AC2.2 | Đăng nhập sai mật khẩu | Modal mở lại tab Đăng nhập; thông báo "Tên đăng nhập hoặc mật khẩu không đúng."; URL vẫn là trang host; tên đăng nhập đã nhập được giữ lại | |
| AC2.3 | Đăng nhập với tên đăng nhập không tồn tại | Cùng thông báo chung như AC2.2 (không lộ tài khoản có tồn tại hay không) | |
| AC2.4 | Tab Đăng ký: để trống toàn bộ rồi gửi | Modal mở lại đúng tab Đăng ký; summary liệt kê ĐỦ lỗi (tên, email, mật khẩu, xác nhận), không chỉ lỗi đầu | |
| AC2.5 | Tab Đăng ký: mật khẩu và xác nhận khác nhau | Modal tab Đăng ký mở lại; lỗi xác nhận hiển thị; chỉ ô sai được tô đỏ | |
| AC2.5b | Tab Đăng ký: mật khẩu 7 ký tự (vd `abcdefg`, cả ô xác nhận) | Modal mở lại tab Đăng ký; hiện đúng "Mật khẩu phải có từ 8 đến 128 ký tự."; chỉ ô mật khẩu bị tô đỏ | |
| AC2.5c | Tab Đăng ký: mật khẩu đúng 8 ký tự (`abcdefgh`) và đúng 128 ký tự | Cả hai đều đăng ký thành công | |
| AC2.5d | Tab Đăng ký: mật khẩu 129 ký tự | Hiện "Mật khẩu phải có từ 8 đến 128 ký tự." | |
| AC2.5e | Tab Đăng nhập: tài khoản cũ có mật khẩu 6-7 ký tự | Vẫn đăng nhập được (đăng nhập không kiểm tra độ dài) | |
| AC2.6 | Tab Đăng ký: email `abc` | Chỉ hiện thông báo tiếng Việt của ứng dụng; KHÔNG có tooltip tiếng Anh của trình duyệt | |
| AC2.7 | Tab Đăng ký: trùng username (khác hoa/thường) rồi trùng email | Thông báo trùng bằng tiếng Việt, không 500; modal mở lại tab Đăng ký | |
| AC2.8 | Gây lỗi ở tab Đăng nhập, sau đó sửa đúng ô đang đỏ | Viền đỏ và `aria-invalid` được gỡ (JS bật) | |
| AC2.9 | Gây lỗi, chờ hơn 10 giây | Thông báo lỗi vẫn hiển thị (không tự ẩn) | |
| AC2.10 | Lỗi ở modal Đăng nhập: kiểm tra form Đăng ký trong cùng modal | Lỗi của ValidationGroup `ModalLogin` không hiện ở panel Đăng ký và ngược lại (hai group độc lập) | |
| AC2.11 | Trên `/Problems/Detail.aspx`, ô code chứa `#include <iostream>`; gây lỗi đăng nhập trong modal | Postback không lỗi (không `HttpRequestValidationException`); modal mở lại với thông báo lỗi; nội dung ô code không làm hỏng trang | |
| AC2.12 | Trên Detail.aspx, ô code chứa `#include <iostream>`; đăng nhập đúng qua modal | Đăng nhập thành công, về đúng trang bài, không 500 | |
| AC2.13 | Nhập `<script>alert(1)</script>` vào ô Tên đăng nhập / Email của modal | Bị chặn bởi request validation hoặc báo không hợp lệ; script không chạy | |
| AC2.14 | Sai mật khẩu 5 lần liên tiếp cùng một tài khoản qua modal | Lần 5 báo tài khoản tạm khóa 15 phút; lần 6 với mật khẩu ĐÚNG vẫn bị từ chối; thông báo hiển thị trong modal | |
| AC2.15 | Gửi 20 lần sai (tên đăng nhập khác nhau) từ cùng IP qua modal, sau đó đăng nhập đúng | Lần thứ 21 bị chặn bằng thông báo thử lại sau ít phút, kể cả mật khẩu đúng; rate limit hoạt động như trang Login | |
| AC2.16 | Đăng nhập ĐÚNG, đăng xuất, lặp lại 25 lần qua modal từ cùng IP | Cả 25 lần thành công; rate limit chỉ đếm lần thất bại | |
| AC2.17 | Bấm đúp nút Đăng nhập / Đăng ký trong modal rất nhanh | Chỉ một lần xử lý; không 500; đăng ký chỉ tạo 1 tài khoản | |
| AC2.18 | Phím Enter trong ô của modal tại Detail.aspx (nơi có nút "Chạy thử") | Submit đúng nút của modal (Đăng nhập hoặc Đăng ký tương ứng tab); KHÔNG kích hoạt "Chạy thử" | |
| AC2.19 | Phím Enter trong ô của tab Đăng ký, rồi trong tab Đăng nhập | Mỗi tab submit đúng ValidationGroup của chính nó | |
| AC2.20 | Sau lỗi trong modal, nhấn Esc rồi bấm lại link "Đăng nhập" trên header | Modal mở lại sạch hoặc theo thiết kế; không kẹt trạng thái lỗi cũ làm vỡ giao diện | |

## AC3 — Đăng ký trong modal

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| AC3.1 | Ở `/`, mở modal tab Đăng ký, điền thông tin hợp lệ, gửi | Tài khoản được tạo; về lại `/`; modal tự mở ở tab Đăng nhập kèm thông báo đăng ký thành công | |
| AC3.2 | Lặp AC3.1 tại `/Problems/Detail.aspx?slug=...` | Về đúng trang bài, giữ query string; modal mở tab Đăng nhập kèm thông báo thành công | |
| AC3.3 | Sau AC3.1, đăng nhập bằng tài khoản vừa tạo ngay trong modal đang mở | Đăng nhập thành công và ở lại trang | |
| AC3.4 | Sau AC3.1, bấm F5 | Không gửi lại form; không tạo thêm tài khoản; thông báo thành công không hiện lại một cách sai (hoặc theo thiết kế flash) | |
| AC3.5 | Chờ sau khi thông báo thành công xuất hiện | Thông báo thành công tự ẩn sau thời gian định sẵn | |
| AC3.6 | Đăng ký bằng mật khẩu `abc<def123` (cả ô xác nhận) | Thành công, không 500 | |
| AC3.7 | Đăng ký bằng mật khẩu `ab&#12;cd34` | Không 500; đăng ký thành công | |
| AC3.8 | Gửi nhiều POST đăng ký giống nhau cùng lúc (DevTools Replay hoặc script) | Đúng 1 request thành công; các request còn lại báo "Tên đăng nhập hoặc email đã được sử dụng.", không HTTP 500 | |
| AC3.9 | Trang `Account/Register.aspx` đăng ký thành công như trước | Hành vi giữ nguyên (chuyển sang Login kèm thông báo), không bị ảnh hưởng bởi modal | |

## AC4 — Tắt JavaScript

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| AC4.1 | Tắt JS (DevTools > Settings > Disable JavaScript). Mở `/`, bấm "Đăng nhập" trên header | Chuyển tới `/Account/Login.aspx`; không modal; form hoạt động | |
| AC4.2 | Tắt JS, bấm "Đăng ký" trên header | Chuyển tới `/Account/Register.aspx`; form hoạt động | |
| AC4.3 | Tắt JS, ở `/Problems/` bấm "Đăng nhập" | Tới trang Login; không có phần tử modal hiển thị đè lên nội dung (modal có thuộc tính `hidden`) | |
| AC4.4 | Tắt JS, để trống form `Account/Register.aspx`, gửi | Validate phía server; summary liệt kê đủ lỗi; ô sai tô đỏ và có `aria-invalid="true"` | |
| AC4.5 | Bật JS nhưng chặn `site.js` (Request blocking) | Link vẫn đi tới `/Account/Login.aspx` và `/Account/Register.aspx`; không lỗi trắng trang | |
| AC4.6 | Bật JS, mở trang không có `#brikAuthModal` (`/Account/Login.aspx`), bấm link "Đăng ký" trên header (nếu có) | Chuyển trang như cũ; không lỗi Console | |
| AC4.7 | Kiểm tra Console khi mở `/`, `/Problems/`, `/Problems/Detail.aspx`, `/Account/Login.aspx` | Không có lỗi JavaScript | |

## AC5 — Forms Auth chuyển hướng

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| AC5.1 | Chưa đăng nhập, mở trang cần đăng nhập (vd `/Problems/Submissions.aspx` hoặc trang nào yêu cầu đăng nhập) | Chuyển tới `/Account/Login.aspx?ReturnUrl=...` (không mở modal) | |
| AC5.2 | Ở trang Login từ AC5.1, đăng nhập đúng | Về đúng URL trong `ReturnUrl` | |
| AC5.3 | Mở `Login.aspx?ReturnUrl=%2FProblems%2F`, đăng nhập đúng | Chuyển về `/Problems/` | |
| AC5.4 | `Login.aspx?ReturnUrl=https%3A%2F%2Fevil.example` rồi `//evil.example`, đăng nhập đúng | Không chuyển ra ngoài; về trang chủ mặc định | |
| AC5.5 | `Register.aspx?ReturnUrl=%2FProblems%2F`, đăng ký thành công rồi đăng nhập | ReturnUrl được giữ như trước khi có modal | |
| AC5.6 | Link "Đăng ký" trên `Login.aspx` và link "Đăng nhập" trên `Register.aspx` khi có `ReturnUrl` | `ReturnUrl` được truyền tiếp | |
| AC5.7 | Đăng nhập qua modal rồi truy cập trang cần đăng nhập | Vào được, không bị chuyển về Login | |
| AC5.8 | Đăng xuất rồi mở lại trang cần đăng nhập | Lại bị chuyển về Login có `ReturnUrl` | |

## AC6 — Esc, nút X, backdrop, focus

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| AC6.1 | Mở modal, nhấn Esc | Modal đóng; URL không đổi; nền mờ biến mất | |
| AC6.2 | Mở modal, bấm nút X | Modal đóng | |
| AC6.3 | Mở modal, click vùng backdrop bên ngoài hộp thoại | Modal đóng | |
| AC6.4 | Mở modal, click bên trong hộp thoại (vùng trống, nhãn) | Modal KHÔNG đóng | |
| AC6.5 | Chọn text trong ô nhập rồi nhả chuột ngoài hộp thoại (kéo chọn ra backdrop) | Modal KHÔNG đóng nhầm | |
| AC6.6 | Mở modal bằng link "Đăng nhập", đóng bằng Esc | Focus quay về đúng link "Đăng nhập" đã mở | |
| AC6.7 | Mở bằng link "Đăng ký", đóng bằng nút X | Focus quay về link "Đăng ký" | |
| AC6.8 | Mở bằng bàn phím (Tab tới link, Enter), đóng bằng backdrop | Focus quay về link đã mở | |
| AC6.9 | Khi modal mở, nhấn Tab liên tục | Focus xoay vòng trong modal, không thoát ra nội dung nền | |
| AC6.10 | Khi modal mở, nhấn Shift+Tab từ phần tử đầu tiên | Focus nhảy tới phần tử cuối trong modal (focus trap) | |
| AC6.11 | Khi modal mở, cuộn chuột / phím mũi tên trên nền | Nội dung nền không cuộn (khóa scroll); đóng modal thì cuộn lại bình thường | |
| AC6.12 | Khi modal mở, focus ban đầu | Focus nằm trong modal (ô đầu tiên của tab hiện tại hoặc hộp thoại) | |
| AC6.13 | Trên Detail.aspx, mở modal khi focus đang ở trình soạn code (CodeMirror), nhấn Esc | Modal đóng; focus về nút đã mở; phím không bị trình soạn code nuốt | |
| AC6.14 | Mở modal, đóng, mở lại nhiều lần (10 lần) | Không nhân đôi sự kiện, không xuất hiện nhiều backdrop, không lỗi Console | |
| AC6.15 | Sau postback lỗi (modal tự mở lại), nhấn Esc | Modal đóng được; focus về vị trí hợp lý (body hoặc nút đăng nhập), không mất focus hẳn | |

## A11y (trợ năng)

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| A11Y.1 | Kiểm tra DOM của hộp thoại | `role="dialog"`, `aria-modal="true"`, `aria-labelledby` trỏ tới tiêu đề, `aria-describedby` trỏ tới mô tả; nút X có `aria-label="Đóng"` | |
| A11Y.2 | Kiểm tra thanh tab | `role="tablist"`; mỗi tab có `role="tab"`, `aria-selected` đúng, `aria-controls` đúng panel; tab không chọn có `tabindex="-1"` | |
| A11Y.3 | Chuyển tab bằng phím mũi tên trái/phải khi focus ở tab (nếu hỗ trợ) | Chuyển tab đúng, `aria-selected` cập nhật; nếu không hỗ trợ thì Tab/Enter vẫn dùng được | |
| A11Y.4 | Dùng toàn bộ modal chỉ bằng bàn phím (mở, điền, gửi, đóng) | Hoàn thành được; thứ tự Tab hợp lý; vòng focus nhìn thấy rõ (focus ring) | |
| A11Y.5 | Gửi form lỗi, dùng screen reader (NVDA/Narrator) | Summary có `role="alert"` hoặc tương đương và được đọc; ô sai có `aria-invalid="true"` | |
| A11Y.6 | Mở modal bằng screen reader | Đọc tiêu đề và mô tả; nội dung nền không bị đọc (aria-modal) | |
| A11Y.7 | Mỗi ô nhập | Có `label` liên kết; `autocomplete` phù hợp (`username`, `current-password`, `new-password`, `email`) | |
| A11Y.8 | Logo trong modal | Có `alt="BRIK"`; chỉ một logo (sáng/tối) hiển thị theo theme | |
| A11Y.9 | Kiểm tra độ tương phản chữ, viền ô lỗi, link trong modal (Lighthouse hoặc axe) | Không có vi phạm tương phản mức AA; axe không báo lỗi nghiêm trọng trong modal | |
| A11Y.10 | Bật `prefers-reduced-motion: reduce` (DevTools > Rendering) rồi mở/đóng modal | Không có animation chuyển động (hoặc giảm đáng kể); chức năng không đổi | |
| A11Y.11 | Phóng to chữ 200% (Ctrl +) | Modal vẫn dùng được, nội dung không bị cắt, cuộn được trong hộp thoại | |

## RES — Responsive

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| RES.1 | Thu viewport 375px, mở modal ở `/` | Hộp thoại vừa màn hình, không cuộn ngang; nút X chạm được | |
| RES.2 | 375px, tab Đăng ký (nhiều ô nhất) | Toàn bộ form thao tác được; nếu cao hơn màn hình thì cuộn bên trong modal, nút gửi vẫn tới được | |
| RES.3 | 375px, mở bàn phím ảo / thu chiều cao 600px | Ô đang nhập không bị che; cuộn được | |
| RES.4 | 375px, gây lỗi validation (summary dài) | Summary hiển thị đủ, không tràn ngang, modal cuộn được | |
| RES.5 | 768px và 1280px | Modal căn giữa, có độ rộng tối đa hợp lý; không giãn bất thường | |
| RES.6 | 375px trên `/Problems/Detail.aspx` | Modal nằm trên trình soạn code; đóng được; nền không cuộn | |
| RES.7 | Xoay ngang (landscape) ở điện thoại / giả lập | Hộp thoại cuộn được, không mất nút đóng | |

## DARK — Dark theme

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| DARK.1 | Bật dark theme, mở modal | Nền hộp thoại, chữ, viền, ô nhập đúng màu dark; không có phần nền trắng chói | |
| DARK.2 | Dark theme, backdrop | Nền mờ đủ tối, nội dung nền bên dưới vẫn phân biệt được | |
| DARK.3 | Dark theme, logo | Hiện logo trắng, ẩn logo thường | |
| DARK.4 | Dark theme, gây lỗi validation | Viền đỏ, thông báo lỗi và summary đọc rõ, đủ tương phản | |
| DARK.5 | Dark theme, thông báo đăng ký thành công | Thông báo thành công dễ đọc, đủ tương phản | |
| DARK.6 | Đổi theme khi modal đang mở (nếu có nút đổi theme truy cập được) | Màu cập nhật ngay, không vỡ bố cục | |
| DARK.7 | Light theme, kiểm tra tương tự DARK.1 | Màu đúng light; ô nhập, tab, nút nhìn rõ | |
| DARK.8 | Tab đang chọn, hover và focus của tab/nút trong dark theme | Trạng thái nhìn thấy rõ | |

## REG — Hồi quy

| ID | Bước | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|
| REG.1 | Chạy lại toàn bộ `docs/testing/manual-checklist-t18-t21-auth.md` trên `Account/Login.aspx` và `Account/Register.aspx` | Tất cả mục vẫn Pass (mật khẩu có `<`, double submit, hiển thị lỗi, ReturnUrl, khóa 5 lần, rate limit) | |
| REG.2 | `Account/Login.aspx` với ValidationGroup mặc định | Validator của trang Login không bị lẫn với `ModalLogin`/`ModalRegister`; summary chỉ hiện lỗi của form đang gửi | |
| REG.3 | `Account/Login.aspx` đăng nhập đúng không có ReturnUrl | Về trang mặc định như trước | |
| REG.4 | Dùng form tìm kiếm / lọc / phân trang ở `/Problems/` khi chưa đăng nhập (modal đóng) | Hoạt động bình thường; modal không chặn hay gửi form | |
| REG.5 | Detail.aspx: bấm "Chạy thử" và "Nộp bài" khi đã đăng nhập; khi chưa đăng nhập | Hành vi như trước (đã đăng nhập chạy được; chưa đăng nhập bị yêu cầu đăng nhập đúng cách) | |
| REG.6 | Detail.aspx: nhấn Enter trong trình soạn code | Xuống dòng như bình thường; không submit modal | |
| REG.7 | Đăng xuất | Đăng xuất thành công; trở lại trang chủ/trang hiện tại; header hiện lại link Đăng nhập/Đăng ký mở được modal | |
| REG.8 | Thông báo flash sau khi đăng ký ở `Account/Register.aspx` | Hiển thị đúng ở trang Login như trước; không hiện trùng ở modal | |
| REG.9 | Nguồn trang `/` khi chưa đăng nhập | Có đúng một `#brikAuthModal`; ID control của modal không trùng với ID trên trang; ViewState hợp lệ (không lỗi MAC) | |
| REG.10 | Mở modal, đăng nhập đúng rồi nhấn Back của trình duyệt nhiều lần | Không lỗi ViewState / không trang lỗi; trang cũ hiển thị hợp lý | |
| REG.11 | Mở hai tab trình duyệt, đăng nhập ở tab 1 rồi gửi modal ở tab 2 (đã hết hiệu lực) | Không 500; xử lý hợp lý (đã đăng nhập hoặc báo lại) | |
| REG.12 | Chạy `dotnet test BRIK.Tests --filter "Category!=Judge&Category!=Database"` | Toàn bộ unit test hiện có vẫn Pass | |

## Ghi chú kết quả

- Người kiểm thử: ______  Ngày: ______  Trình duyệt/phiên bản: ______
- Tổng số mục: 112 (AC1: 15, AC2: 20, AC3: 9, AC4: 7, AC5: 8, AC6: 15, A11Y: 11, RES: 7, DARK: 8, REG: 12)
- Lỗi phát hiện: ______
