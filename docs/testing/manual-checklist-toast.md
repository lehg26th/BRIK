# Checklist kiểm thử thủ công — Toast / Flash dùng chung

- **Môi trường:** F5 trong Visual Studio (IIS Express, `https://localhost:44391/`), LocalDB đã `Update-Database`, có tài khoản mẫu (vd `coder_01`, mật khẩu hợp lệ `Abcd1234x`) và một username/email chưa dùng để đăng ký. Chrome/Edge, mở DevTools khi cần.
- **Phạm vi:** `Common/Flash.cs`, `Controls/FlashMessage.ascx(.cs)`, `Site.Master`, `Scripts/site.js` (`initServerToasts`, `BRIK.toast`, `BRIK.dismissToasts`), `Content/css/components.css`/`base.css`; luồng Login, modal đăng nhập, UserMenu (đăng xuất), Profile/ChangePassword, Register, `/Problems/` (chọn ngẫu nhiên).
- **Quy ước:** "Toast" = phần tử do `BRIK.toast` tạo; "alert gốc" = `div` có `data-brik-toast` do `FlashMessage.ascx` render (JS đổi thành toast rồi xóa). Cột Pass/Fail ghi `Pass` hoặc `Fail` kèm ghi chú.
- **Mặc định:** thời gian tự ẩn 4500 ms, tối đa 3 toast cùng lúc.
- **Lưu ý code:** không có test tự động cho phần này vì logic nằm trong project web `BRIK` (code-behind/JS), `BRIK.Tests` không tham chiếu project web. `Flash.Set` (Session, fallback cookie `brik_flash`) là logic phụ thuộc `HttpContext`; nếu muốn unit test cần tách xuống Application.

## T1 — API client `BRIK.toast` (chạy trong Console của DevTools)

| ID | Bước | Dữ liệu | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|---|
| T1.1 | Gọi `BRIK.toast('Xin chào', 'success')` | type success | Toast hiện, icon `circle-check`, nút đóng (icon `x`); tự ẩn sau ~4,5 s | |
| T1.2 | Gọi lần lượt với type `info`, `warning`, `error` | message bất kỳ | Icon tương ứng `info`, `triangle-alert`, `circle-x`; màu theo từng loại | |
| T1.3 | Gọi `BRIK.toast('x', 'danger')` | alias | Hiển thị giống `error` | |
| T1.4 | Gọi `BRIK.toast('x')` không có type / `BRIK.toast('x','abc')` | type thiếu/sai | Không ném lỗi JS; toast hiện với kiểu mặc định hợp lý (ghi lại kiểu thực tế) | |
| T1.5 | `BRIK.toast('Giữ mãi', 'info', {duration: 0})` | duration 0 | Không tự ẩn sau 10 s; chỉ đóng khi bấm nút x | |
| T1.6 | `BRIK.toast('Ngắn', 'info', {duration: 1000})` | duration 1000 | Tự ẩn sau ~1 s | |
| T1.7 | Gọi 4-5 toast khác message liên tiếp | 5 message | Tối đa 3 toast hiển thị cùng lúc; không vỡ layout; toast cũ nhất bị loại (ghi lại hành vi) | |
| T1.8 | Gọi `BRIK.toast('Trùng','info')` hai lần cách nhau ~2 s | cùng message+type | Không sinh toast thứ hai; thời gian đếm lại từ đầu (toast tồn tại thêm ~4,5 s kể từ lần gọi sau) | |
| T1.9 | Gọi cùng message nhưng khác type | `('A','info')`, `('A','error')` | Hai toast riêng biệt | |
| T1.10 | Di chuột lên toast đang đếm giờ, giữ > 5 s | hover | Toast không ẩn khi đang hover; rời chuột thì tiếp tục đếm và ẩn | |
| T1.11 | Dùng Tab để focus vào nút đóng của toast, chờ > 5 s | focus | Toast không ẩn khi đang focus; blur thì tiếp tục đếm | |
| T1.12 | Bấm nút đóng (x) bằng chuột và bằng Enter/Space khi đang focus | | Toast đóng, có hiệu ứng ẩn; focus không bị kẹt (không lỗi console) | |
| T1.13 | Tạo vài toast rồi gọi `BRIK.dismissToasts()` | | Mọi toast bị ẩn/xóa | |
| T1.14 | `BRIK.toast('', 'info')`, `BRIK.toast(null,'info')` | message rỗng/null | Không ném lỗi JS; không hiện toast rỗng (ghi lại hành vi) | |
| T1.15 | Chặn tải lucide (DevTools > Network > Block request URL chứa `lucide`), tải lại trang, gọi `BRIK.toast('Không icon','success')` | không có lucide | Toast vẫn hiện, đóng được, không lỗi console làm hỏng trang (icon có thể trống) | |

