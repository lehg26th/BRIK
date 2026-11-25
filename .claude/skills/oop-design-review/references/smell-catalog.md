# Smell catalog — phát hiện & refactor (C# 7.3, Web Forms)

| # | Smell (cách phát hiện) | Nguyên tắc | Refactoring |
|---|---|---|---|
| 1 | `{ get; set; }` public trên entity; service/page gán `entity.Status = ...` | Đóng gói | Encapsulate Field → method nghiệp vụ |
| 2 | `public List<T> Items` lộ ra ngoài | Đóng gói | Collection `internal` cho EF + `IReadOnlyCollection<T>` + `AddX()` |
| 3 | Entity chỉ có property, mọi logic nằm trong `*Service` (anemic) | Đóng gói / Tell-Don't-Ask | Move Method vào entity |
| 4 | `switch (language)` / `if (type == ...)` lặp ở ≥ 2 nơi | OCP, Đa hình | Replace Conditional with Polymorphism → Strategy |
| 5 | `new ConcreteService()` / `new AppDbContext()` trong page hoặc service | DIP | Extract Interface + constructor injection (WebObjectActivator) |
| 6 | Constructor > 5 dependency, class > 300 dòng | SRP | Extract Class theo trách nhiệm |
| 7 | Interface có method mà implementer ném `NotImplementedException` | ISP, LSP | Tách interface nhỏ |
| 8 | Lớp con override làm yếu hậu điều kiện / ném `NotSupportedException` | LSP | Dùng composition, bỏ kế thừa |
| 9 | Kế thừa chỉ để dùng lại helper (`ProblemService : BaseHelper`) | Composition over inheritance | Inject helper |
| 10 | Truyền `string` thô cho khái niệm nghiệp vụ (slug, email) nhiều nơi kèm validate lặp | Primitive Obsession | Value Object (`Slug`, `Email`) |
| 11 | Method > 4 tham số | — | Introduce Parameter Object (class bất biến) |
| 12 | **Fat code-behind**: `*.aspx.cs` có `if` nghiệp vụ, `using System.Data.Entity`, `db.` | SRP, ranh giới layer | Move to Application service; trang chỉ gọi service + bind DTO |
| 13 | `catch (Exception) { }` nuốt lỗi | — | Bắt cụ thể, log, chuyển thành `Result`/verdict |
| 14 | `static` mutable state, `HttpContext.Current` trong Application, service locator | DIP, testability | Constructor injection; `ICurrentUser` |
| 15 | `DateTime.Now`, `Guid.NewGuid()`, `Random` trong logic cần test | Testability | Inject `IClock` / truyền giá trị vào |
| 16 | **Entity bind lên control** (`gv.DataSource = db.Problems.ToList()`) | Ranh giới layer, bảo mật | Service trả DTO; Model Binding `ItemType=DTO` |
| 17 | **Session làm biến toàn cục** (`Session["Problem"]`, `Session["UserId"]` thay cho identity) | Đóng gói, bảo mật | `ICurrentUser` đọc từ `User.Identity`; dữ liệu đọc lại từ DB hoặc query string |
| 18 | **`static` field trong Page/UserControl** | Thread-safety | Field instance; dữ liệu dùng chung → cache có kiểm soát |
| 19 | Logic trùng lặp ở nhiều trang (thông báo, xử lý `Result`) | DRY | `BasePage` mỏng hoặc User Control; không nhồi mọi thứ vào `BasePage` |

## Ví dụ trước / sau

### Smell 1 + 3: Anemic entity

Trước:
```csharp
public class Problem
{
    public ProblemStatus Status { get; set; }
    public List<TestCase> TestCases { get; set; } = new List<TestCase>();
}

// ProblemEdit.aspx.cs
if (problem.TestCases.Count(t => t.IsHidden) == 0) lblError.Text = "...";
problem.Status = ProblemStatus.Published;
db.SaveChanges();
```

Sau:
```csharp
public class Problem : BaseEntity
{
    protected Problem() { }

    public ProblemStatus Status { get; private set; }
    internal virtual ICollection<TestCase> TestCaseSet { get; private set; } = new List<TestCase>(); // EF6 map qua InternalsVisibleTo
    public IReadOnlyCollection<TestCase> TestCases { get { return TestCaseSet.ToList().AsReadOnly(); } }

    public void AddTestCase(string input, string expected, bool isHidden, DateTime now)
    {
        if (Status == ProblemStatus.Archived) throw new DomainException("Archived problem cannot be changed.");
        TestCaseSet.Add(TestCase.Create(input, expected, isHidden, TestCaseSet.Count + 1, now));
    }

    public void Publish()
    {
        if (Status != ProblemStatus.Draft) throw new DomainException("Only draft problems can be published.");
        if (!TestCaseSet.Any(t => !t.IsHidden)) throw new DomainException("Need at least one sample test.");
        if (!TestCaseSet.Any(t => t.IsHidden)) throw new DomainException("Need at least one hidden test.");
        Status = ProblemStatus.Published;
    }
}
```

