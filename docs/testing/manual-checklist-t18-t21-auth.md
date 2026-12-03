# Checklist kiểm thử thủ công — Đăng ký / Đăng nhập (T18, T21)

- **Môi trường:** F5 trong Visual Studio (IIS Express, `https://localhost:44391/`), LocalDB đã `Update-Database`, đã có tài khoản mẫu (vd `coder_01`).
- **Phạm vi:** `Account/Register.aspx`, `Account/Login.aspx`, rate limit đăng nhập theo IP (chỉ đếm lần thất bại), khóa tài khoản 5 lần sai, unique `UserName`/`Email`.
- **Lưu ý:** Mục A1-A4 và B1-B2 cần mật khẩu có ký tự `<` (`ValidateRequestMode="Disabled"` chỉ trên ô mật khẩu). Các ô khác vẫn phải bị RequestValidation chặn.

## A. Mật khẩu chứa ký tự đặc biệt

| # | Kịch bản | Thao tác | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| A1 | Đăng ký với `<` | Đăng ký với mật khẩu `abc<def123` (cả ô xác nhận) | Đăng ký thành công, không trang lỗi 500 / `HttpRequestValidationException` | [ ] |
| A2 | Đăng nhập với `<` | Đăng nhập bằng tài khoản vừa tạo, mật khẩu `abc<def123` | Đăng nhập thành công | [ ] |
| A3 | Sai mật khẩu có `<` | Đăng nhập với mật khẩu `xyz<abc999` (sai) | Hiện "Tên đăng nhập hoặc mật khẩu không đúng.", không 500 | [ ] |
| A4 | Chuỗi `&#` | Đăng ký và đăng nhập với mật khẩu `ab&#12;cd34` | Không 500; đăng ký/đăng nhập thành công | [ ] |
| A5 | Không lộ mật khẩu | Sau lỗi postback, xem lại ô mật khẩu và nguồn trang | Ô mật khẩu rỗng; mật khẩu không xuất hiện trong HTML | [ ] |
| A6 | Ô khác vẫn được bảo vệ | Nhập `<script>alert(1)</script>` vào ô Tên đăng nhập / Email | Bị chặn (trang lỗi request validation hoặc thông báo hợp lệ), không chạy script | [ ] |

## B. Double submit và đăng ký trùng

| # | Kịch bản | Thao tác | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| B1 | Bấm đúp nút Đăng ký | Điền form hợp lệ, bấm nút 2 lần liên tiếp rất nhanh | Chỉ 1 tài khoản được tạo; không trang lỗi 500 | [ ] |
| B2 | Gửi đồng thời | Dùng DevTools (Replay XHR) hoặc script gửi 4 POST giống nhau cùng lúc | Đúng 1 request thành công; các request còn lại hiện thông báo "Tên đăng nhập hoặc email đã được sử dụng.", không có HTTP 500 | [ ] |
| B3 | Trùng tên đăng nhập | Đăng ký lại cùng username (khác hoa/thường) | Thông báo trùng bằng tiếng Việt, không 500 | [ ] |
| B4 | Trùng email | Đăng ký lại cùng email | Thông báo trùng bằng tiếng Việt, không 500 | [ ] |

## C. Hiển thị lỗi và accessibility

| # | Kịch bản | Thao tác | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| C1 | Summary hiện đủ lỗi | Để trống toàn bộ form Đăng ký, bấm gửi | `ValidationSummary` liệt kê ĐỦ mọi lỗi (tên, email, mật khẩu, xác nhận), không chỉ lỗi đầu tiên | [ ] |
| C2 | Summary đủ lỗi khi tắt JS | Tắt JavaScript, lặp lại C1 | Giống C1 (validate phía server) | [ ] |
| C3 | Ô sai tô đỏ | Nhập sai một số ô rồi gửi | Mỗi ô sai có viền đỏ (`is-invalid`) và `aria-invalid="true"`; ô đúng không bị tô | [ ] |
| C4 | Tô đỏ khi tắt JS | Tắt JavaScript, lặp lại C3 | Giống C3 (server render class và `aria-invalid`) | [ ] |
| C5 | Sửa lại thì hết đỏ | Nhập đúng ô đang đỏ | Viền đỏ và `aria-invalid` được gỡ (JS bật) | [ ] |
| C6 | Thông báo lỗi không tự ẩn | Gây lỗi (sai mật khẩu, trùng username), chờ > 10 giây | Thông báo lỗi vẫn hiển thị | [ ] |
| C7 | Thông báo thành công tự ẩn | Đăng ký thành công / sự kiện có thông báo thành công, chờ | Thông báo thành công tự ẩn sau thời gian định sẵn | [ ] |
| C8 | Email không hợp lệ | Nhập email `abc`, gửi | Chỉ hiện thông báo tiếng Việt của ứng dụng; KHÔNG có tooltip tiếng Anh của trình duyệt ("Please include an '@'...") | [ ] |
| C9 | Focus và đọc màn hình | Gửi form lỗi, dùng Tab / screen reader | Summary có `role="alert"` hoặc tương đương; focus hợp lý | [ ] |

## D. Đăng nhập

