# Đặc tả Yêu cầu Phần mềm (SRS)

| Mục | Nội dung |
|---|---|
| Tên tài liệu | Software Requirements Specification — Đặc tả Yêu cầu Phần mềm |
| Hệ thống | BRIK — Mini LeetCode trên ASP.NET Web Forms |
| Phiên bản | v0.2.7 |
| Ngày | 2026-12-07 |
| Chuẩn áp dụng | ISO/IEC/IEEE 29148:2018, mục 9.5 "SRS content" (thay thế IEEE 830-1998) |
| Trạng thái | Bản nháp, chờ người dùng xác nhận Giả định (Phụ lục A) và Câu hỏi mở (Phụ lục B) |
| Người soạn | spec-analyst (Business Analyst / kiến trúc sư phần mềm) |

> **Lưu ý về trạng thái hiện thực.** Bản v0.1 (2026-11-25) viết khi repo mới có project Web Forms rỗng. Từ v0.2 (2026-11-29), **tầng Domain (`BRIK.Domain`) đã được code**: entity, enum, value object `Slug`, `DomainException` + `DomainErrorCodes`, `SubmissionJudgedEvent`. Mục 3.5 phản ánh code Domain thật (đã đối chiếu `BRIK.Domain/` và `docs/reviews/domain-layer-review.md`). Các phần còn lại (Application, Infrastructure, trang `.aspx`, JudgeWorker, test) vẫn là **dự kiến**.

---

## Mục lục

1. Giới thiệu
2. Tài liệu tham chiếu
3. Yêu cầu cụ thể
4. Kiểm chứng (Verification)
5. Phụ lục: A. Giả định & phụ thuộc · B. Câu hỏi mở · C. Ma trận truy vết · D. Lịch sử phiên bản

---

## 1. Giới thiệu

### 1.1 Mục đích

Tài liệu đặc tả yêu cầu cho hệ thống **BRIK**, một website luyện lập trình thu nhỏ theo phong cách LeetCode, là đồ án cuối kỳ môn Lập trình ASP.NET. Tài liệu dùng để:

- làm căn cứ cho việc hiện thực theo lộ trình giai đoạn 0–6 trong `README.md`;
- làm căn cứ viết test (unit, integration `Category=Database`/`Category=Judge`, checklist thủ công) và kiểm tra phân quyền/IDOR;
- làm phần "Phân tích yêu cầu" trong báo cáo đồ án.

Đối tượng đọc: nhóm phát triển, giảng viên chấm đồ án, các agent `feature-developer`, `test-writer`, `oop-reviewer`, `security-auditor`.

### 1.2 Phạm vi

**Tên sản phẩm:** BRIK. **Sản phẩm làm gì:** cho người dùng chọn bài, viết lời giải vào hàm mẫu bằng C#, Python 3 hoặc C++ trên trình duyệt, chạy thử, nộp bài và nhận kết quả chấm tự động trên test công khai và test ẩn [R §Giới thiệu].

**In scope** (thiết kế mục tiêu, chưa hiện thực):