## T2 — Đăng nhập

| ID | Bước | Dữ liệu | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|---|
| T2.1 | Chưa đăng nhập, mở `/Account/Login.aspx`, đăng nhập đúng | `coder_01` / `Abcd1234x` | Sau redirect, toast success "Đăng nhập thành công. Chào mừng trở lại, `<tên>`!" hiện; alert gốc không còn trong DOM sau khi JS chạy | |
| T2.2 | Sau T2.1, bấm F5 | | Toast không hiện lại (flash chỉ dùng một lần); không hộp thoại gửi lại form | |
| T2.3 | Sau T2.1, bấm Back rồi Forward | | Không hiện lại toast cũ; không trang lỗi | |
| T2.4 | Mở `/Problems/`, mở modal đăng nhập ở header, đăng nhập đúng | `coder_01` / `Abcd1234x` | Ở lại `/Problems/` (giữ query string); toast success hiện đúng một lần; modal không còn | |
| T2.5 | Đăng nhập sai mật khẩu (trang Login và modal) | mật khẩu sai | KHÔNG có toast success; lỗi hiện trong form/modal như cũ (modal tự mở lại) | |
| T2.6 | Tên hiển thị chứa ký tự HTML (xem T7) | | Tên hiển thị dạng text thô trong toast, không chạy script | |
| T2.7 | Đăng nhập với "Ghi nhớ" bật/tắt | | Toast hiện như nhau ở cả hai trường hợp | |
| T2.8 | Đăng nhập tài khoản role `User` từ `/Account/Login.aspx?ReturnUrl=/Admin/Problems.aspx` | `coder_01` / `Abcd1234x` | Kết thúc ở `/`; chỉ có toast warning "Bạn không có quyền truy cập khu vực quản trị."; toast success đăng nhập không hiện ở trang này hay trang kế tiếp (F5 cũng không) | |
| T2.9 | Đã đăng nhập role `User`, mở thẳng `/Admin/Problems.aspx` (URL authorization áp dụng dù chưa có trang, T27) | | Chuyển về `/`, toast warning hiện đúng một lần; F5 không hiện lại; không vòng lặp redirect | |
| T2.10 | Admin mở `/Admin/Problems.aspx` | `admin` | Không toast warning quyền truy cập; qua lớp phân quyền (404 vì chưa có trang là chấp nhận được) | |

## T3 — Đăng xuất

| ID | Bước | Dữ liệu | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|---|
| T3.1 | Đã đăng nhập, mở menu tài khoản, bấm Đăng xuất | | Chuyển về trang đích; toast info "Bạn đã đăng xuất." hiện (kể cả khi Session bị abandon, nhờ cookie `brik_flash`) | |
| T3.2 | Sau T3.1 xem cookie `brik_flash` trong DevTools > Application | | Cookie đã bị xóa sau khi toast hiển thị | |
| T3.3 | Sau T3.1 bấm F5 | | Toast không hiện lại | |
| T3.4 | Sau đăng xuất, bấm Back | | Không còn truy cập được trang cần đăng nhập (chuyển về Login); không toast "đăng nhập thành công" | |
| T3.5 | Đăng xuất rồi đăng nhập lại ngay | | Chỉ toast success của lần đăng nhập; toast "đã đăng xuất" cũ không còn sót | |

## T4 — Đổi mật khẩu

| ID | Bước | Dữ liệu | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|---|
| T4.1 | Mở `/Account/Profile.aspx#settings`, đổi mật khẩu đúng | mật khẩu cũ đúng, mới `Abcd1234y` | Toast success hiện; tab settings vẫn đúng; không có alert trùng lặp | |
| T4.2 | Mở `/Account/ChangePassword.aspx` khi đã đăng nhập | — | Chuyển ngay tới `/Account/Profile.aspx#settings`, tab Cài đặt đang mở, không có form riêng | |
| T4.3 | Đổi mật khẩu với mật khẩu cũ sai | cũ sai | KHÔNG toast success; lỗi hiện trong form | |
| T4.4 | Đổi mật khẩu với mật khẩu mới 7 ký tự | `abcdefg` | KHÔNG toast success; validator báo "Mật khẩu phải có từ 8 đến 128 ký tự." | |
| T4.5 | Sau T4.1 bấm F5 | | Toast không hiện lại; không hộp thoại gửi lại form (PRG) | |
| T4.6 | (Dọn dẹp) đặt lại mật khẩu cũ để các test sau dùng được | | Đổi thành công | |

