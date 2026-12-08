# Checklist kiểm thử thủ công — T24: Hồ sơ cá nhân, Đổi mật khẩu & Phân quyền khu `/Admin`

- **Môi trường:** IIS Express (`https://localhost:44391/`), DB `BRIK` đã seed (có tài khoản `admin`, mật khẩu admin theo `Seed:AdminPassword` trong `AppSettings.secrets.config` (không ghi vào tài liệu), và 1 tài khoản `User` thường tự đăng ký).
- **Phạm vi SRS:** `F-05` (phân quyền `/Admin` & trang bảo vệ), `F-06` (xem hồ sơ), `F-07` (đổi mật khẩu), `F-09` (hủy phiên user bị khóa), `F-33` (thống kê cá nhân), `GĐ-01`, `GĐ-04`, `GĐ-05`.

## A. Bảo vệ trang & Phân quyền khu `/Admin` (`F-05`)

| # | Kịch bản | Thao tác | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| A1 | Guest vào `/Account/Profile.aspx` | Khi chưa đăng nhập, mở `/Account/Profile.aspx` | Chuyển hướng về `/Account/Login.aspx?ReturnUrl=%2fAccount%2fProfile.aspx` | [ ] |
| A2 | Guest vào `/Account/ChangePassword.aspx` | Khi chưa đăng nhập, mở `/Account/ChangePassword.aspx` | Chuyển hướng về `/Account/Login.aspx?ReturnUrl=%2fAccount%2fChangePassword.aspx` | [ ] |
| A3 | Guest vào `/Admin/Problems.aspx` | Khi chưa đăng nhập, mở `/Admin/Problems.aspx` | Chuyển hướng về `/Account/Login.aspx?ReturnUrl=%2fAdmin%2fProblems.aspx` | [ ] |
| A4 | User thường vào `/Admin/Problems.aspx` | Đăng nhập tài khoản role `User`, mở `/Admin/Problems.aspx` | Chuyển về trang chủ `/` (không còn ở `Login.aspx`, không còn panel `pnlAccessDenied`), hiện toast warning "Bạn không có quyền truy cập khu vực quản trị.", **không bị vòng lặp redirect** và không lộ dữ liệu Admin | [ ] |
| A4b | Không vòng lặp redirect với user thường | Như A4, quan sát tab Network (bật Preserve log) | Chuỗi redirect hữu hạn, kết thúc ở `/` với 200; không có `ERR_TOO_MANY_REDIRECTS` | [ ] |
| A4c | User thường đăng nhập qua ReturnUrl Admin | Chưa đăng nhập, mở `/Account/Login.aspx?ReturnUrl=/Admin/Problems.aspx`, đăng nhập tài khoản role `User` | Kết thúc ở `/`; chỉ thấy toast warning quyền truy cập; toast "Đăng nhập thành công" **không** bật lại ở trang kế tiếp (không hiện cả hai chồng nhau, không hiện lại sau F5) | [ ] |
| A4d | Guest không đổi hành vi | Như A3 sau khi đã đăng xuất | Vẫn chuyển tới `/Account/Login.aspx?ReturnUrl=…`, không toast quyền truy cập | [ ] |
| A5 | Admin vào `/Admin/Problems.aspx` | Đăng nhập `admin`, bấm mục **Quản trị** trên header hoặc mở `/Admin/Problems.aspx` | Qua lớp phân quyền (không bị đẩy về Login), trả về `404` (**Không tìm thấy trang**) vì trang quản trị chưa dựng UI (sẽ làm ở T27) | [ ] |

## B. Hồ sơ cá nhân & chống IDOR (`F-06`, `F-33`, `GĐ-05`)

| # | Kịch bản | Thao tác | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| B1 | Xem hồ sơ của chính mình | Đăng nhập User `alice`, bấm **Hồ sơ cá nhân** trong menu góc phải | HTTP 200, hiện đúng tên đăng nhập, email, vai trò, ngày tham gia, tổng điểm, tiến độ Easy/Medium/Hard và tỉ lệ AC cá nhân | [ ] |
| B2 | Chống IDOR qua query string | Đang đăng nhập `alice`, mở `/Account/Profile.aspx?userId=1` và `?id=1` | Vẫn chỉ hiển thị hồ sơ của `alice`, tham số trên URL bị bỏ qua hoàn toàn | [ ] |

## C. Đổi mật khẩu (`F-07`, `GĐ-01`)

| # | Kịch bản | Thao tác | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| C1 | Bỏ trống trường / mật khẩu < 8 ký tự / xác nhận lệch | Bấm **Đổi mật khẩu** với từng trường hợp lỗi | Validation Controls chặn đúng, highlight ô lỗi, hiện danh sách lỗi tiếng Việt | [ ] |
| C2 | Sai mật khẩu hiện tại | Nhập sai mật khẩu cũ, nhập mật khẩu mới hợp lệ, bấm **Đổi mật khẩu** | Hiện `"Mật khẩu hiện tại không đúng."`, mật khẩu cũ vẫn đăng nhập được | [ ] |
| C3 | Đổi mật khẩu thành công (kể cả ký tự `<`) | Nhập đúng mật khẩu cũ, mật khẩu mới hợp lệ (vd: `New<Pass>123`), bấm **Đổi mật khẩu** | Không lỗi RequestValidation, chuyển về `/Account/Profile.aspx` kèm flash `"Đổi mật khẩu thành công."`; đăng xuất rồi thử mật khẩu cũ bị từ chối, mật khẩu mới đăng nhập thành công | [ ] |

## D. Hủy phiên tài khoản bị khóa (`F-09 AC2`, `GĐ-04`)

| # | Kịch bản | Thao tác | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| D1 | Khóa tài khoản đang đăng nhập | Đăng nhập `bob`, cập nhật `Users.IsLocked = 1` trong SQL, rồi tải lại `/Account/Profile.aspx` | Phiên của `bob` bị hủy ngay ở request kế tiếp (cookie bị xóa) và bị chuyển về `/Account/Login.aspx` | [ ] |

## E. Giao diện & Responsive

| # | Kịch bản | Thao tác | Kết quả mong đợi | Đạt |
|---|---|---|---|---|
| E1 | Light / Dark theme | Chuyển đổi theme sáng/tối trên `Profile.aspx` (cả hai tab) | Màu chữ, thẻ, thanh tiến độ và nút tương phản rõ, không lỗi Console/404 | [ ] |
| E2 | Responsive `375px` | Mở DevTools mobile `375px` trên cả 2 trang | Không cuộn ngang, các thẻ xếp dọc gọn gàng | [ ] |
