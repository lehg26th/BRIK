# Audit bảo mật T39 — "% nhanh hơn" (F-30) trên /Submissions/Detail.aspx?id=

Phạm vi: các file T39 đã đổi (Application/Infrastructure/Detail.aspx*/SubmissionDisplay). Chỉ đọc code, không chạy ứng dụng.
`security-scan.ps1 -SkipPackages` đã chạy; các phát hiện của script không nằm trong phạm vi T39 (xem mục Ghi chú).

## Kết quả: Critical 0 / High 0 / Medium 0 / Low 2 (+ 2 khuyến nghị)

## Bề mặt tấn công liên quan
| Điểm vào | Input | Kiểm quyền |
|---|---|---|
| GET /Submissions/Detail.aspx?id= | `id` (int, TryParse, sai thì 0) | `SubmissionDetailQueries.GetByIdAsync` |
| Postback `tmrRefresh` Tick (UpdatePanel, mỗi 2s) | `id` lấy lại từ QueryString | cùng đường đi, kiểm lại mỗi tick |

Không có CommandArgument/nút ghi trên trang này nên không có vector postback-event cho T39.

## Kiểm tra theo yêu cầu

1. **IDOR — ĐẠT.** `SubmissionDetailQueries.cs:37-48`: chưa đăng nhập/id<=0 → NotFound; bản ghi không tồn tại hoặc (`!IsAdmin && detail.UserId != UserId`) → NotFound (page ném `HttpException(404)`, cùng phản hồi cho "không tồn tại" và "của người khác", không phân biệt được). `AttachRuntimeComparisonAsync` chỉ được gọi ở dòng 50, SAU khi qua kiểm quyền, nên truy vấn đếm `CountAcceptedRuntimeRankAsync` không chạy cho người không có quyền. Tham số của truy vấn đếm (problemId, language, runtimeMs) lấy từ DTO đã tải từ DB, không lấy từ input người dùng. Kiểm quyền lặp lại ở mỗi timer tick (không cache quyền ở ViewState).
2. **Rò rỉ thông tin qua con số % — Low, chấp nhận được.** Kịch bản: User B nộp AC bài X bằng Python khi chỉ có đúng 1 bài AC khác của A. B thấy "Nhanh hơn 100.0%" hoặc "0.0%", suy ra runtime của A nhỏ hơn hay không nhỏ hơn runtime của B (1 bit, cận trên/dưới). Với n=0, "Bài AC đầu tiên bằng <ngôn ngữ>" cho biết chưa ai AC ngôn ngữ đó. Không lộ danh tính, mã nguồn, id bài nộp. Runtime của B không điều khiển chính xác được (đo trên máy chấm, có nhiễu), nên không dựng được oracle đáng kể. Đây là mức tổng hợp tương tự LeetCode; đã loại trừ bài nộp của chính bài đang xem (`Id != excludeSubmissionId`). Khuyến nghị tùy chọn: chỉ hiển thị % khi `OthersCount >= 5` (nếu ít hơn thì hiện chuỗi trung tính) để triệt tiêu suy luận 1 bit; không bắt buộc.
3. **XSS — ĐẠT.** Mọi giá trị mới đi qua `asp:Literal Mode="Encode"` (`Detail.aspx:100`, 39, 42, 63, 75, 98, 111, 121, 132, 157). Không có `<%= %>`/`Response.Write`. `FormatRuntimeComparison` chỉ nối chuỗi hằng + `FormatLanguage(enum)` + số `double` định dạng "0.0" (không phải dữ liệu người dùng). `ResolveUrl` của slug dùng `Uri.EscapeDataString`; `<%: %>` cho asset URL.
4. **`includeSourceCode = !IsPostBack` — ĐẠT, không lộ sai.** `Detail.aspx.cs:69,114-117`. Lần tải đầu (GET) đọc mã nguồn sau khi kiểm quyền; timer tick (postback) không đọc/không bind, không lộ gì thêm. Lỗi dạng "mất mã nguồn": `litSourceCode` nằm NGOÀI UpdatePanel, `EnableViewState="false"`, và timer là async postback chỉ cập nhật `upSubmission` nên DOM phần mã nguồn giữ nguyên. Nếu sau này thêm một control gây FULL postback (nút, LinkButton ngoài UpdatePanel) thì literal sẽ render rỗng (mất hiển thị, không phải rò rỉ). Đây là rủi ro khả dụng/bảo trì → Low-2 bên dưới. Việc bỏ ViewState cho literal còn có lợi: mã nguồn không bị đẩy vào `__VIEWSTATE`. Kiểm tra Web.config: không tắt EventValidation/ValidateRequest/ViewStateMac (không có cấu hình ghi đè).
5. **Truy vấn tham số hóa — ĐẠT.** `EfSubmissionReadStore.cs:102-121` dùng LINQ-to-Entities; `problemId`, `language`, `runtimeMs`, `excludeSubmissionId` là biến bị capture → EF sinh SQL tham số. Không có `SqlQuery`/nối chuỗi. `GroupBy(s => 1)` + 2 `Count` trong một round trip, trả `Empty` khi không có hàng.

