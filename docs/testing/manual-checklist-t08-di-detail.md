# Checklist thủ công — T08 (DI cho web) và Problems/Detail.aspx (T07 + sửa font)

Môi trường: F5 trong Visual Studio (IIS Express, `https://localhost:44391/`), LocalDB đã có `ConnectionStrings.config`.
Trình duyệt: Chrome/Edge, mở DevTools (F12). Ghi kết quả vào cột cuối: PASS / FAIL + ghi chú.

Unit test tự động đi kèm: `BRIK.Tests/Infrastructure/WebCompositionTests.cs` (composition Application + Infrastructure + ICurrentUser giả). Các class web (`DependencyConfig`, `ScopedWebObjectActivator`, `HttpCurrentUser`, `Global.asax.cs`) không test tự động được vì project test không tham chiếu project web, nên kiểm bằng danh sách dưới đây.

## A. DI và Default.aspx (T08)

| # | Bước | Kết quả mong đợi | Kết quả |
|---|---|---|---|
| A1 | Chạy F5, mở `/Default.aspx` khi chưa đăng nhập | HTTP 200, không có Yellow Screen. Trang tạo được dù `Default` chỉ có constructor có tham số (`ICurrentUser`), tức `WebObjectActivator` hoạt động | |
| A2 | Cùng trang, chưa đăng nhập | Nút/CTA "Đăng ký" hiển thị (chứng minh `ICurrentUser.IsAuthenticated == false` được tiêm đúng) | |
| A3 | Đăng nhập (khi T-đăng-nhập đã có) rồi mở lại `/Default.aspx` | CTA đăng ký ẩn, navbar theo role (dùng cột A2 để so) | |
| A4 | Mở `/Default.aspx` bằng `curl -k -i https://localhost:44391/Default.aspx` | `200 OK`, body có tiếng Việt đúng dấu | |
| A5 | Refresh 20 lần liên tiếp (Ctrl+F5) | Mọi lần 200, không lỗi "scope/DbContext disposed", không tăng dần thời gian phản hồi | |
| A6 | Mở trang không tồn tại `/khong-co.aspx` | 404 theo trang lỗi chung, không crash do activator (type nội bộ ASP.NET vẫn tạo được) | |
| A7 | Mở `/Problems/Detail.aspx`, `/Default.aspx`, trang có Master Page | Master Page, handler nội bộ (WebResource, ScriptResource) vẫn tải, không lỗi 500 | |

### Quan sát scope theo request (A8, tùy chọn)
Cách quan sát khi cần chứng minh "mỗi request một scope và được dispose":
1. Đặt breakpoint ở `DependencyConfig.BeginRequest` và `DependencyConfig.EndRequest` (App_Start/DependencyConfig.cs dòng 41 và 47).
2. Mở một trang, thấy `BeginRequest` rồi `EndRequest` đúng 1 lần mỗi request; `context.Items["__brik_di_scope"]` có giá trị ở Begin và đã bị xóa sau End.
3. Trong `EndRequest`, bước `scope.Dispose()` chạy; mở Output window, bật Entity Framework logging (nếu có) để thấy kết nối đóng.
4. Dừng IIS Express (Stop debugging): `Application_End` gọi `DependencyConfig.Shutdown()`, root provider được dispose, không còn exception.

| # | Bước | Kết quả mong đợi | Kết quả |
|---|---|---|---|
| A8 | Làm theo 4 bước trên | Begin/End đúng 1 cặp mỗi request, scope dispose, shutdown sạch | |
| A9 | Xóa/đổi tên `ConnectionStrings.config` rồi chạy | Lỗi cấu hình rõ ràng (`ConfigurationErrorsException` "Connection string ... is missing"), không phải NullReference. Khôi phục file sau khi thử | |

## B. Problems/Detail.aspx — tiếng Việt và font

| # | Bước | Kết quả mong đợi | Kết quả |
|---|---|---|---|
| B1 | Mở `/Problems/Detail.aspx` | Tiêu đề tab, "Đề bài", "Lịch sử nộp", "Bình luận", "Chạy thử", "Nộp bài", "Sẵn sàng soạn thảo" hiển thị đúng dấu, không có ký tự lỗi kiểu `Ä`, `áº`, `�` | |
| B2 | Xem Response headers (DevTools > Network > Detail.aspx) | `Content-Type: text/html; charset=utf-8` | |
| B3 | Mở file `.aspx`, `.js` liên quan bằng VS: File > Advanced Save Options | Encoding là UTF-8 (with signature) cho các file có tiếng Việt | |
| B4 | DevTools > Elements, chọn dòng code trong editor CodeMirror, tab Computed > font-family | `JetBrains Mono` (là font được dùng thực sự) | |
| B5 | DevTools > Network > lọc Font | Có tải `JetBrains Mono` (woff2) từ `Content/css/fonts.css`, status 200, không 404 | |
| B6 | Ký tự ligature/độ rộng đều (gõ `iiiii` và `WWWWW`) | Cùng độ rộng (monospace) | |