## T5 — Đăng ký (KHÔNG dùng toast)

| ID | Bước | Dữ liệu | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|---|
| T5.1 | Đăng ký thành công qua trang `/Account/Register.aspx` | username/email mới | Notice hiện TRONG form đăng nhập như trước; không có toast | |
| T5.2 | Đăng ký thành công qua modal | username/email mới | Notice hiện trong form đăng nhập của modal; không có toast | |
| T5.3 | Đăng ký trùng username/email | dữ liệu đã tồn tại | Lỗi hiện trong form; không có toast | |

## T6 — Trang `/Problems/` nút "Chọn ngẫu nhiên 1 bài"

| ID | Bước | Dữ liệu | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|---|
| T6.1 | Mở `/Problems/` (có bài), bấm "Chọn ngẫu nhiên 1 bài" | | Toast info "Đang chọn ngẫu nhiên một bài…" hiện ngay khi bấm (trước khi chuyển trang) | |
| T6.2 | Tiếp T6.1, chờ chuyển sang `Detail.aspx` | | Toast success "Đã chọn ngẫu nhiên: `<tên bài>`" hiện trên trang Detail; toast info cũ không còn | |
| T6.3 | Sau T6.2 bấm F5 | | Toast success không hiện lại | |
| T6.4 | Lọc để danh sách rỗng (vd từ khóa không khớp), bấm "Chọn ngẫu nhiên 1 bài" | từ khóa vô nghĩa | Toast warning hiện; KHÔNG chuyển trang; URL và bộ lọc giữ nguyên | |
| T6.5 | Sau T6.1 (khi vừa chuyển sang Detail) bấm Back về `/Problems/` | | Toast info "Đang chọn..." cũ bị ẩn (không hiện từ bfcache/lịch sử) | |
| T6.6 | Bấm nút liên tiếp nhiều lần nhanh | | Không chồng quá 3 toast; message trùng được đếm lại giờ, không nhân đôi | |
| T6.7 | Tên bài chứa ký tự đặc biệt (`<`, `&`, `"`) nếu có dữ liệu | | Tên hiển thị thô trong toast, không bị giải mã HTML | |

## T7 — XSS và dữ liệu không tin cậy

| ID | Bước | Dữ liệu | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|---|
| T7.1 | Đăng ký user có tên `<img src=x onerror=alert(1)>` (nếu validation cho phép; nếu bị chặn thì ghi "N/A, validation chặn"), rồi đăng nhập | tên chứa HTML | Toast chào hiển thị chuỗi thô; không có hộp thoại `alert`; không có phần tử `img` thật trong DOM toast | |
| T7.2 | Đã có cookie `brik_flash` (xem T3), sửa tay giá trị trong DevTools thành chuỗi chứa `<script>alert(1)</script>` hoặc `<img src=x onerror=alert(1)>` rồi tải lại trang | cookie bị sửa | Nếu server chấp nhận: toast hiện text thô, không chạy script. Nếu server từ chối giá trị: không toast, không lỗi 500 | |
| T7.3 | Sửa cookie `brik_flash` thành giá trị rác/không đúng định dạng (base64 hỏng, rỗng, rất dài > 4 KB) | cookie rác | Không 500; không toast hoặc toast an toàn; cookie bị dọn | |
| T7.4 | Sửa cookie `brik_flash` với type lạ (`type=evil`) | type sai | Không lỗi; rơi về kiểu mặc định hoặc bỏ qua | |
| T7.5 | `BRIK.toast('<b>đậm</b><script>alert(1)</script>','info')` trong Console | HTML | Hiện text thô, không in đậm, không chạy script | |
| T7.6 | View Source trang sau đăng nhập: tìm alert gốc `data-brik-toast` | | Nội dung được mã hóa (`&lt;`...), không có HTML thô chưa mã hóa | |

## T8 — Giao diện, theme, responsive

