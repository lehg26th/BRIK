# Review OOP/SOLID: T22, trang chi tiết bài + CodeEditor (chế độ A)

- **Nhánh:** `feature/t22-problem-detail` (so với `main`, working tree chưa commit)
- **Ngày:** 2026-12-04
- **Người review:** oop-reviewer
- **Phạm vi:** `BRIK.Application/Problems/{IProblemWorkspaceQueries, ProblemWorkspaceQueries, ProblemWorkspaceDto, ProblemQueriesServiceCollectionExtensions}.cs`, `BRIK.Application/Problems/Templates/CodeTemplateServiceCollectionExtensions.cs`, `App_Start/DependencyConfig.cs`, `App_Start/ProblemQueriesWebStartup.cs` (đã xóa), `Problems/Detail.aspx(.cs)`, `Controls/CodeEditor.ascx(.cs)`, `Scripts/editor.js`, `Content/css/problem-detail.css`, `BRIK.csproj`.
- **Các quyết định đã chốt (không đánh giá lại):** đề bài hiển thị dạng text đã mã hóa, chưa render Markdown. Đổi ngôn ngữ ở phía client qua `data-templates`. Nút Run/Submit để disabled tới T25. CodeEditor sẽ được dùng lại ở T28 ở chế độ read-only.

## 1. Kết quả `check-architecture.ps1`

```
WARN  [XSS] Problems\Default.aspx:120 unencoded data-binding <%# %> -> use <%#: %>
Architecture check PASSED (1 warning(s)).
```

**Passed, 1 warning.** Warning này nằm ở `Problems/Default.aspx`, ngoài phạm vi T22. Các file T22 không có warning: không có `<%= %>`, không có truy vấn EF trong code-behind, các file mới đều đã khai báo trong `BRIK.csproj`.

## 2. Kiểm tra riêng cho Web Forms

| Tiêu chí | Kết quả | Bằng chứng |
|---|---|---|
| Code-behind có nghiệp vụ hoặc truy vấn EF | Không | `Problems/Detail.aspx.cs:36-45` đọc slug, gọi service, gặp lỗi thì ném 404. `Bind` (47-75) chỉ gán giá trị |
| Bind entity lên control | Không | Repeater dùng `ItemType="System.String"` và `ItemType="BRIK.Application.Problems.SampleTestDto"` (`Detail.aspx:32,48`) |
| Dùng `Session` làm biến toàn cục | Không | Không có `Session` trong các file thuộc phạm vi |
| `static` field trong page/control | Không có field mutable | `CodeEditor.ascx.cs:25` chỉ là `static readonly` dictionary rỗng, bất biến, nên chia sẻ giữa các người dùng vẫn an toàn |
| Service nhận qua constructor (DC-10) | Đạt | `Detail.aspx.cs:25-29` |
| Async đúng quy ước | Đạt | `Async="true"`, `RegisterAsyncTask(new PageAsyncTask(...))`, có `CancellationToken`, không gọi `.Result`/`.Wait()` |
| Mã hóa output | Đạt | `Literal Mode="Encode"`, `<%#: %>`, `<%: %>`. `Title` được `HtmlEncode` thủ công (`Detail.aspx.cs:52`) |

Nhận xét cũ DC-12/DC-10 (`docs/reviews/t08-di-web-review.md:117`) đã được xử lý: `<script runat="server">` của mockup T07 đã được thay bằng code-behind mỏng và inject service qua constructor.

## 3. Điểm thiết kế tốt (điểm cộng)

1. **Gộp DI về một container duy nhất.** File `App_Start/ProblemQueriesWebStartup.cs` cũ dài 176 dòng và gồm `PreApplicationStartMethod`, một `IHttpModule`, một `ServiceProvider` thứ hai có sub-scope riêng, `CompositeServiceProvider` và cả kiểm tra cứng `typeof(BRIK.Problems.Default).IsAssignableFrom(...)`. Toàn bộ đã được thay bằng 2 dòng ở `App_Start/DependencyConfig.cs:36-37`. Thay đổi này bỏ được 2 vấn đề: `AppDbContext` bị resolve chéo giữa hai container, và activator phải biết tên trang cụ thể (vi phạm OCP). Bây giờ chỉ còn một composition root với một vòng đời scope, và `ValidateOnBuild` kiểm tra toàn bộ đồ thị phụ thuộc. Đây là thay đổi KISS rất dễ bảo vệ trước hội đồng.
   - Việc giữ `AddProblemReadStore()`/`AddProblemQueries()` tách khỏi `AddInfrastructure()`/`AddApplication()` **là hợp lý**. `ProblemQueries` cần `ICurrentUser`, mà JudgeWorker không có `ICurrentUser`. Nếu gộp vào `AddApplication()`, `ValidateOnBuild` của JudgeWorker sẽ báo lỗi.
   - Dùng `TryAddEnumerable`/`TryAddSingleton` (`CodeTemplateServiceCollectionExtensions.cs:18-22`) giúp việc đăng ký idempotent. Điều này cần thiết vì `FunctionSignatureParser` cũng được đăng ký trong `AddApplication()` (`DependencyInjection.cs:26`).