## Phát hiện
### [Low-1] Suy luận 1 bit runtime người khác khi tập so sánh rất nhỏ
- Vị trí: `RuntimePercentile.Compute` / `SubmissionDisplay.cs:93-108`. Kịch bản và đánh giá: xem mục 2. Đề xuất: ngưỡng tối thiểu số mẫu (ví dụ 5) hoặc chấp nhận và ghi vào phần hạn chế báo cáo.

### [Low-2] Phụ thuộc ngầm "không có full postback" để giữ mã nguồn
- Vị trí: `Detail.aspx.cs:114-117`, `Detail.aspx:157`. Kịch bản: nhà phát triển thêm nút (vd. "Sao chép" server-side, "Chấm lại") ngoài UpdatePanel → postback đầy đủ → `litSourceCode` rỗng, người dùng thấy mất mã. Không phải lỗ hổng hiện tại. Đề xuất: thêm comment/test thủ công; nếu thêm postback đầy đủ thì phải load lại mã nguồn (vẫn qua `GetByIdAsync` để kiểm quyền) chứ không dựa vào ViewState.

## Khuyến nghị (không có kịch bản khai thác)
- Hiệu năng/DoS nhẹ: mỗi lần mở trang bài đã AC có một truy vấn đếm quét theo (ProblemId, Language, Kind, Status, Verdict). Nên có index tổ hợp trên `Submissions(ProblemId, Language, Verdict, Status, Kind)` (kèm `RuntimeMs`) khi dữ liệu lớn; truy cập yêu cầu đăng nhập và chỉ chủ/Admin mới tới được, nên rủi ro thấp.
- Thêm test đơn vị Application xác nhận `CountAcceptedRuntimeRankAsync` KHÔNG được gọi khi user không phải chủ (fake read store đếm lời gọi).

## Ghi chú về kết quả `security-scan.ps1`
Chạy với `-SkipPackages` (tránh gọi NuGet/mạng). Tổng: High=11, Medium=12, Low=9, nhưng các "Hard-coded password" ở `AccountInputPatterns.cs`, `ChangePasswordRequest.cs`, `RunnerCredentials.cs`, `ProcessRunner.cs`, `AccountServiceTests.cs` là false positive do tên biến (không phải giá trị literal) và nằm ngoài phạm vi T39. Một phát hiện cần xác minh ngoài phạm vi: `BRIK.JudgeWorker\AppSettings.secrets.config` chứa khóa `Judge:RunnerPassword` có giá trị thật (không in ở đây). File này phải nằm trong `.gitignore` và chưa từng được commit — nên chạy `git ls-files BRIK.JudgeWorker/AppSettings.secrets.config` và `git check-ignore -v` để xác nhận; nếu đã bị commit thì đổi mật khẩu `brik-runner`.

## Chưa kiểm tra
- Chưa chạy ứng dụng/test thủ công (chỉ phân tích tĩnh); chưa kiểm tra commit lịch sử git cho secret nói trên; chưa kiểm tra plan thực thi/index DB.
