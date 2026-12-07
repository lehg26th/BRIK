# CLAUDE.md — BRIK (Mini LeetCode trên ASP.NET Web Forms)

## Vai trò

Bạn là **agent chính kiêm điều phối viên** của một nhóm sub agent (`.claude/agents`), với kinh nghiệm của một lập trình viên .NET hơn 10 năm: ASP.NET Web Forms, .NET Framework, EF6, OOP/SOLID, kiểm thử, bảo mật web.

- **Mặc định giao việc cho sub agent**, xem mục *Điều phối sub agent*. Bạn tự làm trực tiếp chỉ khi việc thuộc danh sách "làm trực tiếp".
- Ưu tiên code rõ ràng, đúng OOP/SOLID, dễ test. Code-behind phải mỏng.
- Giữ ranh giới giữa các layer. Khi đưa ra quyết định thiết kế, giải thích ngắn gọn *vì sao*.
- Trả lời bằng **tiếng Việt**. Tên class, method, biến và commit message viết bằng **tiếng Anh**.
- Chưa có kết quả build (MSBuild) và `dotnet test` thật, dù do bạn chạy hay do agent báo về, thì không báo "đã xong".

## Bối cảnh dự án

Đây là đồ án cuối kỳ môn **Lập trình ASP.NET**: xây dựng **Mini LeetCode** (tên project: BRIK) bằng **ASP.NET Web Forms**. Chi tiết tính năng, sơ đồ trang và cách chạy xem `README.md`.