2. **Use case đặt đúng layer, áp dụng SRP và ISP.** `IProblemWorkspaceQueries` chỉ có 1 method, tách khỏi `IProblemQueries` (3 method). `ProblemWorkspaceQueries` **kết hợp** `IProblemQueries` thay vì sao chép logic (`ProblemWorkspaceQueries.cs:52`), nhờ đó luật hiển thị GĐ-09 (slug không hợp lệ, bài Draft với người không phải admin) chỉ nằm ở một chỗ. Trang danh sách không phụ thuộc vào phần sinh template. Constructor nhận 4 dependency, dưới ngưỡng 5. Chữ ký bị hỏng không làm hỏng trang mà trả về `StarterCodes` rỗng (`ProblemWorkspaceQueries.cs:69-71`). Đây là graceful degradation có chủ đích và đã được ghi lại trong `<remarks>`.
3. **CodeEditor là User Control đóng gói tốt và tái sử dụng được.** Control có API rõ ràng: `StarterCodes`, `DefaultLanguage`, `ReadOnly`, `InitialCode`, `SourceCode`, `SelectedLanguage` (`CodeEditor.ascx.cs:38-79`). Control không phụ thuộc service và chỉ nhận dữ liệu thuần, nên T28 dùng lại được mà không phải sửa. Một số chi tiết đáng ghi nhận:
   - Chọn `PreRenderComplete` (`CodeEditor.ascx.cs:111-129`) là đúng vòng đời. Task đăng ký bằng `RegisterAsyncTask` chạy sau `PreRender` và trước `PreRenderComplete`, nên nếu dùng `OnPreRender` thì control sẽ nhận dữ liệu rỗng. Quyết định này đã được ghi trong `<remarks>`.
   - `SelectedLanguage` từ chối giá trị số và giá trị ngoài enum (`:66-77`), nên không tin input dạng `"999"` từ dropdown bị sửa.
   - `ValidateRequestMode="Disabled"` chỉ áp dụng cho `hfSource`, không áp dụng cho cả trang, có chú thích lý do (`CodeEditor.ascx:31-33`). JSON được mã hóa trong attribute bằng `<%: %>` và không có inline script (`CodeEditor.ascx:27`).
   - `editor.js` đọc mọi thiết lập từ `data-*`, khởi tạo theo selector (`initAll`) và chặn khởi tạo hai lần (`host.brikEditor`). Patch `__doPostBack` chỉ chạy một lần và đồng bộ được mọi editor trên trang (`editor.js:146-157`).
4. **`ProblemWorkspaceDto` bất biến:** setter `private`, sao chép dictionary vào `ReadOnlyDictionary` (`ProblemWorkspaceDto.cs:30-32`). Đưa `IsAuthenticated` vào DTO giúp trang chỉ cần một dependency, không phải inject thêm `ICurrentUser`.

## 4. Phát hiện (Cao → Thấp)

Không có phát hiện mức **Cao**: không vi phạm ranh giới layer, không phá invariant, không có kiểm tra quyền nằm ở code-behind.

### [Trung bình] M-1: `BRIK.Application/Problems/ProblemWorkspaceDto.cs:59-62` + `Problems/Detail.aspx.cs:72-73`: `CanSubmit` được tính nhưng trang không dùng, nên có hai nguồn sự thật

**Vi phạm:** SRP/nhất quán quy tắc, YAGNI. Service tính `canSubmit = isAuthenticated && Status == Published` (`ProblemWorkspaceQueries.cs:59`), nhưng trang quyết định hiển thị nút nộp chỉ dựa trên `IsAuthenticated` (`Detail.aspx.cs:72`). Không có chỗ nào đọc `CanSubmit`.

