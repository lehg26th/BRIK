# Audit bảo mật T40: Account + khu Admin (bản cuối sau T43)

**Ngày:** 2026-12-08. **Nhánh:** `feature/t40-t43-security` (chưa commit). **Mục đích:** đầu vào cho T43; mục 0 là kết quả kiểm lại sau T43. Các mục 1 đến 7 giữ nguyên làm hồ sơ phát hiện ban đầu.

## 0. Trạng thái sau T43 (kiểm lại ngày 2026-12-08)

**Kết luận: còn Critical 0, High 0. Đạt tiêu chí T43 "Không còn Critical/High".** Phát hiện Medium còn lại đều đã được người dùng chốt là hạn chế hoặc chấp nhận rủi ro (M2, M4, M5). Chưa chạy lại `dotnet test` trong lượt này (audit chỉ đọc mã); các kết luận dưới đây là suy luận từ mã nguồn.

| Mã | Trạng thái | Chi tiết |
|---|---|---|
| M1 open redirect | **Đã sửa** | `BRIK.Application/Accounts/ReturnUrlPolicy.cs:25-56` (`ToSafeLocalUrl`), được `Security/FormsAuthHelper.cs:143-146` ủy quyền; test `BRIK.Tests/Application/Accounts/ReturnUrlPolicyTests.cs`. |
| L1 vòng redirect `/%41dmin` | **Đã sửa** | `ReturnUrlPolicy.IsAdminPath:62-84` (bỏ query/fragment, giải mã đến khi ổn định, chuẩn hóa `..`, `\`, `//`), dùng ở `Account/Login.aspx.cs:37`. |
| M3 đăng ký không rate limit | **Đã sửa phần (a)** | `AccountService.cs:114` (`register:ip:<ip>`, 5 lần/1 giờ, sau validation định dạng, trước kiểm trùng và PBKDF2); `Controls/RegisterForm.ascx.cs:95` truyền `Request.UserHostAddress`; test `AccountServiceRegisterRateLimitTests.cs`. Phần (b) (ViewState `Admin/Users.aspx`) chưa làm, chuyển thành hạn chế: tấn công cần vượt 5 tài khoản/giờ/IP nên nhiều IP mới đủ làm ViewState vượt 1 MB. |
| M5 mật khẩu seed trong docs | **Chấp nhận rủi ro** | Dòng 3 của `docs/testing/manual-checklist-t24-profile-admin-auth.md` đã thay bằng chỉ dẫn "xem `AppSettings.secrets.config`". Người dùng quyết định không đổi mật khẩu seed vì ứng dụng chỉ chạy cục bộ (LocalDB, IIS Express), không triển khai, mật khẩu chỉ dùng demo. Giá trị cũ vẫn còn trong 1 commit lịch sử (`git log --all -S`: 1 commit); không viết lại lịch sử. Điều kiện của việc chấp nhận: nếu repo đẩy công khai hoặc có bản triển khai thật thì phải đổi mật khẩu trước. Mật khẩu `brik-runner`: 0 commit trong lịch sử. |
| M2 vé không thu hồi | **Hạn chế báo cáo** | Không sửa theo quyết định phạm vi T43. Cookie `.BRIKAUTH` bị đánh cắp còn hiệu lực đến 14 ngày sau đổi mật khẩu/đăng xuất. |
| M4 khóa tài khoản từ xa | **Hạn chế báo cáo** | Không sửa (cần migration tách cột khóa). Đánh đổi: ưu tiên chống brute-force hơn tính sẵn sàng của tài khoản Admin. |
| L2, L3, L4, L5, L6, L7, L8 | **Hạn chế báo cáo** (không sửa trong T43) | Không có kịch bản vượt quyền; L3 (cookie session), L2 (flash), L5 (logout GET), L8 (CSP/HSTS/no-store) là ứng viên sửa nếu còn thời gian. |
| K1 đến K5 | **Hạn chế báo cáo** | Như mục 2. |
| N1 (mới) | **Còn mở, Info** | `ReturnUrl` chứa khoảng trắng mã hóa (`%20`) bị coi là không an toàn, nên người dùng quay về `~/` thay vì trang gốc (`ReturnUrlPolicy.cs:100`, nguồn: `Problems/Detail.aspx.cs:331` truyền `Request.RawUrl`). Chỉ ảnh hưởng tiện dụng (an toàn theo hướng chặn), không phải lỗ hổng. |
| N2 (mới) | **Hạn chế báo cáo, Low** | Rate limit đăng ký/đăng nhập theo chuỗi IP: kẻ tấn công có khối IPv6 /64 xoay địa chỉ để né giới hạn; IP rỗng gộp chung vào khóa `unknown` (`AccountService.cs:231`, chặn chung, an toàn theo hướng đóng). Sau reverse proxy mọi người dùng cùng một IP; không áp dụng ở chạy cục bộ. Bộ đếm mất khi recycle app pool. |

### Kiểm lại các payload (suy luận từ mã, chưa chạy runtime)

`Request.QueryString` đã giải mã 1 lần, `ToSafeLocalUrl` giải mã thêm tối đa 4 lần và kiểm tra từng dạng (đầu `/`, ký tự thứ hai không phải `/` hay `\`, không ký tự điều khiển/khoảng trắng/`\`, không `:` trong đoạn đầu), cuối cùng `Uri.TryCreate(Relative)`.

| Payload | Kết quả |
|---|---|
| `/%09/evil.com`, `/\t/` | Chặn (tab sau giải mã, `IsControl`) |
| `/%2509/` | Chặn (giải mã lần 2 ra tab) |
| `/%5C`, `/%2F/`, `/%2Fevil.com` | Chặn (dạng giải mã bắt đầu `/\` hoặc `//`) |
| `／／evil.com` (fullwidth solidus) | Chặn (ký tự đầu không phải `/`); `/／evil.com` là đường dẫn cục bộ, trình duyệt không chuẩn hóa U+FF0F thành `/` trong path |
| `/%E3%80%82evil.com`, `/．/evil.com` | Cho qua nhưng là đường dẫn cục bộ trên cùng nguồn, không phải host |
| `/%u002f` | Cho qua; `Uri.UnescapeDataString` không giải mã `%u`, trình duyệt coi là ký tự thường |
| `/.//evil.com`, `/..//evil.com` | Cho qua; trình duyệt phân tích như path (WHATWG giữ `/.` khi tuần tự hóa), không thành host |
| URL dài hoặc lồng mã hóa | Giới hạn 5 lượt giải mã, mỗi lượt O(n); độ dài bị giới hạn bởi `maxQueryString`/`maxUrl` của IIS. Không DoS |
| `IsAdminPath("/%2e%2e/Admin")` | True (chuẩn hóa `..`), đúng hướng |
| `IsAdminPath("/Admin%00")`, `"/Admin;x"` | False, nhưng `ToSafeLocalUrl` đã loại `%00`, còn `/Admin;x` không khớp `<location path="Admin">` nên không phát sinh bounce hay vòng lặp. `IsAdminPath` chỉ để tránh vòng redirect, không phải kiểm soát quyền (quyền do `Web.config` và `RequireAdmin`) |

`Request.UserHostAddress` lấy từ `REMOTE_ADDR`, không đọc `X-Forwarded-For` (grep `X-Forwarded` trong `*.cs`, `*.config` rỗng), nên không giả mạo được bằng header. `MemoryRateLimiter` prune theo thời hạn của mọi khóa (không phân biệt tiền tố), ngưỡng 4096 bucket, chu kỳ 1 phút; khóa `register:ip:*` hết hạn sau 1 giờ nên được dọn. Kẻ tấn công thay đổi IP nguồn chỉ tăng bộ nhớ O(số IP), có chặn trần gián tiếp bởi việc bucket hết hạn.

### Kiểm tra secret trong git

Đối chiếu giá trị `Seed:AdminPassword` và `Judge:RunnerPassword` trong 2 file `AppSettings.secrets.config` với nội dung mọi file đang được git track: **Đúng, không file nào chứa** (0/0). `git ls-files` chỉ có hai file `*.example.config`. Lịch sử: mật khẩu seed còn trong 1 commit cũ (M5, chấp nhận rủi ro), mật khẩu runner không có trong lịch sử. Giá trị không được ghi vào báo cáo.
**Phạm vi đã đọc:** `Account/*` (Login, Register, Logout, Profile, ChangePassword), `Controls/LoginForm|RegisterForm|FlashMessage`, `Security/FormsAuthHelper.cs`, `Security/HttpCurrentUser.cs`, `Common/Flash.cs`, `Global.asax.cs`, `Site.Master(.cs)`, `Web.config`, `Scripts/site.js` (toast), `BRIK.Application/Accounts/*`, `BRIK.Application/Admin/*`, `BRIK.Domain/Entities/User.cs`, `BRIK.Infrastructure` (`MemoryRateLimiter`, `UserRepository`, `EfAccountProfileReadStore`, `ProblemRepository`, `UnitOfWork`), toàn bộ `Admin/*.aspx(.cs)`.
**Phương pháp:** đọc code theo luồng dữ liệu, chạy lại `security-scan.ps1 -SkipPackages` (bỏ qua NuGet vì chỉ cần quét mã nguồn), đối chiếu 4 báo cáo audit cũ. Không chạy ứng dụng, không sửa code. Các PoC trong báo cáo là suy luận từ code, chưa chạy runtime trừ khi ghi khác.

## 1. Tóm tắt

| Mức | Số | Mã |
|---|---:|---|
| Critical | 0 | |
| High | 0 | |
| Medium | 5 | M1 open redirect, M2 phiên không bị thu hồi, M3 đăng ký không rate limit + Admin Users DoS, M4 khóa tài khoản từ xa, M5 mật khẩu seed Admin nằm trong git |
| Low | 8 | L1 đến L8 |
| Khuyến nghị/Hạn chế | 5 | K1 đến K5 |

Kết luận chung: phân quyền Admin 3 tầng (`<location path="Admin">`, `AdminMaster.Page_Init`, `AdminAuthorization.RequireAdmin` trong mọi service Admin) đạt. Không tìm thấy IDOR, XSS lưu trữ hay CSRF trong phạm vi Account/Admin. 11 lớp service Admin đều có `RequireAdmin` (kiểm bằng grep: mọi public method của `AdminProblemService`, `AdminTagService`, `AdminTestCaseService`, `AdminUserService` và 6 lớp `*Queries`).

## 2. Phát hiện còn mở

### Medium

#### M1. Open redirect qua `SafeReturnUrl` (ký tự điều khiển, tab)
- **Vị trí:** `Security/FormsAuthHelper.cs:142-158` (chỉ chặn `//` và `/\`). Dùng ở `Account/Login.aspx.cs:33` và `Controls/LoginForm.ascx.cs:123-128`.
- **Kịch bản:** kẻ tấn công gửi nạn nhân `https://brik/Account/Login.aspx?ReturnUrl=/%09/evil.com`. `Request.QueryString` giải mã thành `"/\t/evil.com"`. `Trim()` không bỏ tab ở giữa, chuỗi bắt đầu bằng `/` nhưng không phải `//` hay `/\` nên được chấp nhận. `Response.Redirect` chỉ từ chối CR/LF. Trình duyệt bỏ tab khi phân tích URL nên `Location: /<TAB>/evil.com` thành `//evil.com`. Biến thể `/%09\evil.com` cũng qua. Sau khi nạn nhân đăng nhập (hoặc nếu đã đăng nhập thì ngay lúc mở link, `Login.aspx.cs:25-44`) bị chuyển sang trang giả mạo. Mức độ: chưa PoC runtime, nhưng điều kiện logic đã xác minh bằng đọc code.
- **Sửa:** từ chối khi có `char.IsControl`, `\`, hoặc `:` trước dấu `/` đầu tiên; ưu tiên so sánh bằng `Uri.TryCreate(s, UriKind.Relative)` và kiểm tra `Uri.IsWellFormedUriString`. Nên tách thành lớp `LocalUrl` trong Application hoặc Common để test được.
- **Kiểm chứng (test):** theory cho `SafeReturnUrl` với `/\t/evil.com`, `/%09/x` (đã decode), `/\t\\evil.com`, `/ /x`, `//evil.com`, `/\evil.com`, `https://evil.com`, `/Problems/Detail.aspx?slug=a` (phải giữ), kỳ vọng mọi giá trị đáng ngờ trả `~/`. `BRIK.Tests` không tham chiếu project web, nên cần chuyển hàm vào Application hoặc link file nguồn vào test.

#### M2. Đổi mật khẩu và đăng xuất không thu hồi vé đăng nhập đã cấp
- **Vị trí:** `Security/FormsAuthHelper.cs:49-56` (vé stateless, `RememberDays = 14`), `:112-139` (chỉ kiểm tồn tại/khóa), `BRIK.Application/Accounts/AccountProfileService.cs:118-129`, `Account/Logout.aspx.cs`.
- **Kịch bản:** kẻ tấn công lấy được cookie `.BRIKAUTH` (máy dùng chung, malware, log proxy). Nạn nhân phát hiện và đổi mật khẩu hoặc bấm Đăng xuất. Cookie cũ vẫn hợp lệ đến 14 ngày (nếu chọn Ghi nhớ) vì ticket mã hóa do máy chủ cấp, không có cột kiểm tra phía DB. `RestoreAndValidatePrincipalAsync` chỉ kiểm `state == null || state.IsLocked`.
- **Sửa không cần migration:** đưa dấu vân tay mật khẩu (ví dụ 8 byte đầu của SHA-256 của `PasswordHash`) vào `UserData` của vé (`userId|role|fp`), đọc `PasswordHash` trong `GetActiveUserStateAsync`, so sánh ở `RestoreAndValidatePrincipalAsync`, lệch thì `ClearPrincipal`. Đổi mật khẩu sẽ vô hiệu hóa mọi vé cũ, phiên hiện tại cần được cấp lại vé mới ngay sau khi đổi. Đăng xuất vẫn không thu hồi được vé đã bị đánh cắp; ghi vào hạn chế.
- **Kiểm chứng:** test web/integration: đăng nhập tạo vé A, đổi mật khẩu, gửi lại vé A thì nhận 302 về Login; unit test hàm tính dấu vân tay và so sánh.

#### M3. Đăng ký không giới hạn tần suất, làm Admin Users tê liệt (đã nêu ở audit cũ M-02, vẫn mở)
- **Vị trí:** `BRIK.Application/Accounts/AccountService.cs:70-151` (không gọi `_rateLimiter`), `Admin/Users.aspx:62` (`rptUsers` bật ViewState, không phân trang server), `BRIK.Application/Admin/AdminUserQueries.cs:25`, `Web.config:18,64` (giới hạn 1 MB).
- **Kịch bản:** script chưa đăng nhập đăng ký vài nghìn tài khoản qua `/Account/Register.aspx` (mỗi lần tốn một PBKDF2 200000 vòng, cũng là vector CPU DoS). Admin mở `/Admin/Users.aspx`, `__VIEWSTATE` vượt 1 MB, mọi nút Khóa/Nâng/Hạ trả lỗi 404.13/500, Admin không dọn được tài khoản rác bằng UI.
- **Sửa:** (a) `TryAcquire("register:ip:"+ip, 5, 1h)` trong `RegisterAsync` (cùng cơ chế `MemoryRateLimiter` đã dùng cho đăng nhập); (b) phân trang server-side cho `AdminUserQueries` (Skip/Take, tối đa 50) hoặc `EnableViewState="false"` cho phần hiển thị và dựng lại hành động từ `CommandArgument` bằng `UniqueID` ổn định.
- **Kiểm chứng:** unit test `AccountServiceTests` gọi `RegisterAsync` 6 lần cùng IP, lần 6 trả `RateLimited`; test đo kích thước `__VIEWSTATE` với 3000 user.

#### M4. Khóa tài khoản từ xa và ép đăng xuất (audit cũ L-05, nâng lên Medium)
- **Vị trí:** `BRIK.Domain/Entities/User.cs:66-84` (`RegisterFailedLogin` ghi `LockedUntil`), `BRIK.Infrastructure/Persistence/ReadStores/EfAccountProfileReadStore.cs:167` (`IsLocked = u.IsLocked || LockedUntil > now`), `AccountService.cs:197-200`.
- **Kịch bản:** username công khai (bảng xếp hạng, bình luận). Kẻ tấn công không cần đăng nhập gửi 5 lần sai mật khẩu cho `admin`. `LockedUntil = now+15'`, ở request kế tiếp của Admin `ClearPrincipal` hủy cookie và session, Admin không đăng nhập lại được trong 15 phút. Lặp lại mỗi 15 phút; giới hạn IP 20 lần/15 phút vẫn cho phép khóa 4 tài khoản mỗi chu kỳ. Với tài khoản Admin duy nhất, đây là DoS khu quản trị.
- **Sửa:** tách cột khóa BR-20 (chỉ chặn đăng nhập mới) khỏi cột khóa do Admin (thu hồi phiên), cần migration. Nếu không đổi schema thì ghi vào hạn chế của báo cáo (đánh đổi: ưu tiên chống brute-force hơn tính sẵn sàng).
- **Kiểm chứng:** test tích hợp: 5 lần sai không làm `GetActiveUserStateAsync` trả `IsLocked = true` cho phiên đang có (sau khi tách cột), còn `CanSignIn` vẫn false.

#### M5. Mật khẩu tài khoản Admin seed nằm trong lịch sử git
- **Vị trí:** `docs/testing/manual-checklist-t24-profile-admin-auth.md:3` (mật khẩu thật của tài khoản `admin`, thêm bởi commit `696956e`, nằm trong mọi nhánh). Giá trị không được chép vào báo cáo này. Cùng giá trị có trong `AppSettings.secrets.config` (local, đã gitignore).
- **Kịch bản:** repo được đẩy lên GitHub. Ai đọc tài liệu biết cả username (`admin` cố định, `DbSeeder`) lẫn mật khẩu; nếu bản demo/triển khai dùng lại mật khẩu seed thì chiếm quyền Admin ngay (rate limit 20 lần/IP không cản được lần đoán đúng).
- **Sửa:** đổi mật khẩu seed (cấu hình local) và mọi DB đã seed bằng mật khẩu đó, thay dòng trong checklist bằng "xem `AppSettings.secrets.config`", cân nhắc `git filter-repo` nếu repo công khai. Bắt buộc `Seed:AdminPassword` mạnh, từ chối seed khi thiếu (đã kiểm: seed chỉ chạy khi có khóa cấu hình). Kiểm tra tương tự cho mật khẩu runner `brik-runner`: không có trong lịch sử git (`git log --all -S` rỗng), nhưng giá trị hiện tại yếu và dễ đoán, nên đổi trước demo.
- **Kiểm chứng:** `git grep` trên mọi commit không còn chuỗi; test `DbSeeder` không seed khi thiếu mật khẩu.

### Low

| Mã | Vấn đề | Vị trí | Kịch bản / ghi chú | Sửa + kiểm chứng |
|---|---|---|---|---|
| L1 | `IsAdminReturnUrl` so sánh chuỗi thô, vòng redirect | `FormsAuthHelper.cs:164-177`, `Login.aspx.cs:37-41` | Request `/%41dmin/x` được IIS chuẩn hóa thành `/Admin/x` nên bị `<location>` chặn. `ReturnUrl` mang giá trị thô `/%41dmin/x`, `IsAdminReturnUrl` trả false cho user thường đã đăng nhập, redirect lại `/%41dmin/x`, lại bị chuyển về Login: vòng lặp (chỉ tự gây lỗi cho trình duyệt của chính người dùng, không vượt quyền). | Giải mã `Uri.UnescapeDataString` + chuẩn hóa `..`, `\`, `//` trước khi so sánh, hoặc đơn giản: user đã đăng nhập mà không phải Admin vào Login có `ReturnUrl` thì luôn về `~/`. Test: `/%41dmin/x`, `/ADMIN`, `/Admin;x`. |
| L2 | Cookie `brik_flash` không giới hạn thời gian, không lọc ký tự điều khiển/bidi | `Common/Flash.cs:49-56, 90-99, 108-142` | Cookie phiên, không `Expires`. Giá trị là base64 nên người dùng/XSS/subdomain tự đặt được thông báo bất kỳ (tối đa 500 ký tự, kể cả ký tự bidi `U+202E`, ký tự điều khiển) để hiển thị như toast tin cậy. Chỉ tự lừa chính mình (cookie của chính trình duyệt), đầu ra vẫn được mã hóa (`<%: NoticeText %>`, `textContent`), không XSS. `Secure` phụ thuộc `IsSecureConnection`. | `NormalizeMessage` loại `char.IsControl` và bidi (`U+200E/F`, `U+202A-E`, `U+2066-9`), đặt `Expires = UtcNow + 2 phút`. Test `Flash.NormalizeMessage`/`ParseCookie` với chuỗi chứa `‮`, `\r\n`, 600 ký tự. |
| L3 | `SignIn` abandon session nhưng không xóa `ASP.NET_SessionId` (audit cũ M3) | `FormsAuthHelper.cs:39-43` (so với `SignOut` `:89-90`) | Session cookie cài sẵn vẫn được dùng lại làm ID của session mới. Hạ xuống Low vì Session chỉ chứa cờ giao diện (`Flash.cs:35`, `AuthModalSignal.cs:28`; grep `Session[` chỉ có 2 file này), quyền nằm ở cookie `.BRIKAUTH`. | Gọi `ExpireCookie(context, "ASP.NET_SessionId", "/")` sau `Abandon()`, nhớ thêm guard `SessionAbandonedItemKey` cho `AuthModalSignal.RequestLoginTab`. Test: response sau đăng nhập có `Set-Cookie: ASP.NET_SessionId=; expires=...`. |
| L4 | Bộ đếm đăng nhập sai mất cập nhật khi request song song (`User` không có `RowVersion`); đổi mật khẩu không đếm lần nhập sai mật khẩu hiện tại | `User.cs:66-84`, `AccountService.cs:197-200`, `AccountProfileService.cs:111-116` | Tối đa vài chục request song song cùng đọc `N` ghi `N+1`, kéo dài số lần đoán trước khi khóa; vẫn bị giới hạn IP 20 lần. Với cookie bị đánh cắp, kẻ tấn công thử mật khẩu hiện tại ở trang Profile không giới hạn. | Ghi nhận là hạn chế (cần migration `RowVersion` hoặc `UPDATE ... SET FailedLoginCount = FailedLoginCount + 1`). Thêm `TryAcquire("pwchange:user:"+id, 5, 15')` trong `ChangePasswordAsync` (không cần migration). |
| L5 | Đăng xuất bằng GET (CSRF logout) | `Account/Logout.aspx.cs:9-14` | Trang bất kỳ chứa `<img src="https://brik/Account/Logout.aspx">` đăng xuất người dùng (SameSite=Lax chặn cookie với sub-resource xuyên site nên chỉ ảnh hưởng một số tình huống top-level link). Tác động thấp. | Chuyển sang POST có `ViewStateUserKey`, hoặc ghi vào hạn chế. Test: GET không đăng xuất. |
| L6 | Lộ sự tồn tại tài khoản (thông báo, thời gian) | `AccountService.cs:110-122` (thông báo trùng username/email khác nhau), `:189-194` (thông báo khóa), `:181-184` (không chạy hash giả khi không có user) | Dò username/email hợp lệ để phục vụ brute-force/phishing; nhánh đăng nhập không có user trả nhanh hơn so với có user (PBKDF2). | Hash giả với hằng cố định khi `user == null`; giữ hoặc chấp nhận thông báo khóa; ghi vào hạn chế. |
| L7 | TOCTOU mất Admin cuối cùng (cũ M-01 của audit Users/Tags) và Publish vs xóa test (cũ M-01 của audit F-18) | `AdminUserService.cs:79-86,140-147,201-208,244-255`; `AdminProblemService.cs:168-217` + `AdminTestCaseService.cs:158-186`; `UserRepository.cs:50-57` | Đã xác minh còn mở: `grep UPDLOCK|HOLDLOCK|Serializable|BeginTransaction` trong `BRIK.Infrastructure` không có kết quả; chỉ `Submission` có `RowVersion`. Hạ từ Medium xuống Low vì kẻ khai thác phải là Admin đã xác thực và cần hai request đồng thời trong cửa sổ mili giây; không có nguồn bên ngoài kích hoạt. Hậu quả nếu xảy ra: 0 Admin hoạt động (Seeder không tạo lại vì còn bản ghi Admin bị khóa) hoặc bài `Published` thiếu test. | Ghi vào hạn chế; nếu cần sửa: `TransactionScope`/`Serializable` hoặc `sp_getapplock` quanh bước đếm + lưu. Test `Category=Database` với `Task.WhenAll` (đã mô tả ở audit cũ). |
| L8 | Cấu hình header/cookie nền: CSP còn `'unsafe-inline' 'unsafe-eval'`; thiếu HSTS; cookie `__AntiXsrfToken`, `brik_flash`, `.BRIKAUTH` đặt `Secure` theo `IsSecureConnection`; không có `Cache-Control: no-store` cho trang đã đăng nhập/Admin | `Web.config:77, 72-78`; `Site.Master.cs:104`; `Flash.cs:52`; `FormsAuthHelper.cs:62`; không có `Cache-Control` trong code (grep) | CSP gần như không chặn XSS nếu có lỗ hổng; sau đăng xuất nút Back có thể hiển thị lại trang Profile/Admin từ cache trình duyệt. | Thêm HSTS trong `Web.Release.config`, `Response.Cache.SetCacheability(NoCache)` + `SetNoStore()` trong `AdminMaster.Page_Init` và Profile; ghi CSP vào hạn chế. Test: kiểm tra header response. |

### Khuyến nghị / Hạn chế (không có kịch bản khai thác độc lập)

- **K1. Chưa có quên mật khẩu** (Q-23, ngoài phạm vi): ghi vào hạn chế. Người dùng mất mật khẩu phải nhờ Admin tạo lại tài khoản.
- **K2. Mật khẩu có thể vào `__VIEWSTATE`** (audit cũ M2): nghi không đúng với .NET Framework (`TextBox` với `TextMode=Password` không lưu `Text` vào ViewState khi render, theo cài đặt `SaveTextViewState`), nhưng chưa decode `__VIEWSTATE` ở runtime nên chưa kết luận. Biện pháp rẻ: `EnableViewState="false"` cho 6 ô mật khẩu (`LoginForm.ascx:24`, `RegisterForm.ascx:27,47`, `Profile.aspx:393,416,439`). Kiểm chứng: sau một lần đăng nhập sai, tìm chuỗi mật khẩu trong base64 của `__VIEWSTATE`.
- **K3. Hệ thống quản lý ViewState lớn trên `Admin/Problems.aspx`, `Tags.aspx`** (rủi ro thấp, chỉ Admin tạo dữ liệu).
- **K4. `AdminProblemService.GetActorUserId()` trả 0 khi `UserId` null** (`AdminProblemService.cs:219-222`, đối chiếu `AdminUserService.RequireAdminActor` đã fail-closed). Không có kịch bản khai thác, chỉ làm log sai.
- **K5. Môi trường triển khai:** `compilation debug="true"` (`Web.config:17`, Release transform chỉ gỡ khi publish), `customErrors mode="RemoteOnly"` (nên `On` khi chạy thật), chưa ghim `machineKey` (cookie/ViewState mất hiệu lực khi đổi máy hoặc recycle trên host chia sẻ), `requireSSL="true"` chặn đăng nhập qua HTTP khi demo không có HTTPS.

## 3. Kiểm tra đạt (có xác minh trong code)

- **Phân quyền:** `Web.config:32-39` (`allow Admin`, `deny *`), `AdminMaster.Page_Init:37-40` ném 404, `AdminAuthorization.RequireAdmin` ở mọi service. Role nạp lại từ DB mỗi request động (`FormsAuthHelper.cs:128-139`), nên Admin bị hạ quyền/khóa mất quyền ở request kế tiếp. `Profile.aspx`, `Submissions` có `deny users="?"`.
- **IDOR / `?id=`:** chỉ có `Admin/ProblemEdit.aspx?id=` (`:312-324`) và `Admin/TestCases.aspx?problemId=` (`:471-483`), đều `int.TryParse` > 0, lỗi thì 404, truy vấn qua service có `RequireAdmin`. `Profile.aspx` bỏ qua mọi id trên URL, dùng `ICurrentUser`. Test case của bài khác bị chặn vì `Problem.FindTestCase`/`RemoveTestCase` chỉ duyệt tập test của chính aggregate.
- **CommandArgument / postback Admin:** `Users.aspx.cs:126-145` (lọc `CommandName` theo danh sách, `int.TryParse` > 0), `Tags`, `Problems`, `TestCases` tương tự. Không tìm thấy `EnableEventValidation="false"`, `EnableViewStateMac`, `ViewStateEncryptionMode` hay `ValidateRequest="false"` ở cấp trang/ cấu hình (grep). `ValidateRequestMode="Disabled"` chỉ trên 6 ô mật khẩu, `txtSearch` (Problems), ô Mô tả/Chữ ký (`ProblemEdit.aspx:245`), ô Input/Expected (`TestCases.aspx:140,165`), `hfSource`; mọi giá trị này đều ra HTML qua control tự mã hóa hoặc `<%#: %>`.
- **`hdnTempLockUserId` (Users.aspx:216):** audit cũ nói lưu trong ViewState; hiện là `HiddenField` do client sửa được. Không vượt ranh giới: Admin vốn được tạm khóa bất kỳ user nào, `TemporaryLockAsync` vẫn kiểm tự khóa, Admin cuối cùng, thời hạn `(0, 525600]`. Thời hạn chọn từ `RadioButtonList` được `EventValidation` kiểm.
- **Admin không tự khóa/hạ quyền mình:** `AdminUserService.cs:65-70, 119-124, 180-185` (so với `RequireAdminActor` fail-closed `:228-242`), UI vô hiệu nút (`Users.aspx.cs:196-303`).
- **CSRF:** `Site.Master.cs:89-128` đặt `ViewStateUserKey` bằng GUID ngẫu nhiên trong cookie HttpOnly `SameSite=Lax` và so sánh `UserName` ở PreLoad. Mọi trang `.aspx` dùng master, trừ `ChangePassword.aspx` chỉ redirect. Không có `.ashx`, `.asmx`, `WebMethod`. Đổi trạng thái chỉ qua POST (ngoại lệ L5).
- **XSS:** grep `<%=`, `InnerHtml`, `<%#` không mã hóa trên `.aspx/.ascx/.Master`: chỉ còn chuỗi hằng/boolean trong `ProblemDiscussion.ascx` (ngoài phạm vi, và `Item.Body` đi qua `<%#: %>`). `Literal` đều `Mode="Encode"` trong Account/Admin/Controls. `Label.Text` chỉ gán `string.Empty` hoặc qua `HttpUtility.HtmlEncode` (`Tags.aspx.cs:396`, `TestCases.aspx.cs:451`). `Page.Title` được `HtmlEncode` trước khi gán (`ProblemEdit.aspx.cs:108,178`, `TestCases.aspx.cs:343`). `Scripts/site.js` toast: `textContent`, `getAttribute`; `innerHTML` ở `site.js:747,1203` không nhận dữ liệu người dùng trong phạm vi này (`1203` chỉ xóa menu); `admin.js` không có `innerHTML/eval/document.write`.
- **Rate limit đăng nhập:** `TryAcquire` nguyên tử trước PBKDF2 (`AccountService.cs:161`), `Release` khi thành công; `MemoryRateLimiter` khóa theo bucket, prune theo chu kỳ 1 phút. Nhớ rằng bộ đếm mất khi recycle app pool và khóa theo IP (`Request.UserHostAddress`, không đọc `X-Forwarded-For`).
- **Mật khẩu:** PBKDF2-SHA256 200000 vòng, muối 16 byte, so sánh hằng thời gian (`Pbkdf2PasswordHasher.cs`). Mật khẩu không render lại và không log.
- **Cookie:** `.BRIKAUTH` `HttpOnly`, `SameSite=Lax`, `protection="All"`, `requireSSL="true"`, `slidingExpiration`; `<httpCookies requireSSL httpOnlyCookies sameSite>` bật.
- **Lỗi:** `Application_Error` xóa lỗi và hiển thị trang chung có mã tham chiếu; `ErrorPages.WritePlain` dùng `HtmlEncode`; `trace` tắt; `enableVersionHeader=false`; `X-Powered-By` gỡ.
- **Secret:** `AppSettings.secrets.config` và `BRIK.JudgeWorker/AppSettings.secrets.config` bị gitignore (`.gitignore:490`, `git check-ignore -v` xác nhận), không có trong `git ls-files`, nằm trong `<hiddenSegments>`.

## 4. Kết quả `security-scan.ps1 -SkipPackages` (High 12, Medium 12, Low 9)

| Mức | Vị trí | Phân loại | Lý do |
|---|---|---|---|
| High | `AppSettings.secrets.config:3` | **Không phải lỗ hổng mã nguồn, nhưng liên quan M5** | File cấu hình local đã gitignore (`.gitignore:490`). Mật khẩu trùng giá trị có trong tài liệu checklist (M5) nên cần đổi. |
| High | `BRIK.JudgeWorker\AppSettings.secrets.config:7` | False positive (file local); ghi chú | Đã gitignore (xác nhận `git check-ignore -v`), không có trong lịch sử git. Giá trị yếu, nên đổi trước demo (không ghi giá trị vào báo cáo). |
| High | `AccountInputPatterns.cs:31` | False positive | Biểu thức chính quy `Password` (độ dài), không chứa secret. |
| High | `ChangePasswordRequest.cs:11,12,13` | False positive | Gán thuộc tính DTO. |
| High | `ProcessRunner.cs:283` | False positive | `psi.Password = _credentials.Password` đọc từ cấu hình runtime. |
| High | `RunnerCredentials.cs:23,29,49` | False positive | Kiểm tra null, gán thuộc tính, đọc `settings[PasswordKey]`. |
| High | `AccountServiceTests.cs:148,172` | False positive | Test tạo chuỗi `new string('a', length)`. |
| Medium | `BRIK.Tests/.../EfAdminTagReadStoreTests.cs:161`, `EfJudgeQueueTests.cs:34`, `PersistenceTests.cs:45,408,410,411,543`, `SchemaAndSeedContentTests.cs:38`, `SeederTests.cs:35`, `TestDatabase.cs:60` | False positive (ngoài sản phẩm) | SQL tĩnh hoặc tham số `@p0` trong test tích hợp, không nhận dữ liệu người dùng. |
| Medium | `Common/ErrorPages.cs:145` | False positive | `Response.Write` nhưng mọi thành phần đã `HtmlEncode` (`title`, `message`, `reference`), `href` là hằng. |
| Medium | `Problems/Default.aspx.cs:107` (`txtSearch.Text = Request.QueryString["q"]`) | False positive | `TextBox.Text` được mã hóa thuộc tính khi render; `txtSearch` có `ValidateRequestMode="Disabled"` nhưng giá trị còn vào `BuildFilterUrl` qua `Uri.EscapeDataString` (`:317-340`). Còn dòng `Problems/Default.aspx:289` dùng `<%: txtSearch.ClientID %>` (ID, không phải giá trị). |
| Low | `Admin/Tags.aspx.cs:376`, `Admin/TestCases.aspx.cs:441,443,445` | False positive | Gán `string.Empty`; chỗ gán lỗi thật đã `HtmlEncode` (`Tags.aspx.cs:396`, `TestCases.aspx.cs:451`). Có thể đổi sang `Literal Mode="Encode"` cho thống nhất. |
| Low | `Admin/TestCases.aspx:0` | False positive | Trùng mẫu tên `Test*.aspx`, đây là trang quản lý test case thật (được theo dõi trong git và dùng trong menu Admin). |
| Low | `Leaderboard.aspx:144` (`litPagerButtons`) | False positive | `BuildPagerHtml` chỉ nối số trang và `href` đã qua `HttpUtility.HtmlAttributeEncode`, URL dựng bằng `Uri.EscapeDataString` (`Leaderboard.aspx.cs:323-350`). |
| Low | `Problems/Default.aspx:154` (`litPagerButtons`) | False positive | Tương tự (`Problems/Default.aspx.cs:415-449`); tên tag được `HtmlEncode` (`:296`). |
| Low | `Problems/Detail.aspx:213,217` (`litDescription` PassThrough) | Ngoài phạm vi; đã có audit riêng | Mô tả bài được làm sạch trước khi gán (`docs/audits/markdown-rendering-audit.md`, `t22-problem-detail-audit.md`). Admin là nguồn duy nhất. |

Thật sự không có phát hiện nào của scan là lỗ hổng. M5 là phát hiện do audit thủ công (`git grep`), scan không bắt được vì nằm trong `.md`.

## 5. Đối chiếu audit cũ

| Audit cũ | Mục | Trạng thái hiện tại |
|---|---|---|
| audit-auth-fixes-t18-t21 | M1 TOCTOU rate limit IP | **Đã sửa** (`TryAcquire`/`Release`, `AccountService.cs:161,214`) |
| | M2 prune quét mỗi request | **Đã sửa** (`PruneInterval` 1 phút, `MemoryRateLimiter.cs:17,114-148`) |
| | L1 prune race | **Đã sửa** (cờ `Removed` + retry) |
| | M1 phụ: lost update khóa tài khoản (không có RowVersion) | **Còn mở** (L4), hạn chế |
| | L2 lộ tồn tại tài khoản | **Còn mở** (L6) |
| | L3 Register lộ username/email, không rate limit | **Còn mở** (L6, M3 nâng mức do DoS Admin) |
| | L4 khóa IP chung sau NAT | Chấp nhận, hạn chế |
| | L5 CSP unsafe | **Còn mở** (L8) |
| audit-auth-modal | M1 open redirect ký tự tab | **Còn mở, đã xác minh bằng đọc code** (M1) |
| | M2 mật khẩu trong ViewState | **Chưa kết luận, nghi không đúng** (K2) |
| | M3 SignIn không xóa cookie session | **Còn mở, hạ Low** (L3) |
| | L1 cờ `AuthModalSignal` kẹt | Chưa kiểm tra lại (UX, không phải lỗ hổng) |
| | L2, L3 (UX khi stale form / request validation) | Chưa kiểm tra lại (UX) |
| | L4 CSP | **Còn mở** (L8) |
| security-audit-admin-users-tags | M-01 TOCTOU Admin cuối | **Còn mở, hạ Low** (L7) |
| | M-02 ViewState `Users.aspx` | **Còn mở** (M3) |
| | L-01 fail-closed `UserId` | **Đã sửa** (`AdminUserService.RequireAdminActor:228-242`) |
| | L-02 nhật ký thao tác Admin | **Đã sửa** (`Trace.TraceInformation`, `AdminUserService.cs:98-102,159-163,220-224`) |
| | L-03 CSP | **Còn mở** (L8) |
| | L-04 HSTS, cookie `Secure` | **Còn mở** (L8) |
| | L-05 dùng chung `LockedUntil` | **Còn mở, nâng Medium** (M4) |
| | Mô tả `TempLockUserId` trong ViewState | **Không còn đúng**: hiện là `HiddenField hdnTempLockUserId` (`Users.aspx:216`), đánh giá lại ở mục 3, không vượt ranh giới |
| | K-01 `Label` ở Tags | Vẫn là `Label`, đã mã hóa (`Tags.aspx.cs:396`), chỉ là nợ nhỏ |
| security-audit-f18-problem-lifecycle | M-01 Publish vs xóa test | **Còn mở, hạ Low** (L7) |
| | L-01 CSP, L-02 HSTS/`Secure` | **Còn mở** (L8) |
| | K-02 `GetActorUserId()` trả 0 | **Còn mở** (K4) |
| | K-01 `NotFound` trong `Problems.aspx.cs` | Không còn thấy xử lý `ErrorType.NotFound` riêng (grep trống); chưa xác minh hành vi, thấp |
| | K-03 ViewState `rptProblems` | **Còn mở** (K3) |

## 6. Đề xuất cho T43 (xếp theo ưu tiên)

### Phải sửa (Medium khai thác được)
1. **M1** `SafeReturnUrl`: từ chối ký tự điều khiển, `\`, kiểm `Uri.TryCreate(Relative)`. Kèm sửa **L1** (cùng file, cùng test). Chi phí: thấp.
2. **M3** `RegisterAsync` rate limit theo IP + phân trang server cho `Admin/Users` (hoặc ít nhất tắt ViewState). Chi phí: thấp (a), trung bình (b).
3. **M2** dấu vân tay mật khẩu trong vé đăng nhập (không migration). Chi phí: trung bình.
4. **M5** đổi mật khẩu seed Admin và mật khẩu `brik-runner`, sửa dòng trong checklist T24. Chi phí: rất thấp, nhưng người dùng tự đổi mật khẩu thật trong DB/tài khoản Windows.

### Nên sửa nếu còn thời gian (Low, rẻ)
5. **L3** xóa cookie `ASP.NET_SessionId` trong `SignIn`.
6. **L2** lọc ký tự điều khiển/bidi và đặt hạn 2 phút cho `brik_flash`.
7. **L5** logout bằng POST; **L8** `Cache-Control: no-store` cho Admin/Profile, HSTS ở `Web.Release.config`.
8. **L4** `TryAcquire` cho đổi mật khẩu; **K2** `EnableViewState="false"` cho ô mật khẩu; **L6** hash giả khi không có user.

### Ghi vào phần hạn chế của báo cáo đồ án
- **M4** khóa tài khoản từ xa (cần migration tách cột khóa).
- **L4** lost update bộ đếm đăng nhập (cần `RowVersion`).
- **L7** TOCTOU Admin cuối cùng và Publish/xóa test (cần giao dịch Serializable).
- **K1** chưa có quên mật khẩu (Q-23); vé đăng nhập không thu hồi được khi đăng xuất (stateless); bộ đếm rate limit trong bộ nhớ, mất khi recycle app pool; CSP còn `'unsafe-inline' 'unsafe-eval'` do Web Forms; khóa theo IP bị ảnh hưởng bởi NAT.

## 7. Chưa kiểm tra được

- Chưa chạy ứng dụng/IIS Express nên chưa PoC runtime cho M1 (header `Location` có tab), K2 (nội dung `__VIEWSTATE`), M3 (kích thước ViewState với dữ liệu lớn) và các race L7.
- Chưa quét NuGet (`-SkipPackages`; `BRIK.csproj` dùng `packages.config` nên script không kiểm được các gói web).
- Không đọc phần judge/runner (đã có `t42-judge-open-findings.md`), không chạy smoke test vì phạm vi T40 không gồm sandbox.
- Không đối chiếu mã `Controls/ProblemDiscussion.ascx` ngoài việc kiểm cú pháp binding.
- Không có test hiện hữu cho `FormsAuthHelper` (project test không tham chiếu project web), nên mọi kiểm chứng về `SafeReturnUrl`/`IsAdminReturnUrl`/`Flash` cần chuyển logic sang Application/Common hoặc link file nguồn vào `BRIK.Tests`.
