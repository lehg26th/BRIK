# Checklist thủ công: sửa lỗi bảo mật T43 (ReturnUrl, đường dẫn Admin, giới hạn đăng ký)

Môi trường: IIS Express `https://localhost:44391/`. Mật khẩu admin: theo `Seed:AdminPassword` trong `AppSettings.secrets.config`. Dùng cửa sổ ẩn danh hoặc xóa cookie giữa các mục khi cần.

Chuẩn bị: một tài khoản user thường (ví dụ `tester_01`), một tài khoản admin (từ seed).

## 1. ReturnUrl độc hại bị bỏ qua (open redirect)

Với mỗi URL dưới đây, mở trang đăng nhập, đăng nhập bằng user thường và quan sát nơi trình duyệt chuyển tới.

| # | URL mở | Kết quả mong đợi |
|---|---|---|
| 1.1 | `/Account/Login.aspx?ReturnUrl=%2F%2509%2Fevil.com` | Sau đăng nhập về `/` (trang chủ), không rời khỏi `localhost:44391` |
| 1.2 | `/Account/Login.aspx?ReturnUrl=%2F%2Fevil.com` | Về `/` |
| 1.3 | `/Account/Login.aspx?ReturnUrl=https%3A%2F%2Fevil.com` | Về `/` |
| 1.4 | `/Account/Login.aspx?ReturnUrl=%2F%5Cevil.com` | Về `/` |
| 1.5 | `/Account/Login.aspx?ReturnUrl=javascript%3Aalert(1)` | Về `/`, không hiện hộp thoại alert |
| 1.6 | `/Account/Login.aspx?ReturnUrl=%2Fevil.com%0d%0aSet-Cookie%3Ax` | Về `/`, không có cookie `x` trong DevTools |

## 2. ReturnUrl hợp lệ vẫn hoạt động

- [ ] Mở `/Account/Login.aspx?ReturnUrl=%2FProblems%2FDetail.aspx%3Fslug%3Dtwo-sum`, đăng nhập: về đúng `/Problems/Detail.aspx?slug=two-sum`.
- [ ] Mở `/Account/Login.aspx?ReturnUrl=%2FLeaderboard.aspx`, đăng nhập: về `/Leaderboard.aspx`.
- [ ] Mở `/Account/Login.aspx?ReturnUrl=%2FAccount%2FProfile.aspx%23submissions`: về hồ sơ, đúng mục lịch sử nộp bài.

## 3. User thường không vào được /Admin dù mã hóa tên đường dẫn

Đăng nhập bằng user thường, rồi mở lần lượt:

- [ ] `/%41dmin/Users.aspx`
- [ ] `/%2541dmin/Users.aspx`
- [ ] `/x/../Admin/Users.aspx`
- [ ] `/ADMIN/Users.aspx`

Mong đợi mỗi mục: trình duyệt về `/`, hiện toast cảnh báo (không có quyền), không có vòng lặp chuyển hướng (không báo `ERR_TOO_MANY_REDIRECTS`), thanh địa chỉ không kẹt ở `Login.aspx`.

Đối chứng:
- [ ] Khi chưa đăng nhập, mở `/%41dmin/Users.aspx`: được chuyển tới trang đăng nhập, `ReturnUrl` không đưa user thường vào khu Admin.
- [ ] Đăng nhập admin rồi mở `/Admin/Users.aspx` và `/%41dmin/Users.aspx`: vào được bình thường.
- [ ] Đường dẫn `/Administrator` (không phải khu Admin) không bị coi là khu Admin: trả 404 thường, không báo toast "không có quyền".

## 4. Giới hạn đăng ký 5 tài khoản/giờ theo IP

- [ ] Từ cùng một máy, đăng ký liên tiếp 5 tài khoản hợp lệ (`rl_user_1` .. `rl_user_5`, email khác nhau): cả 5 đều thành công.
- [ ] Đăng ký tài khoản thứ 6 với dữ liệu hợp lệ: bị chặn, hiện thông báo tiếng Việt "Bạn đã đăng ký quá nhiều tài khoản. Vui lòng thử lại sau.", không tạo user mới (kiểm tra ở Admin > Users).
- [ ] Đăng nhập bằng một tài khoản đã có vẫn hoạt động bình thường khi đã bị chặn đăng ký (hai bộ đếm riêng).
- [ ] Nhập sai định dạng (mật khẩu ngắn, xác nhận không khớp) nhiều lần: chỉ báo lỗi validation, không làm hết lượt đăng ký.
- [ ] Đăng ký trùng tên đăng nhập hoặc email vẫn bị tính một lượt (thử 5 lần trùng, lần kế tiếp hợp lệ phải bị chặn).
- [ ] Sau khi khởi động lại ứng dụng (recycle) bộ đếm được đặt lại: đăng ký lại được (bộ đếm nằm trong bộ nhớ).

## 5. Đăng ký qua modal vẫn quay lại đúng trang

- [ ] Mở `/Problems/` (đăng xuất), bấm Đăng ký trong header để mở modal, đăng ký hợp lệ: sau khi xong vẫn ở `/Problems/` (đã đăng nhập).
- [ ] Làm tương tự trên `/Problems/Detail.aspx?slug=two-sum`: quay lại đúng bài đó, không về trang chủ.
- [ ] Làm tương tự trên `/Leaderboard.aspx`: quay lại bảng xếp hạng.
- [ ] Trang đăng ký đầy đủ `/Account/Register.aspx?ReturnUrl=%2F%2509%2Fevil.com`: sau đăng ký về `/`, không tới `evil.com`.

Ghi kết quả (Đạt / Không đạt) và ngày giờ kiểm tra bên cạnh từng mục.