**Hậu quả:** admin xem bài Draft/Archived (được phép theo GĐ-09) vẫn thấy nút "Nộp bài". Hiện nút đang disabled nên chưa gây lỗi. Tới T25, người làm dễ chỉ bật nút trong `phSubmit` mà không nhận ra luật "Draft không được nộp" đã có sẵn trong DTO nhưng bị bỏ qua. Ngược lại, nếu sau này trang dựa vào `CanSubmit` để chặn, thì luật lại chỉ nằm ở tầng hiển thị.

**Đề xuất:** chọn một trong hai hướng, nên chọn (a):
- (a) Dùng `CanSubmit` cho UI ngay bây giờ, và ghi rõ trong comment rằng `SubmissionService` ở T25 **phải** kiểm tra lại `Status == Published` (DTO chỉ là gợi ý hiển thị).
- (b) Bỏ `CanSubmit` cho tới T25 (YAGNI).

```csharp
// Detail.aspx.cs (đề xuất)
phSubmit.Visible = workspace.CanSubmit;
phSignIn.Visible = !workspace.IsAuthenticated;
// IsAuthenticated && !CanSubmit (admin xem Draft): không hiện nút nào; tùy chọn hiện ghi chú "Bài chưa xuất bản".
```

### [Trung bình] M-2: `BRIK.Application/Problems/ProblemWorkspaceDto.cs:15-16,52-56` + `Controls/CodeEditor.ascx.cs:23` + `Problems/Detail.aspx.cs:67-70`: câu thông báo tiếng Việt nằm ở Application và bị lặp ở hai layer

**Vi phạm:** tách biệt trách nhiệm hiển thị (Application chứa chuỗi giao diện) và DRY. Chuỗi `"Bài chưa có hàm mẫu."` xuất hiện ở `ProblemWorkspaceDto.MissingStarterCodeMessage` và ở `CodeEditor.DefaultMissingStarterCodeMessage`. Code-behind có thêm một `if` chỉ để chép lại chính chuỗi mà control đã đặt làm mặc định.

Hai chỗ còn khác nhau về **ngữ nghĩa**. DTO chỉ trả thông báo khi *mọi* ngôn ngữ đều thiếu hàm mẫu. Control thì hiện thông báo theo *từng* ngôn ngữ (`ShowMissingNotice` ở `CodeEditor.ascx.cs:106-109`, `showNotice` ở `editor.js:93-95`). Như vậy `StarterCodeMessage` của DTO không còn mang thông tin gì mà control chưa có.

**Hậu quả:** khi đổi câu chữ hoặc làm đa ngôn ngữ, phải sửa ở hai project. Application, vốn để JudgeWorker và test dùng lại, lại chứa text giao diện. `if` ở code-behind là logic thừa.

**Đề xuất:** xóa `MissingStarterCodeMessage` và `StarterCodeMessage` khỏi DTO, chỉ giữ `HasStarterCode` (hoặc chỉ giữ `StarterCodes`). Câu chữ để ở control. Code-behind chỉ còn:

```csharp
ucEditor.StarterCodes = workspace.StarterCodes;
```

### [Thấp] L-1: `Scripts/editor.js:43-46,108` + `Controls/CodeEditor.ascx:5-34`: control không có phần tử gốc, JS tìm thành phần qua `.brik-editor-panel` của trang chủ

**Vi phạm:** đóng gói và hợp đồng ngầm giữa control và trang. Control render 3 phần tử ngang hàng (header, notice, container). `findInPanel` dùng `closest('.brik-editor-panel')`, là class do **trang** cung cấp (`Detail.aspx:67`), để tìm notice, nút reset và `[data-editor-status]` (nằm ở footer của trang).

**Hậu quả:** ở T28, nếu đặt 2 editor trong cùng một khối (ví dụ so sánh hai lần nộp) hoặc đặt editor không có wrapper `.brik-editor-panel`, thì `querySelector` sẽ lấy nhầm notice hoặc nút reset của editor đầu tiên, hoặc phải dựa vào `parentNode`.

**Đề xuất:** bọc output của control trong một phần tử gốc (ví dụ `<div class="brik-editor" data-brik-editor-root="true">`) và để JS tìm notice/reset theo `host.closest('[data-brik-editor-root]')`. Riêng thanh trạng thái thì vẫn tìm theo panel, vì đó là phần của trang. Sửa ít, giữ nguyên hành vi.

### [Thấp] L-2: `BRIK.Application/Problems/ProblemWorkspaceQueries.cs:25-26` + `Controls/CodeEditor.ascx:9-11` + `Scripts/editor.js:15-19`: danh sách ngôn ngữ khai báo cứng ở 3 nơi, kèm một `public static` field trên service

