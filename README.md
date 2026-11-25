# BRIK — Mini LeetCode trên ASP.NET Web Forms

Website luyện lập trình thu nhỏ theo phong cách LeetCode, viết bằng **ASP.NET Web Forms (.aspx)** trên **.NET Framework 4.7.2**.

Người dùng chọn bài, viết lời giải vào **hàm mẫu có sẵn** bằng C#, Python 3 hoặc C++ ngay trên trình duyệt, chạy thử với ví dụ rồi nộp bài. Hệ thống **chấm tự động** trên bộ test công khai và test ẩn.

> **Trạng thái:** mới có khung project Web Forms rỗng (`BRIK.csproj`). Các project và tính năng bên dưới là **thiết kế mục tiêu**, sẽ được làm dần theo [Lộ trình](#lộ-trình).

---

## Tính năng

**Khách (chưa đăng nhập)**
- Xem danh sách bài: phân trang, lọc theo độ khó (Easy/Medium/Hard) và tag, tìm theo tiêu đề.
- Xem đề bài, ví dụ, ràng buộc và bảng xếp hạng.

**Người dùng**
- Đăng ký, đăng nhập, đăng xuất, xem hồ sơ, đổi mật khẩu.
- Trạng thái từng bài trong danh sách: *Đã giải* / *Đã thử*.
- Trình soạn code trên trình duyệt (CodeMirror), có **hàm mẫu sẵn cho 3 ngôn ngữ**, sinh tự động từ chữ ký hàm.
- **Chạy thử** với test mẫu. Kết quả chạy thử không tính vào thống kê.
- **Nộp bài** và nhận kết quả chấm. Trang kết quả tự cập nhật (UpdatePanel + Timer) với các verdict: Accepted, Wrong Answer, Time Limit Exceeded, Memory Limit Exceeded, Runtime Error, Compilation Error.
- Xem runtime và **% nhanh hơn** các bài nộp khác cùng ngôn ngữ.
- Xem lịch sử nộp bài, thống kê cá nhân và **bảng xếp hạng**. Điểm tính theo độ khó: Easy 1 · Medium 2 · Hard 3.
- **Bình luận** dưới mỗi bài. Ai cũng xem được, nhưng chỉ người đã giải bài mới viết được. Có trả lời 1 cấp, sửa, xóa và like.

**Admin** (khu vực `/Admin`)
- Soạn bài toán theo vòng đời Draft → Published → Archived: khai báo chữ ký hàm, time limit, memory limit, test mẫu và test ẩn.
- Quản lý tag và người dùng (khóa/mở khóa, đổi vai trò), xem mọi submission, xóa bình luận.

## Công nghệ

| Thành phần | Công nghệ |
|---|---|
| Nền tảng | .NET Framework 4.7.2, C# 7.3 |
| Giao diện | ASP.NET Web Forms: Master Page, User Control (`.ascx`), ListView/Repeater + DataPager, Model Binding (`ItemType`, `SelectMethod`), Validation Controls, UpdatePanel |
| UI phía client | Bootstrap 5, CodeMirror 5 (trình soạn code) |
| Dữ liệu | Entity Framework 6 (Code First + Migrations) + SQL Server / LocalDB |
| Xác thực | Forms Authentication (cookie) + băm mật khẩu PBKDF2, phân quyền theo vai trò `User` / `Admin` |
| DI | `Microsoft.Extensions.DependencyInjection` gắn vào `HttpRuntime.WebObjectActivator`, nên page nhận dependency qua constructor (hỗ trợ từ 4.7.2) |
| Chấm bài | `BRIK.JudgeWorker` (console app riêng) chạy code thành process con, bọc bởi **Windows Job Object** (giới hạn RAM, CPU, số process), dưới tài khoản quyền thấp `brik-runner`, bị chặn đọc thư mục project bằng ACL và chặn mạng bằng Windows Firewall |
| Toolchain chấm | Python 3.12 embeddable, MinGW-w64 (`g++`), Roslyn `csc`, đặt trong `C:\brik-judge\` |
| Kiểm thử | xUnit 2 (net472), NSubstitute |
| IDE | Visual Studio 2022 17.13+ / Visual Studio 2026 (solution `.slnx`), IIS Express |

## Kiến trúc

Dự án dùng kiến trúc phân lớp theo Clean Architecture, phụ thuộc chỉ hướng vào trong. `BRIK.csproj` (Web Forms) nằm ở thư mục gốc, các project còn lại là thư mục con:

| Project | Vai trò | Tham chiếu |
|---|---|---|
| `BRIK` (`BRIK.csproj`, thư mục gốc) | Web Forms: `.aspx/.ascx`, `Site.Master`, `Global.asax`, `Web.config`, composition root | Application, Infrastructure |
| `BRIK.Domain` | Entity, value object, enum, domain event | Không phụ thuộc gì |
| `BRIK.Application` | Use case/service, DTO, interface, `JudgeService` | Domain |
| `BRIK.Infrastructure` | EF6, repository, PBKDF2, `JobObject`, `LocalProcessCodeRunner` | Application, Domain |
| `BRIK.JudgeWorker` | Console app (x64): lấy submission Pending từ DB rồi chấm | Application, Infrastructure |
| `BRIK.Tests` | xUnit | Domain, Application, Infrastructure |

- **Trang `.aspx` chỉ lo phần hiển thị.** Code-behind nhận input, gọi service ở Application rồi hiển thị DTO.
- **Entity có hành vi.** Setter để `private`, trạng thái chỉ đổi qua method nghiệp vụ, ví dụ `submission.Complete(...)` hay `problem.Publish()`.
- **Code người dùng nộp không bao giờ chạy trong IIS.** Web chỉ lưu `Submission(Pending)`. `BRIK.JudgeWorker` chạy code trong một process con bị giới hạn.
- Thiết kế thể hiện đủ 4 tính chất OOP, SOLID và các pattern **Strategy** (toolchain theo ngôn ngữ, sinh hàm mẫu), **Factory**, **Repository / Unit of Work**, **Template Method** (quy trình chấm) và **Domain Event**.

## Sơ đồ trang

| URL | Ai truy cập | Nội dung |
|---|---|---|
| `/Default.aspx` | Mọi người | Trang chủ, bài nổi bật |
| `/Problems/Default.aspx` | Mọi người | Danh sách bài, lọc, tìm kiếm, phân trang |
| `/Problems/Detail.aspx?slug=two-sum` | Mọi người; nộp bài cần đăng nhập | Đề bài, ví dụ, editor, nút Chạy thử / Nộp bài, bình luận |
| `/Submissions/Default.aspx` | User | Lịch sử nộp bài của mình |
| `/Submissions/Detail.aspx?id=…` | Chủ submission, Admin | Code, verdict, runtime, test sai đầu tiên (chỉ khi là test mẫu) |
| `/Leaderboard.aspx` | Mọi người | Bảng xếp hạng |
| `/Account/Login.aspx`, `Register.aspx`, `Profile.aspx`, `ChangePassword.aspx` | — | Tài khoản |
| `/Admin/Problems.aspx`, `ProblemEdit.aspx`, `TestCases.aspx`, `Tags.aspx`, `Users.aspx`, `Submissions.aspx` | Admin | Quản trị |

## Luồng nộp bài

```
[Detail.aspx] Nộp bài
   │  SubmissionService.SubmitAsync(): validate → Submission(Pending) → SaveChanges → redirect Submissions/Detail.aspx?id=
   ▼
[SQL Server] Submissions.Status = Pending
   ▲  poll mỗi 1s
[BRIK.JudgeWorker] StartJudging() (RowVersion chống chấm trùng) → thuê slot C:\brik-judge\slots\N
   │  compile (g++/csc) rồi chạy từng test dưới brik-runner, trong Job Object:
   │  RAM theo bài, 1 process, timeout → TerminateJobObject; firewall chặn mạng
   ▼
Submission.Complete(verdict, …) → SaveChanges → SubmissionJudgedEvent (cập nhật thống kê)
   ▲
[Submissions/Detail.aspx] UpdatePanel + Timer hỏi lại trạng thái tới khi có verdict
```

## Cấu trúc thư mục (dự kiến)

```
BRIK/                         # thư mục gốc = project Web Forms (BRIK.csproj, BRIK.slnx)
├── Account/  Admin/  Problems/  Submissions/
├── Controls/                 # CommentList.ascx, DifficultyBadge.ascx, CodeEditor.ascx …
├── Content/  Scripts/        # Bootstrap, CodeMirror, site.css, site.js
├── App_Start/                # DependencyConfig, RouteConfig
├── Site.Master  Global.asax  Web.config
├── ConnectionStrings.example.config  AppSettings.secrets.example.config
├── BRIK.Domain/              # Entities/ ValueObjects/ Enums/ Events/ Exceptions/
├── BRIK.Application/         # Abstractions/ Common/ Problems/ Submissions/ Accounts/ Comments/ Judging/ …
├── BRIK.Infrastructure/      # Persistence/ (AppDbContext, Configurations/, Migrations/, Seed/) Repositories/ Security/ Judging/
├── BRIK.JudgeWorker/         # Program.cs  App.config  AppSettings.secrets.config (gitignore)
├── BRIK.Tests/               # Domain/ Application/ Infrastructure/ Judging/ TestUtilities/
└── docs/                     # specs/ reviews/ audits/ design/ testing/

C:\brik-judge\                # ngoài repo, do setup-local-judge.ps1 tạo
  python\  mingw\  roslyn\  slots\0..3\
```

## Cài đặt & chạy

**Yêu cầu:** Windows 10/11 x64, Visual Studio 2022 17.13+ hoặc 2026 có workload *ASP.NET and web development* và *.NET Framework 4.7.2 targeting pack*, SQL Server LocalDB (đi kèm Visual Studio) hoặc SQL Server.

1. **Cấu hình bí mật.** Ở thư mục gốc, copy `ConnectionStrings.example.config` thành `ConnectionStrings.config` và `AppSettings.secrets.example.config` thành `AppSettings.secrets.config`, rồi điền giá trị. Các file thật đã nằm trong `.gitignore`.
   ```xml
   <connectionStrings>
     <add name="Default" providerName="System.Data.SqlClient"
          connectionString="Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BRIK;Integrated Security=True;MultipleActiveResultSets=True" />
   </connectionStrings>
   ```
2. **Restore và build.** Mở `BRIK.slnx` trong Visual Studio rồi bấm *Build Solution*. Nếu dùng dòng lệnh (Developer PowerShell):
   ```powershell
   msbuild BRIK.slnx /restore /p:RestorePackagesConfig=true /p:Configuration=Debug /v:minimal
   ```
3. **Tạo database.** Trong Package Manager Console:
   ```powershell
   Update-Database -ProjectName BRIK.Infrastructure -StartUpProjectName BRIK
   ```
   Ở môi trường Debug, seeder tạo sẵn tag, vài bài mẫu và tài khoản admin (mật khẩu lấy từ `Seed:AdminPassword`).
4. **Chuẩn bị máy chấm** (một lần):
   1. Mở PowerShell **Administrator** ở thư mục gốc repo, rồi chạy:
      ```powershell
      $pw = Read-Host -AsSecureString "Password for brik-runner"
      powershell -ExecutionPolicy Bypass -File .claude/skills/code-execution-sandbox/scripts/setup-local-judge.ps1 -RunnerPassword $pw
      ```
      Script tạo `C:\brik-judge\` (khóa ACL), tài khoản `brik-runner`, ACL Deny trên thư mục project và firewall rule chặn mạng.
   2. Copy toolchain:
      - Python 3.12 *embeddable* (x64) vào `C:\brik-judge\python\`.
      - MinGW-w64 vào `C:\brik-judge\mingw\`.
      - Thư mục `tasks\net472\` của package NuGet `Microsoft.Net.Compilers.Toolset` vào `C:\brik-judge\roslyn\`.
   3. Ghi `Judge:RunnerUser` và `Judge:RunnerPassword` vào `BRIK.JudgeWorker/AppSettings.secrets.config`.
   4. Kiểm tra:
      ```powershell
      powershell -ExecutionPolicy Bypass -File .claude/skills/code-execution-sandbox/scripts/local-sandbox-smoke-test.ps1 -RunnerUser brik-runner -RunnerPassword $pw
      ```

   Bỏ qua bước này thì worker chạy ở **DEMO MODE**: vẫn có giới hạn thời gian/RAM/số process, nhưng code chạy dưới user của bạn, đọc được file và có mạng. Chế độ này chỉ dùng để thử nghiệm một mình.
5. **Chạy.** Trong *Solution → Configure Startup Projects*, chọn *Multiple startup projects* gồm `BRIK` và `BRIK.JudgeWorker`, rồi nhấn F5. Web chạy tại `https://localhost:44391/`.

**Chạy test**
```powershell
dotnet test BRIK.Tests --filter "Category!=Judge&Category!=Database"   # nhanh, không cần gì thêm
dotnet test BRIK.Tests                                                  # đủ (cần LocalDB + C:\brik-judge)
```

## Bảo mật (tóm tắt)

- Mật khẩu băm PBKDF2-SHA256 (`Rfc2898DeriveBytes`, salt 16 byte, ≥ 100.000 vòng). Cookie đăng nhập để `HttpOnly`, `requireSSL`, `SameSite=Lax`.
- Chống CSRF bằng `ViewStateUserKey` + anti-XSRF token trong `Site.Master`. Chống XSS bằng `<%: %>`; Markdown đề bài được render bằng Markdig rồi sanitize.
- Chống IDOR: mọi `?id=` / `CommandArgument` đều được kiểm tra chủ sở hữu ở Application service. Không có quyền thì trả 404.
- `/Admin` bị chặn bằng `<location>` trong `Web.config` và được kiểm tra lại role trong service.
- Test ẩn không bao giờ xuất hiện trong DTO gửi cho người dùng.
- **Chấm bài:** Job Object giới hạn RAM, CPU, 1 process, không bật hộp thoại lỗi. Code chạy dưới tài khoản `brik-runner` (không phải admin), bị ACL Deny trên thư mục project và bị firewall chặn mạng. Compile cũng chạy dưới `brik-runner`. Slot làm việc được dọn sau mỗi lần chấm.
- **Hạn chế:** đây không phải cô lập mức kernel như container/VM. Judge chỉ dùng để demo trên máy cá nhân, không mở public. Chi tiết xem `.claude/skills/code-execution-sandbox/SKILL.md`.

## Làm việc với Claude Code

Repo có sẵn cấu hình cho Claude Code. Agent chính **điều phối** các sub agent theo quy trình trong `CLAUDE.md`, ví dụ: tính năng mới → `feature-developer` → `test-writer` ∥ `oop-reviewer` ∥ `security-auditor`.

- **Sub agent** (`.claude/agents/`): `spec-analyst`, `feature-developer`, `test-writer`, `oop-reviewer`, `security-auditor`.
- **Skill** (`.claude/skills/`): `requirements-spec`, `oop-design-review`, `webforms-feature`, `webforms-ui`, `ef6-data`, `dotnet-testing`, `webforms-security`, `code-execution-sandbox`.

Script kiểm tra (chạy ở thư mục gốc):
```powershell
powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-feature/scripts/check-architecture.ps1
powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-security/scripts/security-scan.ps1
powershell -ExecutionPolicy Bypass -File .claude/skills/code-execution-sandbox/scripts/local-sandbox-smoke-test.ps1
```

## Lộ trình

| Giai đoạn | Nội dung |
|---|---|
| 0 | Khung solution: tạo 3 class library (Domain, Application, Infrastructure) + console worker + project test, DI, Site.Master, Bootstrap |
| 1 | Domain + EF6: entity, configuration, migration đầu tiên, seeder |
| 2 | Tài khoản: đăng ký, đăng nhập, Forms Auth, phân quyền, hồ sơ |
| 3 | Bài toán: danh sách, chi tiết, khu Admin soạn bài + test case |
| 4 | Nộp bài & chấm: JudgeWorker, Job Object runner, setup máy chấm, trang kết quả tự cập nhật |
| 5 | Thống kê, bảng xếp hạng, bình luận |
| 6 | Review OOP + bảo mật, hoàn thiện báo cáo (UML, bảng ánh xạ OOP/SOLID/pattern) |

## Tài liệu

| Thư mục | Nội dung |
|---|---|
| `docs/specs/` | SRS, user story, sơ đồ trang, domain model, ma trận truy vết |
| `docs/design/`, `docs/reviews/` | Sơ đồ lớp/tuần tự, review OOP |
| `docs/audits/` | Threat model, kết quả audit bảo mật |
| `docs/testing/` | Checklist kiểm thử thủ công từng trang |