| ID | Bước | Dữ liệu | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|---|
| T8.1 | Light theme, hiện đủ 4 loại toast | | Màu nền, viền, chữ, icon đủ tương phản và đọc rõ | |
| T8.2 | Dark theme, hiện đủ 4 loại toast | | Như T8.1; không chói/mất chữ | |
| T8.3 | Đổi theme khi toast đang hiện | | Toast đổi màu theo theme, không vỡ | |
| T8.4 | Viewport 375 px (DevTools device toolbar) | | Toast rộng full width, lề 16 px mỗi bên, không tràn ngang, không che nút quan trọng đến mức không dùng được | |
| T8.5 | Viewport desktop 1366 px và 1920 px | | Toast đúng vị trí quy ước (góc), độ rộng hợp lý, không đè header cố định | |
| T8.6 | Message dài (~300 ký tự) và một từ rất dài không ngắt | | Xuống dòng/ngắt từ, không tràn ra ngoài toast | |
| T8.7 | Bật `prefers-reduced-motion: reduce` (DevTools > Rendering) | | Không có hiệu ứng trượt/chuyển động lớn; toast vẫn hiện và ẩn đúng | |
| T8.8 | Toast cùng lúc với modal đăng nhập đang mở | | Toast nằm trên (z-index) và không bị modal/backdrop che | |
| T8.9 | Toast không chặn thao tác phần còn lại của trang (click xuyên vùng trống quanh toast) | | Vùng chứa toast không chặn click ngoài phần tử toast | |

## T9 — Trợ năng (a11y)

| ID | Bước | Dữ liệu | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|---|
| T9.1 | Kiểm tra DOM toast success/info trong DevTools | | `role="status"` và `aria-live="polite"` (hoặc tương đương) | |
| T9.2 | Kiểm tra DOM toast warning/error | | `role="alert"` và `aria-live="assertive"` (hoặc tương đương) | |
| T9.3 | Dùng NVDA/Narrator, gọi `BRIK.toast` | | Nội dung được đọc khi toast xuất hiện; icon trang trí có `aria-hidden="true"` | |
| T9.4 | Nút đóng có tên truy cập | | Có `aria-label` (vd "Đóng"); thao tác được bằng bàn phím | |
| T9.5 | Chỉ dùng bàn phím: Tab tới nút đóng, Enter | | Toast đóng; thứ tự Tab không bị kẹt | |

## T10 — Tắt JavaScript (suy giảm êm)

| ID | Bước | Dữ liệu | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|---|
| T10.1 | Tắt JavaScript (DevTools > Command menu > Disable JavaScript), mở `/Account/Login.aspx`, đăng nhập đúng | | Alert gốc (success) vẫn hiển thị trong trang (không toast); nội dung đọc được | |
| T10.2 | Với JS tắt, đăng xuất | | Alert gốc "Bạn đã đăng xuất." hiển thị | |
| T10.3 | Với JS tắt, đổi mật khẩu thành công | | Alert gốc hiển thị | |
| T10.4 | Bật lại JS, lặp T2.1 | | Alert gốc bị thay bằng toast; không còn alert trùng trên trang | |

## T11 — Hồi quy và độ bền

| ID | Bước | Dữ liệu | Kết quả mong đợi | Pass/Fail |
|---|---|---|---|---|
| T11.1 | Thực hiện thao tác đặt flash rồi redirect (đăng nhập), quan sát khi trang đích có redirect trung gian | | Flash không bị tiêu thụ ở trang bị redirect (notice bị bỏ qua khi đang redirect); chỉ hiện ở trang đích cuối | |
| T11.2 | Mở hai tab cùng phiên, đăng xuất ở tab A, quan sát tab B và A | | Toast chỉ hiện ở trang nhận flash đầu tiên; không hiện hai lần ở cả hai tab; không lỗi | |
| T11.3 | Trang không dùng flash (`/`, `/Problems/`) tải bình thường | | Không toast thừa; không lỗi console | |
| T11.4 | Kiểm tra Console trên mọi trang đã thử | | Không lỗi JS đỏ liên quan `BRIK.toast`/`initServerToasts` | |
| T11.5 | Cookie `brik_flash` cờ bảo mật (khi dùng fallback) | | Có `HttpOnly` (nếu thiết kế yêu cầu) và `Secure` trên HTTPS; hết hạn/xóa sau khi dùng. Ghi lại giá trị thực tế | |
| T11.6 | Trang Detail/Problems/Profile vẫn hoạt động (submit bài, đổi tab Profile, lọc danh sách) | | Không hỏng chức năng sẵn có do thay đổi `site.js`/`FlashMessage` | |