**Vi phạm:** OCP (nhẹ). Mỗi nơi tự liệt kê `CSharp/Python/Cpp`. Ngoài ra `SupportedLanguages` là `public static readonly` trên một class service. Đây là API công khai mà chưa có nơi nào khác dùng.

**Hậu quả:** BR-05 chốt 3 ngôn ngữ nên rủi ro thấp. Tuy vậy, nếu thêm ngôn ngữ mà quên sửa một trong ba chỗ thì dropdown sẽ có ngôn ngữ không có hàm mẫu, hoặc có hàm mẫu mà không có chế độ tô màu cú pháp.

**Đề xuất (tối thiểu, đúng YAGNI):** đổi `SupportedLanguages` thành `private static readonly`, hoặc duyệt `Enum.GetValues(typeof(Language))` vì enum `Language` (`BRIK.Domain/Enums/Language.cs`) đã chính là BR-05. **Không** cần sinh dropdown động hay tạo registry ngôn ngữ.

```csharp
foreach (Language language in Enum.GetValues(typeof(Language)))
{
    var generated = _templates.Generate(parsed.Value, language);
    if (generated.IsSuccess) codes[language] = generated.Value;
}
```

### [Thấp] L-3: `BRIK.Application/Problems/Templates/CodeTemplateServiceCollectionExtensions.cs:9-10` + `ProblemQueriesServiceCollectionExtensions.cs:8-10`: comment nêu lý do đã lỗi thời

Comment vẫn ghi "*Additive DI registration ... without modifying existing DI files*". Lý do này thuộc về cách làm vòng ngoài (`ProblemQueriesWebStartup`) vừa bị xóa. Lý do thật bây giờ là: *tách khỏi `AddApplication()` vì cần `ICurrentUser`, thứ mà JudgeWorker không có*. Nên sửa lại để người đọc (và hội đồng) không hiểu nhầm là "không được sửa DependencyConfig".

### [Thấp] L-4: `Problems/Detail.aspx.cs:39-42`: mọi `IsFailure` đều thành 404

Hiện `GetBySlugAsync` chỉ trả về `NotFound`, nên hành vi đúng. Nếu sau này service trả thêm loại lỗi khác (ví dụ Forbidden), thì lỗi đó sẽ bị che thành 404 mà không ai thấy. **Đề xuất:** để nguyên, nhưng thêm comment "only NotFound is possible here (GĐ-09)" hoặc kiểm tra mã lỗi khi `Error` có phân loại. Không cần thêm abstraction.

### [Thấp] L-5: `Problems/Detail.aspx.cs:74`: URL đăng nhập viết cứng

`"~/Account/Login.aspx?ReturnUrl="` bị lặp lại cấu hình `<forms loginUrl>` trong `Web.config`. **Đề xuất (tùy chọn):** dùng `FormsAuthentication.LoginUrl` để chỉ còn một nguồn cấu hình.

## 5. Ghi chú (không trừ điểm)

- **Độ dài `Bind`** (`Detail.aspx.cs:47-75`, khoảng 28 dòng): dài hơn ngưỡng 20 dòng nhưng toàn bộ là gán giá trị lên control, không có `if` nghiệp vụ. Sau khi áp dụng M-2, chỉ còn một biểu thức điều kiện thuộc về hiển thị (`phNoSamples`). **Chấp nhận được.** Không cần tách thêm.
- **Model Binding:** Repeater dùng `DataSource` và `DataBind()` thay vì `SelectMethod`. Lựa chọn này hợp lý vì dữ liệu được nạp một lần qua `RegisterAsyncTask`. `ItemType` vẫn được khai báo, nên vẫn có kiểm tra kiểu cho `Item`.
- **Constructor `protected Detail()`** (`Detail.aspx.cs:21-23`): dùng cho Design View. `ScopedWebObjectActivator.NeedsInjection` chỉ xét constructor public, nên trang vẫn được tạo qua DI. Hợp lệ.
- **Hợp đồng vòng đời của CodeEditor:** trang chủ phải gán thuộc tính trước `PreRenderComplete`. Điều này đã được ghi trong `<remarks>`. Ở T28 (read-only), trang chủ cũng nạp dữ liệu bằng `RegisterAsyncTask` nên vẫn đúng.
- **Chưa có unit test** cho `ProblemWorkspaceQueries` (không tìm thấy trong `BRIK.Tests`). Các trường hợp nên có: NotFound được truyền nguyên từ `IProblemQueries`; chữ ký hỏng thì `StarterCodes` rỗng và không ném lỗi; `CanSubmit` bằng false cho khách và cho bài Draft; đủ 3 ngôn ngữ khi chữ ký hợp lệ.
- `ProblemDetailDto` (ngoài phạm vi T22) vẫn có setter public, nên không đồng nhất với `ProblemWorkspaceDto` bất biến. Không cần sửa trong T22.