## C. Editor, ngôn ngữ và postback

| # | Bước | Kết quả mong đợi | Kết quả |
|---|---|---|---|
| C1 | Chọn ngôn ngữ C# trong dropdown | Code mẫu C#, mode `text/x-csharp` (tô màu từ khóa `class`, `int`) | |
| C2 | Đổi sang Python 3 | Code mẫu Python, mode `python` (tô màu `def`) | |
| C3 | Đổi sang C++ | Code mẫu C++, mode `text/x-c++src` (tô màu `#include`) | |
| C4 | Với mỗi ngôn ngữ ở C1-C3: bấm "Chạy thử" | Sau postback, mode editor vẫn đúng ngôn ngữ đang chọn, không rơi về `text/plain` | |
| C5 | Với mỗi ngôn ngữ: bấm "Nộp bài" | Như C4 | |
| C6 | Sửa code, bấm "Khôi phục code mẫu" | Code trở lại mẫu ban đầu của ngôn ngữ hiện tại | |
| C7 | Sửa code, đổi ngôn ngữ, đổi lại | Hành vi nhất quán (ghi lại: code có bị mất không, đối chiếu đặc tả) | |

## D. Request validation và mã hóa đầu ra (bảo mật)

| # | Bước | Kết quả mong đợi | Kết quả |
|---|---|---|---|
| D1 | Chọn C++, dán code có `#include <vector>` rồi bấm "Chạy thử" | Không có `HttpRequestValidationException` ("A potentially dangerous Request.Form value"), trang xử lý bình thường | |
| D2 | Như D1 nhưng bấm "Nộp bài" | Như D1 | |
| D3 | Nhập `<script>alert(1)</script>` làm code, bấm "Chạy thử" | Không có popup `alert`. Nếu nội dung hiển thị lại (editor, thông báo, kết quả) thì thấy nguyên văn chữ `<script>...`, trong Page Source là `&lt;script&gt;` | |
| D4 | Nhập `"><img src=x onerror=alert(1)>` vào code, bấm Nộp | Không chạy script, hiển thị dạng text | |
| D5 | Xem Page Source (Ctrl+U) sau D3/D4 | Không còn chuỗi `<script>alert(1)</script>` hoặc `onerror=` chưa mã hóa ngoài vùng giá trị đã encode (kể cả trong `txtInitialSource`, `hfCurrentSource`, và chuỗi script đăng ký mode) | |
| D6 | Nhập `<script>` vào ô bình luận hoặc trường khác ngoài editor (nếu có control `runat=server`) | Request validation vẫn chặn (chỉ `txtInitialSource` và `hfCurrentSource` được `ValidateRequestMode="Disabled"`) | |
| D7 | Xác nhận trong `Web.config`: không có `validateRequest="false"` ở cấp trang/toàn cục, `requestValidationMode` giữ 4.5 | Đúng | |

## E. Giao diện

| # | Bước | Kết quả mong đợi | Kết quả |
|---|---|---|---|
| E1 | Theme sáng | Bố cục chia đôi (đề bài/editor) rõ, chữ đủ tương phản, editor dùng theme sáng | |
| E2 | Chuyển theme tối (nút chuyển theme) | Editor, tab, nền đổi theo; không vùng trắng chói; font vẫn JetBrains Mono | |
| E3 | Reload sau khi đổi theme | Theme được giữ | |
| E4 | DevTools device toolbar 375px | Không cuộn ngang; đề bài và editor xếp dọc; nút Chạy thử/Nộp bài chạm được (>= 44px chiều cao hiệu dụng hoặc đủ khoảng cách) | |
| E5 | 768px và 1366px | Bố cục chia đôi hợp lý, không chồng chéo | |
| E6 | Điều hướng bàn phím (Tab) | Tab đề bài/lịch sử/bình luận, dropdown ngôn ngữ, nút Chạy/Nộp focus được, có viền focus | |
| E7 | Console DevTools | Không lỗi JavaScript (đỏ), không 404 cho css/js/font | |

## F. Ghi chú kết quả
- Người kiểm: ____  Ngày: ____  Build/commit: ____
- Lỗi phát hiện (mô tả, bước tái hiện, ảnh chụp): ____
