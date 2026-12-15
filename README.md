<div align="center">

<a href="#">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="Content/images/brik-logo-white.png">
    <img src="Content/images/brik-logo.png" alt="BRIK" width="260">
  </picture>
</a>

### Nền tảng luyện thuật toán kiểu LeetCode, xây dựng bằng ASP.NET Web Forms

Chọn bài · Viết code ngay trên trình duyệt · Chấm tự động trên test công khai và test ẩn

<br>

![.NET Framework](https://img.shields.io/badge/.NET_Framework-4.7.2-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-7.3-239120?style=for-the-badge&logo=csharp&logoColor=white)
![ASP.NET Web Forms](https://img.shields.io/badge/ASP.NET-Web_Forms-0078D4?style=for-the-badge&logo=dotnet&logoColor=white)
![SQL Server](https://img.shields.io/badge/SQL_Server-LocalDB-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)
<br>
![Entity Framework](https://img.shields.io/badge/Entity_Framework-6.5-68217A?style=for-the-badge)
![Bootstrap](https://img.shields.io/badge/Bootstrap-5.3-7952B3?style=for-the-badge&logo=bootstrap&logoColor=white)
![xUnit](https://img.shields.io/badge/tested_with-xUnit-5E2CA5?style=for-the-badge)
![Windows](https://img.shields.io/badge/platform-Windows-0078D6?style=for-the-badge&logo=windows&logoColor=white)

<br>

[Tính năng](#tính-năng) •
[Công nghệ](#công-nghệ) •
[Kiến trúc](#kiến-trúc) •
[Cài đặt](#cài-đặt--chạy) •
[Bảo mật](#bảo-mật) •
[Kiểm thử](#kiểm-thử)

</div>

---

## Giới thiệu

**BRIK** là website luyện lập trình thu nhỏ theo phong cách LeetCode, là đồ án cuối kỳ môn **Lập trình ASP.NET**. Người dùng chọn bài, viết lời giải vào **hàm mẫu có sẵn** bằng **C#**, **Python 3** hoặc **C++**, chạy thử với ví dụ rồi nộp bài. Máy chấm chạy code trong một **sandbox cục bộ trên Windows** (Job Object + tài khoản quyền thấp + firewall) và trả về verdict trong vài giây.

<!-- Gợi ý: thêm ảnh chụp màn hình vào Content/images/ rồi bỏ comment dòng dưới
<p align="center"><img src="Content/images/screenshot-problem-detail.png" alt="Trang làm bài" width="90%"></p>
-->

## Tính năng

<table>
<tr>
<td width="50%" valign="top">

#### Người dùng
- Đăng ký, đăng nhập, hồ sơ cá nhân, đổi mật khẩu
- Danh sách bài: lọc **Easy / Medium / Hard**, lọc theo tag, tìm kiếm, phân trang
- Trạng thái từng bài: *Đã giải* / *Đã thử*
- Trình soạn code **CodeMirror**, hàm mẫu sinh tự động cho 3 ngôn ngữ
- **Chạy thử** trên test mẫu, **Nộp bài** trên toàn bộ test
- Lịch sử nộp bài, thống kê, kỹ năng thuật toán, chuỗi ngày luyện tập
- **Bảng xếp hạng** theo điểm (Easy 1 · Medium 2 · Hard 3)
- **Bình luận** dưới mỗi bài: trả lời, sửa, xóa, like

</td>
<td width="50%" valign="top">

#### Quản trị viên
- Trang tổng quan số liệu hệ thống
- Soạn bài theo vòng đời **Draft → Published → Archived**
- Khai báo chữ ký hàm, time limit, memory limit
- Quản lý **test case** công khai và ẩn
- Quản lý **tag**
- Quản lý **người dùng**: khóa theo thời hạn, mở khóa, đổi vai trò
- Tra cứu và lọc mọi **submission**

#### Máy chấm
| Verdict | Ý nghĩa |
|:---:|---|
| **AC** | Accepted |
| **WA** | Wrong Answer |
| **TLE** | Time Limit Exceeded |
| **MLE** | Memory Limit Exceeded |
| **RE** | Runtime Error |
| **CE** | Compilation Error |

</td>
</tr>
</table>

## Công nghệ

| Hạng mục | Công nghệ |
|---|---|
| **Nền tảng** | .NET Framework 4.7.2 · C# 7.3 · IIS Express |
| **Giao diện** | ASP.NET Web Forms: Master Page, User Control, Model Binding, Validation Controls, UpdatePanel |
| **Front-end** | Bootstrap 5.3 · CodeMirror 5 · Lucide icons |
| **Dữ liệu** | Entity Framework 6.5 (Code First + Migrations) · SQL Server / LocalDB |
| **Xác thực** | Forms Authentication · băm mật khẩu PBKDF2-SHA256 · phân quyền `User` / `Admin` |
| **DI** | `Microsoft.Extensions.DependencyInjection` gắn vào `HttpRuntime.WebObjectActivator` |
| **Nội dung** | Markdig (Markdown đề bài) · HtmlSanitizer |
| **Máy chấm** | Windows Job Object · tài khoản `brik-runner` · ACL · Windows Firewall |
| **Toolchain** | Python 3 embeddable · MinGW-w64 `g++` · Roslyn `csc` |
| **Kiểm thử** | xUnit 2 (net472) |

## Kiến trúc

Kiến trúc phân lớp theo hướng **Clean Architecture**, phụ thuộc chỉ đi vào trong.

```mermaid
flowchart LR
    Web["BRIK<br/>Web Forms UI"] --> App["BRIK.Application<br/>Use case · DTO · Interface"]
    Web --> Infra["BRIK.Infrastructure<br/>EF6 · Repository · Runner"]
    Worker["BRIK.JudgeWorker<br/>Console chấm bài"] --> App
    Worker --> Infra
    Infra --> App
    App --> Domain["BRIK.Domain<br/>Entity · Value Object · Event"]
    Infra --> Domain
```

| Project | Vai trò |
|---|---|
| `BRIK` | Trang `.aspx/.ascx`, `Site.Master`, code-behind mỏng, composition root (`App_Start/DependencyConfig.cs`) |
| `BRIK.Domain` | Entity giàu hành vi, value object, enum, domain event, repository interface. Không phụ thuộc gì |
| `BRIK.Application` | Service theo tính năng, DTO, `Result<T>`, `JudgeService` |
| `BRIK.Infrastructure` | `AppDbContext`, migration, repository, `Pbkdf2PasswordHasher`, `JobObject`, `LocalProcessCodeRunner` |
| `BRIK.JudgeWorker` | Console x64: lấy submission *Pending*, chấm song song theo slot, khôi phục job kẹt |
| `BRIK.Tests` | Unit test, integration test EF (`Category=Database`), test máy chấm thật (`Category=Judge`) |

**Design pattern:** Strategy (sinh hàm mẫu, toolchain theo ngôn ngữ) · Factory · Repository / Unit of Work · Template Method (quy trình chấm) · Domain Event.

### Luồng nộp bài

```mermaid
sequenceDiagram
    autonumber
    actor U as Người dùng
    participant W as Web (Detail.aspx)
    participant DB as SQL Server
    participant J as JudgeWorker
    participant S as Sandbox (Job Object)
    U->>W: Nộp bài
    W->>DB: Lưu Submission (Pending)
    W-->>U: Chuyển tới trang kết quả
    loop mỗi 1 giây
        J->>DB: Lấy submission Pending
    end
    J->>S: Biên dịch + chạy từng test dưới brik-runner
    S-->>J: Output, thời gian, bộ nhớ
    J->>DB: Cập nhật verdict (AC/WA/TLE/MLE/RE/CE)
    U->>W: Trang kết quả tự cập nhật
    W-->>U: Hiện verdict
```

> Web **không bao giờ tự chạy code người dùng**: nó chỉ ghi bản ghi *Pending*. Code chỉ chạy trong process con của JudgeWorker, bọc bởi Job Object.

### Cấu trúc thư mục

```
BRIK/
├── Account/  Admin/  Problems/  Submissions/   # các trang .aspx
├── Controls/            # User Control: CodeEditor, VerdictBadge, ProblemDiscussion, ...
├── App_Start/           # DependencyConfig: đăng ký DI, scope theo request
├── Common/  Security/   # adapter phụ thuộc System.Web (HttpCurrentUser, Flash, ...)
├── Content/  Scripts/   # CSS, JS, font, ảnh, CodeMirror
├── BRIK.Domain/
├── BRIK.Application/
├── BRIK.Infrastructure/
├── BRIK.JudgeWorker/
├── BRIK.Tests/
├── tools/               # setup máy chấm, smoke test, kiểm tra kiến trúc, quét bảo mật
├── Site.Master  Global.asax  Web.config
└── BRIK.slnx  BRIK.csproj
```

## Cài đặt & chạy

### Yêu cầu

- Windows 10/11 x64
- Visual Studio 2022 (17.13+) hoặc 2026, workload **ASP.NET and web development** và **.NET Framework 4.7.2 targeting pack**
- SQL Server LocalDB (đi kèm Visual Studio) hoặc SQL Server

### 1. Clone

```bash
git clone https://github.com/letrankhang/BRIK.git
cd BRIK
```

### 2. Cấu hình

Copy các file mẫu thành file thật (file thật đã nằm trong `.gitignore`):

| Tạo file | Từ file mẫu | Ở đâu |
|---|---|---|
| `ConnectionStrings.config` | `ConnectionStrings.example.config` | thư mục gốc **và** `BRIK.JudgeWorker\` |
| `AppSettings.secrets.config` | `AppSettings.secrets.example.config` | thư mục gốc **và** `BRIK.JudgeWorker\` |

```xml
<connectionStrings>
  <add name="Default" providerName="System.Data.SqlClient"
       connectionString="Data Source=(localdb)\MSSQLLocalDB;Initial Catalog=BRIK;Integrated Security=True;MultipleActiveResultSets=True" />
</connectionStrings>
```

> [!IMPORTANT]
> Hai file `ConnectionStrings.config` phải trỏ **cùng một database**. Nếu lệch, bài nộp sẽ đứng mãi ở *Pending*.

### 3. Build và tạo database

Mở `BRIK.slnx` → **Build Solution**, sau đó trong **Package Manager Console**:

```powershell
Update-Database -ProjectName BRIK.Infrastructure -StartUpProjectName BRIK
```

Lệnh này áp migration rồi seed tag, bài mẫu và tài khoản `admin` (mật khẩu lấy từ `Seed:AdminPassword` trong `AppSettings.secrets.config`).

### 4. Chuẩn bị máy chấm (một lần)

<details>
<summary><b>Setup đầy đủ (khuyến nghị cho máy demo)</b></summary>

<br>

Mở **Windows PowerShell (Administrator)** ở thư mục gốc repo:

```powershell
Set-ExecutionPolicy -Scope Process Bypass -Force
$pw = Read-Host -AsSecureString "Password for brik-runner"
& .\tools\setup-local-judge.ps1 -ProjectRoot (Get-Location).Path -RunnerPassword $pw
```

Script tạo `C:\brik-judge\`, tài khoản `brik-runner`, ACL Deny trên thư mục project và firewall rule chặn mạng. Sau đó:

1. Copy toolchain:
   - Python 3 *embeddable* (x64) → `C:\brik-judge\python\`
   - MinGW-w64 → `C:\brik-judge\mingw\`
   - Thư mục `tasks\net472\` của NuGet `Microsoft.Net.Compilers.Toolset` → `C:\brik-judge\roslyn\`
2. Ghi `Judge:RunnerUser` và `Judge:RunnerPassword` vào `BRIK.JudgeWorker\AppSettings.secrets.config`.
3. Kiểm tra:
   ```powershell
   & .\tools\local-sandbox-smoke-test.ps1 -RunnerUser brik-runner -RunnerPassword $pw
   ```

</details>

<details>
<summary><b>Demo mode (thử nhanh, không cần quyền Admin)</b></summary>

<br>

Trong `BRIK.JudgeWorker\App.config` đặt `Judge:AllowDemoMode` = `true` và copy toolchain vào `C:\brik-judge\` như trên. Code vẫn bị giới hạn thời gian / RAM / số process, nhưng chạy dưới user hiện tại, đọc được file và có mạng. **Chỉ dùng để thử nghiệm một mình.**

</details>

### 5. Chạy

**Solution → Configure Startup Projects → Multiple startup projects**, đặt *Start* cho `BRIK` và `BRIK.JudgeWorker`, rồi nhấn **F5**.

Web chạy tại **https://localhost:44391/**

## Bảo mật

| Mối đe dọa | Biện pháp |
|---|---|
| Lộ mật khẩu | PBKDF2-SHA256, salt 16 byte, ≥ 100.000 vòng |
| Chiếm phiên | Cookie `HttpOnly`, `requireSSL`, `SameSite=Lax` |
| CSRF | `ViewStateUserKey` + anti-XSRF token trong `Site.Master` |
| XSS | Mã hóa output `<%: %>` / `<%#: %>`, Markdown được sanitize |
| IDOR | Mọi `?id=` / `CommandArgument` kiểm tra chủ sở hữu ở service, không có quyền → 404 |
| Leo quyền | `/Admin` chặn bằng `Web.config` **và** kiểm tra lại role trong service |
| Lộ test ẩn | Test ẩn không bao giờ có trong DTO gửi cho người dùng |
| Code độc hại | Job Object (RAM, CPU, 1 process) · tài khoản `brik-runner` · ACL Deny · firewall chặn mạng · dọn slot sau mỗi lần chấm |

> [!WARNING]
> Sandbox của BRIK không cô lập ở mức kernel như container/VM. Máy chấm chỉ dùng để demo trên máy cá nhân, **không mở public**.

## Kiểm thử

```powershell
dotnet test BRIK.Tests --filter "Category!=Judge&Category!=Database"   # unit test, không cần gì thêm
dotnet test BRIK.Tests --filter "Category=Database"                    # cần LocalDB
dotnet test BRIK.Tests --filter "Category=Judge"                       # cần C:\brik-judge đã setup
```

Script kiểm tra (chạy ở thư mục gốc):

```powershell
powershell -ExecutionPolicy Bypass -File tools/check-architecture.ps1   # ranh giới layer, code-behind đụng DB, file thiếu trong csproj
powershell -ExecutionPolicy Bypass -File tools/security-scan.ps1        # quét bảo mật tĩnh + Web.config
```

---

<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="Content/images/brik-logo-white.png">
  <img src="Content/images/brik-logo.png" alt="BRIK" width="110">
</picture>


<div align="center">

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="Content/images/brik-logo-white.png">
  <img src="Content/images/brik-logo.png" alt="BRIK" width="110">
</picture>

## Thành viên

<table width="100%">
<tr>
<th align="center" width="6%">STT</th>
<th align="left" width="20%">Họ và tên</th>
<th align="center" width="16%">MSSV</th>
<th align="center" width="28%">GitHub</th>
<th align="center" width="15%">Vai trò</th>
</tr>
<tr>
<td align="center">1</td>
<td>Lê Trần Khang</td>
<td align="center">0024416242</td>
<td align="center"><a href="https://github.com/letrankhang">@letrankhang</a></td>
<td align="center">Leader</td>
</tr>
<tr>
<td align="center">2</td>
<td>Lê Hồng Gấm</td>
<td align="center">0024418359</td>
<td align="center"><a href="https://github.com/lehg26th">@lehg26th</a></td>
<td align="center">Member</td>
</tr>
<tr>
<td align="center">3</td>
<td>Trần Thái Kiệt</td>
<td align="center">0024418590</td>
<td align="center"><a href="https://github.com/karie-212">@karie-212</a></td>
<td align="center">Member</td>
</tr>
</table>

<sub>Đồ án cuối kỳ môn <b>Lập trình ASP.NET</b> · 2026</sub>

</div>


<sub>Đồ án cuối kỳ môn <b>Lập trình ASP.NET</b> · 2026</sub>

</div>