## 6. Sơ đồ

### Lớp (phạm vi T22)

```mermaid
classDiagram
    direction LR
    class IProblemQueries {
        <<interface>>
        +SearchAsync(filter, skip, take, ct) Task~PagedResult~
        +GetBySlugAsync(slug, ct) Task~Result~ProblemDetailDto~~
    }
    class IProblemWorkspaceQueries {
        <<interface>>
        +GetBySlugAsync(slug, ct) Task~Result~ProblemWorkspaceDto~~
    }
    class ProblemWorkspaceQueries {
        -IProblemQueries _problems
        -FunctionSignatureParser _signatureParser
        -ICodeTemplateGenerator _templates
        -ICurrentUser _currentUser
        +GetBySlugAsync(slug, ct)
        -GenerateStarterCodes(json) IDictionary
    }
    class ProblemWorkspaceDto {
        +Detail ProblemDetailDto
        +StarterCodes IReadOnlyDictionary~Language,string~
        +HasStarterCode bool
        +IsAuthenticated bool
        +CanSubmit bool
    }
    class ICodeTemplateGenerator {
        <<interface>>
        +Generate(signature, language) Result~string~
    }
    class Detail {
        <<Page>>
        -IProblemWorkspaceQueries _workspace
        -LoadWorkspaceAsync(ct)
        -Bind(dto)
    }
    class CodeEditor {
        <<UserControl>>
        +StarterCodes
        +DefaultLanguage
        +ReadOnly
        +InitialCode
        +SourceCode
        +SelectedLanguage
        -Page_PreRenderComplete()
    }
    IProblemWorkspaceQueries <|.. ProblemWorkspaceQueries
    ProblemWorkspaceQueries --> IProblemQueries : composes
    ProblemWorkspaceQueries --> ICodeTemplateGenerator
    ProblemWorkspaceQueries ..> ProblemWorkspaceDto : creates
    Detail --> IProblemWorkspaceQueries : ctor injection
    Detail *-- CodeEditor : ucEditor
    Detail ..> ProblemWorkspaceDto : binds
```

### Vòng đời request GET `/Problems/Detail.aspx?slug=...`

```mermaid
sequenceDiagram
    participant P as Detail.aspx
    participant E as CodeEditor.ascx
    participant W as ProblemWorkspaceQueries
    participant Q as ProblemQueries
    participant T as ICodeTemplateGenerator
    P->>E: OnInit: subscribe Page.PreRenderComplete
    P->>P: Page_Load: RegisterAsyncTask(LoadWorkspaceAsync)
    Note over P: PreRender, then the async tasks run
    P->>W: GetBySlugAsync(slug, ct)
    W->>Q: GetBySlugAsync(slug, ct) (GĐ-09)
    Q-->>W: Result<ProblemDetailDto>
    W->>T: Generate(signature, lang) x3
    W-->>P: Result<ProblemWorkspaceDto>
    alt IsFailure
        P-->>P: throw HttpException(404)
    else Success
        P->>E: StarterCodes = dto.StarterCodes
    end
    Note over E: PreRenderComplete
    E->>E: choose language, ResolveEditorCode, hfSource.Value
    E-->>P: Render data-templates (JSON, HTML-encoded)
```

## 7. Tóm tắt

| Mức | Số lượng | Mã |
|---|---|---|
| Cao | 0 | Không có |
| Trung bình | 2 | M-1 (`CanSubmit` không được dùng), M-2 (thông báo UI ở Application, bị lặp) |
| Thấp | 5 | L-1 (control không có phần tử gốc), L-2 (danh sách ngôn ngữ ở 3 nơi), L-3 (comment lỗi thời), L-4 (mọi lỗi thành 404), L-5 (URL đăng nhập viết cứng) |

Nên sửa trước khi merge: M-1 và M-2 (mỗi mục chỉ vài dòng). L-1 nên làm trước T28. Các mục còn lại là tùy chọn.