| # | Kịch bản | Thao tác | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| D1 | Remember me bật | Đăng nhập có tick Ghi nhớ, xem cookie `.ASPXAUTH` | Cookie persistent (có ngày hết hạn); đóng/mở lại trình duyệt vẫn đăng nhập | [ ] |
| D2 | Remember me tắt | Đăng nhập không tick | Cookie session; đóng trình duyệt thì mất đăng nhập | [ ] |
| D3 | ReturnUrl hợp lệ | Mở `/Problems/` trang cần đăng nhập (hoặc `Login.aspx?ReturnUrl=%2FProblems%2F`), đăng nhập | Chuyển về URL nội bộ đó | [ ] |
| D4 | ReturnUrl ngoại lai | `Login.aspx?ReturnUrl=https%3A%2F%2Fevil.example` hoặc `//evil.example`, đăng nhập | Không chuyển ra ngoài; về trang chủ mặc định | [ ] |
| D5 | Khóa 5 lần sai | Nhập sai mật khẩu 5 lần liên tiếp cùng một tài khoản | Lần 5 báo tài khoản tạm khóa 15 phút; lần 6 với mật khẩu ĐÚNG vẫn bị từ chối | [ ] |
| D6 | Hết khóa | Sau 15 phút (hoặc chỉnh DB `LockedUntil`), đăng nhập đúng | Thành công | [ ] |
| D7 | Thông báo chung | Sai tên đăng nhập và sai mật khẩu | Cùng một thông báo, không lộ tài khoản có tồn tại hay không | [ ] |
| D8 | Rate limit chỉ đếm lần sai | Đăng nhập ĐÚNG, đăng xuất, lặp lại 25 lần liên tiếp từ cùng IP trong 15 phút | Cả 25 lần đều thành công, không thông báo "quá nhiều lần" | [ ] |
| D9 | Rate limit khi sai nhiều | Thử 20 lần sai (tên đăng nhập khác nhau để tránh khóa tài khoản) từ cùng IP, sau đó đăng nhập đúng | Lần thứ 21 bị chặn bằng thông báo thử lại sau ít phút, kể cả khi mật khẩu đúng | [ ] |
| D10 | Đăng nhập khi đã đăng nhập | Mở lại `Login.aspx` khi đã đăng nhập | Hành vi theo đặc tả (chuyển hướng hoặc hiển thị hợp lý), không lỗi | [ ] |
| D11 | Back/Refresh sau đăng nhập (PRG) | Đăng nhập xong, nhấn F5 / Back | Không gửi lại form (không popup resubmit) | [ ] |

## E. Request validation ở các ô không phải mật khẩu

Form có `novalidate` (để chỉ hiện thông báo tiếng Việt của ứng dụng) và request validation của ASP.NET vẫn bật cho mọi ô trừ mật khẩu.

| # | Kịch bản | Thao tác | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| E1 | Email chứa `<` | Trang Đăng ký: nhập email `a<b@c.d`, các ô khác hợp lệ, gửi | Hiện lỗi validate tiếng Việt cho ô email (ví dụ "Địa chỉ email không hợp lệ."), KHÔNG ra trang lỗi 500 | [ ] |
| E2 | Tên đăng nhập chứa `<` ở Login | Trang Đăng nhập: nhập tên đăng nhập `<abc`, mật khẩu bất kỳ, gửi | Hiện lỗi validate tiếng Việt, KHÔNG ra trang lỗi 500 | [ ] |
| E3 | Bỏ qua validator | Dùng DevTools/curl gửi POST thủ công, ô không phải mật khẩu chứa `<script` | Trang lỗi 400 thân thiện (không phải 500, không lộ stack trace) | [ ] |
| E4 | Mật khẩu vẫn chấp nhận `<` | Sau E1-E3, lặp lại A1-A2 | Vẫn đăng ký/đăng nhập được với `abc<def123` | [ ] |

## F. Độ dài mật khẩu (GĐ-01: 8 đến 128 ký tự)

Quy tắc áp dụng khi ĐĂNG KÝ. Đăng nhập không kiểm tra độ dài, nên tài khoản cũ có mật khẩu 6-7 ký tự vẫn đăng nhập được.

| # | Kịch bản | Thao tác | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| F1 | 7 ký tự bị từ chối | Đăng ký với mật khẩu `abcdefg` (7 ký tự, cả ô xác nhận) | Hiện đúng thông báo "Mật khẩu phải có từ 8 đến 128 ký tự.", không tạo tài khoản | [ ] |
| F2 | 6 ký tự bị từ chối | Đăng ký với mật khẩu `abcdef` | Giống F1 | [ ] |
| F3 | 8 ký tự được chấp nhận | Đăng ký với mật khẩu `abcdefgh` | Đăng ký thành công | [ ] |
| F4 | 128 ký tự được chấp nhận | Đăng ký với mật khẩu 128 ký tự (vd 128 chữ `a`) | Đăng ký thành công | [ ] |
| F5 | 129 ký tự bị từ chối | Đăng ký với mật khẩu 129 ký tự | Hiện "Mật khẩu phải có từ 8 đến 128 ký tự." | [ ] |
| F6 | Tắt JavaScript | Lặp lại F1 khi tắt JS | Vẫn hiện đúng thông báo (validate server) | [ ] |
| F7 | Thông báo của validator | Gõ mật khẩu 7 ký tự rồi rời ô (JS bật) | Thông báo phía client cùng nội dung "8 đến 128", không còn chữ "6" | [ ] |
| F8 | Tài khoản cũ (6-7 ký tự) vẫn đăng nhập | Với tài khoản có mật khẩu 6 ký tự đã tồn tại từ trước (tạo trực tiếp trong DB hoặc seed cũ), đăng nhập | Đăng nhập thành công, không báo lỗi độ dài | [ ] |
