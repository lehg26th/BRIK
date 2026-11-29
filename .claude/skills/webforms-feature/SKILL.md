---
name: webforms-feature
description: Thêm một tính năng mới cho BRIK (ASP.NET Web Forms, .NET Framework 4.7.2, C# 7.3) xuyên suốt Domain → Application → Infrastructure → trang .aspx/.ascx → Tests theo kiến trúc phân lớp, kèm script kiểm tra vi phạm phụ thuộc, code-behind truy cập DB, <%= %> và file chưa khai báo trong BRIK.csproj. Dùng khi người dùng yêu cầu "thêm chức năng", "tạo trang...", "thêm entity", "CRUD ...", "thêm form", "user control", hoặc hỏi code nên đặt ở đâu.
---

# Thêm tính năng (Web Forms + kiến trúc phân lớp)

Tài nguyên:
- `references/code-templates.md` – code mẫu C# 7.3 cho từng layer: BaseEntity, Result, entity, DTO, service, repository, DI + `WebObjectActivator`, `BasePage`, trang `.aspx` (Model Binding, async, UpdatePanel), khai báo trong `BRIK.csproj`, csproj SDK-style cho project mới.
- `scripts/check-architecture.ps1` – kiểm tra tham chiếu project, `using` bị cấm, code-behind đụng DB, `<%= %>`, `static` field trong page, file chưa có trong `BRIK.csproj`. Chạy: `powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-feature/scripts/check-architecture.ps1`

## Quy tắc phụ thuộc (bắt buộc)

```
BRIK (Web) ──► Application ──► Domain
     └──────► Infrastructure ──► Application
BRIK.JudgeWorker ──► Application, Infrastructure
BRIK.Tests ──► Domain, Application, Infrastructure   (KHÔNG tham chiếu project web)
```

## Bước 0 — Khảo sát trước khi viết

1. Đọc `Global.asax.cs`, `App_Start/DependencyConfig.cs`, `Site.Master`, `BasePage` và một trang có sẵn của feature tương tự, để **bắt chước quy ước hiện tại**. Quy ước trong repo được ưu tiên hơn template.
2. Kiểm tra hạ tầng chung đã có chưa: `BaseEntity`, `Result<T>`, `IUnitOfWork`, `IClock`, `ICurrentUser`, `AppDbContext`, `DependencyConfig`, `BasePage`, trang lỗi. Thiếu cái nào thì tạo theo `references/code-templates.md` **một lần**, sau đó tái sử dụng.
3. Nếu các project `BRIK.Domain/Application/Infrastructure` chưa tồn tại (giai đoạn 0): tạo bằng mẫu csproj SDK-style ở `code-templates.md` §0, thêm vào `BRIK.slnx`, thêm `ProjectReference` vào `BRIK.csproj`.
4. Nếu yêu cầu mơ hồ (ai được dùng? hiển thị gì? lỗi nào?): dựa vào đặc tả trong `docs/specs/` (skill `requirements-spec`). Không có đặc tả thì hỏi người dùng.

## Bước 1 — Quyết định code đặt ở đâu

Duyệt bảng từ trên xuống, dừng ở dòng đầu tiên khớp:

| Câu hỏi | Nếu ĐÚNG → đặt ở |
|---|---|
| Là quy tắc luôn đúng bất kể UI/DB (invariant, chuyển trạng thái, tính toán nghiệp vụ)? | **Domain**, dưới dạng method của entity/value object |
| Là điều phối một hành động người dùng (lấy dữ liệu, kiểm tra quyền sở hữu, gọi domain, lưu)? | **Application**, trong service theo feature |
| Cần lấy/lưu một aggregate (User, Problem, Tag, Submission, Comment)? | Repository interface ở **Domain/Interfaces**, hiện thực ở **Infrastructure** |
| Cần nói chuyện với thế giới bên ngoài khác (file, process, Job Object, đồng hồ, băm mật khẩu, user hiện tại, UoW)? | Interface ở **Application/Abstractions**, hiện thực ở **Infrastructure** (hoặc Web với `ICurrentUser`) |
| Liên quan HTTP/Web Forms (control, postback, query string, cookie, Session, Forms Auth, redirect)? | **BRIK (Web)**: code-behind / `.ascx` / `Global.asax` |
| Chỉ là định dạng dữ liệu vào/ra? | DTO (class bất biến) ở **Application** |
| Phần UI lặp lại ở ≥ 2 trang? | User Control `.ascx` trong `BRIK/Controls/` |

Các phản mẫu thường gặp và cách sửa:
- `if (submission.Status != Pending) ...` nằm trong service → chuyển vào `Submission.StartJudging()`.
- Code-behind `using (var db = new AppDbContext())` → tạo method ở repository/queries và service, rồi inject service vào page qua constructor.
- `gv.DataSource = db.Problems.ToList()` → service trả DTO, dùng Model Binding `ItemType` + `SelectMethod`.
- Service gọi `HttpContext.Current.User` → `ICurrentUser` (adapter `HttpCurrentUser` nằm ở project web).
- `DateTime.Now` rải rác trong domain → nhận `DateTime now` làm tham số (Application lấy từ `IClock`).

## Bước 2 — Domain (`BRIK.Domain`)

- Tạo trong `Entities/`, `ValueObjects/`, `Enums/`, `Common/` (BaseEntity, DomainException, DomainErrorCodes), `Events/`, `Interfaces/` (repository interface theo aggregate root, chỉ dùng kiểu Domain + BCL).
- Constructor `protected` không tham số (cho EF6) + factory `static Create(...)` kiểm tra invariant, ném `DomainException` khi sai.
- Setter `private`. Collection cho EF6 khai báo `internal virtual ICollection<T>` và expose ra ngoài dạng `IReadOnlyCollection<T>`. `AssemblyInfo`/csproj có `InternalsVisibleTo("BRIK.Infrastructure")` và `InternalsVisibleTo("BRIK.Tests")`.
- Mỗi lần chuyển trạng thái là một method có tên nghiệp vụ, có kiểm tra trạng thái nguồn.
- Không dùng attribute EF/DataAnnotations, không tham chiếu `System.Web` hay NuGet.

## Bước 3 — Application (`BRIK.Application`)

- Mỗi feature một thư mục `BRIK.Application/<Feature>/`, gồm `Dtos/`, `<Feature>Service.cs` (lệnh) và `<Feature>Queries.cs` (đọc, trả DTO), cùng validator.
- Interface hạ tầng (không phải repository) đặt ở `BRIK.Application/Abstractions/`. Repository interface ở `BRIK.Domain/Interfaces/`.
- Service trả `Result` / `Result<T>` cho lỗi nghiệp vụ dự kiến (NotFound, Validation, Conflict, Forbidden, RateLimited). Chỉ ném exception cho lỗi không lường trước.
- Kiểm tra **quyền sở hữu và role** ở đây. Lấy user từ `ICurrentUser` được inject, không nhận `userId` từ query string, HiddenField hay ViewState.
- Map entity sang DTO bằng method tĩnh hoặc projection. Không lộ entity ra ngoài.
- Method I/O là `async Task<...>` và nhận `CancellationToken`.
- Đăng ký trong `ServiceCollectionExtensions.AddApplication()`.

## Bước 4 — Infrastructure (`BRIK.Infrastructure`)

- Repository/queries chỉ chứa truy vấn EF6, không chứa nghiệp vụ.
- Mỗi entity mới cần `EntityTypeConfiguration<T>` (xem skill `ef6-data`), `DbSet<T>` (nếu là aggregate root) và migration mới.
- Đăng ký trong `ServiceCollectionExtensions.AddInfrastructure(connectionString)`. `AppDbContext` và repository đăng ký Scoped.

## Bước 5 — Web (`BRIK`)

1. Tạo `X.aspx` + `X.aspx.cs` + `X.aspx.designer.cs` trong thư mục đúng khu vực (`Problems/`, `Submissions/`, `Account/`, `Admin/`). Dùng `MasterPageFile="~/Site.Master"`. Trang có I/O thì thêm `Async="true"`.
2. Code-behind kế thừa `BasePage`, nhận service qua **constructor** (`WebObjectActivator`). Không dùng `new` cho service.
3. Hiển thị dữ liệu:
   - Danh sách: `ListView`/`Repeater`/`GridView` + `DataPager`, `ItemType` là DTO, `SelectMethod` gọi service, `<%#: Item.X %>`.
   - Giá trị đơn: `<asp:Literal Mode="Encode">`, hoặc `<%: %>`. Lưu ý **`asp:Label.Text` không tự mã hóa**.
   - Control chỉ hiển thị thì đặt `EnableViewState="false"`.
4. Form: Validation Controls (`RequiredFieldValidator`, `RegularExpressionValidator`, `CustomValidator`) cùng `ValidationGroup`. Trong handler, kiểm tra `if (!Page.IsValid) return;` rồi gọi service và hiện `Result.Error` bằng `ShowError`/`ModelState.AddModelError`.
5. Lỗi: NotFound/Forbidden → `throw new HttpException(404, "Not found")`. Validation → hiện trên form. Thành công → `Response.Redirect(url, false)` + `Context.ApplicationInstance.CompleteRequest()` (PRG pattern).
6. Phân quyền: thư mục `/Admin` dùng `<location path="Admin">` trong `Web.config`. Trang cần đăng nhập dùng `<location>` hoặc `BasePage.RequireLogin()`. **Service vẫn phải kiểm tra lại** quyền.
7. **Khai báo mọi file mới trong `BRIK.csproj`** (mẫu ở `code-templates.md` §10). Field control trong `.designer.cs` phải khớp với `ID` trong markup.
8. Nếu cần trang tự làm mới (trạng thái chấm): dùng `ScriptManager` (trong `Site.Master`) + `UpdatePanel` + `asp:Timer`, và tắt Timer khi đã có kết quả cuối.

## Bước 6 — Tests

Tối thiểu: 1 test cho mỗi invariant domain mới, 1 test happy path + 1 test lỗi + 1 test phân quyền cho service (skill `dotnet-testing`). Phần UI thì ghi checklist kiểm thử thủ công: trang nào, thao tác gì, kỳ vọng gì.

## Bước 7 — Xác minh (không bỏ qua)

```powershell
$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -prerelease -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
& $msbuild BRIK.slnx /restore /p:RestorePackagesConfig=true /p:Configuration=Debug /v:minimal
dotnet test BRIK.Tests --filter "Category!=Judge&Category!=Database"
powershell -ExecutionPolicy Bypass -File .claude/skills/webforms-feature/scripts/check-architecture.ps1
```
Báo cáo kết quả thật của cả 3 lệnh. Script trả exit code ≠ 0 thì phải sửa vi phạm trước khi kết thúc.
Markup `.aspx` chỉ được compile khi trang được mở lần đầu. Nếu muốn bắt lỗi markup lúc build, chạy thêm `aspnet_compiler -v / -p . -errorstack` (trong `%WINDIR%\Microsoft.NET\Framework\v4.0.30319\`), hoặc liệt kê các trang để người dùng mở thử.

## Checklist hoàn thành

- [ ] Script kiến trúc PASS, không có cảnh báo "not included in BRIK.csproj".
- [ ] Không entity nào xuất hiện trong code-behind (`ItemType`, `DataSource`).
- [ ] Không có `<%= %>` / `Label.Text = <dữ liệu người dùng>` chưa mã hóa.
- [ ] Mọi `?id=` / `CommandArgument` đều được service kiểm tra quyền sở hữu.
- [ ] Method I/O là `async` + `CancellationToken`, trang có `Async="true"`, không có `.Result`/`.Wait()`.
- [ ] Migration mới (nếu có) đã được đọc lại.
- [ ] Test mới PASS, build không có warning mới. Code đúng C# 7.3.