| Nhóm | Nội dung | Nguồn |
|---|---|---|
| Account | Đăng ký, đăng nhập, đăng xuất, ghi nhớ đăng nhập, hồ sơ, đổi mật khẩu, phân quyền User/Admin, chống brute force | [R §Tính năng], [R §Bảo mật], [SEC §2, §5] |
| Problem | Danh sách bài (phân trang, lọc độ khó/tag, tìm tiêu đề), chi tiết bài, editor với hàm mẫu 3 ngôn ngữ, vòng đời Draft → Published → Archived | [R §Tính năng], [R §Sơ đồ trang] |
| TestCase | Admin khai báo test mẫu và test ẩn; test ẩn không bao giờ lộ ra người dùng | [R §Tính năng], [R §Bảo mật] |
| Submission & Judge | Chạy thử, nộp bài, chấm bất đồng bộ bằng `BRIK.JudgeWorker` cục bộ (Job Object, `brik-runner`, ACL, firewall), verdict AC/WA/TLE/MLE/RE/CE (+ IE), trang kết quả tự cập nhật, lịch sử nộp bài | [R §Luồng nộp bài], [SBX] |
| Statistics & Leaderboard | Thống kê cá nhân, % nhanh hơn, bảng xếp hạng theo điểm độ khó | [R §Tính năng] |
| Comment | Bình luận theo bài, trả lời 1 cấp, sửa, xóa (like: Won't, đã chốt 2026-11-29) | [R §Tính năng] |
| Admin | Quản lý bài, test, tag, người dùng (khóa/mở khóa, đổi vai trò), xem mọi submission, xóa bình luận | [R §Tính năng (Admin)] |

**Out of scope** (không làm trong phiên bản này):

| Nội dung | Lý do / nguồn |
|---|---|
| Contest có thời gian, rating Elo | [S-RS Bước 4] Won't; [CAT §Out of scope]; README không đề cập |
| Chat/thông báo realtime (SignalR) | [S-RS Bước 4] Won't; [CAT §Out of scope] |
| Đăng nhập mạng xã hội, premium/thanh toán, phát hiện đạo code | [CAT §Out of scope]; README không đề cập |
| Editorial / lời giải mẫu | Có trong [CAT] nhưng README không đề cập → Won't trong bản này, xem Q-20 |
| Quên mật khẩu / xác nhận email | Không có trong nguồn → xem Q-23 |
| Triển khai public trên internet, cô lập judge mức kernel (container/VM, Docker) | [R §Bảo mật — Hạn chế], [C §Công nghệ], [SBX §Hạn chế] |
| Chấm trên nhiều máy (distributed judge) | Không có trong nguồn; kiến trúc giả định 1 máy |

### 1.3 Tổng quan sản phẩm

#### 1.3.1 Bối cảnh sản phẩm

BRIK là hệ thống độc lập, chạy trên một máy Windows cá nhân. Gồm hai tiến trình: ứng dụng web ASP.NET Web Forms chạy trong IIS Express/IIS, và console app `BRIK.JudgeWorker`. Hai tiến trình **chỉ giao tiếp qua database**: bảng `Submissions` đóng vai trò hàng đợi [R §Luồng nộp bài], [SBX §Quyết định thiết kế]. Code người dùng nộp lên **không bao giờ** chạy trong IIS hay trong process worker, mà chạy trong process con bị giới hạn [C §Quy ước code].

```mermaid
flowchart LR
  B["Browser<br/>Guest / User / Admin"] -->|"HTTPS: GET, postback,<br/>query string, cookie .BRIKAUTH"| W["IIS Express / IIS<br/>BRIK Web Forms (.aspx)<br/>Application + Infrastructure"]
  W -->|"EF6 / System.Data.SqlClient<br/>ghi Submission(Pending), đọc verdict"| D[("SQL Server / LocalDB<br/>bảng Submissions = hàng đợi")]
  J["BRIK.JudgeWorker<br/>console app x64<br/>chạy dưới user của người vận hành"] -->|"poll 1s, claim bằng RowVersion,<br/>ghi verdict"| D
  J -->|"CreateProcessWithLogon +<br/>AssignProcessToJobObject"| P["Process con KHÔNG tin cậy<br/>csc / g++ / python.exe / main.exe<br/>tài khoản brik-runner, trong Job Object"]
  P -->|"chỉ đọc/thực thi toolchain,<br/>chỉ ghi slots\N"| T["C:\brik-judge\<br/>python, mingw, roslyn, slots"]
  FW["Windows Firewall"] -.->|"chặn mạng"| P
  ACL["ACL Deny"] -.->|"chặn đọc thư mục project"| P
```

Ranh giới tin cậy: mọi dữ liệu từ Browser (kể cả ViewState, HiddenField, `CommandArgument`, giá trị DropDownList) và từ process con (stdout/stderr, thông báo lỗi compile) là **không tin cậy** [TM §Ranh giới tin cậy].

#### 1.3.2 Chức năng sản phẩm (tóm tắt)

| Module | Chức năng chính | Mã yêu cầu |
|---|---|---|
| Account | Đăng ký, đăng nhập/đăng xuất, ghi nhớ đăng nhập, phân quyền, hồ sơ, đổi mật khẩu, chống brute force, chặn tài khoản bị khóa | F-01 – F-09 |
| Problem | Danh sách/lọc/tìm/phân trang, trạng thái Đã giải/Đã thử, tỉ lệ AC, chi tiết bài, editor + hàm mẫu, trang chủ, Admin soạn bài, vòng đời bài | F-10 – F-18 |
| TestCase | Admin CRUD test, ẩn test ẩn | F-19 – F-20 |
| Submission & Judge | Nộp bài, chạy thử, rate limit, chấm bất đồng bộ, phân loại verdict, chuẩn hóa output, trang kết quả tự cập nhật, chi tiết + phân quyền, lịch sử, % nhanh hơn, khôi phục job kẹt, cảnh báo DEMO MODE | F-21 – F-32 |
| Statistics & Leaderboard | Thống kê cá nhân, bảng xếp hạng, cập nhật thống kê qua domain event | F-33 – F-35 |
| Comment | Xem, viết (sau khi AC), trả lời 1 cấp, sửa/xóa của mình (like: Won't) | F-36 – F-39 (F-40 Won't) |
| Admin | Tag, người dùng, mọi submission, xóa bình luận, dữ liệu seed (audit log: Won't) | F-41 – F-44, F-46 (F-45 Won't) |
| Won't | Contest, realtime, social login, editorial, premium, đạo code | F-47 – F-52 |

#### 1.3.3 Đặc điểm người dùng

| Actor | Mô tả | Quyền truy cập dữ liệu | Kỹ năng giả định |
|---|---|---|---|
| **Guest** | Khách chưa đăng nhập | Chỉ đọc dữ liệu công khai: bài Published, test mẫu, bảng xếp hạng, bình luận. Không đọc được submission, hồ sơ, dữ liệu Admin | Biết dùng trình duyệt |
| **User** | Người dùng đã đăng nhập, `Role = User` | Mọi quyền của Guest, cộng: tạo Submission của chính mình; đọc/không sửa Submission **của chính mình**; sửa/xóa Comment **của chính mình**; đọc/sửa hồ sơ **của chính mình**. Không bao giờ đọc được test ẩn, submission hay hồ sơ người khác | Biết lập trình cơ bản bằng C#, Python 3 hoặc C++ |
| **Admin** | Quản trị, `Role = Admin` | Mọi quyền của User, cộng: CRUD Problem/TestCase/Tag (kể cả test ẩn); xem mọi Submission; khóa/mở khóa, đổi vai trò User; xóa mọi Comment. Quyền được kiểm tra hai lớp: `<location path="Admin">` và kiểm tra role ở service | Hiểu cách viết đề, chữ ký hàm, test case |
| **System/Judge** | Tiến trình `BRIK.JudgeWorker` (actor hệ thống) | Đọc Submission Pending và TestCase (kể cả ẩn) của bài tương ứng; chỉ ghi trạng thái/verdict của Submission đã claim. Không có giao diện người dùng. Giữ mật khẩu `brik-runner` trong file bí mật | — |
| *(Người vận hành)* | Người chạy máy demo (thường là thành viên nhóm, cũng là Admin) | Chạy `setup-local-judge.ps1`, `Update-Database`, cấu hình secret. Không phải actor của ứng dụng web | Quản trị Windows cơ bản, PowerShell Administrator |

#### 1.3.4 Giới hạn (limitations)

| Mã | Giới hạn | Nguồn |
|---|---|---|
| LIM-01 | **Không cô lập mức kernel** như container/VM. `brik-runner` vẫn đọc được những gì nhóm Users đọc được (`C:\Windows`, `C:\Program Files`, `C:\Users\Public`), liệt kê được process, ghi được vào thư mục tạm của mình | [SBX §Hạn chế], [TM §Rủi ro còn lại] |
| LIM-02 | Judge **chỉ dùng để demo trên máy cá nhân**, không mở public, không cho người lạ trên internet nộp bài | [R §Bảo mật], [SBX §Hạn chế] |
| LIM-03 | Có khoảng hở cỡ micro giây giữa `Process.Start` và `AssignProcessToJobObject` | [SBX §Hạn chế] |
| LIM-04 | MLE được suy ra bằng heuristic: exit ≠ 0 và đỉnh RAM ≥ 90% giới hạn | [SBX §Hạn chế] |
| LIM-05 | Thời gian chạy đo bằng wall-clock, gồm cả thời gian khởi động interpreter (Python ~30–60ms); timeout thực tế = `TimeLimitMs + Judge:ExecOverheadMs` | [SBX §Hạn chế], [JI §7] |
| LIM-06 | Không có quota đĩa trong slot | [SBX §Hạn chế] |
| LIM-07 | Nếu chưa chạy setup, worker chạy **DEMO MODE**: chỉ còn giới hạn Job Object, code chạy dưới user của người vận hành, đọc được file và có mạng | [R §Cài đặt bước 4], [SBX §Hạn chế] |
| LIM-08 | Rate limiter đăng nhập theo IP là in-memory: mất khi app pool recycle, không chia sẻ giữa nhiều server | [SEC §5] |
| LIM-09 | Domain event được dispatch **sau** khi commit; lỗi trong handler thống kê không rollback submission | [EF §DbContext] |
| LIM-10 | CSP phải cho phép `'unsafe-inline'` vì Web Forms/UpdatePanel sinh inline script | [SEC §1] |
| LIM-11 | Bảng `Submissions` làm hàng đợi, poll 1s → độ trễ nhận job ≤ 1s | [SBX §Quyết định thiết kế] |
| LIM-12 | Chỉ chạy trên Windows 10/11 x64 (Job Object, ACL, Windows Firewall, .NET Framework 4.7.2) | [R §Cài đặt], [C §Công nghệ] |

### 1.4 Định nghĩa, từ viết tắt

| Thuật ngữ | Định nghĩa |
|---|---|
| Problem | Bài toán lập trình gồm tiêu đề, slug, đề (Markdown), ràng buộc, ví dụ, độ khó, chữ ký hàm, time limit, memory limit, tag và bộ test |
| Slug | Định danh dạng chữ thường trong URL của bài, ví dụ `two-sum` trong `/Problems/Detail.aspx?slug=two-sum` |
| Function signature (chữ ký hàm) | Mô tả tên hàm, tham số, kiểu trả về (lưu dạng JSON), dùng để sinh hàm mẫu và driver cho 3 ngôn ngữ |
| Test case | Cặp (input, expected output) có thứ tự `Order`. `IsHidden = false`: test mẫu, hiển thị trong đề; `IsHidden = true`: test ẩn, không bao giờ hiển thị cho user |
| Submission | Một lần gửi code cho một Problem. `Kind = Submit`: nộp thật, tính thống kê; `Kind = Run`: chạy thử với test mẫu, không tính thống kê |
| Verdict | Kết quả chấm: AC (Accepted), WA (Wrong Answer), TLE (Time Limit Exceeded), MLE (Memory Limit Exceeded), RE (Runtime Error), CE (Compilation Error), IE (Internal Error) |
| JudgeWorker | Console app `BRIK.JudgeWorker` chấm bài cục bộ |
| Job Object | Cơ chế Windows nhóm process và áp giới hạn RAM, CPU time, số process |
| `brik-runner` | Tài khoản Windows quyền thấp dùng để compile và chạy code người dùng |
| Slot | Thư mục làm việc cố định `C:\brik-judge\slots\N`; số slot = số job chấm song song |
| DEMO MODE | Chế độ worker khi chưa cấu hình `Judge:RunnerUser`: code chạy dưới user hiện tại |
| Postback | Form Web Forms gửi lại chính trang đó khi người dùng bấm nút |
| ViewState / EventValidation | Cơ chế lưu trạng thái control và kiểm tra giá trị postback của Web Forms |
| IDOR | Insecure Direct Object Reference: đổi `?id=`/`CommandArgument` để truy cập dữ liệu người khác |
| CSRF / XSS | Cross-Site Request Forgery / Cross-Site Scripting |
| PBKDF2 | Hàm dẫn xuất khóa dùng để băm mật khẩu |
| DTO | Data Transfer Object, dữ liệu trả từ Application lên trang |
| MoSCoW | Mức ưu tiên Must / Should / Could / Won't |
| AC (tiêu chí) | Acceptance criteria, viết dạng Given/When/Then. Phân biệt với verdict AC bằng ngữ cảnh ("AC1", "AC2" là tiêu chí) |
| F-xx / NF-xx / DC-xx / BR-xx / UC-xx / GĐ-xx / Q-xx / LIM-xx | Yêu cầu chức năng / phi chức năng / ràng buộc thiết kế / business rule / use case / giả định / câu hỏi mở / giới hạn |
| [TK] / [ĐX] | Nhãn loại nguồn: [TK] = thiết kế mục tiêu đã nêu trong `README.md`/`CLAUDE.md`; [ĐX] = đề xuất rút từ tài liệu kỹ thuật nội bộ (skill references), README chưa nêu, cần người dùng xác nhận |

---

## 2. Tài liệu tham chiếu

### 2.1 Tiêu chuẩn và tài liệu bên ngoài

| Mã | Tài liệu |
|---|---|
| [ISO29148] | ISO/IEC/IEEE 29148:2018 — Systems and software engineering — Life cycle processes — Requirements engineering |
| [IEEE830] | IEEE Std 830-1998 — Recommended Practice for Software Requirements Specifications (đã được thay thế bởi ISO29148, chỉ tham khảo) |
| [OWASP] | OWASP Top 10:2021 |
| [MS-JOB] | Microsoft Learn — Windows Job Objects (`JOBOBJECT_EXTENDED_LIMIT_INFORMATION`) |
| [MS-WF] | Microsoft Learn — ASP.NET Web Forms (Forms Authentication, Model Binding, UpdatePanel) |

### 2.2 Tài liệu nội bộ (nguồn yêu cầu)

Chưa có đề bài hay rubric của giảng viên (xem Q-01). Các nguồn duy nhất hiện có:

| Mã viết tắt | File | Ghi chú |
|---|---|---|
| [R] | `README.md` | Tính năng, công nghệ, kiến trúc, sơ đồ trang, luồng nộp bài, cài đặt, bảo mật, lộ trình |
| [C] | `CLAUDE.md` | Bối cảnh, ràng buộc kỹ thuật, kiến trúc, quy ước code |
| [S-RS] | `.claude/skills/requirements-spec/SKILL.md` | Quy trình đặc tả, MoSCoW cho đồ án |
| [TPL] | `.claude/skills/requirements-spec/references/srs-template.md` | Khung SRS, bảng UC, NFR mẫu |
| [CAT] | `.claude/skills/requirements-spec/references/minileetcode-catalog.md` | Danh mục đối chiếu (không phải nguồn yêu cầu) |
| [TM] | `.claude/skills/webforms-security/references/threat-model.md` | Threat model STRIDE, rủi ro còn lại, test bảo mật judge |
| [SEC] | `.claude/skills/webforms-security/references/secure-setup.md` | Cấu hình Web.config, Forms Auth, PBKDF2, anti-XSRF, rate limit, Markdown an toàn, trang lỗi |
| [SBX] | `.claude/skills/code-execution-sandbox/SKILL.md` | Kiến trúc judge cục bộ, lớp bảo vệ, hạn chế, thuật toán verdict |
| [JI] | `.claude/skills/code-execution-sandbox/references/judge-implementation.md` | Chi tiết runner, giới hạn, worker |
| [CT] | `.claude/skills/webforms-feature/references/code-templates.md` | Entity `Submission`, enum, `Result<T>`/`Error`, `SubmissionService`, trang mẫu |
| [EF] | `.claude/skills/ef6-data/SKILL.md`, `references/ef6-templates.md` | Mapping, index unique, độ dài chuỗi, seeder, claim job |

Cách ghi nguồn: `[R §Tính năng]` = README.md, mục "Tính năng".

---

## 3. Yêu cầu cụ thể

### 3.1 Giao diện bên ngoài

#### 3.1.1 Giao diện người dùng (sơ đồ trang)

Giao diện là các trang `.aspx` dùng chung `Site.Master` (Bootstrap 5), User Control (`CommentList.ascx`, `DifficultyBadge.ascx`, `CodeEditor.ascx`…), editor CodeMirror 5 [R §Công nghệ], [R §Cấu trúc thư mục].

| Trang | Actor được truy cập | Hành động chính (nút / postback / query string) | Kết quả trên giao diện | UC | Nguồn |
|---|---|---|---|---|---|
| `/Default.aspx` | Mọi người | Xem; liên kết tới bài | Trang chủ, danh sách bài nổi bật; toast cảnh báo khi User bị chuyển về từ `/Admin` (F-05 AC2) | UC-04, UC-13 | [R §Sơ đồ trang]; GĐ-31 |
| `/Problems/Default.aspx?difficulty=&tag=&q=&page=` | Mọi người | Chọn bộ lọc độ khó, tag, ô tìm tiêu đề; DataPager | Bảng bài Published, badge độ khó, cột Đã giải/Đã thử (User) | UC-04 | [R §Sơ đồ trang], [CT §10b] |
| `/Problems/Detail.aspx?slug=` | Mọi người; nộp bài cần đăng nhập | Chọn ngôn ngữ; nút **Chạy thử**, **Nộp bài**; form bình luận | Đề, ví dụ, ràng buộc, editor có hàm mẫu; chuyển tới trang kết quả; danh sách bình luận | UC-05, UC-06 | [R §Sơ đồ trang] |
| `/Submissions/Default.aspx` | User (chỉ của mình) | DataPager | Lịch sử nộp bài của chính mình, chỉ gồm lần Nộp bài (`Kind = Submit`, GĐ-14) | UC-09 | [R §Sơ đồ trang] |
| `/Submissions/Detail.aspx?id=` | Chủ submission, Admin | Timer tự hỏi lại 2s | Code, verdict, test qua/tổng, runtime, % nhanh hơn, test sai đầu tiên (chỉ khi là test mẫu), thông báo CE | UC-08 | [R §Sơ đồ trang], [CT §10a] |
| `/Leaderboard.aspx` | Mọi người | DataPager | Bảng xếp hạng theo điểm | — (F-34, Should) | [R §Sơ đồ trang] |
| `/Account/Register.aspx` | Guest | Nút **Đăng ký** | Tạo tài khoản; lỗi validation trên form | UC-01 | [R §Sơ đồ trang] |
| `/Account/Login.aspx?ReturnUrl=` | Guest | Nút **Đăng nhập**, ô "Ghi nhớ đăng nhập" | Chuyển tới `ReturnUrl` an toàn hoặc trang chủ; thông báo lỗi chung | UC-02 | [R §Sơ đồ trang], [SEC §2] |
| `/Account/Profile.aspx` | User (chỉ của mình) | Xem | Hồ sơ, thống kê cá nhân | — (F-06, Should) | [R §Sơ đồ trang], [SEC §1] |
| `/Account/ChangePassword.aspx` | User | — | Chuyển hướng tới `/Account/Profile.aspx#settings` (URL cũ, giữ để link cũ không gãy; GĐ-32) | — (F-07, Should) | [R §Sơ đồ trang] |
| `/Admin/Problems.aspx` | Admin | Nút **Xuất bản**, **Lưu trữ**, liên kết sửa (`CommandArgument = Id`) | Danh sách mọi bài kèm trạng thái | UC-11 | [R §Sơ đồ trang] |
| `/Admin/ProblemEdit.aspx[?id=]` | Admin | Nút **Lưu** | Tạo/sửa bài | UC-10 | [R §Sơ đồ trang] |
| `/Admin/TestCases.aspx?problemId=` | Admin | Thêm/sửa/xóa test, đánh dấu ẩn | Danh sách test của bài | UC-12 | [R §Sơ đồ trang] |
| `/Admin/Tags.aspx` | Admin | Thêm/sửa/xóa tag | Danh sách tag | — (F-41, Should) | [R §Sơ đồ trang] |
| `/Admin/Users.aspx` | Admin | **Khóa**/**Mở khóa**, **Đổi vai trò** | Danh sách người dùng | — (F-42, Should) | [R §Sơ đồ trang] |
| `/Admin/Submissions.aspx` | Admin | Lọc, liên kết tới `/Submissions/Detail.aspx?id=` | Mọi submission | — (F-43, Should) | [R §Sơ đồ trang] |
| `/Error.aspx` | Mọi người | — | "Đã có lỗi xảy ra" + mã tham chiếu, không có stack trace | UC (ngoại lệ chung) | [SEC §7] [ĐX] |
| `/NotFound.aspx` | Mọi người | — | Trang "Không tìm thấy" (dùng cho NotFound và Forbidden) | UC (ngoại lệ chung) | [SEC §7], [CT §9] [ĐX] |

Quy ước hiển thị lỗi (áp dụng cho mọi trang) [C §Quy ước code], [CT §9]:
- Lỗi validation → hiện trên form (Validation Controls / `ValidationSummary` / alert của `Site.Master`).
- `NotFound` và `Forbidden` từ service → trang `/NotFound.aspx` (không phân biệt "không tồn tại" và "không có quyền").
- Lỗi không lường trước → `Application_Error` ghi log + `/Error.aspx`.
- Guest mở trang trong `/Admin`, `/Submissions`, `/Account/Profile.aspx`, `/Account/ChangePassword.aspx` → chuyển về `/Account/Login.aspx?ReturnUrl=…` (Forms Authentication) [SEC §1], [TM §Elevation of privilege].
- User đã đăng nhập nhưng `Role = User` mở trang trong `/Admin` → chuyển về trang chủ `/` kèm toast cảnh báo "Bạn không có quyền truy cập khu vực quản trị.", không thấy dữ liệu Admin (F-05 AC2, GĐ-31, đã chốt 2026-12-04).
- Thông báo một lần (thành công, cảnh báo, lỗi) dùng cơ chế toast chung: phía server `Flash.Set(Context, FlashType, message)` (sống qua một lần redirect, hiển thị bởi `Controls/FlashMessage.ascx`), phía client `BRIK.toast(message, type)` [code: `Common/Flash.cs`, `Common/FlashType.cs`, `Controls/FlashMessage.ascx`, `Scripts/site.js`].

#### 3.1.2 Giao diện phần cứng

Không có thiết bị phần cứng chuyên biệt. Hệ thống chạy trên một máy Windows 10/11 x64 [R §Cài đặt]. Cấu hình tối thiểu chưa có trong nguồn, xem GĐ-23.

#### 3.1.3 Giao diện phần mềm

| Thành phần | Phiên bản / vị trí | Vai trò | Nguồn |
|---|---|---|---|
| SQL Server / SQL Server LocalDB (`(localdb)\MSSQLLocalDB`) | Đi kèm Visual Studio | Lưu dữ liệu, bảng `Submissions` là hàng đợi chấm | [R §Cài đặt] |
| Entity Framework 6.5 (Code First + Migrations) | NuGet | ORM ở Infrastructure | [C §Công nghệ] |
| IIS Express / IIS | `https://localhost:44391/` | Host ứng dụng Web Forms | [C §Công nghệ] |
| Python 3.12 embeddable x64 | `C:\brik-judge\python\` | Chạy code Python 3 | [R §Công nghệ], [SBX §Cài đặt] |
| MinGW-w64 (`g++`) | `C:\brik-judge\mingw\` | Compile C++ | [R §Công nghệ] |
| Roslyn `csc` (`Microsoft.Net.Compilers.Toolset`, `tasks\net472\`) | `C:\brik-judge\roslyn\` | Compile C# | [R §Cài đặt] |
| Windows Job Object API (P/Invoke) | Windows | Giới hạn RAM, CPU time, số process, tự hủy | [SBX §Các lớp bảo vệ] |
| `CreateProcessWithLogon` / tài khoản `brik-runner` | Windows | Chạy compile/run dưới tài khoản quyền thấp | [TM §Ranh giới tin cậy] |
| NTFS ACL | Windows | Deny `brik-runner` trên thư mục project; khóa kế thừa `C:\brik-judge` | [SBX] |
| Windows Firewall | Windows | Chặn mạng của `python.exe` và `slots\N\main.exe` | [SBX] |
| Bootstrap 5, CodeMirror 5 | Thư mục `Content/`, `Scripts/` | UI, trình soạn code | [R §Công nghệ] |
| Markdig + HtmlSanitizer | NuGet | Render Markdown đề bài an toàn | [R §Bảo mật], [SEC §6]; xem GĐ-27 |
| `Microsoft.Extensions.DependencyInjection` 8.0.x | NuGet | DI qua `HttpRuntime.WebObjectActivator` | [R §Công nghệ], [CT §8] |

#### 3.1.4 Giao diện truyền thông

| Mã | Giao diện | Yêu cầu | Nguồn |
|---|---|---|---|
| CI-01 | Browser ↔ Web | Chỉ HTTPS (`requireSSL="true"`, HSTS `max-age=31536000`); cookie `.BRIKAUTH` | [SEC §1] |
| CI-02 | Web/Worker ↔ DB | `System.Data.SqlClient`, connection string trong `ConnectionStrings.config` (không commit) | [R §Cài đặt] |
| CI-03 | Process con ↔ mạng | **Không có**: firewall chặn mọi kết nối của chương trình người dùng | [SBX], [TM] |
| CI-04 | Worker ↔ process con | stdin (input test), stdout/stderr (đọc có giới hạn 1MB) | [SBX §Các lớp bảo vệ] |

### 3.2 Yêu cầu chức năng

Quy ước cho mỗi yêu cầu: **Mã — Tên** · Ưu tiên · Actor · Nhãn nguồn [TK]/[ĐX] · Nguồn cụ thể. "Quyền dữ liệu" nêu rõ actor được đọc/ghi dữ liệu nào, dùng để kiểm tra phân quyền và IDOR. Tất cả yêu cầu có trạng thái hiện thực **"Chưa có code"**.

#### 3.2.1 Module Account

**F-01 — Đăng ký tài khoản** · Must · Guest · [TK] · [R §Tính năng (Người dùng)], [R §Sơ đồ trang], [EF §Index unique], [TM §EoP]
- Phát biểu: Hệ thống phải cho phép Guest tạo tài khoản trên `/Account/Register.aspx` với tên đăng nhập, email và mật khẩu; tên đăng nhập và email là duy nhất; tài khoản mới luôn có `Role = User`.
- Quyền dữ liệu: Guest chỉ tạo tài khoản cho chính mình; trường Role không nhận từ input (gán phía server).
- AC1 (happy): Given Guest mở `/Account/Register.aspx` và tên `alice`, email `alice@x.vn` chưa tồn tại, When nhập mật khẩu hợp lệ (GĐ-01), xác nhận khớp và bấm **Đăng ký**, Then hệ thống tạo User `Role = User` với mật khẩu đã băm, chuyển tới `/Account/Login.aspx` và hiện thông báo "Đăng ký thành công" (GĐ-02).
- AC2 (lỗi trùng): Given đã có user `alice`, When đăng ký lại với tên `alice`, Then form hiện "Tên đăng nhập hoặc email đã được sử dụng", không tạo bản ghi mới.
- AC3 (lỗi validation): When để trống trường bắt buộc hoặc xác nhận mật khẩu không khớp, Then Validation Controls hiện lỗi cạnh trường, không có postback xử lý nghiệp vụ (`Page.IsValid = false`).

**F-02 — Đăng nhập** · Must · Guest · [TK] · [R §Công nghệ (Xác thực)], [R §Bảo mật], [SEC §2]
- Phát biểu: Hệ thống phải xác thực bằng Forms Authentication (cookie `.BRIKAUTH`) trên `/Account/Login.aspx`, so khớp mật khẩu bằng PBKDF2, và sau khi thành công chuyển tới `ReturnUrl` nếu là đường dẫn nội bộ, ngược lại về trang chủ.
- Quyền dữ liệu: ticket chỉ chứa `UserId` và `Role` của chính user đó.
- AC1: Given user `alice` tồn tại, không bị khóa, When nhập đúng mật khẩu và bấm **Đăng nhập** từ `/Account/Login.aspx?ReturnUrl=%2fSubmissions%2fDefault.aspx`, Then trình duyệt nhận cookie `.BRIKAUTH` (`HttpOnly`, `Secure`, `SameSite=Lax`) và hiển thị `/Submissions/Default.aspx`; thanh điều hướng hiện tên `alice`.
- AC2 (sai mật khẩu): When nhập sai mật khẩu, Then trang hiện đúng một thông báo chung "Tên đăng nhập hoặc mật khẩu không đúng" (GĐ-03), không cấp cookie.
- AC3 (open redirect): When đăng nhập đúng với `ReturnUrl=https://evil.example` hoặc `//evil.example`, Then hệ thống chuyển về trang chủ `/`.

**F-03 — Ghi nhớ đăng nhập** · Should · Guest · [ĐX] · [SEC §2]
- Phát biểu: Hệ thống phải cung cấp ô "Ghi nhớ đăng nhập" trên `/Account/Login.aspx`; khi chọn, cookie là persistent với thời hạn 14 ngày (GĐ-10); khi không chọn, phiên hết hạn sau 30 phút không hoạt động (sliding).
- AC1: Given chọn "Ghi nhớ đăng nhập", When đăng nhập thành công, đóng và mở lại trình duyệt trong 14 ngày, Then vẫn ở trạng thái đã đăng nhập.
- AC2: Given không chọn, When không thao tác 31 phút rồi mở `/Submissions/Default.aspx`, Then bị chuyển về `/Account/Login.aspx`.

**F-04 — Đăng xuất** · Must · User, Admin · [TK] · [R §Tính năng], [SEC §2]
- Phát biểu: Hệ thống phải cho phép người đã đăng nhập đăng xuất từ thanh điều hướng của `Site.Master`; hệ thống hủy Forms ticket và Session.
- AC1: Given `alice` đã đăng nhập, When bấm **Đăng xuất**, Then về trang chủ, thanh điều hướng hiện **Đăng nhập**/**Đăng ký**, cookie `.BRIKAUTH` bị xóa.
- AC2 (lỗi): Given vừa đăng xuất, When bấm Back của trình duyệt về `/Submissions/Default.aspx` và tải lại, Then bị chuyển tới `/Account/Login.aspx`.

**F-05 — Phân quyền theo vai trò và trang được bảo vệ** · Must · Guest, User, Admin · [TK] · [R §Bảo mật], [R §Sơ đồ trang], [SEC §1], [C §Quy ước code]
- Phát biểu: Hệ thống phải chặn thư mục `/Admin` bằng `<location path="Admin">` (chỉ role Admin), chặn `/Submissions` và `/Account/Profile.aspx` với Guest, và kiểm tra lại role/quyền ở Application service cho mọi thao tác Admin.
- Quyền dữ liệu: xem 1.3.3.
- AC1: Given Guest, When mở `/Admin/Problems.aspx` hoặc `/Submissions/Default.aspx`, Then bị chuyển tới `/Account/Login.aspx?ReturnUrl=…`.
- AC2 (đã chốt 2026-12-04, GĐ-31; trước đây: chuyển tới `/Account/Login.aspx`): Given User `alice` đã đăng nhập (Role = User), When mở `/Admin/Users.aspx` (hoặc bất kỳ trang `/Admin/*`), Then bị chuyển về trang chủ `/` và thấy toast cảnh báo "Bạn không có quyền truy cập khu vực quản trị." (`FlashType.Warning`, chỉ hiện một lần), không thấy dữ liệu Admin.
- AC3: Given User gọi một service Admin trực tiếp (unit test với `ICurrentUser` role User), Then service trả `Forbidden` và trang hiển thị `/NotFound.aspx`.

**F-06 — Xem hồ sơ cá nhân** · Should · User · [TK] · [R §Tính năng], [R §Sơ đồ trang]
- Phát biểu: Hệ thống phải hiển thị trên `/Account/Profile.aspx` hồ sơ **của chính người đang đăng nhập**, gồm tên đăng nhập, email và thống kê cá nhân (F-33). Nội dung cụ thể: GĐ-05, Q-03.
- Quyền dữ liệu: chỉ hồ sơ của `ICurrentUser.UserId`; trang không nhận `?id=`/`?userId=` để xem người khác.
- AC1: Given `alice` đăng nhập, When mở `/Account/Profile.aspx`, Then thấy tên `alice`, email và các chỉ số GĐ-05.
- AC2 (IDOR): When mở `/Account/Profile.aspx?userId=2`, Then vẫn chỉ thấy hồ sơ của `alice` (tham số bị bỏ qua).

**F-07 — Đổi mật khẩu** · Should · User · [TK] · [R §Tính năng]
- Phát biểu: Hệ thống phải cho phép người đã đăng nhập đổi mật khẩu của chính mình ở tab **Cài đặt** của `/Account/Profile.aspx` (`#settings`; `/Account/ChangePassword.aspx` chỉ chuyển hướng tới đây, GĐ-32) sau khi nhập đúng mật khẩu hiện tại; mật khẩu mới tuân GĐ-01 và được băm lại bằng PBKDF2.
- AC1: When nhập đúng mật khẩu cũ, mật khẩu mới hợp lệ, bấm **Đổi mật khẩu**, Then hiện "Đổi mật khẩu thành công"; lần đăng nhập sau mật khẩu cũ không còn dùng được.
- AC2: When nhập sai mật khẩu hiện tại, Then hiện "Mật khẩu hiện tại không đúng", mật khẩu không đổi.

**F-08 — Chống dò mật khẩu (rate limit, khóa tạm)** · Should · Guest · [ĐX] · [SEC §5], [TM §Spoofing]
- Phát biểu: Hệ thống phải giới hạn ≤ 20 lần thử đăng nhập/phút/IP, và khóa tạm một tài khoản 15 phút khi có ≥ 5 lần đăng nhập sai trong 15 phút (BR-20).
- AC1: Given `alice`, When đăng nhập sai 5 lần liên tiếp rồi nhập đúng ở lần 6 trong vòng 15 phút, Then vẫn hiện thông báo chung của GĐ-03 và không được đăng nhập.
- AC2: Given một IP, When gửi lần thử thứ 21 trong cùng 1 phút, Then hiện "Bạn thử đăng nhập quá nhiều lần, vui lòng thử lại sau", không kiểm tra mật khẩu.

**F-09 — Chặn tài khoản bị Admin khóa** · Should · User · [TK] · [R §Tính năng (Admin)], [CAT §Account]
- Phát biểu: Hệ thống phải không cho tài khoản đang bị khóa (F-42) đăng nhập; phiên đang mở của tài khoản bị hủy ở request kế tiếp (GĐ-04, Q-11).
- AC1: Given Admin đã khóa `bob`, When `bob` đăng nhập đúng mật khẩu, Then hiện thông báo của GĐ-03, không cấp cookie.
- AC2: Given `bob` đang đăng nhập ở trình duyệt khác, When Admin khóa `bob` và `bob` tải lại `/Submissions/Default.aspx`, Then `bob` bị chuyển tới `/Account/Login.aspx`.

#### 3.2.2 Module Problem

**F-10 — Danh sách bài: phân trang, lọc, tìm kiếm** · Must · Guest, User, Admin · [TK] · [R §Tính năng (Khách)], [CT §10b], [EF §ProblemReadStore]
- Phát biểu: Hệ thống phải hiển thị trên `/Problems/Default.aspx` các bài **Published**, phân trang bằng DataPager (20 bài/trang, tối đa 100), lọc theo độ khó Easy/Medium/Hard và theo tag, tìm theo tiêu đề; bộ lọc nằm trên query string (`difficulty`, `tag`, `q`, `page`) để chia sẻ link được.
- Quyền dữ liệu: chỉ đọc bài Published; bài Draft/Archived không xuất hiện.
- AC1: Given có 45 bài Published, When Guest mở `/Problems/Default.aspx?difficulty=Easy&page=2`, Then thấy tối đa 20 bài, đều có badge Easy, và DataPager ở trang 2.
- AC2: When mở `/Problems/Default.aspx?q=sum&tag=Array`, Then chỉ thấy bài có tiêu đề chứa "sum" và có tag "Array".
- AC3 (rỗng/lỗi): When tìm `q=khongtontai`, Then hiện "Không có bài nào."; When `difficulty=Abc`, Then bộ lọc độ khó bị bỏ qua (GĐ-25), trang không báo lỗi.

**F-11 — Trạng thái Đã giải / Đã thử** · Should · User · [TK] · [R §Tính năng (Người dùng)]
- Phát biểu: Hệ thống phải hiển thị trên `/Problems/Default.aspx` trạng thái *Đã giải* (có ≥ 1 Submit AC) hoặc *Đã thử* (GĐ-10) cho từng bài, tính theo người đang đăng nhập.
- Quyền dữ liệu: chỉ tính trên submission của `ICurrentUser.UserId`; Guest không thấy cột.
- AC1: Given `alice` có Submit AC bài "Two Sum", When mở danh sách, Then dòng "Two Sum" hiện *Đã giải*.
- AC2: Given `alice` chỉ có Submit WA bài "Valid Parentheses", Then dòng đó hiện *Đã thử*; Guest mở cùng trang không thấy cột trạng thái.

**F-12 — Tỉ lệ AC của bài** · Could · Mọi người · [ĐX] · [CT §10b], [EF §ProblemReadStore]
- Phát biểu: Hệ thống phải hiển thị trên `/Problems/Default.aspx` tỉ lệ AC = số Submit AC / tổng Submit của bài (0% nếu chưa có Submit); Run không tính.
- AC1: Given bài có 4 Submit, 1 AC, Then cột tỉ lệ hiện "25%".

**F-13 — Chi tiết bài** · Must · Guest, User, Admin · [TK] · [R §Tính năng (Khách)], [R §Sơ đồ trang], [R §Bảo mật], [SEC §6]
- Phát biểu: Hệ thống phải hiển thị trên `/Problems/Detail.aspx?slug=` tiêu đề, độ khó, tag, đề bài (Markdown đã render và sanitize), ràng buộc, ví dụ (test mẫu), time limit và memory limit của bài Published.
- Quyền dữ liệu: chỉ bài Published (GĐ-09); không bao giờ chứa test ẩn (F-20).
- AC1: When mở `/Problems/Detail.aspx?slug=two-sum`, Then thấy tiêu đề "Two Sum", badge Easy, đề bài, các test mẫu, "2000 ms / 256 MB".
- AC2 (lỗi): When mở `?slug=khong-ton-tai` hoặc slug của bài Draft (non-Admin), Then hiển thị `/NotFound.aspx`.
- AC3 (XSS): Given đề bài chứa `<script>alert(1)</script>` và `[x](javascript:alert(1))`, When mở trang, Then không có script nào chạy; thẻ bị loại hoặc hiển thị dạng văn bản.

**F-14 — Trình soạn code và hàm mẫu 3 ngôn ngữ** · Must · Guest (xem), User · [TK] · [R §Tính năng (Người dùng)], [CT §8 `AddCodeTemplates`], [SEC §8]
- Phát biểu: Hệ thống phải cung cấp trên `/Problems/Detail.aspx` editor CodeMirror với dropdown ngôn ngữ C#, Python 3, C++; mỗi ngôn ngữ có hàm mẫu sinh tự động từ chữ ký hàm của bài (định dạng BR-24). Hàm mẫu và driver chấm bài (F-24) dùng chung **một parser chữ ký hàm duy nhất ở Application** (đã chốt 2026-11-29).
- AC1: Given bài có chữ ký `twoSum(int[] nums, int target) -> int[]`, When chọn Python 3, Then editor chứa hàm mẫu Python tương ứng; When chọn C++, Then chứa hàm mẫu C++ (GĐ-30 cho việc ghi đè code đang soạn).
- AC2 (lỗi): Given code chứa `<`, `>` (ví dụ `vector<int>`), When bấm **Nộp bài**, Then không bị lỗi Request Validation (HiddenField chứa code có `ValidateRequestMode="Disabled"`), code hiển thị lại đã mã hóa.

**F-15 — Trang chủ, bài nổi bật** · Could · Mọi người · [TK] · [R §Sơ đồ trang]
- Phát biểu: Hệ thống phải hiển thị trên `/Default.aspx` danh sách bài nổi bật (tiêu chí: Q-17) và liên kết tới `/Problems/Default.aspx`.
- AC1: When Guest mở `/`, Then thấy danh sách bài nổi bật, mỗi bài là liên kết tới `/Problems/Detail.aspx?slug=…`.

**F-16 — Admin: danh sách mọi bài** · Must · Admin · [TK] · [R §Sơ đồ trang], [R §Tính năng (Admin)]
- Phát biểu: Hệ thống phải hiển thị trên `/Admin/Problems.aspx` mọi bài ở mọi trạng thái (Draft, Published, Archived) kèm trạng thái, số test mẫu/ẩn và thao tác sửa, xuất bản, lưu trữ.
- Quyền dữ liệu: chỉ Admin (F-05).
- AC1: Given có 1 bài Draft và 2 bài Published, When Admin mở trang, Then thấy cả 3 bài với nhãn trạng thái đúng.
- AC2 (lỗi): Given User thường đã đăng nhập, When mở trang, Then bị chuyển về trang chủ `/` kèm toast "Bạn không có quyền truy cập khu vực quản trị." (F-05 AC2, GĐ-31); Guest thì bị chuyển tới `/Account/Login.aspx?ReturnUrl=…` (F-05 AC1).

**F-17 — Admin: tạo/sửa bài** · Must · Admin · [TK] · [R §Tính năng (Admin)], [EF §Configurations]
- Phát biểu: Hệ thống phải cho Admin tạo/sửa bài trên `/Admin/ProblemEdit.aspx[?id=]` với: tiêu đề (≤ 200), slug duy nhất (≤ 100, GĐ-06), đề Markdown, độ khó, tag, chữ ký hàm, time limit (ms), memory limit (MB). Bài mới có trạng thái Draft.
- Quyền dữ liệu: chỉ Admin; `?id=` không tồn tại → NotFound.
- AC1: When Admin nhập đủ dữ liệu hợp lệ, slug `two-sum-2`, bấm **Lưu**, Then bài được tạo ở trạng thái Draft và xuất hiện trên `/Admin/Problems.aspx`.
- AC2 (lỗi trùng slug): When lưu với slug đã tồn tại, Then form hiện "Slug đã tồn tại", không lưu.
- AC3 (lỗi validation): When time limit ngoài 1–10.000 ms, memory limit ngoài 1–1.024 MB, slug sai định dạng (GĐ-06), hoặc chữ ký hàm không đúng BR-24 (JSON sai hoặc không chuẩn RFC 8259 như nháy đơn/comment/`NaN`/khóa trùng/thừa hoặc thiếu khóa; kiểu ngoài danh sách hỗ trợ; thiếu `name`/`returns`; 0 tham số hoặc hơn 10 tham số; tên hàm/tham số sai mẫu `^[A-Za-z][A-Za-z0-9_]*$`, chứa `__`, dài hơn 50 ký tự, trùng từ khóa/tên dành riêng; tên tham số trùng nhau hoặc trùng tên hàm), Then form hiện lỗi tương ứng (khoảng giới hạn: đã chốt 2026-11-29, đóng Q-14; định dạng chữ ký: đã chốt 2026-11-29, đóng Q-16; luật tham số/tên/JSON chặt: chốt 2026-12-01, T09).
- Ví dụ chữ ký hợp lệ nhập vào ô chữ ký hàm: `{"name":"twoSum","params":[{"name":"nums","type":"int[]"},{"name":"target","type":"int"}],"returns":"int[]"}`.
- Ghi chú: slug do Admin nhập trên form (có thể bấm nút tiện ích *"Tự sinh slug"* phía client để điền nháp từ tiêu đề, server không tự sinh ngầm); hệ thống tự trim và chuyển chữ thường trước khi kiểm tra (cập nhật 2026-12-05, T27). Sửa nội dung bài được ở mọi trạng thái (Draft, Published, Archived). Khi sửa chữ ký hàm của bài đã có test case mà nội dung chữ ký thay đổi, service kiểm tra toàn bộ test hiện có bằng `TestCaseFormatValidator` và từ chối lưu nếu có test không còn khớp (đóng Q-31, 2026-12-05).

**F-18 — Vòng đời bài Draft → Published → Archived** · Must · Admin · [TK] · [R §Tính năng (Admin)], [R §Kiến trúc `problem.Publish()`], [CAT §Problem]
- Phát biểu: Hệ thống phải chỉ cho phép chuyển trạng thái bài qua nút **Xuất bản** (Draft → Published) và **Lưu trữ** (Published → Archived) trên `/Admin/Problems.aspx`; chỉ xuất bản được khi bài có ≥ 1 test mẫu và ≥ 1 test ẩn (BR-17, GĐ-08).
- AC1: Given bài Draft có 2 test mẫu, 3 test ẩn, When Admin bấm **Xuất bản**, Then trạng thái thành Published và bài hiện trên `/Problems/Default.aspx`.
- AC2 (lỗi): Given bài Draft chưa có test ẩn, When bấm **Xuất bản**, Then hiện "Bài cần ít nhất 1 test mẫu và 1 test ẩn để xuất bản", trạng thái không đổi.
- AC3: Given bài Published, When bấm **Lưu trữ**, Then bài biến khỏi danh sách công khai và nút Nộp bài không còn dùng được (GĐ-09).
- AC4 (lỗi, đã chốt 2026-11-29): Given bài Archived, Then trên `/Admin/Problems.aspx` không có nút **Xuất bản** hay **Lưu trữ**; nếu postback giả mạo gọi Publish/Archive, Then hiện "Không thể chuyển trạng thái" (`Problem.InvalidTransition`), trạng thái không đổi. Archived là trạng thái cuối, không mở lại.

#### 3.2.3 Module TestCase

**F-19 — Admin: quản lý test case** · Must · Admin · [TK] · [R §Tính năng (Admin)], [EF §TestCaseConfiguration]
- Phát biểu: Hệ thống phải cho Admin thêm, sửa, xóa test case của một bài trên `/Admin/TestCases.aspx?problemId=`, mỗi test gồm input, expected output, cờ `IsHidden` và thứ tự `Order` duy nhất trong bài.
- Quyền dữ liệu: chỉ Admin; `problemId` không tồn tại → NotFound.
- AC1: When Admin nhập input `[2,7,11,15]\n9`, expected `[0,1]`, Order 1, không đánh dấu ẩn, bấm **Thêm**, Then test xuất hiện trong danh sách với nhãn "Mẫu".
- AC2 (lỗi): When thêm test có Order trùng với test đã có, Then hiện "Thứ tự đã tồn tại", không lưu.
- AC3 (lỗi): Given bài Published chỉ có 1 test ẩn, When xóa test ẩn đó (hoặc sửa nó thành test mẫu), Then hiện thông báo vi phạm BR-17 và không lưu (GĐ-08).
- AC4 (lỗi, đã chốt 2026-11-29): When input hoặc expected output rỗng hoặc chỉ có khoảng trắng, Then hiện lỗi cạnh trường tương ứng, không lưu.
- Định dạng (BR-25, đã chốt 2026-11-29): input mỗi dòng một giá trị JSON theo thứ tự tham số của chữ ký hàm; expected output là một giá trị JSON ở dạng gọn (ví dụ `[0,1]`, không phải `[0, 1]`); `null` bị từ chối; int/long trong phạm vi Int32/Int64; dòng trống ở giữa input là lỗi (chốt 2026-12-01, T09). Mỗi trường input/expected tối đa 1.000.000 ký tự (BR-25(d), chốt 2026-12-01); nội dung được lưu nguyên văn (không trim). Service gọi `TestCaseFormatValidator` khi lưu test case (đóng Q-31, 2026-12-05, gắn ở T30).

**F-20 — Test mẫu hiển thị, test ẩn không bao giờ lộ** · Must · Guest, User · [TK] · [R §Bảo mật], [SBX §Quyết định thiết kế], [TM §Information disclosure]
- Phát biểu: Hệ thống phải hiển thị test mẫu trong đề bài, và không bao giờ đưa input/expected output của test ẩn vào DTO, ViewState, HTML, thông báo lỗi hay trang kết quả của người không phải Admin.
- Quyền dữ liệu: chỉ Admin và System/Judge đọc test ẩn.
- AC1: Given bài có test ẩn với input chứa chuỗi đánh dấu `HIDDEN_MARKER_123`, When User mở `/Problems/Detail.aspx?slug=…` và `/Submissions/Detail.aspx?id=…` của bài nộp sai ở test ẩn, Then mã nguồn HTML (kể cả ViewState đã decode) không chứa `HIDDEN_MARKER_123`.
- AC2: Given bài nộp sai ở test mẫu số 2, When mở trang kết quả, Then hiện "Sai ở test mẫu #2"; Given sai ở test ẩn, Then chỉ hiện số test qua/tổng, không có input/expected.

#### 3.2.4 Module Submission & Judge

**F-21 — Nộp bài** · Must · User · [TK] · [R §Luồng nộp bài], [CT §5 `SubmitAsync`], [CT §2 `Submission.Create`]
- Phát biểu: Hệ thống phải cho User đã đăng nhập bấm **Nộp bài** trên `/Problems/Detail.aspx?slug=`; hệ thống kiểm tra mã nguồn không rỗng, ≤ 65.536 ký tự (GĐ-29), ngôn ngữ ∈ {C#, Python 3, C++}, bài đang Published, rate limit (F-23); sau đó tạo `Submission(Kind = Submit, Status = Pending)` và chuyển tới `/Submissions/Detail.aspx?id=<id mới>`.
- Quyền dữ liệu: `UserId` của submission luôn lấy từ `ICurrentUser`, không từ input.
- AC1: Given `alice` đăng nhập, bài "Two Sum" Published, When chọn Python 3, nhập code hợp lệ và bấm **Nộp bài**, Then trình duyệt chuyển tới `/Submissions/Detail.aspx?id=N` hiển thị "Đang chấm…" và DB có Submission N `Pending`, `Kind = Submit`, `UserId = alice`.
- AC2 (lỗi kích thước): When code dài 65.537 ký tự, Then trang hiện "Mã nguồn tối đa 64KB.", không tạo Submission.
- AC3 (lỗi rỗng / chưa đăng nhập): When code rỗng, Then hiện "Vui lòng nhập mã nguồn"; When Guest bấm nút nộp (hoặc liên kết thay thế GĐ-19), Then chuyển tới `/Account/Login.aspx?ReturnUrl=…`.
- AC4 (giả mạo): When giá trị DropDownList ngôn ngữ bị sửa thành `99`, Then postback bị EventValidation từ chối (trang `/Error.aspx`) hoặc service trả "Ngôn ngữ không được hỗ trợ."; không tạo Submission.

**F-22 — Chạy thử với test mẫu** · Should · User · [TK] · [R §Tính năng], [SBX §Quyết định thiết kế "Chạy thử dùng chung pipeline"]
- Phát biểu: Hệ thống phải cho User bấm **Chạy thử** trên `/Problems/Detail.aspx`, tạo `Submission(Kind = Run)` chỉ chấm trên test mẫu, dùng chung pipeline với nộp bài; kết quả chạy thử không tính vào thống kê, điểm, trạng thái Đã giải/Đã thử, tỉ lệ AC (BR-10). Nơi hiển thị kết quả: GĐ-14.
- AC1: Given bài có 2 test mẫu và 5 test ẩn, When bấm **Chạy thử** với code đúng, Then trang kết quả hiện "Accepted 2/2" và điểm trên `/Leaderboard.aspx` không đổi.
- AC2 (lỗi): When chạy thử code sai cú pháp, Then trang kết quả hiện "Compilation Error" kèm thông báo compile đã cắt gọn.

**F-23 — Giới hạn tần suất nộp bài** · Should · User · [ĐX] · [CT §5 `MaxSubmissionsPerMinute = 5`], [TM §DoS]
- Phát biểu: Hệ thống phải từ chối lần gửi thứ 6 trong vòng 1 phút của cùng một user (tính chung Run và Submit, GĐ-15).
- AC1: Given `alice` đã gửi 5 lần trong 60 giây, When bấm **Nộp bài** lần 6, Then trang hiện "Bạn nộp quá nhanh, vui lòng thử lại sau 1 phút.", không tạo Submission.
- AC2: Given đã qua 60 giây kể từ lần gửi thứ nhất, When nộp lại, Then được chấp nhận.

**F-24 — Chấm bất đồng bộ bởi JudgeWorker** · Must · System/Judge · [TK] · [R §Luồng nộp bài], [SBX §Kiến trúc], [EF §Worker claim job]
- Phát biểu: Hệ thống (JudgeWorker) phải poll bảng `Submissions` mỗi 1 giây, claim submission `Pending` theo thứ tự `Id` bằng `StartJudging()` + RowVersion, thuê một slot, sinh driver từ chữ ký hàm (BR-24, dùng chung parser với F-14; driver đọc input theo BR-25 và in kết quả dạng JSON, `double` in dạng round-trip, để so với ExpectedOutput theo F-26), compile (C#/C++) rồi chạy từng test theo `Order` dưới `brik-runner` trong Job Object, và ghi kết quả bằng `Submission.Complete(...)`. Số job song song = số slot (mặc định 4).
- Luật chạy driver (chốt 2026-12-04, T23): (a) khi chấm, output người dùng tự in ra (Python `print`, C# `Console.Write*`) được chuyển sang stderr và **không tham gia so sánh**; stdout chỉ chứa giá trị trả về của hàm do driver in (giống LeetCode); (b) stderr bị giới hạn 64 KB và không hiển thị cho người dùng (cho tới khi có tính năng riêng); (c) C# được biên dịch với entry point cố định của driver (tùy chọn `-main:` của `csc`), nên `static void Main` trong code người dùng không gây lỗi biên dịch.
- Quyền dữ liệu: worker chỉ cập nhật submission mà chính nó claim thành công.
- AC1: Given Submission N `Pending` code Python đúng, When worker đang chạy, Then trong ≤ NF-10 giây, `/Submissions/Detail.aspx?id=N` hiện "Accepted" và `TotalTests` = tổng số test của bài.
- AC2 (chống chấm trùng): Given 2 worker cùng chạy và 1 submission Pending, Then submission được chấm đúng 1 lần (worker còn lại gặp xung đột RowVersion và bỏ qua).
- AC3 (lỗi): Given gán process vào Job Object thất bại, Then process bị kill, submission nhận verdict Internal Error (F-25).

**F-25 — Phân loại verdict** · Must · System/Judge · [TK] · [R §Tính năng (verdict)], [SBX §Thuật toán phân loại verdict], [CT §2 enum `Verdict`]
- Phát biểu: Hệ thống phải gán đúng một verdict theo thứ tự ưu tiên BR-11, dừng ở test sai đầu tiên, lưu số test qua/tổng, runtime (GĐ-12), `FailedSampleOrder` (chỉ khi test sai là test mẫu), và `CompileOutput` (CE, ≤ 4KB, đã bỏ đường dẫn slot/judge root).
- AC1 (bảng kiểm, test `Category=Judge`): code đúng → Accepted; output sai → Wrong Answer; `while True: pass` → Time Limit Exceeded; cấp phát dần tới giới hạn → Memory Limit Exceeded; chia cho 0 / gọi `subprocess` → Runtime Error; lỗi cú pháp C++/C# → Compilation Error.
- AC2 (lỗi hệ thống): Given exception không lường trước khi chấm, Then verdict Internal Error, trang kết quả hiện thông báo chung (GĐ-24), không lộ stack trace.
- AC3: Given CE, Then thông báo trên trang kết quả ≤ 4KB và không chứa chuỗi `C:\brik-judge`.

**F-26 — Chuẩn hóa output khi so sánh** · Must · System/Judge · [TK] · [SBX §Thuật toán (Normalize)]
- Phát biểu: Hệ thống phải so sánh output sau khi chuẩn hóa: đổi `\r\n`/`\r` thành `\n`, bỏ khoảng trắng cuối mỗi dòng, bỏ dòng trống ở cuối, giữ khoảng trắng đầu dòng (BR-23). Khi `returns` của bài là `double`, output và ExpectedOutput được parse thành số và so với sai số |a − b| ≤ 1e-6 · max(1, |b|); output không parse được thành số → Wrong Answer (BR-25, đã chốt 2026-12-04, đóng Q-32). Hiện thực đề xuất: `OutputComparer` ở Application (T23).
- AC1: Given expected `"1 2\n"`, When chương trình in `"1 2  \r\n\r\n"`, Then test được tính là qua.
- AC2 (lỗi): When chương trình in `" 1 2"` (thêm khoảng trắng đầu dòng), Then Wrong Answer.
- AC3 (`double`): Given `returns` = `double` và expected `0.3`, When chương trình in `0.30000000000000004`, Then test được tính là qua; When chương trình in `0.31`, Then Wrong Answer.
- AC4 (`double`, lỗi): Given `returns` = `double`, When chương trình in `abc` (không parse được thành số), Then Wrong Answer.
- AC5: Given `returns` = `string` và expected `"1.0"`, When chương trình in `"1"`, Then Wrong Answer (kiểu khác `double` vẫn so theo chuỗi).

**F-27 — Trang kết quả tự cập nhật** · Must · User (chủ), Admin · [TK] · [R §Tính năng], [R §Luồng nộp bài], [CT §10a]
- Phát biểu: Hệ thống phải dùng UpdatePanel + Timer (2 giây) trên `/Submissions/Detail.aspx?id=` để hỏi lại trạng thái; hiển thị "Đang chấm…" khi Pending/Running, và tắt Timer khi đã có verdict cuối.
- AC1: Given submission đang Pending, When mở trang, Then thấy "Đang chấm…"; khi worker hoàn tất, trong ≤ 2 giây tiếp theo badge verdict tự hiện mà không tải lại toàn trang.
- AC2: Given đã có verdict, Then không còn yêu cầu Timer nào được gửi (kiểm bằng DevTools Network trong 10 giây).

**F-28 — Xem chi tiết submission, chỉ chủ sở hữu và Admin** · Must · User (chủ), Admin · [TK] · [R §Sơ đồ trang], [R §Bảo mật (IDOR)], [CT §5 `GetDetailAsync`]
- Phát biểu: Hệ thống phải hiển thị trên `/Submissions/Detail.aspx?id=` tên bài, ngôn ngữ, loại (Run/Submit), mã nguồn (đã mã hóa HTML), verdict, số test qua/tổng, runtime, % nhanh hơn (F-30), test mẫu sai đầu tiên và thông báo CE; chỉ cho chủ submission hoặc Admin.
- Quyền dữ liệu: User chỉ đọc submission có `UserId = ICurrentUser.UserId`; Admin đọc mọi submission; không ai sửa được.
- AC1: Given `alice` sở hữu submission 10, When mở `?id=10`, Then thấy đầy đủ thông tin.
- AC2 (IDOR): Given `bob` đăng nhập, When mở `?id=10`, Then hiển thị `/NotFound.aspx`, giống hệt khi mở `?id=999999` không tồn tại.
- AC3 (lỗi tham số): When mở `?id=abc` hoặc thiếu `id`, Then hiển thị `/NotFound.aspx`.
- AC4 (XSS): Given code hoặc output chứa `<script>alert(1)</script>`, Then trang hiển thị nguyên văn dạng text, không có script chạy.

**F-29 — Lịch sử nộp bài của mình** · Must · User · [TK] · [R §Tính năng], [R §Sơ đồ trang]
- Phát biểu: Hệ thống phải hiển thị trên `/Submissions/Default.aspx` và tab **Lịch sử nộp bài** của `/Account/Profile.aspx` (`#submissions`) danh sách submission `Kind = Submit` **của chính người đăng nhập**, mới nhất trước, có phân trang, mỗi dòng gồm bài, ngôn ngữ, verdict/trạng thái, runtime, thời điểm và liên kết tới trang chi tiết. Lần Chạy thử (`Kind = Run`) **không** xuất hiện trong danh sách; danh sách không có cột và bộ lọc "Loại" (GĐ-14, đã chốt 2026-12-08). Admin vẫn thấy cả Run và Submit trên `/Admin/Submissions.aspx` (F-43).
- Quyền dữ liệu: lọc theo `ICurrentUser.UserId` và `Kind = Submit`; mọi tham số `userId` trên query string bị bỏ qua.
- Hiện trạng code (2026-12-08): **chưa theo quyết định**: User Control `Controls/SubmissionHistoryTable.ascx` (dùng ở cả hai trang) còn cột "Loại" và hiển thị cả Run.
- AC1: Given `alice` có 3 submission `Kind = Submit`, `bob` có 2, When `alice` mở trang, Then thấy đúng 3 dòng của mình.
- AC2 (IDOR): When `alice` mở `/Submissions/Default.aspx?userId=<id của bob>`, Then vẫn chỉ thấy 3 dòng của `alice`.
- AC3: Given user chưa nộp bài nào, Then hiện "Bạn chưa nộp bài nào."
- AC4 (chỉ Submit): Given `alice` có 2 lần Nộp bài và 3 lần Chạy thử, When mở `/Submissions/Default.aspx` hoặc tab `#submissions` của `/Account/Profile.aspx`, Then thấy đúng 2 dòng, không có cột/bộ lọc "Loại".
- AC5 (Run vẫn xem được): Given `alice` vừa bấm **Chạy thử** và được chuyển tới `/Submissions/Detail.aspx?id=<run>`, When mở lại liên kết đó, Then trang chi tiết vẫn hiển thị kết quả chạy thử (theo quyền F-28), dù lần chạy này không có trong lịch sử.
- AC6 (Admin): Given như AC4, When Admin mở `/Admin/Submissions.aspx`, Then thấy cả 5 submission của `alice` (Run và Submit).
- AC7 (chỉ có Run): Given user chỉ từng Chạy thử, chưa Nộp bài, Then lịch sử hiện "Bạn chưa nộp bài nào."

**F-30 — Runtime và % nhanh hơn** · Should · User (chủ), Admin · [TK] · [R §Tính năng]
- Phát biểu: Hệ thống phải hiển thị trên trang kết quả của một Submit Accepted: runtime (ms) và tỉ lệ % các bài nộp khác cùng ngôn ngữ mà bài này nhanh hơn (cách tính: GĐ-11, đã chốt 2026-12-07, T39).
- Cách tính (đã chốt):
  - Điều kiện hiển thị: submission đang xem là `Kind = Submit`, `Status = Completed`, `Verdict = Accepted` và có `RuntimeMs`; ngược lại không hiển thị gì về % nhanh hơn.
  - Tập so sánh: mọi Submission `Kind = Submit`, `Verdict = Accepted`, cùng `ProblemId`, cùng `Language`, có `RuntimeMs`, **trừ đúng submission đang xem** (vẫn tính các Submit AC khác của chính người đó).
  - % nhanh hơn = (số bài trong tập có `RuntimeMs` **lớn hơn hẳn** `RuntimeMs` của bài này) / (tổng số bài trong tập) × 100, làm tròn 1 chữ số thập phân. Runtime bằng nhau không tính là nhanh hơn.
  - Tập rỗng: không hiện %, hiện dòng "Bài AC đầu tiên bằng <ngôn ngữ>".
  - Không thêm index/migration: dữ liệu demo nhỏ, index `(ProblemId, Verdict)` hiện có là đủ.
- AC1: Given bài có 4 Submit AC Python khác với runtime 120, 130, 150, 80 ms, When `alice` mở `/Submissions/Detail.aspx?id=` của Submit AC Python 110 ms của mình, Then trang hiện "Nhanh hơn 75,0%" (3/4 bài lớn hơn 110 ms).
- AC2: Given submission không phải Submit, chưa Completed, không Accepted hoặc không có `RuntimeMs`, When chủ submission hoặc Admin mở `/Submissions/Detail.aspx?id=`, Then không hiển thị % nhanh hơn (cũng không hiện dòng "Bài AC đầu tiên").
- AC3 (runtime bằng nhau): Given bài có 4 Submit AC Python khác với runtime 100, 110, 150, 80 ms, When `alice` mở trang kết quả Submit AC Python 110 ms, Then trang hiện "Nhanh hơn 25,0%" (chỉ 150 ms lớn hơn 110 ms; bài 110 ms bằng nhau không tính → 1/4).
- AC4 (tập rỗng): Given bài chưa có Submit AC Python nào khác ngoài bài đang xem (có thể đã có AC bằng ngôn ngữ khác), When `alice` mở trang kết quả Submit AC Python của mình, Then không hiện %, trang hiện "Bài AC đầu tiên bằng Python".

**F-31 — Khôi phục job kẹt khi khởi động worker** · Must · System/Judge · [TK] · [SBX §Kiến trúc "khởi động: mọi Submission Running → Requeue()"], [CT §2 `Requeue`]
- Phát biểu: Hệ thống (JudgeWorker) phải, khi khởi động, chuyển mọi submission `Running` về `Pending` rồi chấm lại, và in số job được requeue ra console.
- AC1: Given worker bị tắt khi submission N đang `Running`, When khởi động lại worker, Then console in "Requeued 1 stuck submission(s)." và `/Submissions/Detail.aspx?id=N` cuối cùng hiện verdict.
- AC2: Given không có job kẹt, Then worker không in dòng requeue và không đổi dữ liệu.

**F-32 — Cảnh báo DEMO MODE** · Must · System/Judge · [TK] · [R §Cài đặt bước 4], [SBX §Hạn chế "BẮT BUỘC"], [JI §DI]
- Phát biểu: Hệ thống (JudgeWorker) phải in cảnh báo "DEMO MODE: submissions run as <current user>" khi khởi động nếu chưa cấu hình `Judge:RunnerUser`/`Judge:RunnerPassword`.
- AC1: Given file `AppSettings.secrets.config` của worker không có `Judge:RunnerUser`, When khởi động worker, Then dòng cảnh báo DEMO MODE xuất hiện trước khi chấm job đầu tiên.
- AC2: Given đã cấu hình đúng, Then không có cảnh báo; process con chạy dưới `brik-runner` (kiểm bằng code `whoami` tương đương qua smoke test).

#### 3.2.5 Module Statistics & Leaderboard

**F-33 — Thống kê cá nhân** · Should · User · [TK] · [R §Tính năng]
- Phát biểu: Hệ thống phải hiển thị cho người đăng nhập thống kê cá nhân của chính mình (vị trí hiển thị và chỉ số: GĐ-05, Q-03), chỉ tính `Kind = Submit`. Thống kê được tính trực tiếp từ bảng `Submissions` khi truy vấn, không có bảng thống kê riêng (đã chốt 2026-11-29).
- Quyền dữ liệu: chỉ dữ liệu của `ICurrentUser.UserId`.
- AC1: Given `alice` đã AC 2 bài Easy, 1 bài Medium bằng Submit và AC 1 bài Hard bằng Run, When mở `/Account/Profile.aspx`, Then thấy Easy 2, Medium 1, Hard 0, điểm 4.

**F-34 — Bảng xếp hạng** · Should · Guest, User, Admin · [TK] · [R §Tính năng], [R §Sơ đồ trang]
- Phát biểu: Hệ thống phải hiển thị trên `/Leaderboard.aspx` thứ hạng người dùng theo tổng điểm: Easy 1 · Medium 2 · Hard 3, mỗi bài tính một lần (GĐ-13); hòa điểm xếp theo thời điểm đạt điểm sớm hơn (GĐ-13, Q-06); có phân trang.
- Quyền dữ liệu: công khai tên đăng nhập và điểm; không hiển thị email.
- AC1: Given `alice` 5 điểm, `bob` 7 điểm, When Guest mở `/Leaderboard.aspx`, Then `bob` hạng 1, `alice` hạng 2.
- AC2: Given `alice` AC cùng một bài Easy 3 lần, Then điểm của bài đó chỉ cộng 1.

**F-35 — Cập nhật thống kê qua domain event** · Should · System · [TK] · [R §Luồng nộp bài `SubmissionJudgedEvent`], [CT §2 `Complete`]
- Phát biểu: Hệ thống phải phát `SubmissionJudgedEvent` khi một Submission `Kind = Submit` hoàn tất; Submission `Kind = Run` không phát event. (Phần phát event đã có trong `Submission.Complete`.) Vì thống kê/điểm tính trực tiếp từ `Submissions` (không có bảng riêng, đã chốt 2026-11-29), handler của event không cập nhật bảng thống kê; việc handler làm gì xem Q-30.
- AC1 (unit test): When `Complete(...)` trên submission Kind = Submit, Then `DomainEvents` chứa đúng 1 `SubmissionJudgedEvent`; với Kind = Run, Then `DomainEvents` rỗng.

#### 3.2.6 Module Comment

**F-36 — Xem bình luận** · Could · Guest, User, Admin · [TK] · [R §Tính năng ("Ai cũng xem được")]
- Phát biểu: Hệ thống phải hiển thị dưới `/Problems/Detail.aspx` danh sách bình luận của bài kèm trả lời, tên người viết, thời điểm; nội dung mã hóa HTML. (Không có số like: F-40 Won't.)
- AC1: Given bài có 2 bình luận và 1 trả lời, When Guest mở trang, Then thấy cả 3, trả lời nằm thụt dưới bình luận cha.

**F-37 — Viết bình luận (chỉ sau khi đã giải)** · Could · User · [TK] · [R §Tính năng ("chỉ người đã giải bài mới viết được")]
- Phát biểu: Hệ thống phải chỉ cho User đã có Submit Accepted của bài viết bình luận (BR-14); nội dung không rỗng, ≤ 2000 ký tự sau khi trim, văn bản thuần (GĐ-17, đã chốt 2026-11-29).
- Quyền dữ liệu: `AuthorId` lấy từ `ICurrentUser`.
- AC1: Given `alice` đã AC bài, When nhập bình luận và bấm **Gửi**, Then bình luận xuất hiện đầu danh sách.
- AC2: Given `bob` chưa AC, Then ô bình luận bị ẩn, thay bằng "Giải bài này để tham gia bình luận"; nếu postback giả mạo, service trả Forbidden.

**F-38 — Trả lời một cấp** · Could · User · [TK] · [R §Tính năng ("trả lời 1 cấp")]
- Phát biểu: Hệ thống phải cho phép trả lời bình luận gốc; không cho trả lời một trả lời (BR-15). Điều kiện viết như F-37.
- AC1: When trả lời bình luận gốc, Then trả lời hiện dưới bình luận đó; trả lời không có nút **Trả lời**.

**F-39 — Sửa/xóa bình luận của mình** · Could · User · [TK] · [R §Tính năng], [TM §Tampering], [C §Quy ước code (CommandArgument)]
- Phát biểu: Hệ thống phải chỉ cho tác giả sửa/xóa bình luận của mình; service kiểm tra chủ sở hữu theo `CommandArgument`.
- Quyền dữ liệu: chỉ bình luận có `AuthorId = ICurrentUser.UserId` (Admin xóa theo F-44).
- AC1: When `alice` sửa bình luận của mình và bấm **Lưu**, Then nội dung mới hiện ra.
- AC2 (IDOR): When `bob` sửa `CommandArgument` nút **Xóa** thành Id bình luận của `alice`, Then bình luận không bị xóa và trang hiển thị `/NotFound.aspx`.

**F-40 — Like bình luận** · **Won't** (đã chốt 2026-11-29, trước đây Could) · User · [TK] · [R §Tính năng ("like")]
- Người dùng đã chốt không làm trong phiên bản này; Domain không có entity `CommentLike`. Xem mục 3.2.8. Đóng GĐ-16, Q-09.

#### 3.2.7 Module Admin

**F-41 — Quản lý tag** · Should · Admin · [TK] · [R §Tính năng (Admin)], [R §Sơ đồ trang]
- Phát biểu: Hệ thống phải cho Admin thêm, đổi tên, xóa tag trên `/Admin/Tags.aspx`; tên tag duy nhất.
- AC1: When thêm tag "Graph", Then tag xuất hiện trong bộ lọc của `/Problems/Default.aspx`.
- AC2: When thêm tag trùng tên, Then hiện "Tag đã tồn tại". (Xóa tag đang được dùng: Q-28.)

**F-42 — Quản lý người dùng: khóa/mở khóa, đổi vai trò** · Should · Admin · [TK] · [R §Tính năng (Admin)]
- Phát biểu: Hệ thống phải cho Admin khóa/mở khóa tài khoản và đổi vai trò User ↔ Admin trên `/Admin/Users.aspx`; Admin không tự khóa hoặc tự hạ quyền mình (GĐ-18).
- AC1: When Admin bấm **Khóa** tài khoản `bob`, Then trạng thái `bob` là "Đã khóa" và F-09 có hiệu lực.
- AC2 (lỗi): When Admin bấm **Đổi vai trò** trên chính mình, Then hiện "Không thể tự thay đổi vai trò của chính mình".

**F-43 — Xem mọi submission** · Should · Admin · [TK] · [R §Tính năng (Admin)], [R §Sơ đồ trang]
- Phát biểu: Hệ thống phải hiển thị trên `/Admin/Submissions.aspx` mọi submission của mọi user, có phân trang, liên kết tới `/Submissions/Detail.aspx?id=` (Admin được xem theo F-28). Bộ lọc: Q-19.
- AC1: Given 3 user mỗi người 2 submission, When Admin mở trang, Then thấy 6 dòng.
- Ghi chú (2026-12-08): danh sách Admin gồm cả `Kind = Run` và `Kind = Submit` (khác lịch sử của User ở F-29, GĐ-14).

**F-44 — Admin xóa bình luận** · Could · Admin · [TK] · [R §Tính năng (Admin)]
- Phát biểu: Hệ thống phải cho Admin xóa bất kỳ bình luận nào trên `/Problems/Detail.aspx`; service kiểm tra role Admin. (Xử lý trả lời con: Q-10.)
- AC1: When Admin bấm **Xóa** trên bình luận của `alice`, Then bình luận không còn hiển thị.

**F-45 — Nhật ký thao tác Admin (audit log)** · **Won't** (đã chốt 2026-11-29, trước đây Could) · Admin, System · [ĐX] · [TM §Repudiation]
- Người dùng đã chốt không làm trong phiên bản này; Domain không có entity `AuditLog`, CSDL không có bảng audit. Rủi ro Repudiation được ghi vào phần hạn chế của báo cáo. Đóng Q-21.

**F-46 — Dữ liệu khởi tạo (seed) cho môi trường Debug** · Must · System (người vận hành chạy) · [TK] · [R §Cài đặt bước 3], [EF §DbSeeder]
- Phát biểu: Hệ thống phải, khi chạy `Update-Database` ở môi trường Debug, tạo sẵn tag, vài bài mẫu (kèm test mẫu và test ẩn) và tài khoản `admin` với mật khẩu lấy từ `Seed:AdminPassword`; seeder idempotent.
- AC1: Given DB rỗng và có `Seed:AdminPassword`, When chạy `Update-Database`, Then `/Problems/Default.aspx` hiện bài "Two Sum" và đăng nhập `admin` được.
- AC2 (lỗi): Given không có `Seed:AdminPassword`, Then không tạo admin, log có cảnh báo "Seed:AdminPassword not set"; chạy `Update-Database` lần 2 không sinh dữ liệu trùng.

#### 3.2.8 Yêu cầu Won't (không làm trong phiên bản này)

| Mã | Yêu cầu | Ưu tiên | Nguồn |
|---|---|---|---|
| F-47 | Contest có thời gian, rating Elo | Won't | [S-RS Bước 4], [CAT §Out of scope] |
| F-48 | Chat/thông báo realtime (SignalR) | Won't | [S-RS Bước 4], [CAT §Out of scope] |
| F-49 | Đăng nhập mạng xã hội | Won't | [CAT §Out of scope] |
| F-50 | Editorial / lời giải mẫu xem sau khi AC | Won't (chờ Q-20) | [CAT §Cộng đồng]; README không đề cập |
| F-51 | Premium / thanh toán | Won't | [CAT §Out of scope] |
| F-52 | Phát hiện đạo code | Won't | [CAT §Out of scope] |
| F-40 | Like bình luận | Won't (đã chốt 2026-11-29) | [R §Tính năng]; quyết định người dùng |
| F-45 | Nhật ký thao tác Admin (audit log) | Won't (đã chốt 2026-11-29) | [TM §Repudiation]; quyết định người dùng |

#### 3.2.9 Tổng hợp ưu tiên

| Mức | Số lượng | Mã |
|---|---|---|
| Must | 22 | F-01, F-02, F-04, F-05, F-10, F-13, F-14, F-16, F-17, F-18, F-19, F-20, F-21, F-24, F-25, F-26, F-27, F-28, F-29, F-31, F-32, F-46 |
| Should | 15 | F-03, F-06, F-07, F-08, F-09, F-11, F-22, F-23, F-30, F-33, F-34, F-35, F-41, F-42, F-43 |
| Could | 7 | F-12, F-15, F-36, F-37, F-38, F-39, F-44 |
| Won't | 8 | F-40, F-45, F-47 – F-52 |
| **Tổng** | **52** | |

Cách xếp MoSCoW theo [S-RS Bước 4]: Must = luồng chính "xem bài → nộp → nhận verdict" + đăng nhập/phân quyền + khu Admin soạn bài; Should = thống kê, leaderboard, quản trị phụ; Could = bình luận; Won't = contest, realtime. Chưa có rubric giảng viên để đối chiếu (Q-01).

### 3.3 Yêu cầu khả dụng (usability)

| Mã | Yêu cầu (đo được) | Nguồn | Kiểm chứng |
|---|---|---|---|
| NF-01 | Mọi trang dùng Bootstrap 5 qua `Site.Master`, hiển thị không có thanh cuộn ngang ở độ rộng 375px và 1366px, trên Chrome, Edge, Firefox bản mới nhất (GĐ-22) | [R §Công nghệ]; ngưỡng: GĐ-22 | Demonstration: DevTools responsive, 3 trình duyệt, checklist mỗi trang |
| NF-02 | 100% thông báo hiển thị cho người dùng (validation, lỗi service, trạng thái chấm) bằng tiếng Việt | [CT §3 `Error.Message` "tiếng Việt"], [C §Vai trò] | Inspection: rà `Error.*`, markup; checklist |
| NF-03 | 100% form nhập liệu dùng Validation Controls phía client và validate lại ở Application; lỗi hiện cạnh trường hoặc trong `ValidationSummary`, không mất dữ liệu đã nhập (trừ ô mật khẩu) | [C §Quy ước code "Validation hai lớp"] | Inspection + Test: unit test service với input sai; checklist tắt JavaScript |
| NF-04 | Trong lúc chấm, trang kết quả luôn hiển thị "Đang chấm…" và tự cập nhật; người dùng không phải bấm F5 lần nào để thấy verdict | [R §Tính năng], [CT §10a] | Demonstration |
| NF-05 | Từ `/Problems/Detail.aspx`, nộp bài cần ≤ 2 thao tác (chọn ngôn ngữ, bấm **Nộp bài**) khi dùng hàm mẫu có sẵn (GĐ-30) | [R §Tính năng]; ngưỡng: GĐ-30 | Demonstration |

### 3.4 Yêu cầu hiệu năng

| Mã | Yêu cầu (đo được) | Nguồn | Kiểm chứng |
|---|---|---|---|
| NF-06 | JudgeWorker poll hàng đợi với chu kỳ 1000 ms (`Judge:PollIntervalMs`); độ trễ từ lúc tạo Pending tới lúc chuyển Running ≤ 1 s khi còn slot trống | [R §Luồng nộp bài], [SBX §Cài đặt bước 3] | Analysis + Test: log timestamp `CreatedAt` vs thời điểm claim, 20 lần |
| NF-07 | Timer trang kết quả hỏi lại mỗi 2000 ms (không nhỏ hơn 2 s) | [CT §10a], [TM §DoS "Timer ≥ 2s"] | Inspection markup + DevTools |
| NF-08 | Trang `/Problems/Default.aspx` có server time p95 ≤ 500 ms với 1.000 bài Published và 10.000 submission | [TPL NF-01]; ngưỡng: GĐ-20 | Test: seed dữ liệu, đo Stopwatch log/`Trace.axd` (local), 100 request |
| NF-09 | ViewState của `/Problems/Default.aspx` ≤ 10 KB (ListView `EnableViewState="false"`) | [TPL NF-02], [CT §10b]; ngưỡng: GĐ-20 | Inspection: xem nguồn trang, đo `__VIEWSTATE` |
| NF-10 | Với bài ≤ 20 test, time limit 2000 ms, slot trống: thời gian từ lúc claim tới khi có verdict ≤ 10 s cho Python; ≤ 10 s + thời gian compile cho C#/C++ | [CAT §NFR]; ngưỡng: GĐ-20 | Test `Category=Judge`, đo 10 lần mỗi ngôn ngữ |
| NF-11 | Số job chấm song song = số slot = 4 (`Judge:Slots`), khớp `-Slots` của setup | [SBX §Cài đặt bước 3], [R §Cấu trúc thư mục `slots\0..3`] | Inspection cấu hình + Test `SlotPool` |
| NF-12 | Compile chạy trong Job Object với giới hạn 20 s (`Judge:CompileTimeoutMs`), 1 GB RAM, ≤ 8 process | [SBX §Kiến trúc], [SBX §Quyết định thiết kế] | Test `Category=Judge`; Inspection `LocalSandboxSession` |
| NF-13 | Danh sách phân trang 20 dòng/trang; service giới hạn tối đa 100 dòng/lần truy vấn kể cả khi tham số yêu cầu nhiều hơn | [CT §10b], [EF §ProblemReadStore] | Test unit `ProblemQueries` với `maximumRows = 1000` → trả ≤ 100 |

### 3.5 Yêu cầu CSDL logic (domain model)

#### 3.5.1 Sơ đồ lớp domain (theo code `BRIK.Domain`, cập nhật 2026-11-29)

Sơ đồ dưới đây vẽ theo code thật trong `BRIK.Domain/` (Entities, Common, Enums, Events, ValueObjects). Ký hiệu `~` = `internal`; `$` = static. `ICodeRunner` thuộc Application, **chưa code**, giữ lại ở dạng `<<dự kiến>>` để thấy vị trí của nó.

```mermaid
classDiagram
  direction LR
  class BaseEntity {
    <<abstract>>
    +int Id
    +DateTime CreatedAt
    +bool IsTransient
    +IReadOnlyCollection~IDomainEvent~ DomainEvents
    #Raise(IDomainEvent e)
    +ClearDomainEvents()
  }
  class IDomainEvent {
    <<interface>>
    +DateTime OccurredAt
  }
  class DomainException {
    +string Code
  }
  class User {
    +string UserName
    +string Email
    +string PasswordHash
    +Role Role
    +bool IsLocked
    +DateTime LockedUntil
    +int FailedLoginCount
    +DateTime FailedLoginWindowStart
    +bool IsAdmin
    +Register(userName, email, passwordHash, now)$ User
    +ChangePassword(newPasswordHash)
    +RegisterFailedLogin(now)
    +RegisterSuccessfulLogin()
    +IsTemporarilyLocked(now) bool
    +CanSignIn(now) bool
    +Lock()
    +Unlock()
    +ChangeRole(newRole)
  }
  class Problem {
    +string Title
    +Slug Slug
    ~string SlugValue
    +string Description
    +Difficulty Difficulty
    +string FunctionSignature
    +int TimeLimitMs
    +int MemoryLimitMb
    +ProblemStatus Status
    ~ICollection~TestCase~ TestCaseSet
    ~ICollection~Tag~ TagSet
    +IReadOnlyCollection~TestCase~ TestCases
    +IReadOnlyCollection~TestCase~ SampleTests
    +IReadOnlyCollection~Tag~ Tags
    +bool IsPublished
    +int SampleTestCount
    +int HiddenTestCount
    +bool HasRequiredTests
    +Create(title, slug, description, difficulty, functionSignature, timeLimitMs, memoryLimitMb, now)$ Problem
    +Update(title, slug, description, difficulty, functionSignature, timeLimitMs, memoryLimitMb)
    +Publish()
    +Archive()
    +FindTestCase(testCaseId) TestCase
    +AddTestCase(input, expectedOutput, isHidden, order, now) TestCase
    +UpdateTestCase(testCaseId, input, expectedOutput, isHidden, order)
    +RemoveTestCase(testCaseId) TestCase
    +HasTag(tagId) bool
    +AddTag(tag)
    +RemoveTag(tagId) bool
    +SetTags(tags)
  }
  class TestCase {
    +int ProblemId
    +string Input
    +string ExpectedOutput
    +bool IsHidden
    +bool IsSample
    +int Order
    ~Create(problemId, input, expectedOutput, isHidden, order, now)$ TestCase
    ~Update(input, expectedOutput, isHidden, order)
  }
  class Slug {
    <<value object, sealed>>
    +string Value
    +Create(raw)$ Slug
    +TryCreate(raw, out slug)$ bool
  }
  class Tag {
    +string Name
    +Create(name, now)$ Tag
    +Rename(name)
  }
  class Submission {
    +int UserId
    +int ProblemId
    +Language Language
    +SubmissionKind Kind
    +string SourceCode
    +SubmissionStatus Status
    +Verdict Verdict
    +int PassedTests
    +int TotalTests
    +int RuntimeMs
    +int FailedSampleOrder
    +string CompileOutput
    +DateTime JudgedAt
    +byte[] RowVersion
    +bool IsCompleted
    +bool IsAccepted
    +bool CountsTowardStatistics
    +Create(userId, problemId, language, kind, sourceCode, now)$ Submission
    +StartJudging()
    +Requeue()
    +Complete(verdict, passedTests, totalTests, runtimeMs, failedSampleOrder, compileOutput, now)
    +IsOwnedBy(userId) bool
  }
  class Comment {
    +int ProblemId
    +int AuthorId
    +int ParentId
    +string Body
    +bool IsDeleted
    +DateTime EditedAt
    +bool IsReply
    +Create(problemId, authorId, body, now)$ Comment
    +Reply(authorId, body, now) Comment
    +Edit(editorId, body, now)
    +Delete(actorId, actorIsAdmin)
    +IsAuthoredBy(userId) bool
    +CanBeDeletedBy(userId, isAdmin) bool
  }
  class SubmissionJudgedEvent {
    <<domain event, sealed>>
    +int SubmissionId
    +int UserId
    +int ProblemId
    +Verdict Verdict
    +DateTime OccurredAt
  }
  class ICodeRunner {
    <<interface, dự kiến - Application>>
    +StartAsync()
  }
  BaseEntity <|-- User
  BaseEntity <|-- Problem
  BaseEntity <|-- TestCase
  BaseEntity <|-- Tag
  BaseEntity <|-- Submission
  BaseEntity <|-- Comment
  IDomainEvent <|.. SubmissionJudgedEvent
  BaseEntity o-- "0..*" IDomainEvent
  Problem "1" *-- "0..*" TestCase : sở hữu
  Problem *-- Slug
  Problem "0..*" o-- "0..*" Tag : ProblemTags (tham chiếu, ngoại lệ có chủ đích)
  User "1" <.. "0..*" Submission : UserId
  Problem "1" <.. "0..*" Submission : ProblemId
  Problem "1" <.. "0..*" Comment : ProblemId
  User "1" <.. "0..*" Comment : AuthorId
  Comment "1" <.. "0..*" Comment : ParentId (trả lời 1 cấp)
  Submission ..> SubmissionJudgedEvent : raise khi Kind = Submit
```

**Không làm (đã chốt 2026-11-29):** `CommentLike` (F-40) và `AuditLog` (F-45) đã bị bỏ khỏi sơ đồ; Domain và CSDL không có các entity/bảng này. Thống kê cá nhân, điểm và leaderboard **tính trực tiếp từ bảng `Submissions`**, không có bảng/read model thống kê riêng (đóng phần "lưu trữ" của Q-03).

Các kiểu liệt kê (enumeration) dùng trong domain:

| Enum | Giá trị |
|---|---|
| `Difficulty` | `Easy = 1`, `Medium = 2`, `Hard = 3` |
| `Language` | `CSharp = 1`, `Python = 2`, `Cpp = 3` |
| `SubmissionKind` | `Run = 1`, `Submit = 2` |
| `SubmissionStatus` | `Pending = 0`, `Running = 1`, `Completed = 2` |
| `Verdict` | `Accepted = 1`, `WrongAnswer = 2`, `TimeLimitExceeded = 3`, `MemoryLimitExceeded = 4`, `RuntimeError = 5`, `CompilationError = 6`, `InternalError = 7` |
| `Role` | `User = 1`, `Admin = 2` |
| `ProblemStatus` | `Draft = 0`, `Published = 1`, `Archived = 2` (đã chốt 2026-11-29) |

Trạng thái khởi đầu có giá trị 0 (`ProblemStatus.Draft`, `SubmissionStatus.Pending`). Các enum còn lại bắt đầu từ 1, nên giá trị mặc định 0 bị `Guard.DefinedEnum` từ chối.

Ghi chú:
- Các thuộc tính `Verdict`, `RuntimeMs`, `FailedSampleOrder`, `JudgedAt`, `LockedUntil`, `FailedLoginWindowStart`, `ParentId`, `EditedAt` là nullable (Mermaid không ký hiệu được `?`).
- `Submission`, `Problem`, `User`, `Comment`, `Tag` là aggregate root riêng. Quan hệ giữa các aggregate **chỉ bằng Id** (`<..`), **với một ngoại lệ có chủ đích: `Problem` giữ tham chiếu tới `Tag`** qua bảng nối `ProblemTags` (many-to-many). Lý do: `Tag` là dữ liệu tham chiếu (lookup) chỉ có `Name`; `Problem` chỉ *gắn/gỡ* tag, không bao giờ tạo hay sửa tag. `Problem.AddTag`/`SetTags` chỉ nhận Tag **đã lưu** (`Id ≠ 0`); tag transient bị từ chối với mã lỗi `Problem.TagNotPersisted`. Đổi tên tag chỉ qua dịch vụ quản lý tag (F-41) [`Problem.cs`, `docs/reviews/domain-layer-review.md` L1, M3].
- `Problem.TestCases` trả **mọi** test (mẫu + ẩn), chỉ dành cho Admin và JudgeWorker; trang công khai dùng `Problem.SampleTests` (BR-19) [`Problem.cs`, review M1].
- `TestCase.Create/Update` là `internal`: ngoài assembly Domain chỉ thêm/sửa/xóa test được qua method của `Problem`. `Problem.RemoveTestCase` trả về `TestCase` đã gỡ để repository xóa dòng tương ứng (EF6 không tự xóa orphan của quan hệ required) [review L2].
- Invariant của `Problem` (BR-17, BR-18) chỉ đúng khi aggregate được nạp **đầy đủ** `TestCases` và `Tags` cho use case ghi (ràng buộc cho Infrastructure, review M2).
- `PasswordHash` có getter `public` (Application cần đọc để gọi `IPasswordHasher.Verify`); không DTO nào được map trường này.
- `ICodeRunner` thuộc Application, hiện thực ở Infrastructure (`LocalProcessCodeRunner`) [C §Kiến trúc] — chưa code.
- Thống kê/điểm **không** có bảng đọc riêng; tính trực tiếp từ `Submissions` (đã chốt 2026-11-29, đóng phần lưu trữ của Q-03).
- Luật cần dữ liệu ngoài aggregate nằm ở Application, không ở entity: BR-01/BR-02 (unique, kèm unique index), BR-06 (bài Published), BR-07 (rate limit), BR-14 (đã AC mới bình luận), GĐ-18 (Admin không tự khóa/hạ quyền) [XML doc trong `BRIK.Domain/Entities`].

#### 3.5.2 Bảng thực thể

Cột "Hiện trạng": **Code** = đã có trong `BRIK.Domain`; ràng buộc unique/index là cấu hình EF ở Infrastructure, **chưa code**.

| Entity / Aggregate | Thuộc tính chính (độ dài) | Invariant (kiểm trong Domain) | Hiện trạng | Nguồn |
|---|---|---|---|---|
| `User` (root) | UserName (≤ 50, trim, unique), Email (≤ 256, trim + chữ thường, unique), PasswordHash (≤ 512, `v1.<iter>.<salt>.<key>`), Role, IsLocked, LockedUntil, FailedLoginCount, FailedLoginWindowStart | `Register` luôn gán `Role = User` (không có tham số role, BR-21); Role chỉ đổi qua `ChangeRole`; PasswordHash không bao giờ là plaintext; lần sai thứ 5 trong cửa sổ 15 phút → `LockedUntil = now + 15'`, đặt lại bộ đếm; lần sai khi đang bị khóa tạm bị bỏ qua (không kéo dài khóa); `Unlock` xóa cả khóa Admin lẫn khóa tạm | Code | [EF §Chuỗi, §Index], [SEC §3, §5], `User.cs` |
| `Problem` (root) | Title (≤ 200, trim), Slug (value object, ≤ 100, unique), Description (Markdown, max, không rỗng), Difficulty, FunctionSignature (JSON ≤ 2000 theo BR-24; Domain chỉ kiểm không rỗng + độ dài, cấu trúc JSON, kiểu, 1–10 tham số và luật tên do `FunctionSignatureParser` ở Application kiểm), TimeLimitMs (1–10.000, mặc định 2000), MemoryLimitMb (1–1.024, mặc định 256), Status, Tags (qua `ProblemTags`) | Tạo mới luôn Draft; chuyển trạng thái theo BR-17 (Archived là trạng thái cuối); Publish cần ≥ 1 test mẫu và ≥ 1 test ẩn; khi Published, thêm/sửa/xóa test không được làm mất điều kiện này (GĐ-08); `Update` cho phép ở mọi trạng thái; chỉ gắn Tag đã lưu | Code | [EF §Configurations], [CAT §Problem], `Problem.cs`; giới hạn: đã chốt 2026-11-29 |
| `TestCase` (thuộc Problem) | ProblemId, Input (max, định dạng BR-25), ExpectedOutput (max, định dạng BR-25), IsHidden, Order (≥ 1) | Input và ExpectedOutput không rỗng/không chỉ khoảng trắng, lưu nguyên văn; Domain không giới hạn độ dài, Application giới hạn mỗi trường ≤ 1.000.000 ký tự và kiểm định dạng JSON theo chữ ký (BR-25, `TestCaseFormatValidator`, chốt 2026-12-01); (ProblemId, Order) unique (BR-18); chỉ thay đổi qua method của `Problem` | Code (unique index: chưa) | [EF §TestCaseConfiguration], `TestCase.cs`; đã chốt 2026-11-29 |
| `Tag` (root) | Name (≤ 50, trim, unique) | Name không rỗng | Code (unique index: chưa) | [EF §DbSeeder], `Tag.cs`; độ dài: đã chốt 2026-11-29 |
| `Submission` (root) | UserId, ProblemId, Language, Kind, SourceCode (≤ 65.536 ký tự), Status, Verdict, PassedTests, TotalTests, RuntimeMs, FailedSampleOrder, CompileOutput (cắt còn ≤ 4000, không cắt đôi cặp surrogate), JudgedAt, RowVersion | BR-04, BR-05, BR-08, BR-09 (mở rộng), BR-10, BR-12; `IsOwnedBy(0)` luôn false; index (UserId, CreatedAt), (ProblemId, Verdict), (Status, Id) | Code (index, RowVersion mapping: chưa) | [CT §2], [EF §SubmissionConfiguration], `Submission.cs` |
| `Comment` (root) | ProblemId, AuthorId, ParentId, Body (≤ 2000, trim, văn bản thuần), IsDeleted, EditedAt | BR-15 (`Reply` chỉ trên bình luận gốc đã lưu, chưa xóa; reply kế thừa ProblemId); BR-16 (`Edit` chỉ tác giả, ghi `EditedAt`; `Delete` là xóa mềm bởi tác giả hoặc Admin, gọi lại là no-op; không sửa/trả lời bình luận đã xóa); BR-14 kiểm ở Application | Code | [R §Tính năng], `Comment.cs`; độ dài: đã chốt 2026-11-29 |
| ~~`CommentLike`~~ | — | — | **Không làm** (F-40 Won't, đã chốt 2026-11-29) | Quyết định người dùng |
| ~~`AuditLog`~~ | — | — | **Không làm** (F-45 Won't, đã chốt 2026-11-29) | Quyết định người dùng |

**Bảng CSDL (đã chốt 2026-11-29): 7 bảng** — `Users`, `Problems`, `TestCases`, `Tags`, `ProblemTags`, `Submissions`, `Comments`. Không có bảng thống kê, like hay audit log. (Bảng `__MigrationHistory` do EF6 tự sinh, không tính.) Mapping EF và migration: **chưa code** (Infrastructure).

**Mã lỗi Domain** (`DomainErrorCodes`, `DomainException.Code`; Application dịch sang thông báo tiếng Việt, không bao giờ hiện mã thô cho người dùng):

| Mã | Khi nào | Thông báo dự kiến trên giao diện |
|---|---|---|
| `Field.Required` / `Field.TooLong` / `Field.OutOfRange` / `Field.Invalid` | Trường rỗng, quá dài, ngoài khoảng, enum/Id không hợp lệ | Lỗi cạnh trường (Validation Controls bắt trước; đây là lưới an toàn cuối) |
| `Slug.Invalid` | Slug sai định dạng hoặc > 100 | "Slug chỉ gồm a-z, 0-9 và dấu - đơn ở giữa" |
| `User.EmailInvalid` | Email sai cấu trúc tối thiểu | "Email không hợp lệ" |
| `Problem.InvalidTransition` | Publish khi không phải Draft; Archive khi không phải Published | "Không thể chuyển trạng thái" |
| `Problem.PublishRequiresTests` | Publish khi thiếu test mẫu hoặc test ẩn | "Bài cần ít nhất 1 test mẫu và 1 test ẩn để xuất bản" |
| `Problem.PublishedRequiresTests` | Sửa/xóa test làm bài Published mất test mẫu hoặc test ẩn cuối cùng | "Bài đã xuất bản cần ít nhất 1 test mẫu và 1 test ẩn" |
| `TestCase.OrderDuplicate` | Order trùng trong bài | "Thứ tự đã tồn tại" |
| `TestCase.NotFound` | Id test không thuộc bài | `/NotFound.aspx` |
| `Problem.TagNotPersisted` | Gắn Tag chưa lưu vào bài | Lỗi lập trình (không do người dùng gây ra) → trang lỗi chung |
| `Submission.InvalidTransition` | Sai máy trạng thái BR-08 | Chỉ xảy ra ở JudgeWorker (log) |
| `Submission.InvalidResult` | Kết quả chấm vi phạm BR-09 | Chỉ xảy ra ở JudgeWorker; JudgeService kết thúc bằng IE 0/0 (BR-09) |
| `Comment.ReplyDepth` / `Comment.Deleted` / `Comment.NotAuthor` | Trả lời một trả lời; sửa/trả lời bình luận đã xóa; không phải tác giả/Admin | "Chỉ trả lời được bình luận gốc" / "Bình luận đã bị xóa" / `/NotFound.aspx` (IDOR, NF-24) |

#### 3.5.3 Business rules

| Mã | Quy tắc | Nguồn |
|---|---|---|
| BR-01 | `Problem.Slug` duy nhất | [EF §Index] |
| BR-02 | `User.UserName` và `User.Email` duy nhất | [EF §Index] |
| BR-03 | Độ dài tối đa: Title 200, Slug 100, Email 256, UserName 50, PasswordHash 512, FunctionSignature 2000, CompileOutput 4000 (cắt bớt, không báo lỗi), Tag.Name 50, Comment.Body 2000. TestCase.Input/ExpectedOutput: cột DB không giới hạn (max), nhưng Application giới hạn mỗi trường ≤ 1.000.000 ký tự (BR-25(d), khớp giới hạn request 1 MB của NF-33) | [EF §Chuỗi], [EF §Configurations]; Tag/Comment/TestCase: đã chốt 2026-11-29; giới hạn 1.000.000 ký tự của TestCase: chốt 2026-12-01 (T09); PasswordHash: `User.cs` |
| BR-03a | Slug: chỉ `a-z`, `0-9` và dấu `-` đơn ở giữa (không ở đầu/cuối, không hai dấu liên tiếp); hệ thống tự trim và chuyển chữ thường trước khi kiểm tra; ≤ 100 ký tự; Admin nhập trực tiếp (có nút tiện ích *"Tự sinh slug"* bấm tay trên UI, server không tự sinh ngầm) | Đã chốt 2026-11-29, cập nhật 2026-12-05 (GĐ-06, T27); `Slug.cs` |
| BR-03b | `TimeLimitMs` ∈ [1, 10.000], mặc định 2000; `MemoryLimitMb` ∈ [1, 1.024], mặc định 256 | Đã chốt 2026-11-29 (đóng Q-14, GĐ-07); `Problem.cs` |
| BR-03c | `TestCase.Input` và `TestCase.ExpectedOutput` không được rỗng hoặc chỉ gồm khoảng trắng; lưu nguyên văn (không trim) | Đã chốt 2026-11-29 (đóng Q-15); `TestCase.cs` |
| BR-04 | `SourceCode` không rỗng và ≤ `Submission.MaxSourceLength` = 65.536 ký tự | [CT §2]; đơn vị: GĐ-29 |
| BR-05 | `Language` ∈ {CSharp, Python, Cpp} | [CT §2], [R §Giới thiệu] |
| BR-06 | Chỉ nộp/chạy thử được trên bài `Published` | [CT §5 `IsPublishedAsync`] |
| BR-07 | Mỗi user tối đa 5 lần gửi (Run + Submit) trong 1 phút | [CT §5]; phạm vi tính: GĐ-15 |
| BR-08 | Máy trạng thái Submission: `Pending → Running` (`StartJudging`), `Running → Pending` (`Requeue`, chỉ khi worker khởi động lại), `Running → Completed` (`Complete`). `Completed` là trạng thái cuối | [CT §2] |
| BR-09 | Tính nhất quán của kết quả chấm, kiểm trong `Submission.Complete` (đã chốt 2026-11-29): (1) `0 ≤ PassedTests ≤ TotalTests`; `RuntimeMs` (nếu có) ≥ 0; `FailedSampleOrder` (nếu có) ≥ 1. (2) Accepted ⇔ `PassedTests = TotalTests > 0`, và Accepted không có `FailedSampleOrder`. (3) WA/TLE/MLE/RE ⇒ `PassedTests < TotalTests`. (4) CE ⇒ `PassedTests = 0`. (5) CE và IE không có `FailedSampleOrder`. Vi phạm → `DomainException(Submission.InvalidResult)`. **JudgeService phải bắt lỗi này** (và lỗi khác khi gọi `Complete`), ghi log, rồi kết thúc submission bằng `InternalError` với `PassedTests = 0`, `TotalTests = 0`, không runtime, không `FailedSampleOrder` — tổ hợp này luôn hợp lệ, nên submission không bị kẹt ở `Running` và không lặp requeue vô hạn | [CT §2 `Complete`], `Submission.cs`; [review L4]; đã chốt 2026-11-29 |
| BR-10 | Chỉ `Kind = Submit` phát `SubmissionJudgedEvent` và được tính vào thống kê, điểm, tỉ lệ AC, Đã giải/Đã thử | [CT §2], [R §Tính năng "không tính vào thống kê"] |
| BR-11 | Thứ tự verdict: compile lỗi → CE; với mỗi test theo `Order`: hết giờ → TLE; exit ≠ 0 và đỉnh RAM ≥ 90% giới hạn → MLE; exit ≠ 0 → RE; output bị cắt → WA; output khác sau chuẩn hóa → WA; hết test → AC; exception không lường trước → IE | [SBX §Thuật toán phân loại verdict] |
| BR-12 | Dừng ở test sai đầu tiên. `FailedSampleOrder` chỉ có giá trị khi test sai là test mẫu; không bao giờ trả input/expected của test ẩn | [SBX §Quyết định thiết kế], [CT §2] |
| BR-13 | Điểm: Easy 1, Medium 2, Hard 3; mỗi bài cộng một lần/user; hòa điểm xếp theo thời điểm đạt điểm sớm hơn | [R §Tính năng]; một lần + tie-break: GĐ-13 |
| BR-14 | Chỉ user có ≥ 1 Submit Accepted của bài mới được viết bình luận/trả lời trong bài đó | [R §Tính năng] |
| BR-15 | Trả lời chỉ 1 cấp: `ParentId` (nếu có) phải trỏ tới bình luận gốc của cùng bài | [R §Tính năng] |
| BR-16 | Chỉ tác giả sửa/xóa bình luận của mình; Admin xóa được mọi bình luận (Admin không sửa được bình luận người khác). Xóa là xóa mềm (`IsDeleted`); sửa ghi `EditedAt` | [R §Tính năng]; `Comment.cs` |
| BR-17 | Vòng đời bài: Draft → Published → Archived (`Draft = 0`, `Published = 1`, `Archived = 2`). Chỉ hai chuyển trạng thái hợp lệ: `Publish()` (Draft → Published) và `Archive()` (Published → Archived). **Archived là trạng thái cuối, không mở lại** (không có Archived → Published/Draft, không có Published → Draft). Publish yêu cầu ≥ 1 test mẫu và ≥ 1 test ẩn. Sửa nội dung bài (`Update`) được ở mọi trạng thái | [R §Tính năng (Admin)]; invariant: GĐ-08; vòng đời: đã chốt 2026-11-29; `Problem.cs` |
| BR-18 | `TestCase.Order` duy nhất trong một bài | [EF §TestCaseConfiguration] |
| BR-19 | Test ẩn chỉ Admin và JudgeWorker đọc được. Trong Domain: trang/DTO công khai chỉ được dùng `Problem.SampleTests` (chỉ test mẫu, theo `Order`); `Problem.TestCases` gồm **cả test ẩn**, chỉ dành cho use case Admin (UC-12) và JudgeWorker (UC-07). Truy vấn đọc cho trang công khai nên project chỉ các test `IsHidden = false`, không nạp test ẩn lên web | [R §Bảo mật]; `Problem.cs`; [review M1] |
| BR-20 | ≥ 5 lần đăng nhập sai trong 15 phút → khóa tạm 15 phút; ≤ 20 lần thử/phút/IP | [SEC §5] |
| BR-21 | Role chỉ gán phía server; đăng ký mới luôn `Role = User` | [TM §EoP] |
| BR-22 | Timeout thực tế mỗi test = `TimeLimitMs + Judge:ExecOverheadMs` (200 ms); CPU time backstop = `TimeLimitMs + 1000 ms`; RAM = `MemoryLimitMb` của bài | [SBX §Cài đặt], [JI §7] |
| BR-23 | Chuẩn hóa output: `\r\n`/`\r` → `\n`, bỏ khoảng trắng cuối dòng, bỏ dòng trống cuối, giữ khoảng trắng đầu dòng. Sau chuẩn hóa, output được so theo chuỗi với ExpectedOutput; riêng `returns` kiểu `double` so theo giá trị số có sai số 1e-6 (BR-25, đóng Q-32) | [SBX §Thuật toán]; quyết định người dùng 2026-12-04 (Q-32) |
| BR-24 | Định dạng chữ ký hàm (`Problem.FunctionSignature`, ≤ 2000 ký tự): một object JSON `{"name": <tên hàm>, "params": [{"name": <tên tham số>, "type": <kiểu>}, …], "returns": <kiểu>}`. Ví dụ: `{"name":"twoSum","params":[{"name":"nums","type":"int[]"},{"name":"target","type":"int"}],"returns":"int[]"}`. Kiểu hỗ trợ (cho cả `params[].type` và `returns`): `int`, `long`, `double`, `bool`, `string`, `int[]`, `string[]`; kiểu khác bị từ chối. Chỉ có **một parser duy nhất ở Application**, dùng chung cho sinh hàm mẫu C#/Python 3/C++ (F-14) và sinh driver chấm bài (F-24); Domain chỉ kiểm không rỗng và độ dài. **Luật bổ sung (chốt 2026-12-01, T09):** (a) `params` có **từ 1 đến 10 phần tử**; không cho 0 tham số vì `TestCase.Input` không được rỗng (BR-03c) nên hàm 0 tham số không thể có test và bài không thể Publish (BR-17); (b) tên hàm và tên tham số khớp `^[A-Za-z][A-Za-z0-9_]*$`, không chứa `__`, dài 1–50 ký tự; (c) tên không trùng từ khóa C#/Python 3/C++ hoặc tên dành riêng của code sinh ra/thư viện chuẩn (ví dụ `len`, `str`, `printf`, `Math`, `main`, `Solution`); **bổ sung (chốt 2026-12-04, T23):** cấm cả tên mà dạng PascalCase trùng tên dành riêng của code sinh ra, so không phân biệt hoa thường (ví dụ `solution`). Lý do: hàm mẫu C# đổi tên hàm sang PascalCase, nên `solution` thành method `Solution` trùng tên class và gây lỗi biên dịch; (d) tên các tham số không trùng nhau và không trùng tên hàm; (e) JSON phải chuẩn RFC 8259: không nháy đơn, không comment, không `NaN`, không khóa trùng, không thừa hay thiếu khóa | Quyết định người dùng, đã chốt 2026-11-29 (đóng Q-16); luật bổ sung chốt 2026-12-01 (T09); hiện thực: `FunctionSignatureParser`, `IdentifierRules`, `StrictJson` (`BRIK.Application/Problems/Signatures/`) |
| BR-25 | Định dạng test case: `Input` gồm **mỗi dòng một giá trị JSON** cho một tham số, đúng thứ tự `params` của BR-24 (ví dụ `[2,7,11,15]\n9`); `ExpectedOutput` là **một giá trị JSON** đúng kiểu `returns` (ví dụ `[0,1]`, `true`). Driver in giá trị trả về dạng JSON; output được so với ExpectedOutput sau chuẩn hóa BR-23. **Luật bổ sung (chốt 2026-12-01, T09):** (a) `ExpectedOutput` là một giá trị JSON ở **dạng gọn**: không có khoảng trắng hay xuống dòng ngoài chuỗi (ví dụ `[0,1]` hợp lệ, `[0, 1]` không hợp lệ); chỉ được có khoảng trắng/xuống dòng ở cuối; mục đích là so khớp theo chuỗi (BR-23) với output dạng gọn do driver in ra; (b) `Input` vẫn cho khoảng trắng quanh giá trị trên mỗi dòng; dòng trống ở cuối được bỏ qua, dòng trống ở giữa là lỗi; (c) `null` bị từ chối; `int`/`long` phải là số nguyên trong phạm vi Int32/Int64; (d) mỗi trường `Input` và `ExpectedOutput` tối đa **1.000.000 ký tự** (khớp NF-33). **So output kiểu `double` (chốt 2026-12-04, đóng Q-32):** khi `returns` của BR-24 là `double`, output của chương trình (sau chuẩn hóa BR-23) và `ExpectedOutput` được parse thành số; test qua khi \|a − b\| ≤ 1e-6 · max(1, \|b\|) (a = output, b = expected; sai số tuyệt đối/tương đối 1e-6); output không parse được thành số → không khớp (Wrong Answer). Mọi kiểu `returns` khác vẫn so theo chuỗi sau BR-23. Driver in `double` dạng round-trip | Quyết định người dùng, đã chốt 2026-11-29 (đóng Q-16); luật bổ sung chốt 2026-12-01 (T09); so `double` chốt 2026-12-04 (đóng Q-32); hiện thực: `TestCaseFormatValidator` (`BRIK.Application/Problems/Signatures/`), chưa gắn vào service (Q-31, T30); so sánh output: `OutputComparer` ở Application (đề xuất, T23, chưa có trong code) |

### 3.6 Ràng buộc thiết kế

| Mã | Ràng buộc | Nguồn |
|---|---|---|
| DC-01 | .NET Framework 4.7.2; IIS Express `https://localhost:44391/` | [C §Công nghệ] |
| DC-02 | C# 7.3 cho mọi project; cấm `record`, `init`, primary constructor, collection expression `[]`, switch expression, `using var`, nullable reference types, `TimeProvider`, `ProcessStartInfo.ArgumentList`, `Process.Kill(true)` (vì `.aspx` compile bằng CodeDom 2.0.1) | [C §Công nghệ] |
| DC-03 | ASP.NET Web Forms, bắt buộc thể hiện: Master Page, User Control, server control, Model Binding, Validation Controls, ViewState/Session/Cookie, Forms Authentication, `Web.config`, UpdatePanel | [C §Mục tiêu học thuật], [R §Công nghệ] |
| DC-04 | `BRIK.csproj` kiểu cũ: mỗi file mới phải khai báo (`Compile`/`Content`/`DependentUpon`); mỗi control `runat="server"` có `ID` phải có field trong `.designer.cs` | [C §Công nghệ] |
| DC-05 | Project Domain, Application, Infrastructure, JudgeWorker, Tests dùng SDK-style, `net472`, `LangVersion 7.3`; JudgeWorker `PlatformTarget x64` | [C §Công nghệ], [CT §0] |
| DC-06 | EF6 6.5 Code First + Migrations, SQL Server/LocalDB; không xóa/sửa migration đã áp dụng lên DB dùng chung | [C §Công nghệ], [C §Không làm] |
| DC-07 | Kiến trúc phân lớp, phụ thuộc hướng vào trong: Web → Application, Infrastructure; Application → Domain; Infrastructure → Application, Domain; Domain không phụ thuộc gì; Web không truy vấn EF trực tiếp, không tham chiếu runner | [C §Kiến trúc] |
| DC-08 | Entity: setter `private`, constructor `protected` cho EF, factory `Create(...)`, đổi trạng thái qua method, thời gian truyền vào từ `IClock` | [C §Quy ước code] |
| DC-09 | Service trả `Result<T>`; NotFound/Forbidden → 404 (`/NotFound.aspx`); Validation → hiện trên form; lỗi khác → `Application_Error` + `/Error.aspx` | [C §Quy ước code], [CT §3] |
| DC-10 | DI qua `HttpRuntime.WebObjectActivator`, scope theo request, page nhận service qua constructor | [C §Quy ước code], [CT §8] |
| DC-11 | Trang có I/O: `Async="true"` + `RegisterAsyncTask`; service `async Task` + `CancellationToken`; cấm `.Result`/`.Wait()` trong web | [C §Quy ước code] |
| DC-12 | Code-behind mỏng: đọc input → gọi service → bind DTO/hiện lỗi; handler > ~20 dòng hoặc có `if` nghiệp vụ phải chuyển xuống Application | [C §Quy ước code] |
| DC-13 | Chấm bài cục bộ trên Windows, **không dùng Docker**; worker là process riêng, không dùng `QueueBackgroundWorkItem`; không chạy code người dùng bằng CodeDom/`Assembly.Load` | [C §Công nghệ], [SBX] |
| DC-14 | Toolchain riêng ở `C:\brik-judge\` (Python 3.12 embeddable, MinGW-w64, Roslyn `csc`), không dùng Python Store/venv | [R §Cài đặt], [SBX §Cài đặt] |
| DC-15 | Kiểm thử bằng xUnit 2 (net472) + NSubstitute; integration gắn `Category=Database`/`Category=Judge` | [R §Công nghệ], [C §Kiến trúc] |
| DC-16 | UI client: Bootstrap 5, CodeMirror 5 | [R §Công nghệ] |
| DC-17 | IDE Visual Studio 2022 17.13+ hoặc 2026, solution `.slnx` | [R §Công nghệ] |
| DC-18 | Không commit secret (`ConnectionStrings.config`, `AppSettings.secrets.config`); chỉ commit `*.example.config` | [C §Không làm], [R §Cài đặt] |
| DC-19 | Không tắt `ValidateRequest`, `EnableViewStateMac`, `EnableEventValidation`; cấm `<%= %>`/`Response.Write` với dữ liệu người dùng | [C §Không làm] |
| DC-20 | Thiết kế thể hiện 4 tính chất OOP, SOLID và các pattern Strategy, Factory, Repository/Unit of Work, Template Method, Domain Event, mỗi pattern có lý do | [C §Mục tiêu học thuật], [R §Kiến trúc] |
| DC-21 | Không thêm package NuGet lớn khi chưa cần; hỏi trước khi đổi kiến trúc hoặc nâng target framework | [C §Không làm] |

### 3.7 Tuân thủ tiêu chuẩn

| Tiêu chuẩn / quy định | Cách tuân thủ | Yêu cầu liên quan |
|---|---|---|
| ISO/IEC/IEEE 29148:2018 | Cấu trúc tài liệu theo mục 9.5; mỗi yêu cầu có mã, nguồn, ưu tiên, tiêu chí chấp nhận, phương pháp kiểm chứng (mục 4) và truy vết (Phụ lục C) | Toàn bộ |
| OWASP Top 10:2021 — A01 Broken Access Control | Kiểm tra quyền ở service, IDOR → NotFound, `/Admin` hai lớp | F-05, F-28, F-29, F-39, NF-24, NF-25 |
| A02 Cryptographic Failures | PBKDF2-SHA256, HTTPS, cookie `Secure` | NF-20, NF-21, CI-01 |
| A03 Injection (gồm XSS) | Mã hóa đầu ra, Markdown sanitize, EF tham số hóa, không ghép input vào dòng lệnh | NF-23, NF-36 |
| A04 Insecure Design | Tách worker khỏi IIS, defense in depth cho judge | NF-27 – NF-30 |
| A05 Security Misconfiguration | `customErrors`, security header, ẩn version header, `hiddenSegments` | NF-32, NF-33 |
| A06 Vulnerable and Outdated Components | Nguồn chưa nêu yêu cầu | Q-26 |
| A07 Identification and Authentication Failures | Rate limit, khóa tạm, session fixation, cookie flags | F-08, NF-21, NF-35 |
| A08 Software and Data Integrity Failures | ViewState MAC, EventValidation, ACL khóa toolchain | NF-22, NF-29 |
| A09 Security Logging and Monitoring Failures | `Application_Error` ghi log (không log mật khẩu/cookie/SourceCode); không có audit log Admin (F-45 Won't, ghi vào hạn chế) | NF-17 |
| A10 Server-Side Request Forgery | Process con không có mạng (firewall) | NF-29 |
| Quy định môn học (ràng buộc kỹ thuật Web Forms, OOP) | Xem DC-03, DC-20 | DC-03, DC-20, NF-41 |

### 3.8 Thuộc tính hệ thống phần mềm

#### 3.8.1 Độ tin cậy (reliability)

| Mã | Yêu cầu (đo được) | Nguồn | Kiểm chứng |
|---|---|---|---|
| NF-14 | Exception khi chấm một submission → submission đó nhận verdict Internal Error, worker tiếp tục chấm job kế tiếp; tỉ lệ worker dừng do lỗi một job = 0 | [SBX §Checklist], [JI §Worker] | Test: `JudgeService` với `ICodeRunner` giả ném exception; Demonstration: chạy bộ code "độc hại" của [TM] |
| NF-15 | Mỗi submission được chấm đúng 1 lần khi có ≥ 2 worker (RowVersion) | [SBX §Quyết định thiết kế], [EF §Worker claim job] | Test `Category=Database`: 2 context claim cùng 50 submission → tổng claim = 50, không trùng |
| NF-16 | Slot luôn được dọn trước/sau mỗi job và trả lại trong `finally`; sau 100 job, số slot rảnh = `Judge:Slots` và thư mục slot rỗng | [SBX §Checklist] | Test unit `SlotPool`; Inspection `LocalProcessCodeRunner` |
| NF-17 | Lỗi không lường trước ở web → `/Error.aspx` với mã tham chiếu đã ghi log; 0 stack trace hiển thị cho client không phải localhost | [SEC §7], [CT §8 `Application_Error`] | Test thủ công: ném exception thử, truy cập qua máy khác/`customErrors On`; Inspection `Web.config` |

#### 3.8.2 Tính khả dụng (availability)

| Mã | Yêu cầu (đo được) | Nguồn | Kiểm chứng |
|---|---|---|---|
| NF-18 | Trong buổi demo, worker chạy liên tục ≥ 60 phút và chấm ≥ 200 submission (gồm 10 mẫu code "độc hại" của [TM §Test case bảo mật]) mà không treo, không crash, không hiện hộp thoại WER (GĐ-26) | [TM §DoS], [SBX]; ngưỡng: GĐ-26 | Demonstration + log |
| NF-19 | Khi JudgeWorker dừng, web vẫn hoạt động: mọi trang mở được, nộp bài vẫn tạo `Pending`; khi worker chạy lại, 100% submission Pending/Running được chấm, không mất job | [SBX §Quyết định thiết kế "restart không mất job"] | Demonstration: tắt worker, nộp 3 bài, bật lại |

#### 3.8.3 Bảo mật (security)

| Mã | Yêu cầu (đo được) | Nguồn | Kiểm chứng |
|---|---|---|---|
| NF-20 | Mật khẩu băm PBKDF2-SHA256 (`Rfc2898DeriveBytes`), salt ngẫu nhiên 16 byte, ≥ 100.000 vòng (thiết kế dùng 120.000), so sánh thời gian hằng | [R §Bảo mật], [SEC §3] | Inspection `Pbkdf2PasswordHasher`; Test: 2 lần hash cùng mật khẩu khác nhau, `Verify` đúng/sai |
| NF-21 | Cookie `.BRIKAUTH`: `HttpOnly`, `Secure`, `SameSite=Lax`, `protection="All"`, timeout 30 phút sliding; cookie Session `HttpOnly`, `SameSite=Lax` | [R §Bảo mật], [SEC §1] | Inspection `Web.config`; Demonstration DevTools → Application → Cookies |
| NF-22 | Chống CSRF: `ViewStateUserKey` + anti-XSRF token trong `Site.Master`; `enableEventValidation="true"`, ViewState MAC bật; 100% trang có postback dùng `Site.Master` hoặc tự đặt `ViewStateUserKey` | [R §Bảo mật], [SEC §4], [TM §Đặc thù Web Forms] | Inspection; Test thủ công: replay postback với ViewState của user khác → `/Error.aspx` |
| NF-23 | Chống XSS: 100% dữ liệu người dùng xuất ra bằng `<%: %>`, `<%#: %>`, `Literal Mode="Encode"`; 0 chỗ dùng `<%= %>` với dữ liệu người dùng; chỉ đề bài dùng `Mode="PassThrough"` sau Markdig (`DisableHtml`) + HtmlSanitizer | [R §Bảo mật], [C §Quy ước code], [SEC §6] | `security-scan.ps1`, `check-architecture.ps1` = 0 vi phạm; Test với payload `<script>alert(1)</script>` ở mọi trường |
| NF-24 | Chống IDOR: 100% tham số `?id=`, `?problemId=`, `CommandArgument` được kiểm tra chủ sở hữu/role ở Application service bằng `ICurrentUser`; không có quyền → `/NotFound.aspx` (không phân biệt với không tồn tại) | [R §Bảo mật], [C §Quy ước code] | Test unit mỗi service đọc/ghi theo Id với user khác → NotFound; checklist thủ công đổi `?id=` |
| NF-25 | `/Admin` chặn bằng `<location path="Admin">` và mọi service Admin kiểm tra role Admin | [R §Bảo mật] | Inspection `Web.config`; Test service với role User → Forbidden |
| NF-26 | 0 trường hợp test ẩn xuất hiện trong DTO dành cho người không phải Admin, ViewState, HTML, thông báo CE | [R §Bảo mật], [SBX §Checklist] | Test unit DTO mapping; Test thủ công chuỗi đánh dấu (F-20 AC1) |
| NF-27 | Code người dùng không bao giờ chạy trong IIS/w3wp hay process JudgeWorker; Web không tham chiếu `LocalProcessCodeRunner`/`ProcessRunner`/`JobObject` | [C §Quy ước code], [SBX] | `check-architecture.ps1`; Inspection reference của `BRIK.csproj` |
| NF-28 | Mọi process compile/run được gán Job Object ngay sau `Start` với `PROCESS_MEMORY` (RAM theo bài; compile 1 GB), `ACTIVE_PROCESS` = 1 khi chạy (8 khi compile), `PROCESS_TIME`, `DIE_ON_UNHANDLED_EXCEPTION`, `KILL_ON_JOB_CLOSE`; hết wall-clock → `TerminateJobObject`; gán thất bại → kill + IE | [R §Bảo mật], [SBX §Các lớp bảo vệ], [SBX §Checklist] | `local-sandbox-smoke-test.ps1` (không tài khoản): mục TLE, RAM, process con, crash PASS; Test `Category=Judge` |
| NF-29 | Khi đã setup: compile và run dưới `brik-runner` (không phải admin); `brik-runner` bị ACL Deny trên thư mục project, chỉ có RX trên toolchain, chỉ ghi được `slots\N`; firewall chặn mạng của `python.exe` và `slots\N\main.exe` | [R §Bảo mật], [C §Công nghệ], [SBX] | `local-sandbox-smoke-test.ps1 -RunnerUser brik-runner -RunnerPassword …` PASS 100% (người dùng tự chạy); bảng test [TM §Test case bảo mật] |
| NF-30 | stdout/stderr đọc có giới hạn 1 MB (`Judge:MaxOutputBytes`), đọc song song với ghi stdin; thông báo CE cắt ≤ 4 KB, bỏ đường dẫn slot/judge root, mã hóa khi hiển thị | [SBX §Các lớp bảo vệ], [TM §Test case bảo mật] | Test `Category=Judge`: in 50.000.000 ký tự → WA, worker không hết RAM; CE không chứa `C:\brik-judge` |
| NF-31 | 0 secret trong file được commit: connection string, `Seed:AdminPassword`, `Judge:RunnerPassword`, `machineKey`; mật khẩu runner không xuất hiện trong log và `Web.config` | [C §Không làm], [SBX §Checklist] | `security-scan.ps1`; Inspection `.gitignore` |
| NF-32 | `customErrors mode="RemoteOnly"`, `enableVersionHeader="false"`, bỏ `X-Powered-By`; có header `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, `Strict-Transport-Security`, `Content-Security-Policy` như [SEC §1] | [SEC §1] | Inspection `Web.config`; DevTools Network xem response header |
| NF-33 | Request tối đa 1 MB (`maxRequestLength="1024"`, `maxAllowedContentLength="1048576"`); `ConnectionStrings.config` và `AppSettings.secrets.config` nằm trong `hiddenSegments` | [SEC §1] | Inspection; Test thủ công: POST > 1 MB → trang lỗi; mở `/ConnectionStrings.config` → 404 |
| NF-34 | Role chỉ gán phía server; thêm field `Role` vào postback đăng ký không có tác dụng | [TM §EoP] | Test unit `AccountService.RegisterAsync` luôn tạo Role User |
| NF-35 | Khi đăng nhập, Session cũ bị hủy (chống session fixation); `ReturnUrl` chỉ chấp nhận đường dẫn bắt đầu bằng `/` và không bắt đầu bằng `//` hoặc `/\` | [SEC §2] | Test unit `SafeReturnUrl`; DevTools: `ASP.NET_SessionId` đổi sau đăng nhập |
| NF-36 | 0 câu SQL nối chuỗi input (chỉ LINQ/`SqlParameter`); 0 lệnh `cmd /c`, mọi tham số dòng lệnh do server sinh và qua `CommandLine.Escape` | [EF §SQL thô], [SBX §Checklist] | `security-scan.ps1`; Inspection `ProcessRunner` |

#### 3.8.4 Khả năng bảo trì (maintainability)

| Mã | Yêu cầu (đo được) | Nguồn | Kiểm chứng |
|---|---|---|---|
| NF-37 | 0 vi phạm ranh giới layer (DC-07): Domain không tham chiếu `System.Web`/`System.Data.Entity`/DataAnnotations; Application không tham chiếu `System.Web`/`DbContext`/`Process`; code-behind không truy vấn EF; mọi file có trong `BRIK.csproj` | [C §Kiến trúc] | `check-architecture.ps1` = 0 vi phạm |
| NF-38 | Mọi event handler code-behind ≤ 20 dòng lệnh (CLAUDE.md ghi "~20 dòng"; lấy 20 làm ngưỡng kiểm), 0 `if` chứa luật nghiệp vụ | [C §Quy ước code] | Inspection bởi `oop-reviewer`; `check-architecture.ps1` |
| NF-39 | Line coverage Domain + Application ≥ 70% (GĐ-21) | [TPL NF-06]; ngưỡng: GĐ-21 | `dotnet test --collect "XPlat Code Coverage"` |
| NF-40 | Mỗi trang `.aspx` có checklist kiểm thử thủ công trong `docs/testing/` | [R §Tài liệu], [CAT §NFR] | Inspection thư mục `docs/testing/` |
| NF-41 | Mỗi pattern của DC-20 được dùng ≥ 1 lần ở đúng chỗ có lý do (Strategy: toolchain/hàm mẫu theo ngôn ngữ; Factory; Repository/UoW; Template Method: quy trình chấm; Domain Event: `SubmissionJudgedEvent`) và có bảng ánh xạ trong `docs/design/` | [R §Kiến trúc], [C §Mục tiêu học thuật] | Inspection bởi `oop-reviewer` (chế độ C) |

#### 3.8.5 Khả năng chuyển đổi (portability)

| Mã | Yêu cầu (đo được) | Nguồn | Kiểm chứng |
|---|---|---|---|
| NF-42 | Build và chạy được trên Windows 10/11 x64 với Visual Studio 2022 17.13+ hoặc 2026, LocalDB hoặc SQL Server, chỉ bằng các bước 1–5 của README mục "Cài đặt & chạy" | [R §Cài đặt] | Demonstration trên máy sạch thứ hai |
| NF-43 | Vị trí toolchain, số slot, chu kỳ poll, overhead, compile timeout, giới hạn output cấu hình được qua `BRIK.JudgeWorker/App.config` (`Judge:*`) mà không build lại | [SBX §Cài đặt bước 3] | Inspection `App.config`; Demonstration đổi `Judge:Slots` |

### 3.9 Thông tin hỗ trợ — Use case

#### 3.9.1 Sơ đồ use case

```mermaid
flowchart LR
  Guest(("Guest"))
  User(("User"))
  Admin(("Admin"))
  Judge(("System/Judge"))

  subgraph BRIK["Hệ thống BRIK"]
    UC01(["UC-01 Đăng ký"])
    UC02(["UC-02 Đăng nhập"])
    UC03(["UC-03 Đăng xuất"])
    UC04(["UC-04 Duyệt danh sách bài"])
    UC05(["UC-05 Xem đề và soạn code"])
    UC06(["UC-06 Nộp bài / Chạy thử"])
    UC07(["UC-07 Chấm bài"])
    UC08(["UC-08 Xem kết quả submission"])
    UC09(["UC-09 Xem lịch sử nộp bài"])
    UC10(["UC-10 Tạo/sửa bài"])
    UC11(["UC-11 Đổi trạng thái bài"])
    UC12(["UC-12 Quản lý test case"])
    UC13(["UC-13 Truy cập trang được bảo vệ"])
    UC14(["UC-14 Khởi động worker, khôi phục job kẹt"])
    UC15(["UC-15 Khởi tạo dữ liệu demo"])
  end

  Guest --> UC01
  Guest --> UC02
  Guest --> UC04
  Guest --> UC05
  Guest --> UC13
  User --> UC03
  User --> UC06
  User --> UC08
  User --> UC09
  Admin --> UC10
  Admin --> UC11
  Admin --> UC12
  Admin --> UC15
  Judge --> UC07
  Judge --> UC14
  User -.->|"kế thừa"| Guest
  Admin -.->|"kế thừa"| User
  UC06 -.->|"include"| UC13
  UC07 -.->|"kích hoạt bởi"| UC06
  UC08 -.->|"extend: tự cập nhật"| UC07
```

#### 3.9.2 Use case chi tiết

##### UC-01 Đăng ký

| Mục | Nội dung |
|---|---|
| Actor chính | Guest |
| Quyền dữ liệu | Chỉ tạo tài khoản cho chính mình; Role luôn = User |
| Trang | `/Account/Register.aspx` |
| Mô tả | Khách tạo tài khoản để nộp bài |
| Tiền điều kiện | Chưa đăng nhập |
| Kích hoạt | Liên kết **Đăng ký** trên thanh điều hướng, nút **Đăng ký** trên form |
| Luồng chính | 1. Guest mở trang. 2. Nhập tên đăng nhập, email, mật khẩu, xác nhận mật khẩu. 3. Bấm **Đăng ký**. 4. Validation Controls kiểm tra phía client. 5. Code-behind kiểm tra `Page.IsValid`, gọi `AccountService.RegisterAsync`. 6. Service validate lại, kiểm tra trùng, băm mật khẩu PBKDF2, tạo `User(Role = User)`, lưu. 7. Chuyển tới `/Account/Login.aspx` với thông báo "Đăng ký thành công" (GĐ-02) |
| Luồng thay thế | A1 (bước 1): người đã đăng nhập mở trang → chuyển về trang chủ (GĐ-02) |
| Ngoại lệ | E1: trường trống → `RequiredFieldValidator` hiện "Vui lòng nhập …". E2: email sai định dạng → "Email không hợp lệ". E3: mật khẩu < 8 ký tự (GĐ-01) → "Mật khẩu tối thiểu 8 ký tự". E4: xác nhận không khớp → `CompareValidator` "Mật khẩu xác nhận không khớp". E5: tên hoặc email đã tồn tại → `ValidationSummary` "Tên đăng nhập hoặc email đã được sử dụng", không tạo User. E6: postback có field `Role=Admin` giả mạo → bị bỏ qua, User vẫn Role User |
| Hậu điều kiện | Có User mới, chưa đăng nhập |
| Business rule | BR-02, BR-03, BR-21 |
| Yêu cầu liên quan | F-01, NF-03, NF-20, NF-34 |

##### UC-02 Đăng nhập

| Mục | Nội dung |
|---|---|
| Actor chính | Guest |
| Quyền dữ liệu | Ticket chỉ chứa UserId, Role của chính user |
| Trang | `/Account/Login.aspx?ReturnUrl=` |
| Mô tả | Xác thực để dùng chức năng của User/Admin |
| Tiền điều kiện | Có tài khoản |
| Kích hoạt | Nút **Đăng nhập**; hoặc bị chuyển tới từ trang được bảo vệ (UC-13) |
| Luồng chính | 1. Nhập tên đăng nhập, mật khẩu, tùy chọn "Ghi nhớ đăng nhập". 2. Bấm **Đăng nhập**. 3. Web lấy IP, gọi `AccountService.LoginAsync`. 4. Service kiểm tra rate limit IP, trạng thái khóa, `Verify` PBKDF2. 5. Web hủy Session cũ, cấp Forms ticket (`UserId|Role`). 6. Chuyển tới `SafeReturnUrl(ReturnUrl)` |
| Luồng thay thế | A1 (bước 1): chọn "Ghi nhớ đăng nhập" → cookie persistent 14 ngày (GĐ-10). A2 (bước 6): `ReturnUrl` là URL ngoài → về `/` |
| Ngoại lệ | E1: sai tên hoặc mật khẩu → "Tên đăng nhập hoặc mật khẩu không đúng" (GĐ-03), tăng bộ đếm sai. E2: ≥ 5 lần sai/15 phút → khóa tạm 15 phút, vẫn thông báo E1. E3: tài khoản bị Admin khóa → thông báo E1 (GĐ-03, Q-11). E4: > 20 lần/phút từ một IP → "Bạn thử đăng nhập quá nhiều lần, vui lòng thử lại sau" |
| Hậu điều kiện | Có cookie `.BRIKAUTH`; Session mới |
| Business rule | BR-20 |
| Yêu cầu liên quan | F-02, F-03, F-08, F-09, NF-20, NF-21, NF-35 |

##### UC-03 Đăng xuất

| Mục | Nội dung |
|---|---|
| Actor chính | User, Admin |
| Quyền dữ liệu | Chỉ phiên của chính mình |
| Trang | Mọi trang dùng `Site.Master` (nút trên thanh điều hướng) → `/Default.aspx` |
| Mô tả | Kết thúc phiên |
| Tiền điều kiện | Đã đăng nhập |
| Kích hoạt | Nút **Đăng xuất** |
| Luồng chính | 1. Bấm **Đăng xuất** (postback có anti-XSRF). 2. `FormsAuthentication.SignOut()` + `Session.Abandon()`. 3. Chuyển về `/Default.aspx`, thanh điều hướng hiện **Đăng nhập**/**Đăng ký** |
| Luồng thay thế | — |
| Ngoại lệ | E1: token anti-XSRF không khớp (CSRF) → `/Error.aspx`, phiên không bị hủy. E2: sau đăng xuất bấm Back và tải lại trang được bảo vệ → chuyển tới `/Account/Login.aspx` |
| Hậu điều kiện | Không còn cookie `.BRIKAUTH` |
| Business rule | — |
| Yêu cầu liên quan | F-04, NF-22 |

##### UC-04 Duyệt danh sách bài

| Mục | Nội dung |
|---|---|
| Actor chính | Guest, User, Admin |
| Quyền dữ liệu | Chỉ bài Published; trạng thái Đã giải/Đã thử chỉ tính trên submission của chính user |
| Trang | `/Problems/Default.aspx?difficulty=&tag=&q=&page=`; `/Default.aspx` (bài nổi bật) |
| Mô tả | Tìm bài để giải |
| Tiền điều kiện | Không |
| Kích hoạt | Liên kết **Bài tập**; chọn bộ lọc; DataPager |
| Luồng chính | 1. Mở trang. 2. Chọn độ khó/tag, nhập từ khóa → trang tải lại với query string tương ứng. 3. `SelectMethod` đọc tham số `[QueryString]`, gọi `IProblemQueries.Search`. 4. Hiển thị ≤ 20 bài/trang với tiêu đề, badge độ khó, tỉ lệ AC (F-12), trạng thái (F-11, chỉ User). 5. Bấm tiêu đề → UC-05 |
| Luồng thay thế | A1 (bước 2): mở link chia sẻ có sẵn query string → hiện đúng kết quả lọc |
| Ngoại lệ | E1: không có kết quả → "Không có bài nào.". E2: `difficulty` không hợp lệ → bỏ qua bộ lọc (GĐ-25). E3: `page` vượt quá số trang → "Không có bài nào." |
| Hậu điều kiện | Không đổi dữ liệu |
| Business rule | — |
| Yêu cầu liên quan | F-10, F-11, F-12, F-15, NF-08, NF-09, NF-13 |

##### UC-05 Xem đề và soạn code

| Mục | Nội dung |
|---|---|
| Actor chính | Guest (xem), User |
| Quyền dữ liệu | Bài Published; chỉ test mẫu |
| Trang | `/Problems/Detail.aspx?slug=` |
| Mô tả | Đọc đề, ví dụ, ràng buộc; soạn lời giải vào hàm mẫu |
| Tiền điều kiện | Bài Published |
| Kích hoạt | Liên kết từ UC-04 hoặc URL trực tiếp |
| Luồng chính | 1. Mở trang với slug. 2. Hệ thống hiển thị đề (Markdown đã sanitize), test mẫu, time/memory limit, tag. 3. Editor CodeMirror hiện hàm mẫu của ngôn ngữ mặc định. 4. User chọn ngôn ngữ khác → editor đổi sang hàm mẫu tương ứng (GĐ-30). 5. User soạn code → UC-06 |
| Luồng thay thế | A1 (bước 3): Guest thấy đề và hàm mẫu; nút nộp thay bằng liên kết "Đăng nhập để nộp bài" (GĐ-19) |
| Ngoại lệ | E1: slug không tồn tại, hoặc bài Draft/Archived với non-Admin → `/NotFound.aspx` (GĐ-09). E2: thiếu tham số `slug` → `/NotFound.aspx` |
| Hậu điều kiện | Không đổi dữ liệu |
| Business rule | BR-12, BR-19 |
| Yêu cầu liên quan | F-13, F-14, F-20, F-36, NF-23, NF-26 |

##### UC-06 Nộp bài / Chạy thử

| Mục | Nội dung |
|---|---|
| Actor chính | User |
| Quyền dữ liệu | Tạo Submission với `UserId = ICurrentUser.UserId`; không chọn được UserId khác |
| Trang | `/Problems/Detail.aspx?slug=` (nút **Nộp bài**, **Chạy thử**) → `/Submissions/Detail.aspx?id=` |
| Mô tả | Gửi code để chấm trên toàn bộ test (Submit) hoặc chỉ test mẫu (Run) |
| Tiền điều kiện | Đã đăng nhập; bài Published |
| Kích hoạt | Nút **Nộp bài** |
| Luồng chính | 1. Bấm **Nộp bài**; JavaScript chép code từ editor vào HiddenField. 2. Code-behind kiểm tra `Page.IsValid`, tạo `SubmitSolutionRequest(problemId, language, source, Kind = Submit)`, gọi `SubmissionService.SubmitAsync`. 3. Service kiểm tra đăng nhập, độ dài, bài Published, rate limit. 4. `Submission.Create(...)` → `Pending`, lưu. 5. Chuyển tới `/Submissions/Detail.aspx?id=<id>` hiển thị "Đang chấm…" → UC-08; worker chấm theo UC-07 |
| Luồng thay thế | A1 (bước 1): bấm **Chạy thử** → như trên với `Kind = Run`, chỉ chấm test mẫu, không tính thống kê (F-22, GĐ-14) |
| Ngoại lệ | E1: chưa đăng nhập → `/Account/Login.aspx?ReturnUrl=…` (UC-13). E2: code rỗng → "Vui lòng nhập mã nguồn", không tạo Submission. E3: code > 65.536 ký tự → "Mã nguồn tối đa 64KB.", không tạo Submission. E4: ngôn ngữ ngoài danh sách (DropDownList bị sửa) → EventValidation từ chối (`/Error.aspx`) hoặc "Ngôn ngữ không được hỗ trợ.". E5: bài không Published → `/NotFound.aspx`. E6: ≥ 5 lần gửi trong 1 phút → "Bạn nộp quá nhanh, vui lòng thử lại sau 1 phút.". E7: token anti-XSRF sai → `/Error.aspx`. E8: request > 1 MB → trang lỗi, không tạo Submission |
| Hậu điều kiện | Có Submission `Pending` thuộc user |
| Business rule | BR-04, BR-05, BR-06, BR-07, BR-10 |
| Yêu cầu liên quan | F-21, F-22, F-23, F-14, NF-03, NF-22, NF-33 |

##### UC-07 Chấm bài

| Mục | Nội dung |
|---|---|
| Actor chính | System/Judge (`BRIK.JudgeWorker`) |
| Quyền dữ liệu | Đọc Submission Pending, Problem và mọi TestCase (kể cả ẩn) của bài; chỉ ghi Submission đã claim |
| Trang | Kết quả quan sát trên `/Submissions/Detail.aspx?id=` |
| Mô tả | Compile và chạy code người dùng trong môi trường bị giới hạn, gán verdict |
| Tiền điều kiện | Worker đang chạy; có slot trống; toolchain ở `C:\brik-judge\` |
| Kích hoạt | Vòng poll 1 s thấy submission `Pending` |
| Luồng chính | 1. `ClaimPendingAsync(số slot trống)`: `StartJudging()` + RowVersion → `Running`. 2. Mỗi job: tạo DI scope, thuê slot `slots\N`, dọn slot. 3. `ICodeTemplateGenerator` ghép code người dùng + driver. 4. C#/C++: compile dưới `brik-runner` trong Job (1 GB, 8 process, 20 s). 5. Với mỗi test theo `Order` (Run: chỉ test mẫu): chạy dưới `brik-runner`, Job (RAM bài, 1 process, CPU backstop), wall-clock = `TimeLimitMs + 200 ms`, đọc output ≤ 1 MB. 6. Chuẩn hóa và so sánh output (BR-23); dừng ở test sai đầu tiên. 7. `Submission.Complete(verdict, …)`, lưu; Kind = Submit → `SubmissionJudgedEvent` cập nhật thống kê (F-35). 8. Dọn slot, trả slot trong `finally` |
| Luồng thay thế | A1 (bước 1): worker khác claim trước (xung đột RowVersion) → bỏ qua submission đó. A2: không có slot trống → chờ vòng poll sau. A3: chưa cấu hình runner → chạy DEMO MODE (UC-14) |
| Ngoại lệ | E1: compile thất bại → CE, `CompileOutput` cắt ≤ 4 KB, bỏ đường dẫn. E2: hết giờ → `TerminateJobObject`, TLE. E3: exit ≠ 0, đỉnh RAM ≥ 90% → MLE. E4: exit ≠ 0 → RE. E5: output bị cắt hoặc khác → WA, ghi `FailedSampleOrder` nếu là test mẫu. E6: gán Job thất bại hoặc exception bất kỳ → kill process, IE, log; worker tiếp tục. E7: `Submission.Complete` ném `DomainException(Submission.InvalidResult)` vì kết quả không nhất quán (BR-09) → JudgeService ghi log rồi gọi lại `Complete(InternalError, 0, 0, null, null, null, now)`; submission thành `Completed`/IE, không kẹt ở `Running` |
| Hậu điều kiện | Submission `Completed` với đúng một verdict; slot sạch |
| Business rule | BR-08, BR-09, BR-10, BR-11, BR-12, BR-22, BR-23, BR-24, BR-25 |
| Yêu cầu liên quan | F-24, F-25, F-26, F-35, NF-06, NF-10, NF-11, NF-12, NF-14, NF-15, NF-16, NF-27 – NF-30 |

##### UC-08 Xem kết quả submission

| Mục | Nội dung |
|---|---|
| Actor chính | User (chủ submission), Admin |
| Quyền dữ liệu | User: chỉ submission có `UserId` = mình; Admin: mọi submission; chỉ đọc |
| Trang | `/Submissions/Detail.aspx?id=` |
| Mô tả | Theo dõi trạng thái chấm và xem kết quả |
| Tiền điều kiện | Đã đăng nhập |
| Kích hoạt | Chuyển tới từ UC-06; liên kết từ UC-09 hoặc `/Admin/Submissions.aspx` |
| Luồng chính | 1. Mở trang. 2. Code-behind parse `id`, gọi `ISubmissionQueries.GetDetailAsync`. 3. Service kiểm tra chủ sở hữu/Admin. 4. Hiển thị tên bài, ngôn ngữ, code (mã hóa), trạng thái. 5. Khi chưa xong: "Đang chấm…", Timer 2 s gọi lại bước 2 trong UpdatePanel. 6. Khi xong: badge verdict, test qua/tổng, runtime, % nhanh hơn (Submit AC), test mẫu sai đầu tiên hoặc thông báo CE; Timer tắt |
| Luồng thay thế | A1 (bước 6): verdict IE → thông báo chung GĐ-24 |
| Ngoại lệ | E1: `id` không phải số / thiếu → `/NotFound.aspx`. E2: không tồn tại → `/NotFound.aspx`. E3: không phải chủ và không phải Admin → `/NotFound.aspx` (giống E2). E4: Guest → `/Account/Login.aspx?ReturnUrl=…` |
| Hậu điều kiện | Không đổi dữ liệu |
| Business rule | BR-12, BR-19 |
| Yêu cầu liên quan | F-27, F-28, F-30, F-20, NF-07, NF-23, NF-24, NF-26 |

##### UC-09 Xem lịch sử nộp bài

| Mục | Nội dung |
|---|---|
| Actor chính | User |
| Quyền dữ liệu | Chỉ submission `Kind = Submit` của chính mình; tham số `userId` bị bỏ qua |
| Trang | `/Submissions/Default.aspx`, `/Account/Profile.aspx#submissions` |
| Mô tả | Xem lại các lần nộp |
| Tiền điều kiện | Đã đăng nhập |
| Kích hoạt | Liên kết **Bài nộp của tôi** |
| Luồng chính | 1. Mở trang (`/Submissions/Default.aspx` hoặc tab `#submissions` của `/Account/Profile.aspx`). 2. Service lọc theo `ICurrentUser.UserId` và `Kind = Submit` (không gồm lần Chạy thử, GĐ-14), mới nhất trước, phân trang. 3. Hiển thị bài, ngôn ngữ, verdict/trạng thái, runtime, thời điểm (không có cột "Loại"). 4. Bấm một dòng → UC-08 |
| Luồng thay thế | — |
| Ngoại lệ | E1: Guest → `/Account/Login.aspx?ReturnUrl=…`. E2: chưa có submission `Kind = Submit` (kể cả khi đã Chạy thử) → "Bạn chưa nộp bài nào.". E3: `?userId=` của người khác → bị bỏ qua, vẫn hiện của mình |
| Hậu điều kiện | Không đổi dữ liệu |
| Business rule | — |
| Yêu cầu liên quan | F-29, NF-13, NF-24 |

##### UC-10 Tạo/sửa bài

| Mục | Nội dung |
|---|---|
| Actor chính | Admin |
| Quyền dữ liệu | Ghi mọi Problem; chỉ role Admin |
| Trang | `/Admin/ProblemEdit.aspx` (tạo), `/Admin/ProblemEdit.aspx?id=` (sửa) |
| Mô tả | Soạn đề, chữ ký hàm, giới hạn, tag |
| Tiền điều kiện | Đăng nhập với role Admin |
| Kích hoạt | Nút **Tạo bài** / liên kết **Sửa** trên `/Admin/Problems.aspx` |
| Luồng chính | 1. Mở trang. 2. Nhập tiêu đề, slug, đề Markdown, độ khó, tag, chữ ký hàm, time limit, memory limit. 3. Bấm **Lưu**. 4. Service kiểm tra role, validate, kiểm tra slug duy nhất. 5. Tạo `Problem` (Draft) hoặc gọi `Update`. 6. Quay về `/Admin/Problems.aspx` với thông báo "Đã lưu" |
| Luồng thay thế | A1 (bước 2): để trống time/memory limit → dùng mặc định 2000 ms / 256 MB (GĐ-07) |
| Ngoại lệ | E1: slug trùng → "Slug đã tồn tại". E2: slug sai định dạng (BR-03a) → "Slug chỉ gồm a-z, 0-9 và dấu - đơn ở giữa" (GĐ-06). E3: time limit ngoài 1–10.000 ms hoặc memory limit ngoài 1–1.024 MB (BR-03b) → lỗi cạnh trường. E4: chữ ký hàm không đúng BR-24 → "Chữ ký hàm không hợp lệ" (đã chốt 2026-11-29, đóng Q-16). E5: `?id=` không tồn tại → `/NotFound.aspx`. E6: không phải Admin → Guest: `/Account/Login.aspx?ReturnUrl=…`; User đã đăng nhập: về `/` kèm toast "Bạn không có quyền truy cập khu vực quản trị." (UC-13 E2, GĐ-31). E7: sửa chữ ký hàm làm test case hiện có không còn khớp BR-25 → chặn lưu và báo test bị xung đột (Q-31, 2026-12-05) |
| Hậu điều kiện | Problem được lưu, trạng thái không đổi khi sửa |
| Business rule | BR-01, BR-03, BR-03a, BR-03b, BR-24 |
| Yêu cầu liên quan | F-17, F-16, NF-25 |

##### UC-11 Đổi trạng thái bài

| Mục | Nội dung |
|---|---|
| Actor chính | Admin |
| Quyền dữ liệu | Ghi trạng thái mọi Problem; chỉ role Admin |
| Trang | `/Admin/Problems.aspx` (nút **Xuất bản**, **Lưu trữ**, `CommandArgument = Id`) |
| Mô tả | Chuyển Draft → Published → Archived |
| Tiền điều kiện | Đăng nhập Admin |
| Kích hoạt | Nút **Xuất bản** hoặc **Lưu trữ** |
| Luồng chính | 1. Bấm nút trên dòng bài. 2. Service kiểm tra role, nạp Problem theo `CommandArgument`. 3. Gọi `Publish()` hoặc `Archive()`. 4. Lưu, danh sách cập nhật nhãn trạng thái, hiện thông báo thành công |
| Luồng thay thế | — |
| Ngoại lệ | E1: Publish khi thiếu test mẫu hoặc test ẩn → "Bài cần ít nhất 1 test mẫu và 1 test ẩn để xuất bản" (GĐ-08). E2: chuyển trạng thái không hợp lệ (Archived → Published, Archived → Archived, Draft → Archived…) → "Không thể chuyển trạng thái" (`Problem.InvalidTransition`; Archived là trạng thái cuối, đã chốt 2026-11-29). E3: `CommandArgument` bị sửa thành Id không tồn tại → `/NotFound.aspx` |
| Hậu điều kiện | Trạng thái mới; bài Published xuất hiện ở UC-04 |
| Business rule | BR-17 |
| Yêu cầu liên quan | F-18, F-16, NF-25 |

##### UC-12 Quản lý test case

| Mục | Nội dung |
|---|---|
| Actor chính | Admin |
| Quyền dữ liệu | Đọc/ghi mọi TestCase, kể cả test ẩn; chỉ role Admin |
| Trang | `/Admin/TestCases.aspx?problemId=` |
| Mô tả | Thêm, sửa, xóa test mẫu/ẩn |
| Tiền điều kiện | Đăng nhập Admin; bài tồn tại |
| Kích hoạt | Liên kết **Test case** trên `/Admin/Problems.aspx` |
| Luồng chính | 1. Mở trang, thấy danh sách test theo `Order` với nhãn Mẫu/Ẩn. 2. Nhập input, expected output, Order, chọn "Ẩn" nếu cần, bấm **Thêm**. 3. Service gọi `Problem.AddTestCase(...)`, lưu. 4. Sửa: bấm **Sửa**, đổi nội dung, **Lưu**. 5. Xóa: bấm **Xóa** (xác nhận) |
| Luồng thay thế | — |
| Ngoại lệ | E1: Order trùng → "Thứ tự đã tồn tại". E2: input hoặc expected rỗng/chỉ khoảng trắng → lỗi cạnh trường (BR-03c, đã chốt 2026-11-29). E3: tổng request > 1 MB → trang lỗi, không lưu (GĐ-28); mỗi trường input/expected > 1.000.000 ký tự hoặc sai định dạng BR-25 → bị `TestCaseFormatValidator` từ chối khi được gắn vào service (Q-31, T30). E4: xóa test làm bài Published vi phạm BR-17 → "Bài đã xuất bản cần ít nhất 1 test mẫu và 1 test ẩn" (GĐ-08). E5: `problemId` không tồn tại hoặc Id test không thuộc bài → `/NotFound.aspx` |
| Hậu điều kiện | Bộ test cập nhật; submission sau đó dùng bộ test mới (chấm lại bài cũ: Q-19) |
| Business rule | BR-03c, BR-17, BR-18, BR-19, BR-25 |
| Yêu cầu liên quan | F-19, F-20, NF-25, NF-33 |

##### UC-13 Truy cập trang được bảo vệ

| Mục | Nội dung |
|---|---|
| Actor chính | Guest, User |
| Quyền dữ liệu | Xem 1.3.3 |
| Trang | `/Admin/*.aspx`, `/Submissions/*.aspx`, `/Account/Profile.aspx`, `/Account/ChangePassword.aspx` → `/Account/Login.aspx` (Guest); `/Admin/*.aspx` → `/` kèm toast cảnh báo (User đã đăng nhập, `Role = User`) |
| Mô tả | Hệ thống chặn truy cập trái phép bằng Forms Authentication + `<location>` + kiểm tra ở service |
| Tiền điều kiện | — |
| Kích hoạt | Mở URL trực tiếp hoặc qua liên kết |
| Luồng chính | 1. Request tới trang được bảo vệ. 2. UrlAuthorization kiểm tra `<location>`. 3. Đủ quyền → trang xử lý bình thường; service kiểm tra lại role/chủ sở hữu |
| Luồng thay thế | — |
| Ngoại lệ | E1: Guest → `/Account/Login.aspx?ReturnUrl=<trang gốc>`. E2 (đã chốt 2026-12-04, GĐ-31): User đã đăng nhập, `Role = User`, mở `/Admin/...` → chuyển về trang chủ `/`, toast cảnh báo "Bạn không có quyền truy cập khu vực quản trị." (`Flash.Set(Context, FlashType.Warning, …)`, hiện một lần), không thấy dữ liệu Admin. E3: vượt qua lớp `<location>` (cấu hình sai) nhưng service phát hiện thiếu role → Forbidden → `/NotFound.aspx` |
| Hậu điều kiện | Không lộ dữ liệu |
| Business rule | BR-21 |
| Yêu cầu liên quan | F-05, F-09, NF-24, NF-25 |

##### UC-14 Khởi động worker và khôi phục job kẹt

| Mục | Nội dung |
|---|---|
| Actor chính | System/Judge (người vận hành khởi động bằng F5 *Multiple startup projects*) |
| Quyền dữ liệu | Ghi trạng thái các Submission `Running` |
| Trang | Kết quả quan sát trên `/Submissions/Detail.aspx?id=` (job kẹt cuối cùng có verdict); console của worker |
| Mô tả | Worker khởi động an toàn sau khi bị tắt giữa chừng |
| Tiền điều kiện | DB truy cập được |
| Kích hoạt | Khởi động `BRIK.JudgeWorker` |
| Luồng chính | 1. Đọc `App.config` (`Judge:*`) và file bí mật. 2. Có `Judge:RunnerUser` → dùng `brik-runner`. 3. `RequeueRunningAsync`: mọi `Running` → `Pending`; in "Requeued N stuck submission(s)." nếu N > 0. 4. Vào vòng poll (UC-07) |
| Luồng thay thế | A1 (bước 2): không có `Judge:RunnerUser` → in "DEMO MODE: submissions run as <current user>" rồi tiếp tục |
| Ngoại lệ | E1: không kết nối được DB → hành vi chưa xác định (Q-29). E2: thiếu toolchain trong `C:\brik-judge\` → submission ngôn ngữ đó nhận IE (Q-29) |
| Hậu điều kiện | Không còn submission kẹt ở `Running` |
| Business rule | BR-08 |
| Yêu cầu liên quan | F-31, F-32, NF-19, NF-43 |

##### UC-15 Khởi tạo dữ liệu demo

| Mục | Nội dung |
|---|---|
| Actor chính | Admin (với vai trò người vận hành), System |
| Quyền dữ liệu | Ghi toàn bộ DB khi migrate |
| Trang | Kết quả quan sát trên `/Problems/Default.aspx` (bài mẫu) và `/Account/Login.aspx` (đăng nhập `admin`) |
| Mô tả | Tạo DB và dữ liệu mẫu để demo |
| Tiền điều kiện | Đã cấu hình `ConnectionStrings.config`, `AppSettings.secrets.config` (`Seed:AdminPassword`) |
| Kích hoạt | `Update-Database -ProjectName BRIK.Infrastructure -StartUpProjectName BRIK` |
| Luồng chính | 1. Chạy migration. 2. `DbSeeder.Seed`: thêm tag nếu chưa có; thêm `admin` (Role Admin, mật khẩu băm) nếu chưa có; thêm bài mẫu (ví dụ "Two Sum") kèm test mẫu và test ẩn, Publish. 3. Mở `/Problems/Default.aspx` thấy bài mẫu |
| Luồng thay thế | A1: chạy lại lần 2 → không sinh bản ghi trùng (idempotent) |
| Ngoại lệ | E1: thiếu `Seed:AdminPassword` → không tạo admin, ghi cảnh báo "Seed:AdminPassword not set; admin user not created."; đăng nhập `admin` thất bại theo UC-02 E1 |
| Hậu điều kiện | DB có dữ liệu demo |
| Business rule | BR-01, BR-02, BR-17 |
| Yêu cầu liên quan | F-46, NF-31, NF-42 |

#### 3.9.3 Ánh xạ trang → use case

| Trang | UC |
|---|---|
| `/Default.aspx` | UC-03, UC-04, UC-13 (E2) |
| `/Problems/Default.aspx` | UC-04, UC-15 |
| `/Problems/Detail.aspx` | UC-05, UC-06 |
| `/Submissions/Default.aspx` | UC-09, UC-13 |
| `/Submissions/Detail.aspx` | UC-06, UC-07, UC-08, UC-14 |
| `/Account/Register.aspx` | UC-01 |
| `/Account/Login.aspx` | UC-02, UC-13, UC-15 |
| `/Admin/Problems.aspx` | UC-11, UC-13 |
| `/Admin/ProblemEdit.aspx` | UC-10 |
| `/Admin/TestCases.aspx` | UC-12 |
| `/Leaderboard.aspx`, `/Account/Profile.aspx`, `/Account/ChangePassword.aspx`, `/Admin/Tags.aspx`, `/Admin/Users.aspx`, `/Admin/Submissions.aspx` | Yêu cầu Should/Could, chưa có UC chi tiết (đặc tả bằng AC trong 3.2) |

---

## 4. Kiểm chứng (Verification)

Phương pháp theo ISO 29148: **I** = Inspection (rà soát code/cấu hình/tài liệu), **A** = Analysis (phân tích, đo, tính toán), **D** = Demonstration (trình diễn trên giao diện), **T** = Test (unit/integration/checklist thủ công). Tên test và checklist là **dự kiến**; checklist nằm ở `docs/testing/manual-checklist-<module>.md`.

### 4.1 Yêu cầu chức năng

| Yêu cầu | Phương pháp | Test / checklist dự kiến |
|---|---|---|
| F-01 | T, D | `AccountServiceTests.Register_*` (trùng tên/email, Role luôn User); `UserTests.Register_*`; checklist account #Đăng ký |
| F-02 | T, D | `AccountServiceTests.Login_*`; `FormsAuthSessionTests.SafeReturnUrl_*`; checklist account #Đăng nhập |
| F-03 | D | Checklist account #Ghi nhớ đăng nhập (đóng/mở trình duyệt) |
| F-04 | D | Checklist account #Đăng xuất |
| F-05 | T, I, D | Service Admin với `ICurrentUser` role User → Forbidden; rà `<location>` trong `Web.config`; checklist security #Truy cập trái phép: (a) Guest mở `/Admin/Problems.aspx` → `/Account/Login.aspx?ReturnUrl=…`; (b) User `Role = User` mở `/Admin/Users.aspx` → về `/`, thấy toast "Bạn không có quyền truy cập khu vực quản trị." một lần, tải lại `/` không còn toast (GĐ-31) |
| F-06 | T, D | `AccountQueriesTests.GetProfile_UsesCurrentUser`; checklist account #Hồ sơ |
| F-07 | T, D | `AccountServiceTests.ChangePassword_*`; checklist |
| F-08 | T | `UserTests.RegisterFailedLogin_FifthFailure_Locks15Minutes`; `AccountServiceTests.Login_RateLimitedByIp` |
| F-09 | T, D | `AccountServiceTests.Login_LockedUser_Fails`; checklist khóa phiên đang mở |
| F-10 | T, D | `ProblemReadStoreTests.Search_*` (`Category=Database`); checklist problems #Lọc/tìm/phân trang |
| F-11 | T | `ProblemReadStoreTests.Search_SolvedAndAttempted_PerUser` |
| F-12 | T | `ProblemReadStoreTests.AcceptanceRate_IgnoresRun` |
| F-13 | T, D | `ProblemQueriesTests.GetBySlug_DraftReturnsNotFound`; `SafeMarkdownRendererTests.StripsScript`; checklist |
| F-14 | T, D | `CodeTemplateGeneratorTests` (3 ngôn ngữ); checklist editor với `vector<int>` |
| F-15 | D | Checklist trang chủ |
| F-16 | D | Checklist admin #Danh sách bài |
| F-17 | T, D | `ProblemAdminServiceTests.Create_DuplicateSlug_Conflict`; `ProblemTests.Create_*`; checklist |
| F-18 | T, D | `ProblemTests.Publish_WithoutHiddenTest_Throws`, `Archive_*`; checklist |
| F-19 | T, D | `ProblemTests.AddTestCase_DuplicateOrder_Throws`; `TestCaseConfigurationTests` (`Category=Database`); checklist |
| F-20 | T, I | `ProblemQueriesTests.Detail_ExcludesHiddenTests`; `SubmissionQueriesTests.Detail_NoHiddenInputExpected`; checklist chuỗi đánh dấu |
| F-21 | T, D | `SubmissionServiceTests.Submit_*` (rỗng, > 65.536, chưa Published, chưa đăng nhập); `SubmissionTests.Create_*`; checklist |
| F-22 | T | `JudgeServiceTests.Run_UsesSampleTestsOnly`; `SubmissionTests.Complete_Run_RaisesNoEvent` |
| F-23 | T | `SubmissionServiceTests.Submit_SixthWithinMinute_TooManyRequests` (đồng hồ giả `IClock`) |
| F-24 | T | `SqlJudgeQueueTests.ClaimPending_*` (`Category=Database`); `LocalProcessCodeRunnerTests` (`Category=Judge`) |
| F-25 | T | `JudgeServiceTests` (bảng verdict với `ICodeRunner` giả); `JudgeIntegrationTests` (`Category=Judge`: AC/WA/TLE/MLE/RE/CE mỗi ngôn ngữ) |
| F-26 | T | `OutputNormalizerTests`; `OutputComparerTests` (đề xuất, T23: sai số `double`, output không parse được) |
| F-27 | D, I | Checklist submissions #Tự cập nhật (DevTools Network); rà `Interval="2000"` |
| F-28 | T, D | `SubmissionQueriesTests.GetDetail_OtherUser_NotFound`, `_Admin_Succeeds`; checklist IDOR |
| F-29 | T, D | `SubmissionQueriesTests.GetMine_OnlyCurrentUser`, `SubmissionQueriesTests.GetMine_ExcludesRunSubmissions` (dự kiến); checklist |
| F-30 | T | `SubmissionQueriesTests.FasterThanPercent_*` |
| F-31 | T, D | `SubmissionTests.Requeue_*`; `SqlJudgeQueueTests.RequeueRunning_*`; demo tắt/bật worker |
| F-32 | D, I | Chạy worker không có `Judge:RunnerUser`, đọc console; rà code khởi động |
| F-33 | T, D | `AccountQueriesTests.Statistics_*` (`Category=Database`, chỉ tính Submit); checklist hồ sơ |
| F-34 | T, D | `LeaderboardQueriesTests.Points_CountOncePerProblem`, `_TieBreak`; checklist |
| F-35 | T | `SubmissionTests.Complete_Submit_RaisesJudgedEvent` |
| F-36 | D | Checklist comments #Xem |
| F-37 | T, D | `CommentServiceTests.Post_NotSolved_Forbidden` |
| F-38 | T | `CommentTests.Reply_ToReply_Throws` |
| F-39 | T, D | `CommentServiceTests.Delete_OtherUsersComment_NotFound`; checklist sửa `CommandArgument` |
| F-40 | — | Won't (đã chốt 2026-11-29): không kiểm chứng |
| F-41 | T, D | `TagAdminServiceTests.Create_Duplicate_Conflict`; checklist |
| F-42 | T, D | `UserAdminServiceTests.ChangeRole_Self_Fails`, `Lock_*`; checklist |
| F-43 | D | Checklist admin #Submissions |
| F-44 | T | `CommentServiceTests.AdminDelete_AnyComment` |
| F-45 | — | Won't (đã chốt 2026-11-29): không kiểm chứng |
| F-46 | T, D | `DbSeederTests.Seed_Twice_NoDuplicates` (`Category=Database`); demo `Update-Database` |
| F-47 – F-52 | — | Won't: không kiểm chứng trong phiên bản này |

### 4.2 Yêu cầu phi chức năng

| Yêu cầu | Phương pháp | Test / checklist dự kiến |
|---|---|---|
| NF-01 | D | Checklist responsive 375/1366 px trên Chrome, Edge, Firefox |
| NF-02 | I | Rà chuỗi trong `Error`, markup, Validation Controls |
| NF-03 | I, T | Rà mọi form có validator + unit test service với input sai |
| NF-04 | D | Checklist trang kết quả |
| NF-05 | D | Đếm thao tác trong checklist nộp bài |
| NF-06 | A, T | Log timestamp claim; `JudgeWorkerTests.PollInterval` |
| NF-07 | I, D | Rà markup Timer; DevTools |
| NF-08 | A, T | Seed 1.000 bài, đo p95 bằng Stopwatch log (100 request) |
| NF-09 | I | Đo `__VIEWSTATE` trong nguồn trang |
| NF-10 | A, T | `Category=Judge`, đo 10 lần/ngôn ngữ |
| NF-11 | I, T | Rà `App.config`; `SlotPoolTests` |
| NF-12 | I, T | Rà `LocalSandboxSession`; `Category=Judge` compile treo → CE/IE sau 20 s |
| NF-13 | T | `ProblemQueriesTests.Search_CapsAt100` |
| NF-14 | T, D | `JudgeServiceTests.RunnerThrows_InternalError`, `JudgeServiceTests.InconsistentResult_FallsBackToInternalError` (BR-09); demo bộ code "độc hại" |
| NF-15 | T | `SqlJudgeQueueTests.TwoWorkers_NoDoubleClaim` (`Category=Database`) |
| NF-16 | T, I | `SlotPoolTests`; rà `finally` |
| NF-17 | T, I | Checklist error page; rà `customErrors` |
| NF-18 | D, A | Demo 60 phút, đọc log |
| NF-19 | D | Tắt worker, nộp 3 bài, bật lại |
| NF-20 | I, T | `Pbkdf2PasswordHasherTests` |
| NF-21 | I, D | Rà `Web.config`; DevTools Cookies |
| NF-22 | I, T | Rà `Site.Master`; checklist replay postback |
| NF-23 | I, T | `security-scan.ps1`, `check-architecture.ps1`; payload XSS trong checklist |
| NF-24 | T | Unit test NotFound cho mọi service nhận Id; checklist IDOR |
| NF-25 | I, T | Rà `Web.config`; unit test role |
| NF-26 | T, I | Unit test DTO; checklist chuỗi đánh dấu |
| NF-27 | I | `check-architecture.ps1`; rà reference `BRIK.csproj` |
| NF-28 | T | `local-sandbox-smoke-test.ps1` (không tài khoản); `Category=Judge` |
| NF-29 | T | `local-sandbox-smoke-test.ps1 -RunnerUser brik-runner` (người dùng tự chạy); bảng [TM §Test case bảo mật] |
| NF-30 | T | `Category=Judge`: output 50 MB → WA; CE không chứa `C:\brik-judge` |
| NF-31 | I | `security-scan.ps1`; rà `.gitignore`, log |
| NF-32 | I, D | Rà `Web.config`; DevTools header |
| NF-33 | I, T | Rà `Web.config`; checklist POST > 1 MB, mở `/ConnectionStrings.config` |
| NF-34 | T | `AccountServiceTests.Register_IgnoresRole` |
| NF-35 | T, D | `FormsAuthSessionTests.SafeReturnUrl_*`; DevTools Session cookie |
| NF-36 | I | `security-scan.ps1`; rà `ProcessRunner`, repository |
| NF-37 | I | `check-architecture.ps1` |
| NF-38 | I | Review `oop-reviewer` |
| NF-39 | A | Báo cáo coverage |
| NF-40 | I | Rà `docs/testing/` |
| NF-41 | I | `docs/design/` bảng ánh xạ pattern |
| NF-42 | D | Cài trên máy sạch theo README |
| NF-43 | I, D | Rà `App.config`; đổi `Judge:Slots` |

---

## 5. Phụ lục

### Phụ lục A. Giả định & phụ thuộc

Trạng thái: **Chờ xác nhận**, hoặc **Đã chốt <ngày>** (người dùng đã xác nhận vào ngày đó, ví dụ 2026-11-29, 2026-12-04). "Đã hiện thực ở Domain" nghĩa là code `BRIK.Domain` đã làm theo giả định, nhưng người dùng chưa xác nhận rõ.

| Mã | Giả định | Lý do / nguồn gợi ý | Ảnh hưởng | Trạng thái |
|---|---|---|---|---|
| GĐ-01 | Mật khẩu tối thiểu 8 ký tự, không yêu cầu thêm độ phức tạp | [CAT §Account]; README không nêu | F-01, F-07, UC-01 | Chờ xác nhận |
| GĐ-02 | Sau đăng ký thành công chuyển tới `/Account/Login.aspx` với thông báo "Đăng ký thành công" (không tự đăng nhập); người đã đăng nhập mở `Register.aspx` được chuyển về trang chủ | Nguồn không nêu | F-01, UC-01 | Chờ xác nhận |
| GĐ-03 | Mọi đăng nhập thất bại (sai mật khẩu, khóa tạm, bị Admin khóa) hiện cùng một thông báo chung | [SEC §2 "thông báo chung"] | F-02, F-08, F-09 | Chờ xác nhận |
| GĐ-04 | Phiên đang mở của user bị khóa bị hủy ở request kế tiếp (kiểm tra trạng thái khóa mỗi request hoặc theo chu kỳ ngắn) | [CAT §Account] | F-09, F-42 | Chờ xác nhận |
| GĐ-05 | Hồ sơ hiển thị: tên đăng nhập, email, tổng điểm, số bài AC theo Easy/Medium/Hard, tỉ lệ AC cá nhân (= Submit AC / tổng Submit); thống kê cá nhân nằm trên `/Account/Profile.aspx` | [CAT §Account]; README chỉ nói "thống kê cá nhân" | F-06, F-33 | Chờ xác nhận |
| GĐ-06 | Slug chỉ gồm `a-z`, `0-9` và `-` đơn ở giữa (không ở đầu/cuối, không liên tiếp), tự trim + chuyển chữ thường, dài ≤ 100; Admin tự nhập, có nút bấm tay *"Tự sinh slug"* phía client (không tự sinh ngầm) | [TPL BR-01], [EF]; quyết định người dùng | F-17, BR-03a | **Đã chốt 2026-11-29; cập nhật 2026-12-05 (T27)** |
| GĐ-07 | Time limit mặc định 2000 ms (khoảng 1–10.000), memory limit mặc định 256 MB (khoảng 1–1.024) | Seeder "Two Sum" [EF], [CAT §NFR]; quyết định người dùng | F-17, BR-03b, BR-22 | **Đã chốt 2026-11-29** |
| GĐ-08 | Chỉ Publish được khi có ≥ 1 test mẫu và ≥ 1 test ẩn; khi bài đã Published thì không cho xóa/sửa test làm vi phạm điều này | [CAT §Problem], [S-RS Bước 6]; README chỉ nói "khai báo test mẫu và test ẩn" | F-18, F-19, BR-17 | Chờ xác nhận (đã hiện thực ở Domain) |
| GĐ-09 | Bài Draft/Archived: không hiện trong danh sách, `Detail.aspx` trả NotFound cho non-Admin, không nộp được; submission cũ vẫn xem được; điểm đã đạt vẫn giữ | Nguồn không nêu | F-13, F-18, F-34 | Chờ xác nhận |
| GĐ-10 | "Ghi nhớ đăng nhập" giữ cookie 14 ngày; "Đã thử" = có ≥ 1 Submit chưa AC (Run không tính) | [SEC §2]; định nghĩa "Đã thử" không có trong nguồn | F-03, F-11 | Chờ xác nhận |
| GĐ-11 | % nhanh hơn: chỉ tính khi submission đang xem là Submit, Completed, Accepted, có `RuntimeMs`. Tập so sánh = các Submit (`Kind = Submit`) Accepted cùng `ProblemId`, cùng `Language`, có `RuntimeMs`, trừ đúng submission đang xem (vẫn tính các Submit AC khác của chính người đó). % = số bài trong tập có `RuntimeMs` lớn hơn hẳn / tổng số bài trong tập × 100, làm tròn 1 chữ số thập phân; bằng nhau không tính là nhanh hơn. Tập rỗng → không hiện %, hiện "Bài AC đầu tiên bằng <ngôn ngữ>". Không thêm index/migration (index `(ProblemId, Verdict)` đủ cho dữ liệu demo) | [R §Tính năng] chỉ nói "các bài nộp khác cùng ngôn ngữ"; quyết định người dùng (T39) | F-30, Q-05 | **Đã chốt 2026-12-07** (T39) |
| GĐ-12 | `RuntimeMs` = thời gian wall-clock lớn nhất trong các test đã chạy | [CAT §Submission "thời gian chạy lớn nhất"] | F-25, F-30 | Chờ xác nhận |
| GĐ-13 | Điểm mỗi bài cộng một lần ở lần Submit AC đầu tiên; hòa điểm xếp theo thời điểm đạt tổng điểm sớm hơn | [CAT §Thống kê] | F-34, BR-13 | Chờ xác nhận |
| GĐ-14 | (a) **Giữ nguyên:** Chạy thử cũng tạo `Submission(Kind = Run)`, được JudgeWorker chấm qua cùng pipeline với Nộp bài (bắt buộc vì chấm bất đồng bộ qua DB); sau khi bấm **Chạy thử** chuyển tới `/Submissions/Detail.aspx?id=`, trang chi tiết của lần chạy thử vẫn xem được qua liên kết đó (quyền theo F-28). (b) **Đổi 2026-12-08:** lịch sử nộp bài của User (`/Submissions/Default.aspx` và tab `#submissions` của `/Account/Profile.aspx`) **chỉ** hiển thị `Kind = Submit`; không còn cột/bộ lọc "Loại" (thay cho giả định cũ "hiển thị cả Run và Submit với cột Loại"). (c) `/Admin/Submissions.aspx` vẫn hiển thị cả Run và Submit. (d) Thống kê, bảng xếp hạng, % nhanh hơn vốn chỉ tính Submit (BR-10, GĐ-11), không đổi. **Hiện trạng code (2026-12-08):** `Controls/SubmissionHistoryTable.ascx` chưa theo (b) | [SBX "dùng chung pipeline"], [CT §5]; quyết định người dùng 2026-12-08 | F-22, F-29, F-43, UC-09 | **Đã xác nhận (2026-12-08)** |
| GĐ-15 | Rate limit 5 lần/phút tính chung Run và Submit | [CT §5 `CountSinceAsync` đếm mọi submission] | F-23, BR-07 | Chờ xác nhận |
| GĐ-16 | ~~Mỗi user like một bình luận tối đa 1 lần; bấm lại để bỏ like~~ | Nguồn chỉ nói "like" | F-40 | **Đã chốt 2026-11-29: không áp dụng** (F-40 Won't, không có `CommentLike`) |
| GĐ-17 | Nội dung bình luận không rỗng, ≤ 2000 ký tự (sau trim), văn bản thuần (không Markdown); `Tag.Name` ≤ 50 ký tự | Nguồn không nêu; quyết định người dùng | F-37, F-41, BR-03 | **Đã chốt 2026-11-29** |
| GĐ-18 | Admin không tự khóa và không tự hạ vai trò của chính mình | Nguồn không nêu | F-42 | Chờ xác nhận |
| GĐ-19 | Guest thấy đề và hàm mẫu trên `Detail.aspx`; nút nộp thay bằng liên kết "Đăng nhập để nộp bài" | [R §Sơ đồ trang "nộp bài cần đăng nhập"] | F-14, F-21, UC-05 | Chờ xác nhận |
| GĐ-20 | Ngưỡng hiệu năng NF-08 (p95 ≤ 500 ms, 1.000 bài), NF-09 (ViewState ≤ 10 KB), NF-10 (verdict ≤ 10 s, ≤ 20 test) lấy từ template/catalog | [TPL], [CAT §NFR] | NF-08 – NF-10 | Chờ xác nhận |
| GĐ-21 | Coverage Domain + Application ≥ 70% | [TPL NF-06] | NF-39 | Chờ xác nhận |
| GĐ-22 | Trình duyệt hỗ trợ: Chrome, Edge, Firefox bản mới nhất; độ rộng 375–1920 px | [CAT §NFR] | NF-01 | Chờ xác nhận |
| GĐ-23 | Máy demo: Windows 10/11 x64, ≥ 4 lõi logic, ≥ 8 GB RAM (đủ 4 slot × 256 MB + compile 1 GB + VS + SQL) | Suy ra từ NF-11, NF-12 | 3.1.2, NF-11 | Chờ xác nhận |
| GĐ-24 | Verdict Internal Error hiển thị "Lỗi hệ thống khi chấm, vui lòng nộp lại", không chi tiết, không tính điểm và không tính "Đã thử" | [SBX "không lộ chi tiết cho user"]; README chỉ liệt kê 6 verdict | F-25, UC-08 | Chờ xác nhận |
| GĐ-25 | Giá trị query string không hợp lệ (ví dụ `difficulty=Abc`) bị bỏ qua như không lọc | Nguồn không nêu | F-10, UC-04 | Chờ xác nhận |
| GĐ-26 | Tiêu chí độ bền worker: 60 phút liên tục, ≥ 200 submission | Nguồn không nêu số | NF-18 | Chờ xác nhận |
| GĐ-27 | Được phép thêm NuGet Markdig + HtmlSanitizer (README đã nêu Markdig) | [R §Bảo mật], [SEC §6], [C §Không làm "hỏi trước"] | F-13, NF-23 | Chờ xác nhận |
| GĐ-28 | Không có giới hạn độ dài riêng cho input/expected của một test ở Domain/DB; kích thước bị chặn bởi giới hạn request 1 MB của cả form. **Điều chỉnh 2026-12-01 (T09):** Application giới hạn mỗi trường ≤ 1.000.000 ký tự (BR-25(d)) | [SEC §1 `maxRequestLength`]; quyết định người dùng | F-19, NF-33, BR-03, BR-03c, BR-25 | **Đã chốt 2026-11-29, điều chỉnh 2026-12-01** |
| GĐ-29 | "64KB" được hiểu là 65.536 **ký tự** (`string.Length`), theo `Submission.MaxSourceLength` | [CT §2] | F-21, BR-04 | Chờ xác nhận (đã hiện thực ở Domain) |
| GĐ-30 | Đổi ngôn ngữ trong editor thay nội dung bằng hàm mẫu của ngôn ngữ mới sau khi người dùng xác nhận (hộp thoại confirm) nếu code đã bị sửa | Nguồn không nêu | F-14, NF-05 | Chờ xác nhận |
| GĐ-31 | Truy cập `/Admin/*` khi không đủ quyền: (a) Guest → `/Account/Login.aspx?ReturnUrl=…` (giữ nguyên F-05 AC1); (b) User đã đăng nhập, `Role = User` → chuyển về trang chủ `/` kèm toast cảnh báo "Bạn không có quyền truy cập khu vực quản trị.", không thấy dữ liệu Admin (thay cho hành vi cũ "chuyển tới `/Account/Login.aspx`"); (c) vẫn chặn hai lớp: `Web.config` `<location path="Admin">` + kiểm role ở Application service (F-05 AC3 giữ nguyên). Thông báo dùng cơ chế toast chung: server `Flash.Set(Context, FlashType, message)` (một lần, sống qua redirect), client `BRIK.toast(message, type)`. **Hiện trạng code (2026-12-04): đã hiện thực** — `Account/Login.aspx.cs` đặt `Flash.Set(Warning)` rồi chuyển về `/` khi User đã đăng nhập bị chuyển từ `/Admin`; panel `pnlAccessDenied` đã bỏ | Quyết định người dùng 2026-12-04; code: `Common/Flash.cs`, `Controls/FlashMessage.ascx`, `Account/Login.aspx(.cs)`, `Web.config` | F-05 (AC2), F-16 (AC2), UC-10 (E6), UC-13 (E2), 3.1.1, NF-25 | **Đã chốt 2026-12-04** (người dùng xác nhận) |
| GĐ-32 | Đổi mật khẩu (F-07) chỉ thực hiện ở tab **Cài đặt** của `/Account/Profile.aspx` (`#settings`). `/Account/ChangePassword.aspx` được giữ làm URL cũ và chỉ chuyển hướng tới `/Account/Profile.aspx#settings` (vẫn chặn Guest bằng `<location>`), không còn form riêng | Quyết định người dùng 2026-12-04; code: `Account/ChangePassword.aspx.cs`, `Account/Profile.aspx(.cs)` | F-07, 3.1.1 | **Đã chốt 2026-12-04** (người dùng xác nhận) |

**Phụ thuộc:**

| Mã | Phụ thuộc | Ảnh hưởng nếu thiếu |
|---|---|---|
| PT-01 | Người vận hành chạy `setup-local-judge.ps1` bằng PowerShell Administrator và copy toolchain vào `C:\brik-judge\` | Worker chạy DEMO MODE; NF-29 không đạt |
| PT-02 | SQL Server LocalDB có sẵn | Không chạy được web, worker, test `Category=Database` |
| PT-03 | Chứng chỉ HTTPS phát triển của IIS Express | Cookie `Secure` không gửi được |
| PT-04 | Đề bài/rubric giảng viên (chưa có) | MoSCoW có thể phải xếp lại |

### Phụ lục B. Câu hỏi mở

| # | Câu hỏi | Ảnh hưởng tới | Người trả lời |
|---|---|---|---|
| Q-01 | Có đề bài/rubric của giảng viên không? Các mục bắt buộc chấm điểm là gì? (MoSCoW hiện chỉ dựa trên README và skill) | Toàn bộ ưu tiên | Người dùng / giảng viên |
| Q-02 | Chính sách mật khẩu: độ dài tối thiểu, có yêu cầu chữ hoa/số/ký tự đặc biệt? | F-01, F-07, GĐ-01 | Người dùng |
| Q-03 | "Thống kê cá nhân" gồm những chỉ số nào, hiển thị ở trang nào? ~~Có lưu bảng thống kê riêng hay tính trực tiếp?~~ **Phần lưu trữ đã chốt 2026-11-29: tính trực tiếp từ `Submissions`, không có bảng riêng.** Phần chỉ số và trang hiển thị vẫn mở (xem GĐ-05) | F-06, F-33 | Người dùng |
| Q-04 | Định nghĩa "Đã thử": có tính Run không? Có bộ lọc danh sách theo trạng thái Đã giải/Chưa giải không (catalog có, README không)? | F-10, F-11 | Người dùng |
| Q-05 | ~~"% nhanh hơn" tính trên tập nào: mọi Submit hay chỉ Submit AC, cùng bài hay toàn hệ thống, có tính bài của chính mình không?~~ **Đã chốt 2026-12-07 (T39): chỉ Submit AC có `RuntimeMs`, cùng bài, cùng ngôn ngữ; loại đúng submission đang xem, vẫn tính các Submit AC khác của chính người đó; đếm `RuntimeMs` lớn hơn hẳn, làm tròn 1 chữ số; tập rỗng hiện "Bài AC đầu tiên bằng <ngôn ngữ>" (GĐ-11, F-30).** | F-30, GĐ-11 | — |
| Q-06 | Leaderboard: mỗi bài tính một lần? Tiêu chí hòa điểm? Bài Archived còn tính điểm? Có hiển thị số bài theo độ khó không? | F-34, BR-13 | Người dùng |
| Q-07 | Bài Archived còn xem/nộp được không? ~~Có chuyển Archived → Published/Draft được không?~~ **Đã chốt 2026-11-29: Archived là trạng thái cuối, không mở lại; sửa nội dung được ở mọi trạng thái (BR-17).** Còn mở: Archived còn xem được qua `Detail.aspx` không (hiện theo GĐ-09: NotFound cho non-Admin), Admin có xem trước bài Draft trên `Detail.aspx` không? | F-13, F-18, GĐ-09 | Người dùng |
| Q-08 | Có cần chức năng xóa bài (xóa mềm `IsDeleted` như template EF) không? | F-16 – F-18 | Người dùng |
| Q-09 | ~~Like: mỗi user 1 like? Có bỏ like? Có like bình luận của chính mình? Like cả trả lời?~~ **Đã chốt 2026-11-29: không làm like (F-40 Won't).** | F-40, GĐ-16 | — |
| Q-10 | Xóa bình luận có trả lời: xóa cả cây hay hiển thị "Bình luận đã bị xóa"? Sửa bình luận có giới hạn thời gian, có hiện "đã sửa"? (Domain hiện có: xóa mềm `IsDeleted` không đụng tới trả lời con; `EditedAt` ghi thời điểm sửa; không giới hạn thời gian sửa. Cách **hiển thị** vẫn cần người dùng chốt) | F-39, F-44 | Người dùng |
| Q-11 | Khi Admin khóa tài khoản: phiên đang mở có bị hủy ngay? Thông báo khi đăng nhập là chung hay "Tài khoản đã bị khóa"? | F-09, GĐ-03, GĐ-04 | Người dùng |
| Q-12 | Admin có được tự hạ quyền/tự khóa? Có bắt buộc luôn còn ≥ 1 Admin? (Domain `User.Lock`/`ChangeRole` không chặn cả hai; nếu cần thì kiểm ở Application) | F-42, GĐ-18 | Người dùng |
| Q-13 | "64KB" là 65.536 ký tự hay 65.536 byte UTF-8? | F-21, BR-04, GĐ-29 | Người dùng |
| Q-14 | ~~Khoảng hợp lệ của time limit và memory limit khi Admin khai báo?~~ **Đã chốt 2026-11-29: TimeLimitMs 1–10.000 (mặc định 2000), MemoryLimitMb 1–1.024 (mặc định 256) — BR-03b.** | F-17, BR-22 | — |
| Q-15 | ~~Kích thước tối đa input/expected của mỗi test? Expected output rỗng có hợp lệ?~~ **Đã chốt 2026-11-29: Input và ExpectedOutput đều không được rỗng/chỉ khoảng trắng; không giới hạn độ dài mỗi test (chỉ giới hạn request 1 MB) — BR-03c, GĐ-28.** | F-19, GĐ-28 | — |
| Q-16 | ~~Chữ ký hàm hỗ trợ những kiểu nào? Định dạng input/output của test?~~ **Đã chốt 2026-11-29: JSON `{name, params[{name,type}], returns}`; kiểu int, long, double, bool, string, int[], string[] (BR-24); input mỗi dòng một giá trị JSON theo thứ tự params, expected là một giá trị JSON (BR-25); một parser duy nhất ở Application.** | F-14, F-17, F-19, F-24 | — |
| Q-17 | Trang chủ "bài nổi bật" chọn theo tiêu chí nào (Admin đánh dấu, mới nhất, nhiều lượt nộp)? | F-15 | Người dùng |
| Q-18 | Chạy thử có cho nhập input tùy chỉnh không, hay chỉ test mẫu? | F-22 | Người dùng |
| Q-19 | `/Admin/Submissions.aspx` cần lọc theo gì? Admin có chức năng chấm lại (rejudge) khi sửa test không? | F-43, UC-12 | Người dùng |
| Q-20 | Có cần editorial/lời giải mẫu không? | F-50 | Người dùng |
| Q-21 | ~~Audit log có bắt buộc không? Nếu có, xem ở trang nào?~~ **Đã chốt 2026-11-29: không làm audit log (F-45 Won't).** | F-45 | — |
| Q-22 | Giảng viên có yêu cầu ngưỡng hiệu năng cụ thể không? | NF-08 – NF-10, GĐ-20 | Người dùng / giảng viên |
| Q-23 | Có cần quên mật khẩu/xác nhận email không? (cần SMTP, hiện Out of scope) | Phạm vi | Người dùng |
| Q-24 | Internal Error hiển thị thế nào với người dùng và có tính "Đã thử" không? | F-25, GĐ-24 | Người dùng |
| Q-25 | ~~Lịch sử nộp bài có hiển thị cả lần Chạy thử không?~~ **Đã trả lời 2026-12-08: Không. Lịch sử của User (`/Submissions/Default.aspx`, `/Account/Profile.aspx#submissions`) chỉ hiển thị `Kind = Submit`, không có cột/bộ lọc "Loại"; lần Chạy thử vẫn tạo `Submission(Kind = Run)`, vẫn xem được trang chi tiết qua liên kết sau khi bấm Chạy thử; Admin vẫn thấy cả Run và Submit (GĐ-14, F-29).** | F-29, GĐ-14 | — |
| Q-26 | Có yêu cầu kiểm tra phiên bản thư viện (Bootstrap, CodeMirror, NuGet) có lỗ hổng đã biết không (OWASP A06)? | 3.7 | Người dùng |
| Q-27 | Phiên bản chuẩn ngôn ngữ dùng để chấm: C++ (C++17/20?), C# (phiên bản ngôn ngữ của `csc` trong toolchain)? | F-24, F-25 | Người dùng |
| Q-28 | Xóa tag đang được bài sử dụng: chặn hay gỡ khỏi bài? | F-41 | Người dùng |
| Q-29 | Worker xử lý thế nào khi mất kết nối DB hoặc thiếu toolchain của một ngôn ngữ (retry, dừng, IE)? | UC-14, NF-14 | Người dùng |
| Q-31 | ~~Khi Admin lưu test case, service có kiểm tra Input/ExpectedOutput đúng BR-25 (đủ số dòng, mỗi dòng parse được JSON đúng kiểu tham số, expected đúng kiểu `returns`) và báo lỗi cạnh trường không, hay chỉ phát hiện lúc chấm (khi đó submission nhận IE)? Khi sửa chữ ký hàm của bài đã có test thì xử lý thế nào?~~ **Đã chốt 2026-12-05 (T27): phương án (1). (a) Khi Admin lưu test case (gắn ở T30), service dùng `TestCaseFormatValidator` kiểm tra `Input` và `ExpectedOutput` theo BR-25; (b) Khi Admin sửa chữ ký hàm trên `/Admin/ProblemEdit.aspx` (T27) mà nội dung chữ ký thay đổi trên bài đã có test case, service kiểm tra toàn bộ test hiện có bằng `TestCaseFormatValidator` và chặn lưu nếu có test không khớp.** | F-17, F-19, UC-10, UC-12 | — |
| Q-32 | ~~Output kiểu `double` so thế nào giữa 3 ngôn ngữ (C#, Python 3, C++ in số thực khác nhau, ví dụ `0.1+0.2`, `1.0` vs `1`, số mũ): (a) so theo chuỗi sau BR-23 như các kiểu khác, yêu cầu driver mỗi ngôn ngữ in cùng một định dạng; hay (b) parse output và ExpectedOutput thành giá trị JSON rồi so có sai số (ví dụ tuyệt đối/tương đối 1e-6)? Cần chốt trước T23~~ **Đã chốt 2026-12-04: phương án (b). Khi `returns` là `double`, parse output và ExpectedOutput thành số, Accept khi \|a − b\| ≤ 1e-6 · max(1, \|b\|); output không parse được → Wrong Answer. Kiểu khác vẫn so chuỗi sau BR-23. Driver in `double` dạng round-trip. Hiện thực: `OutputComparer` ở Application (T23) — BR-25.** | F-24, F-26, BR-23, BR-25 | — |
| Q-30 | Thống kê đã tính trực tiếp từ `Submissions` (không có bảng riêng). Vậy handler của `SubmissionJudgedEvent` làm gì để pattern Domain Event (DC-20, NF-41) vẫn có ý nghĩa: (a) chỉ ghi log "đã chấm xong", (b) xóa cache leaderboard/thống kê nếu có cache, (c) không có handler (chỉ giữ event trong Domain)? | F-35, DC-20, NF-41 | Người dùng |
| Q-33 | Khối "bài nộp gần đây" trên tab Tổng quan của `/Account/Profile.aspx` (`rptRecentSubmissions`, hiện còn nhãn loại Run/Submit) có áp dụng quy tắc "chỉ Submit" của GĐ-14 không? | F-06, F-29, GĐ-14 | Người dùng |
### Phụ lục C. Ma trận truy vết

> **Cột Domain đã khớp code `BRIK.Domain` (2026-11-29).** Các cột Application/Trang/Test vẫn là **DỰ KIẾN** vì chưa có code; cập nhật lại theo code thật ở quy trình Q6. Tên class trong Application theo [CT], [SBX], [EF].

| Yêu cầu | UC | Domain (dự kiến) | Application (dự kiến) | Trang .aspx (dự kiến) | Test (dự kiến) |
|---|---|---|---|---|---|
| F-01 Đăng ký | UC-01 | `User.Register` | `AccountService.RegisterAsync` | `/Account/Register.aspx` (btnRegister) | `AccountServiceTests`, `UserTests` |
| F-02 Đăng nhập | UC-02 | `User.CanSignIn`, `User.RegisterFailedLogin`, `User.RegisterSuccessfulLogin` | `AccountService.LoginAsync`, `IPasswordHasher` | `/Account/Login.aspx` (btnLogin) | `AccountServiceTests`, `FormsAuthSessionTests` |
| F-03 Ghi nhớ | UC-02 | — | — (Web: `FormsAuthSession.SignIn`) | `/Account/Login.aspx` (chkRemember) | checklist account |
| F-04 Đăng xuất | UC-03 | — | — (Web: `FormsAuthSession.SignOut`) | `Site.Master` (btnLogout) | checklist account |
| F-05 Phân quyền | UC-13 | `Role` | `ICurrentUser`, kiểm tra role ở service Admin (`AdminAuthorization`) | `Web.config` `<location>`, `/Admin/*`; User bị chặn → `/Default.aspx` + toast (`Flash.Set`, `Controls/FlashMessage.ascx`) (GĐ-31) | Service tests role, checklist security |
| F-06 Hồ sơ | — | `User` | `AccountQueries.GetProfileAsync` | `/Account/Profile.aspx` | `AccountQueriesTests` |
| F-07 Đổi mật khẩu | — | `User.ChangePassword` | `AccountService.ChangePasswordAsync` | `/Account/Profile.aspx#settings` (`/Account/ChangePassword.aspx` chuyển hướng) | `AccountServiceTests` |
| F-08 Chống dò mật khẩu | UC-02 | `User.RegisterFailedLogin` | `IRateLimiter`, `AccountService.LoginAsync` | `/Account/Login.aspx` | `UserTests`, `AccountServiceTests` |
| F-09 Chặn tài khoản khóa | UC-02, UC-13 | `User.IsLocked`, `User.CanSignIn` | `AccountService.LoginAsync` | `/Account/Login.aspx`, `Global.asax` | `AccountServiceTests` |
| F-10 Danh sách bài | UC-04 | `Problem`, `Difficulty` | `IProblemQueries.Search` | `/Problems/Default.aspx` (lvProblems, pager) | `ProblemReadStoreTests` |
| F-11 Đã giải/Đã thử | UC-04 | `Submission` | `IProblemQueries.Search` | `/Problems/Default.aspx` | `ProblemReadStoreTests` |
| F-12 Tỉ lệ AC | UC-04 | `Submission` | `IProblemQueries.Search` | `/Problems/Default.aspx` | `ProblemReadStoreTests` |
| F-13 Chi tiết bài | UC-05 | `Problem.SampleTests`, `Slug.TryCreate` | `IProblemQueries.GetBySlugAsync`, `IMarkdownRenderer` | `/Problems/Detail.aspx` (litDescription) | `ProblemQueriesTests`, `SafeMarkdownRendererTests` |
| F-14 Editor + hàm mẫu | UC-05 | `Language` | `ICodeTemplateGenerator` | `/Problems/Detail.aspx`, `Controls/CodeEditor.ascx` | `CodeTemplateGeneratorTests` |
| F-15 Trang chủ | UC-04 | `Problem` | `IProblemQueries` | `/Default.aspx` | checklist |
| F-16 Admin DS bài | UC-11 | `Problem`, `ProblemStatus` | `ProblemAdminQueries` | `/Admin/Problems.aspx` | checklist admin |
| F-17 Tạo/sửa bài | UC-10 | `Problem.Create`, `Problem.Update`, `Problem.SetTags`, `Slug.Create` | `ProblemAdminService.SaveAsync` | `/Admin/ProblemEdit.aspx` (btnSave) | `ProblemAdminServiceTests`, `ProblemTests` |
| F-18 Vòng đời bài | UC-11 | `Problem.Publish`, `Problem.Archive` | `ProblemAdminService.PublishAsync/ArchiveAsync` | `/Admin/Problems.aspx` (CommandArgument) | `ProblemTests` |
| F-19 CRUD test | UC-12 | `Problem.AddTestCase/UpdateTestCase/RemoveTestCase`, `TestCase` | `TestCaseAdminService` | `/Admin/TestCases.aspx` | `ProblemTests`, `TestCaseConfigurationTests` |
| F-20 Ẩn test ẩn | UC-05, UC-08 | `Problem.SampleTests` (công khai) vs `Problem.TestCases` (Admin/Judge), `TestCase.IsHidden` | DTO `ProblemDetailDto`, `SubmissionDetailDto` | `/Problems/Detail.aspx`, `/Submissions/Detail.aspx` | `ProblemQueriesTests`, `SubmissionQueriesTests` |
| F-21 Nộp bài | UC-06 | `Submission.Create` | `SubmissionService.SubmitAsync` | `/Problems/Detail.aspx` (btnSubmit) | `SubmissionServiceTests`, `SubmissionTests` |
| F-22 Chạy thử | UC-06 | `SubmissionKind.Run` | `SubmissionService.SubmitAsync`, `JudgeService` | `/Problems/Detail.aspx` (btnRun) | `JudgeServiceTests` |
| F-23 Rate limit nộp | UC-06 | — | `SubmissionService.SubmitAsync`, `ISubmissionRepository.CountSinceAsync` | `/Problems/Detail.aspx` | `SubmissionServiceTests` |
| F-24 Chấm bất đồng bộ | UC-07 | `Submission.StartJudging` | `IJudgeQueue`, `JudgeService.JudgeAsync`, `ICodeRunner` | `/Submissions/Detail.aspx` (quan sát) | `SqlJudgeQueueTests`, `LocalProcessCodeRunnerTests` |
| F-25 Verdict | UC-07 | `Submission.Complete`, `Verdict` | `JudgeService` | `/Submissions/Detail.aspx` | `JudgeServiceTests`, `JudgeIntegrationTests` |
| F-26 Chuẩn hóa output | UC-07 | — | `OutputNormalizer`, `OutputComparer` (đề xuất, T23) | — | `OutputNormalizerTests`, `OutputComparerTests` (đề xuất) |
| F-27 Tự cập nhật | UC-08 | `SubmissionStatus` | `ISubmissionQueries.GetDetailAsync` | `/Submissions/Detail.aspx` (upResult, tmrPoll) | checklist submissions |
| F-28 Chi tiết + quyền | UC-08 | `Submission.IsOwnedBy` | `ISubmissionQueries.GetDetailAsync` | `/Submissions/Detail.aspx` | `SubmissionQueriesTests` |
| F-29 Lịch sử | UC-09 | `Submission`, `SubmissionKind.Submit` | `ISubmissionQueries.GetMineAsync` (lọc `Kind = Submit`) | `/Submissions/Default.aspx`, `/Account/Profile.aspx#submissions` (`Controls/SubmissionHistoryTable.ascx`) | `SubmissionQueriesTests` |
| F-30 % nhanh hơn | UC-08 | `Submission.RuntimeMs` | `ISubmissionQueries` | `/Submissions/Detail.aspx` | `SubmissionQueriesTests` |
| F-31 Requeue | UC-14 | `Submission.Requeue` | `IJudgeQueue.RequeueRunningAsync` | `/Submissions/Detail.aspx` (quan sát) | `SubmissionTests`, `SqlJudgeQueueTests` |
| F-32 DEMO MODE | UC-14 | — | — (JudgeWorker `Program`) | — (console) | checklist judge |
| F-33 Thống kê cá nhân | — | `Submission.CountsTowardStatistics`, `Submission.IsAccepted` | `AccountQueries` (tính trực tiếp từ `Submissions`) | `/Account/Profile.aspx` | `AccountQueriesTests` |
| F-34 Leaderboard | — | `Difficulty` | `LeaderboardQueries` | `/Leaderboard.aspx` | `LeaderboardQueriesTests` |
| F-35 Domain event | UC-07 | `SubmissionJudgedEvent`, `BaseEntity.DomainEvents` | `IDomainEventDispatcher`, handler (vai trò: Q-30) | — | `SubmissionTests` |
| F-36 Xem bình luận | — | `Comment` | `CommentQueries` | `/Problems/Detail.aspx`, `Controls/CommentList.ascx` | checklist comments |
| F-37 Viết bình luận | — | `Comment.Create` | `CommentService.PostAsync` | `Controls/CommentList.ascx` | `CommentServiceTests` |
| F-38 Trả lời 1 cấp | — | `Comment.Reply` | `CommentService.ReplyAsync` | `Controls/CommentList.ascx` | `CommentTests` |
| F-39 Sửa/xóa của mình | — | `Comment.Edit(editorId, …)`, `Comment.Delete(actorId, actorIsAdmin)` | `CommentService.EditAsync/DeleteAsync` | `Controls/CommentList.ascx` (CommandArgument) | `CommentServiceTests` |
| F-40 Like | — | — (Won't, đã chốt 2026-11-29) | — | — | — |
| F-41 Tag | — | `Tag.Create(name, now)`, `Tag.Rename` | `TagAdminService` | `/Admin/Tags.aspx` | `TagAdminServiceTests` |
| F-42 Quản lý user | — | `User.Lock/Unlock/ChangeRole` | `UserAdminService` | `/Admin/Users.aspx` | `UserAdminServiceTests` |
| F-43 Mọi submission | — | `Submission` | `AdminSubmissionQueries` | `/Admin/Submissions.aspx` | checklist admin |
| F-44 Admin xóa bình luận | — | `Comment.Delete` | `CommentService.DeleteAsync` (role Admin) | `Controls/CommentList.ascx` | `CommentServiceTests` |
| F-45 Audit log | — | — (Won't, đã chốt 2026-11-29) | — | — | — |
| F-46 Seed | UC-15 | `User`, `Problem`, `Tag` | — (Infrastructure `DbSeeder`) | `/Problems/Default.aspx` (quan sát) | `DbSeederTests` |
| NF-20 – NF-36 Bảo mật | UC-01 – UC-14 | — | `Pbkdf2PasswordHasher`, `ICurrentUser`, `JobObject`, `ProcessRunner`, `LocalProcessCodeRunner` | `Web.config`, `Site.Master` | `security-scan.ps1`, `local-sandbox-smoke-test.ps1`, unit tests tương ứng |
| NF-37, NF-38 Kiến trúc | — | — | — | Mọi code-behind | `check-architecture.ps1` |

Yêu cầu thiếu UC chi tiết (là Should/Could, đặc tả bằng AC): F-06, F-07, F-33, F-34, F-36 – F-39, F-41 – F-44. Yêu cầu chưa có trang giao diện (bản chất hệ thống/console): F-26, F-32, F-35.

### Phụ lục D. Lịch sử phiên bản

| Phiên bản | Ngày | Tác giả | Mô tả |
|---|---|---|---|
| v0.1 | 2026-11-25 | spec-analyst | Bản nháp đầu tiên theo ISO/IEC/IEEE 29148:2018, dựa trên `README.md`, `CLAUDE.md` và tài liệu kỹ thuật nội bộ trong `.claude/skills/`. Chưa có code; chờ xác nhận GĐ-01 – GĐ-30 và Q-01 – Q-29 |
| v0.2 | 2026-11-29 | spec-analyst | Đồng bộ mục 3.5 với code `BRIK.Domain` và `docs/reviews/domain-layer-review.md`: sơ đồ lớp theo chữ ký thật, bảng thực thể có cột hiện trạng, CSDL 7 bảng, bảng mã lỗi Domain, ngoại lệ Problem–Tag. Ghi các quyết định người dùng chốt 2026-11-29: giới hạn time/memory (BR-03b), slug (BR-03a), test case không rỗng (BR-03c), vòng đời bài + giá trị enum `ProblemStatus` (BR-17), Tag.Name ≤ 50 / Comment.Body ≤ 2000 (BR-03), BR-09 mở rộng + fallback IE, BR-19 rõ `SampleTests`/`TestCases`; F-40 (like) và F-45 (audit log) chuyển sang Won't; thống kê tính trực tiếp từ `Submissions`. Đóng: Q-09, Q-14, Q-15, Q-21, GĐ-06, GĐ-07, GĐ-16, GĐ-17, GĐ-28; đóng một phần: Q-03, Q-07. Thêm Q-30 |
| v0.2.1 | 2026-11-29 | spec-analyst | Chốt Q-16: thêm BR-24 (định dạng JSON chữ ký hàm, 7 kiểu hỗ trợ, một parser duy nhất ở Application) và BR-25 (input mỗi dòng một giá trị JSON theo thứ tự params; expected một giá trị JSON, so sau BR-23). Cập nhật 3.5.2 (FunctionSignature, TestCase), F-14, F-17, F-19, F-24, UC-07, UC-10, UC-12. Thêm Q-31 (kiểm tra test theo chữ ký khi lưu) |
| v0.2.2 | 2026-12-01 | spec-analyst | Chốt T09: BR-24 bổ sung 1–10 tham số, luật tên hàm/tham số (regex, không `__`, 1–50 ký tự, không trùng từ khóa/tên dành riêng, không trùng nhau/trùng tên hàm), JSON chuẩn RFC 8259; BR-25 bổ sung ExpectedOutput dạng JSON gọn, luật khoảng trắng/dòng trống của Input, từ chối `null`, phạm vi Int32/Int64, mỗi trường ≤ 1.000.000 ký tự. Cập nhật BR-03, GĐ-28, 3.5.2 (Problem, TestCase), F-17 AC3, F-19 (định dạng), UC-12 E3. Ghi chú Q-31 (validator đã có, gắn ở T30). Thêm Q-32 (so output `double`) |
| v0.2.3 | 2026-12-04 | spec-analyst | Chốt Q-32 (trước T23): `returns` kiểu `double` so theo giá trị số với sai số \|a − b\| ≤ 1e-6 · max(1, \|b\|), output không parse được → Wrong Answer; kiểu khác so chuỗi sau BR-23; driver in `double` dạng round-trip; hiện thực `OutputComparer` ở Application (T23). Cập nhật BR-23, BR-25, F-24, F-26 (thêm AC3–AC5), ma trận kiểm chứng và ma trận truy vết dòng F-26. Đóng: Q-32. Quyết định T23 cùng ngày: BR-24(c) cấm thêm tên mà dạng PascalCase trùng tên dành riêng của code sinh ra (ví dụ `solution`, không phân biệt hoa thường); F-24 thêm luật chạy driver (output người dùng chuyển sang stderr, không so sánh; stdout chỉ chứa giá trị trả về; stderr ≤ 64 KB, không hiển thị; C# biên dịch với entry point cố định `-main:`). Cập nhật bảng đầu tài liệu |
| v0.2.4 | 2026-12-04 | spec-analyst | Quyết định người dùng 2026-12-04 (GĐ-31, đã chốt): User đã đăng nhập, `Role = User` mở `/Admin/*` được chuyển về trang chủ `/` kèm toast cảnh báo "Bạn không có quyền truy cập khu vực quản trị." (trước đây: chuyển tới `/Account/Login.aspx`); Guest vẫn về `/Account/Login.aspx?ReturnUrl=…`; vẫn chặn hai lớp. Ghi cơ chế toast chung (`Flash.Set` / `BRIK.toast`) vào quy ước hiển thị 3.1.1. Cập nhật 3.1.1 (bảng trang `/Default.aspx`, quy ước hiển thị lỗi), F-05 AC2, F-16 AC2, UC-10 E6, UC-13 (Trang, E2), 3.9.3, ma trận kiểm chứng F-05, ma trận truy vết F-05. Ghi hiện trạng: `Account/Login.aspx.cs` chưa theo quyết định này |
| v0.2.5 | 2026-12-04 | main agent | Quyết định người dùng 2026-12-04 (GĐ-32, đã chốt): đổi mật khẩu chỉ ở tab Cài đặt của `/Account/Profile.aspx`; `/Account/ChangePassword.aspx` chỉ chuyển hướng tới `#settings`. Sửa F-07, sơ đồ trang 3.1.1, Phụ lục C |
| v0.2.6 | 2026-12-05 | main agent | Đóng Q-31 (phương án 1: kiểm `TestCaseFormatValidator` khi sửa chữ ký bài đã có test ở T27 và khi lưu test ở T30) và cập nhật GĐ-06/BR-03a/F-17 (nút *"Tự sinh slug"* bấm tay phía client ở `ProblemEdit`) |
| v0.2.7 | 2026-12-07 | spec-analyst | Quyết định người dùng T39: chốt GĐ-11 và đóng Q-05 (cách tính % nhanh hơn). F-30: thêm mục "Cách tính", sửa dữ liệu AC1 (bộ cũ 100/120/150/80 ms cho ra 2/4 = 50%, không phải 75%; đổi thành 120/130/150/80 ms để giữ kết quả "Nhanh hơn 75,0%"), mở rộng AC2, thêm AC3 (runtime bằng nhau) và AC4 (tập rỗng). Không thêm index/migration |
| v0.2.8 | 2026-12-08 | spec-analyst | Quyết định người dùng 2026-12-08: lịch sử nộp bài của User (`/Submissions/Default.aspx`, tab `#submissions` của `/Account/Profile.aspx`) chỉ hiển thị `Kind = Submit`, bỏ cột/bộ lọc "Loại"; Chạy thử vẫn tạo `Submission(Kind = Run)` qua cùng pipeline và vẫn xem được trang chi tiết; Admin vẫn thấy cả hai; thống kê/xếp hạng/% nhanh hơn không đổi. Xác nhận GĐ-14 (tách phần giữ nguyên/phần đổi), đóng Q-25. Cập nhật F-29 (phát biểu, quyền dữ liệu, hiện trạng code, AC4–AC7), F-43 (ghi chú), UC-09 (quyền dữ liệu, trang, luồng chính, E2), sơ đồ trang 3.1.1, ma trận kiểm chứng và ma trận truy vết dòng F-29 |