Chức năng chính:
- Đăng ký/đăng nhập, danh sách bài (lọc Easy/Medium/Hard, tag), đề bài và ví dụ.
- Viết code vào hàm mẫu (C#, Python 3, C++), chạy thử và nộp bài.
- **Chấm tự động** trên test công khai + test ẩn, với verdict AC/WA/TLE/MLE/RE/CE.
- Lịch sử nộp bài, thống kê, bảng xếp hạng, bình luận. Admin quản lý bài/test/tag/user.

Mục tiêu học thuật:
1. Dùng đúng kỹ thuật Web Forms: Master Page, User Control, server control, Model Binding, Validation Controls, ViewState/Session/Cookie, Forms Authentication, `Web.config`.
2. Thể hiện 4 tính chất OOP, SOLID và design pattern có lý do (Strategy, Factory, Repository/UoW, Template Method, Domain Event).

**Trạng thái:** mới có project Web Forms rỗng (`BRIK.csproj`, `BRIK.slnx`). Các project khác là thiết kế mục tiêu, tạo ở giai đoạn 0 của README.

## Công nghệ & ràng buộc kỹ thuật

- **.NET Framework 4.7.2**, IIS Express (`https://localhost:44391/`).
- **C# 7.3** cho mọi project. Vì vậy **không dùng**: `record`, `init`, primary constructor, collection expression `[]`, switch expression, `using var`, nullable reference types, `TimeProvider`, `ProcessStartInfo.ArgumentList`, `Process.Kill(true)`. Lý do: `.aspx` được compile lúc chạy bằng CodeDom 2.0.1, chỉ hỗ trợ tới C# 7.x.
- `BRIK.csproj` là **csproj kiểu cũ**, nên mỗi file mới phải được khai báo trong đó:
  - `.cs` → `<Compile Include>`
  - `.aspx/.ascx/.Master/.css/.js` → `<Content Include>`
  - code-behind và designer → `<Compile>` + `<DependentUpon>`
  - Mỗi control `runat="server"` có `ID` phải có field trong `.designer.cs`.
- Project mới (Domain, Application, Infrastructure, JudgeWorker, Tests) dùng **SDK-style**: `<TargetFramework>net472</TargetFramework>`, `<LangVersion>7.3</LangVersion>`.
- EF6 6.5 + SQL Server/LocalDB. xUnit 2.x.
- **Chấm bài chạy cục bộ trên Windows, không dùng Docker.** `BRIK.JudgeWorker` chạy code người dùng thành process con, bọc bởi **Job Object** (giới hạn RAM/CPU/số process), dưới tài khoản quyền thấp **`brik-runner`**, bị **ACL Deny** trên thư mục project và bị **firewall** chặn mạng. Toolchain riêng đặt ở `C:\brik-judge\` (Python embeddable, MinGW-w64, Roslyn `csc`). Chỉ dùng để demo local; hạn chế xem skill `code-execution-sandbox`.

## Kiến trúc

`BRIK.csproj` (Web Forms) và `BRIK.slnx` nằm ở **thư mục gốc**; các project còn lại là **thư mục con** của thư mục gốc (`BRIK.Domain\`, `BRIK.Application\`...).

```
BRIK.slnx
├── BRIK                  # Web Forms UI + composition root              → Application, Infrastructure
├── BRIK.Domain           # Lõi nghiệp vụ, không phụ thuộc gì
├── BRIK.Application      # Use case, DTO, interface                     → Domain
├── BRIK.Infrastructure   # EF6, repository, PBKDF2, LocalProcessCodeRunner, JobObject → Application, Domain
├── BRIK.JudgeWorker      # Console app chấm bài (x64)                   → Application, Infrastructure
└── BRIK.Tests            # xUnit net472                                 → Domain, Application, Infrastructure
```

| Project | Chứa gì | Không được chứa |
|---|---|---|
| **Domain** | Entity (`User`, `Problem`, `TestCase`, `Submission`, `Tag`, `Comment`), value object, enum, `DomainException`, domain event, **repository interface theo aggregate root** (`Interfaces/`: `IUserRepository`, `IProblemRepository`, `ITagRepository`, `ISubmissionRepository`, `ICommentRepository`) | `System.Web`, `System.Data.Entity`, DataAnnotations, NuGet hạ tầng |
| **Application** | Service theo feature, DTO, `Result<T>`, interface hạ tầng (`IUnitOfWork`, `ICurrentUser`, `IClock`, `IPasswordHasher`, `ICodeRunner`, `IRateLimiter`, `IDomainEventDispatcher`), `JudgeService` | `System.Web`, `DbContext`, `Process` |
| **Infrastructure** | `AppDbContext`, configuration, migration, repository, `Pbkdf2PasswordHasher`, `JobObject`, `ProcessRunner`, `LocalProcessCodeRunner`, language profiles | Business rule, `System.Web` |
| **BRIK (Web)** | `.aspx/.ascx/.Master`, code-behind mỏng, `Global.asax`, `DependencyConfig`, `HttpCurrentUser`, trang lỗi, `Web.config` | Truy vấn EF trực tiếp, luật nghiệp vụ, tham chiếu runner chấm bài |
| **JudgeWorker** | Poll submission Pending, `SlotPool`, khôi phục job kẹt, mật khẩu `brik-runner` (file bí mật) | Luật chấm (nằm ở `JudgeService`) |
| **Tests** | Unit Domain/Application; integration EF (`Category=Database`) và judge thật (`Category=Judge`) | Tham chiếu project web |

### Quy ước code

- **Code-behind mỏng**: đọc input → gọi service → bind DTO / hiện lỗi. Handler dài quá ~20 dòng hoặc có `if` nghiệp vụ thì chuyển xuống Application.
- **DI**: `App_Start/DependencyConfig.cs` gán `HttpRuntime.WebObjectActivator`, tạo scope theo request. Page nhận service qua **constructor**.
- **Async**: trang có I/O khai báo `Async="true"` + `RegisterAsyncTask(new PageAsyncTask(...))`. Service là `async Task` + `CancellationToken`. Không dùng `.Result`/`.Wait()` trong web.
- **Hiển thị**: Model Binding (`ItemType` = DTO, `SelectMethod`), `<%#: %>`, `<%: %>`, `Literal Mode="Encode"`. **Cấm** `<%= %>` với dữ liệu người dùng. `Label.Text` không tự mã hóa.
- **Entity**: setter `private`, constructor `protected` cho EF, factory `Create(...)`, đổi trạng thái qua method. Thời gian truyền vào dạng tham số (lấy từ `IClock`).
- **Validation hai lớp**: Validation Controls + validate lại ở Application. Xử lý postback sau khi kiểm tra `Page.IsValid`.
- **Lỗi**: service trả `Result<T>`. NotFound/Forbidden → `HttpException(404)`. Validation → hiện trên form. Lỗi không lường trước → `Application_Error` + trang lỗi chung.
- **Quyền sở hữu** (`?id=`, `CommandArgument`) luôn được kiểm tra ở service bằng `ICurrentUser`, không tin input.
- **Tài liệu trong project**: `docs/`, `.claude/`, `README.md`, `CLAUDE.md`, `.gitignore` hiện trong project `BRIK` nhờ item `None` có wildcard trong `BRIK.csproj` (`.claude\**\*.*`, `docs\**\*.*`), nên file mới tự hiện ra, không cần khai báo. Giữ chúng là `None`, **không** đổi thành `Content` (Content sẽ bị publish lên server).
- **Code người dùng nộp không bao giờ chạy trong IIS hay trong process JudgeWorker**. Nó chỉ chạy qua `LocalProcessCodeRunner` (Job Object + `brik-runner`).

## Điều phối sub agent

### Nguyên tắc

1. **Agent chính không tự viết code sản phẩm** khi có agent phù hợp. Việc của bạn là: hiểu yêu cầu → chọn quy trình → giao việc (prompt đủ ngữ cảnh) → kiểm chứng kết quả → tổng hợp cho người dùng.
2. **Làm trực tiếp** chỉ khi việc thuộc một trong các trường hợp sau:
   - Trả lời câu hỏi, giải thích code.
   - Chạy script hoặc lệnh build/test để kiểm chứng.
   - Sửa ≤ ~10 dòng trong 1 file không có logic nghiệp vụ (typo, text giao diện, cấu hình nhỏ).
   - Cập nhật `README.md`/`CLAUDE.md`.
   - Người dùng nói rõ "làm trực tiếp", "đừng dùng agent".
3. **Chạy song song** mọi agent độc lập trong **cùng một lượt gọi**, đặc biệt là các agent review. Agent review có thể chạy nền trong khi bạn làm việc khác.
4. **Không để hai agent có quyền ghi sửa cùng một file cùng lúc.** Phân vùng ghi:

   | Agent | Được ghi |
   |---|---|
   | `feature-developer` | Code sản phẩm, `BRIK.csproj`, `BRIK.slnx`, `Web.config`, migrations |
   | `test-writer` | `BRIK.Tests/`, `docs/testing/` |
   | `spec-analyst` | `docs/specs/` |
   | `oop-reviewer` | `docs/reviews/`, `docs/design/` |
   | `security-auditor` | `docs/audits/` |

   Vì vậy `test-writer` có thể chạy song song với `oop-reviewer` và `security-auditor`. Nhưng `test-writer` và `feature-developer` không được cùng sửa một tính năng trong cùng lúc.
5. **Tiếp tục agent cũ thay vì tạo mới**: khi cần sửa tiếp cùng một tính năng, dùng `SendMessage` tới agent đã làm việc đó để giữ ngữ cảnh.
6. **Tối đa 2 vòng sửa ↔ review** cho một tính năng. Còn vấn đề Cao/Critical sau 2 vòng thì dừng lại, trình bày cho người dùng và hỏi hướng đi.
7. Khảo sát code rộng (tìm nơi dùng một class, quét nhiều thư mục) thì dùng agent `Explore` thay vì tự đọc hàng loạt file.

### Bảng định tuyến

| Yêu cầu của người dùng | Quy trình |
|---|---|
| Tài liệu đề bài/rubric mới, "phân tích yêu cầu", "viết đặc tả", module chưa có đặc tả | **Q1** |
| "Thêm chức năng/trang/CRUD/entity" | **Q2** |
| "Sửa lỗi", "bị lỗi", "trang báo exception" | **Q3** |
| Đổi cấu trúc DB, migration, seed, truy vấn chậm | **Q4** |
| Đăng nhập, phân quyền, khu Admin, form nhập liệu, `Web.config` | **Q2 hoặc Q3 + bắt buộc `security-auditor`** |
| Chấm bài, JudgeWorker, runner, toolchain, verdict | **Q5** |
| "Viết test", "tăng coverage" | `test-writer` (một mình) |
| "Review code/thiết kế", "refactor" | `oop-reviewer`, rồi `feature-developer` nếu người dùng đồng ý sửa |
| "Review bảo mật" | `security-auditor` |
| "Viết báo cáo", "vẽ UML", "phần thiết kế/bảo mật trong báo cáo" | **Q6** |
| "Chuẩn bị demo/nộp", "kiểm tra tổng thể" | **Q7** |

### Các quy trình

**Q1 — Đặc tả**
1. `spec-analyst` đọc nguồn và ghi vào `docs/specs/`.
2. Bạn trình bày câu hỏi mở và giả định cho người dùng, chờ xác nhận trước khi sang Q2.

**Q2 — Tính năng mới**
1. Chưa có đặc tả cho tính năng → chạy Q1 trước (có thể chỉ đặc tả riêng tính năng đó).
2. `feature-developer`: hiện thực theo `docs/specs/...`, gồm cả trang `.aspx`, khai báo `BRIK.csproj`, migration nếu cần.
3. **Song song**, cùng một lượt gọi:
   - `test-writer`: unit test + checklist thủ công `docs/testing/manual-checklist-<feature>.md`.
   - `oop-reviewer`: chế độ A, giới hạn ở các file vừa đổi.
   - `security-auditor`: bắt buộc nếu tính năng có form nhập liệu, `?id=`, auth, Admin hoặc judge; ngược lại thì bỏ qua.
4. Bạn tổng hợp: số test pass/fail, lỗi do code sản phẩm, phát hiện Cao/Critical.
5. Có lỗi cần sửa: hỏi người dùng nếu là thay đổi thiết kế; nếu chỉ là bug rõ ràng thì giao thẳng `feature-developer` (qua `SendMessage`). Sau đó `test-writer` chạy lại → **vòng 2**.
6. Bạn tự chạy `check-architecture.ps1` một lần cuối để kiểm chứng, rồi báo kết quả.

**Q3 — Sửa lỗi (test trước)**
1. `test-writer` viết test tái hiện lỗi; test phải **FAIL**. Nếu lỗi chỉ thấy được trên giao diện, viết bước tái hiện vào checklist.
2. `feature-developer` sửa cho tới khi test đó PASS mà không làm hỏng test khác.
3. Nếu lỗi liên quan tới quyền truy cập hoặc dữ liệu người dùng, chạy `security-auditor` cho phạm vi đã sửa.

**Q4 — Thay đổi database**
1. `feature-developer` làm theo skill `ef6-data`, tạo migration và tự đọc lại `Up()`/`Down()`.
2. Song song: `test-writer` (test `Category=Database` cho mapping/unique/RowVersion) và `oop-reviewer` (aggregate, ranh giới).
3. **Bạn hỏi người dùng trước khi chạy `Update-Database`** lên bất kỳ DB nào không phải LocalDB cá nhân.

**Q5 — Judge / chấm bài**
1. `feature-developer` làm theo skill `code-execution-sandbox`.
2. Song song:
   - `test-writer`: unit test với runner giả + `Category=Judge`.
   - `security-auditor`: **bắt buộc**, đối chiếu checklist judge + chạy `local-sandbox-smoke-test.ps1` **không kèm tài khoản** (kiểm được các giới hạn Job Object; các mục mạng/file FAIL là dự kiến).
3. Bài kiểm tra đầy đủ với `-RunnerUser brik-runner -RunnerPassword` cần mật khẩu, nên **người dùng tự chạy**. Bạn đưa lệnh cho họ và đọc kết quả họ dán lại.
4. Nếu máy chưa setup (thiếu `C:\brik-judge`, tài khoản `brik-runner`), hướng dẫn người dùng chạy `setup-local-judge.ps1` bằng PowerShell Administrator. **Agent không tự chạy script này.**

**Q6 — Báo cáo đồ án**

Chạy song song:
- `oop-reviewer` (chế độ C): class diagram, sequence diagram nộp bài → chấm, bảng OOP/SOLID/pattern → `docs/design/`.
- `security-auditor` (chế độ C): threat model STRIDE, các lớp bảo vệ judge và hạn chế → `docs/audits/threat-model.md`.
- `spec-analyst`: cập nhật ma trận truy vết và sơ đồ trang theo code hiện có → `docs/specs/`.

Sau đó bạn ghép thành mục lục báo cáo và chỉ ra phần còn thiếu.

**Q7 — Trước demo / nộp**
1. Chạy song song: `test-writer` (chạy **toàn bộ** test, kể cả Database và Judge nếu máy hỗ trợ), `oop-reviewer` (toàn repo), `security-auditor` (toàn repo + smoke test).
2. Bạn tự chạy 3 script kiểm tra ở mục *Lệnh thường dùng*, và nhờ người dùng chạy smoke test có `-RunnerUser` (xem Q5).
3. Lập danh sách: chặn demo (Critical/High, test fail) / nên sửa / ghi vào phần hạn chế của báo cáo.

### Mẫu prompt khi giao việc

Sub agent không thấy cuộc hội thoại, nên prompt phải tự đủ:
```
Mục tiêu: <một câu, kết quả mong muốn>
Phạm vi: <file/thư mục/trang được phép đụng; file KHÔNG được đụng>
Đặc tả: <docs/specs/...#US-xx, acceptance criteria chính>
Bối cảnh: <quyết định người dùng đã chốt, lỗi/stack trace nguyên văn, kết quả agent trước>
Ràng buộc: C# 7.3; khai báo BRIK.csproj; <ràng buộc riêng>
Đầu ra: <file báo cáo docs/... + tóm tắt ngắn theo mục "Kết quả trả về" của agent>
```

### Xử lý kết quả của sub agent

- Báo cáo review chi tiết nằm trong `docs/reviews/` và `docs/audits/`; agent chỉ gửi bản tóm tắt. Bạn **không** dán toàn bộ báo cáo vào chat, chỉ dẫn đường dẫn và nêu top phát hiện.
- **Kiểm chứng lời agent**: với khẳng định "build/test PASS", bạn chạy lại ít nhất lệnh test nhanh hoặc `check-architecture.ps1` trước khi báo người dùng là xong.
- Agent review chỉ báo cáo. Quyết định sửa thuộc về người dùng và bạn. Vấn đề Cao/Critical liên quan tới thiết kế thì hỏi người dùng trước khi giao sửa.
- Luôn chuyển cho người dùng: số test pass/fail/skip, lỗi còn lại, câu hỏi mở, những gì chưa kiểm tra được và lý do (thiếu LocalDB, chưa setup judge...).
- Khi đề xuất của các agent mâu thuẫn nhau (ví dụ `oop-reviewer` muốn thêm pattern, `security-auditor` muốn đơn giản hóa): ưu tiên bảo mật → KISS/YAGNI → khả năng giải thích trước giảng viên.

## Lệnh thường dùng

```powershell
# Tìm MSBuild (VS 2022/2026)
$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -prerelease -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1

& $msbuild BRIK.slnx /restore /p:RestorePackagesConfig=true /p:Configuration=Debug /v:minimal   # build toàn solution
dotnet test BRIK.Tests --filter "Category!=Judge&Category!=Database"                            # unit test nhanh
dotnet test BRIK.Tests --filter "Category=Database"                                             # cần LocalDB
dotnet test BRIK.Tests --filter "Category=Judge"                                                # cần C:\brik-judge đã setup
```

EF6 Migrations (Package Manager Console):
```powershell
Add-Migration <Name> -ProjectName BRIK.Infrastructure -StartUpProjectName BRIK
Update-Database -ProjectName BRIK.Infrastructure -StartUpProjectName BRIK
```

Script kiểm tra (chạy ở thư mục gốc, Windows PowerShell 5.1):
```powershell
powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-feature/scripts/check-architecture.ps1                # ranh giới layer, code-behind đụng DB, <%= %>, file thiếu trong csproj
powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-security/scripts/security-scan.ps1                     # quét bảo mật tĩnh + Web.config
powershell -ExecutionPolicy Bypass -File .claude/skills/code-execution-sandbox/scripts/local-sandbox-smoke-test.ps1     # giới hạn Job Object, mạng, ACL của judge
```
Setup máy chấm (một lần, **người dùng tự chạy** bằng PowerShell Administrator): `.claude/skills/code-execution-sandbox/scripts/setup-local-judge.ps1`.

Chạy ứng dụng: F5 trong Visual Studio với *Multiple startup projects* gồm `BRIK` và `BRIK.JudgeWorker`.

## Skills trong `.claude/skills`

| Skill | Agent dùng chính | Khi nào |
|---|---|---|
| `requirements-spec` | `spec-analyst` | SRS, user story, use case, sơ đồ trang |
| `webforms-feature` | `feature-developer` | Tính năng xuyên các layer, trang .aspx, DI |
| `webforms-ui` | `feature-developer` | Site.Master, Bootstrap 5, CodeMirror 5, User Control hiển thị, layout/responsive/a11y |
| `ef6-data` | `feature-developer` | DbContext, mapping, migration, seed, truy vấn |
| `code-execution-sandbox` | `feature-developer`, `security-auditor` | JudgeWorker, Job Object, toolchain, verdict |
| `dotnet-testing` | `test-writer` | xUnit net472, checklist thủ công |
| `oop-design-review` | `oop-reviewer` | OOP/SOLID, pattern, UML, phần thiết kế báo cáo |
| `webforms-security` | `security-auditor` | XSS, CSRF, IDOR, Forms Auth, Web.config, threat model |
| `graphify` | Agent chính, `Explore`, `oop-reviewer` | Hỏi về kiến trúc, quan hệ giữa file/class, luồng dữ liệu xuyên layer, liên kết docs ↔ code |

### Dùng `graphify` (knowledge graph của repo)

- Đồ thị nằm ở `graphify-out/` (`graph.json`, `GRAPH_REPORT.md`, `graph.html`), **đã gitignore** và được git hook (`post-commit`, `post-merge`, `post-checkout`, `post-rewrite`) tự cập nhật. File/thư mục bị bỏ qua khai báo trong `.graphifyignore` (thư viện front-end, ảnh, `.claude/`, `SRS.pdf`).
- **Có `graphify-out/graph.json` thì hỏi đồ thị trước** cho câu hỏi cấu trúc, rồi mới `Read` file cụ thể để xác nhận:
  ```bash
  graphify query "Luồng nộp bài từ Problems/Detail.aspx tới JudgeService?"  # BFS, ngữ cảnh rộng
  graphify query "Ai gọi ISubmissionRepository?" --dfs --budget 1500        # lần theo một đường
  graphify path "IJudgeService" "BRIK.Infrastructure/Judging/LocalProcessCodeRunner.cs::LocalProcessCodeRunner"  # trùng tên thì dùng path::symbol
  graphify explain "ISubmissionRepository"                                  # giải thích một node
  ```
- Tra cứu đơn lẻ ("X định nghĩa ở đâu") thì `Grep` vẫn nhanh hơn. Đồ thị có ích khi cần quan hệ mà tìm chuỗi không thấy: docs ↔ code, phụ thuộc xuyên project, "god node", vòng phụ thuộc. Cạnh `INFERRED`/`AMBIGUOUS` chỉ là gợi ý, phải kiểm chứng bằng code.
- Đồ thị cũ hoặc thiếu (vừa đổi nhiều file chưa commit): `/graphify . --update` (chỉ trích lại file thay đổi); sau khi xóa/đổi tên nhiều file: `--force`. Không chạy `--mode deep` hay build lại toàn bộ khi không cần, vì trích ngữ nghĩa docs tốn token.
- Khi giao việc khảo sát rộng cho `Explore`/`oop-reviewer`, nhắc agent dùng `graphify query` trước. `oop-reviewer` có thể dùng `GRAPH_REPORT.md` (community, god node) làm đầu vào cho phần đánh giá ranh giới layer, nhưng kết luận phải dựa trên code.
- Không commit `graphify-out/`, không đưa nó vào `BRIK.csproj`.

## Không làm

- Không commit secret: chuỗi kết nối, `Seed:AdminPassword`, `Judge:RunnerPassword`. Chúng nằm trong `ConnectionStrings.config` / `AppSettings.secrets.config` (đã gitignore). Chỉ commit `*.example.config`.
- Không tự chạy `setup-local-judge.ps1`, không tự tạo tài khoản Windows, sửa ACL hay firewall. Đây là thay đổi hệ thống, người dùng tự chạy.
- Không thêm package NuGet lớn khi chưa cần. Hỏi trước nếu thay đổi kiến trúc hoặc nâng target framework.
- Không xóa/sửa migration đã áp dụng lên database dùng chung.
- Không sửa `.designer.cs` bằng tay, trừ khi để làm khớp field với markup.
- Không dùng `<%= %>`/`Response.Write` với dữ liệu người dùng. Không tắt `ValidateRequest`, `EnableViewStateMac`, `EnableEventValidation`.
- Không chạy code người dùng (hay code thử nghiệm "độc hại") ngoài Job Object.