### Smell 12 + 16: Fat code-behind, bind entity

Trước (`Problems/Default.aspx.cs`):
```csharp
protected void Page_Load(object sender, EventArgs e)
{
    using (var db = new AppDbContext())
    {
        var q = db.Problems.Where(p => p.Status == ProblemStatus.Published);
        if (ddlDifficulty.SelectedValue != "") q = q.Where(p => p.Difficulty == (Difficulty)int.Parse(ddlDifficulty.SelectedValue));
        gvProblems.DataSource = q.ToList();   // entity lên UI, không phân trang
        gvProblems.DataBind();
    }
}
```

Sau:
```csharp
public partial class Default : BasePage
{
    private readonly IProblemQueries _problems;
    public Default(IProblemQueries problems) { _problems = problems; }

    // <asp:ListView ItemType="BRIK.Application.Problems.ProblemListItemDto" SelectMethod="GetProblems" ...>
    public IEnumerable<ProblemListItemDto> GetProblems(
        [QueryString("difficulty")] Difficulty? difficulty, [QueryString("tag")] string tag, [QueryString("q")] string search,
        int startRowIndex, int maximumRows, out int totalRowCount)
    {
        // IProblemQueries tự lấy userId từ ICurrentUser; trang không truyền userId
        var page = _problems.Search(new ProblemFilter(difficulty, tag, search), startRowIndex, Math.Min(maximumRows, 100));
        totalRowCount = page.Total;
        return page.Items;
    }
}
```
(Model Binding `SelectMethod` là đồng bộ. Nếu cần async, dùng `RegisterAsyncTask` + `DataSource`/`DataBind()`.)

### Smell 4: switch theo ngôn ngữ

Trước:
```csharp
switch (submission.Language)
{
    case Language.Python: /* python.exe -I -B main.py */ break;
    case Language.CSharp: /* csc.exe ... rồi chạy main.exe */ break;
}
```
Sau: mỗi ngôn ngữ một `ILanguageProfile` (Strategy), chọn bằng factory/dictionary. Xem `patterns-minileetcode.md` §1–2. Thêm ngôn ngữ = thêm 1 class + 1 dòng đăng ký DI.

### Smell 10: Primitive obsession

```csharp
public sealed class Slug : IEquatable<Slug>
{
    private static readonly Regex Pattern = new Regex("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.Compiled);
    public string Value { get; private set; }
    private Slug(string value) { Value = value; }

    public static Slug From(string title)
    {
        if (title == null) throw new DomainException("Title is required.");
        var s = Regex.Replace(title.Trim().ToLowerInvariant(), "[^a-z0-9]+", "-").Trim('-');
        if (s.Length == 0 || s.Length > 100 || !Pattern.IsMatch(s)) throw new DomainException("Invalid slug.");
        return new Slug(s);
    }

    public bool Equals(Slug other) { return other != null && other.Value == Value; }
    public override bool Equals(object obj) { return Equals(obj as Slug); }
    public override int GetHashCode() { return Value.GetHashCode(); }
    public override string ToString() { return Value; }
}
```
EF6 không có value converter: lưu cột `Slug` kiểu `string` trên entity (`SlugValue { get; private set; }`), và expose `Slug` dạng property tính toán được `Ignore` trong configuration.

### Smell 15: thời gian không test được

Trước: `CreatedAt = DateTime.Now;` trong entity.
Sau: entity nhận tham số `DateTime now`. Service lấy giá trị từ `IClock.UtcNow` được inject. Test dùng `FakeClock` tự viết.

### Smell 17: Session làm biến toàn cục

Trước: `Session["UserId"] = user.Id;` lúc đăng nhập, sau đó trang nào cũng `(int)Session["UserId"]`.
Sau: lưu UserId trong FormsAuthenticationTicket. `HttpCurrentUser : ICurrentUser` đọc từ `HttpContext.User`. Application chỉ biết `ICurrentUser`, nhờ vậy test được và không phụ thuộc Session (vốn có thể hết hạn trước cookie).
