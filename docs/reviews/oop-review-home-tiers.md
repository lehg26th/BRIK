# Review OOP/kiến trúc: Kho bài tập trên trang chủ (chế độ A)

- **Nhánh:** `feature/t27-admin-problems` (working tree chưa commit)
- **Ngày:** 2026-12-05
- **Người review:** oop-reviewer
- **Phạm vi:** `ViewModels/TierItem.cs`, `Default.aspx`, `Default.aspx.cs`, `Default.aspx.designer.cs`, `Content/css/landing.css`, `BRIK.csproj`.
- **Đọc thêm để hiểu ngữ cảnh (không chấm):** `BRIK.Application/Problems/{IProblemQueries,ProblemQueries,ProblemFilter,ProblemListItemDto,IProblemReadStore}.cs`, `BRIK.Infrastructure/Persistence/ReadStores/{ProblemReadStore,EfStatsReadStore}.cs`, `BRIK.Application/Statistics/{IStatsService,StatsService,SiteStatsDto}.cs`, `BRIK.Domain/Enums/Difficulty.cs`, `App_Start/{DependencyConfig,ScopedWebObjectActivator}.cs`, `Site.Master(.cs)`, `Controls/{AuthModal,LoginForm,RegisterForm}.ascx(.cs)`, `Problems/Default.aspx(.cs)`, `Problems/Detail.aspx(.cs)`, `ViewModels/StatItem.cs`, `Web.config`, `docs/specs/SRS.md`.

## 1. Kết quả `check-architecture.ps1`

```
WARN  [XSS] Problems\Default.aspx:120 unencoded data-binding <%# %> -> use <%#: %>
Architecture check PASSED (1 warning(s)).
```

**Passed, 1 warning.** Warning duy nhất nằm ở `Problems\Default.aspx:120` (ngoài phạm vi thay đổi lần này). Toàn bộ 6 file trong phạm vi review đạt 0 violation và 0 warning: không có truy vấn EF trong code-behind, không có `<%= %>`, không có `static` mutable field, và `ViewModels/TierItem.cs` đã được khai báo trong `BRIK.csproj:366`.

## 2. Kiểm tra riêng cho Web Forms & ràng buộc kỹ thuật

| Tiêu chí | Kết quả | Bằng chứng |
|---|---|---|
| Code-behind mỏng, không chứa nghiệp vụ hay truy vấn EF | **Đạt** | `Default.aspx.cs` không import `System.Data.Entity`, `BRIK.Infrastructure` hay `AppDbContext`. `Page_Init` (4 dòng), `Page_Load` (10 dòng), `rptTiers_ItemDataBound` (15 dòng). `LoadAsync` (`:102-132`, phần thân 29 dòng) chỉ điều phối gọi service và map sang ViewModel hiển thị; các helper `CountFor`, `GetTierSummary`, `BuildStats`, `ProblemUrl`, `DifficultyUrl`, `FormatAcceptanceRate`, `FormatNumber` thuộc tầng trình bày. |
| Bind entity lên UI | **Đạt (Không)** | `rptStats` dùng `ItemType="BRIK.ViewModels.StatItem"` (`Default.aspx:103`); `rptTiers` dùng `ItemType="BRIK.ViewModels.TierItem"` (`Default.aspx:189`); `rptTierProblems` dùng `ItemType="BRIK.Application.Problems.ProblemListItemDto"` (`Default.aspx:198`). `TierItem.Difficulty` chỉ dùng enum `Difficulty`, không dùng entity Domain. |
| `static` mutable field trong Page / dùng `Session` | **Đạt (Không)** | Không dùng `Session`. `FeaturedPerTier` là `const int` (`Default.aspx.cs:24`); `TierOrder` là `private static readonly Difficulty[]` (`Default.aspx.cs:26-31`), chỉ đọc trong `LoadAsync` (xem thêm L-4). |
| DI qua constructor (DC-10) | **Đạt** | `_Default(ICurrentUser, IStatsService, IProblemQueries)` (`Default.aspx.cs:37-46`), 3 dependency (< ngưỡng 5), có null guard, chỉ có một constructor public nên `ScopedWebObjectActivator` (`App_Start/ScopedWebObjectActivator.cs:58-64`) resolve từ scope request. Không có Service Locator. |
| Async và đồng bộ hóa EF6 | **Đạt ở GET, có lỗi vòng đời khi PostBack** | Trang đặt `Async="true"` (`Default.aspx:1`), dùng `RegisterAsyncTask(new PageAsyncTask(LoadAsync))` (`Default.aspx.cs:61`), truyền `CancellationToken`, không gọi `.Result`/`.Wait()`. Các `await` trong `LoadAsync` (`:104-113`) chạy **tuần tự**, tránh lỗi EF6 concurrency trên `AppDbContext` scoped. Tuy nhiên `EnableViewState="false"` kết hợp `if (!IsPostBack)` gây mất dữ liệu `rptTiers` khi `AuthModal` postback lỗi (xem **M-1**). |
| Tuân thủ C# 7.3 | **Đạt** | `ViewModels/TierItem.cs`, `Default.aspx.cs`, `Default.aspx.designer.cs` và các biểu thức trong `Default.aspx` đều dùng cú pháp C# 7.3 (`switch` truyền thống, `Array.Empty<T>()`, string `ArgumentNullException`), tương thích CodeDom 2.0.1 (`Web.config:118`). |
| Mã hóa output `<%#: %>` | **Đạt** | Mọi binding của khối Kho bài tập (`Default.aspx:191-212`) đều dùng `<%#: %>` cho `CssKey`, `DifficultyLabel`, `Points`, `ProblemCount`, `Summary`, `ProblemUrl(Item.Slug)`, `Item.Title` (cả trong `title="..."` và nội dung thẻ), `FormatAcceptanceRate(Item.AcceptanceRate)`, `DifficultyUrl(Item.Difficulty)`. Các URL đi qua `ResolveUrl("~/...")` + `HttpUtility.UrlEncode(...)` (`Default.aspx.cs:82-90`), chặn `javascript:` và attribute breakout. |
| Khai báo `BRIK.csproj` & `.designer.cs` | **Đạt** | `BRIK.csproj:366` có `<Compile Include="ViewModels\TierItem.cs" />`. `Default.aspx.designer.cs:20-21` có `rptTiers`; `rptTierProblems` nằm trong `ItemTemplate` của `rptTiers` nên không cần field ở designer (được tìm qua `e.Item.FindControl("rptTierProblems")` ở `Default.aspx.cs:75`). |

## 3. Đánh giá tái sử dụng `IProblemQueries.SearchAsync` theo YAGNI / KISS

Việc `Default.aspx.cs:109-113` tái sử dụng `IProblemQueries.SearchAsync(new ProblemFilter(difficulty), 0, FeaturedPerTier, cancellationToken)` thay vì tạo service/read-store mới là **hợp lý theo YAGNI/KISS ở thời điểm hiện tại**, đi kèm một số đánh đổi cần nắm rõ khi bảo vệ đồ án hoặc mở rộng sau này:

### Vì sao hợp lý (YAGNI / KISS)
1. **Không tạo abstraction thừa khi đặc tả còn mở:** Trong `docs/specs/SRS.md:346,1447`, tiêu chí chọn "bài nổi bật" của **F-15** đang tham chiếu **Q-17** (chưa chốt là theo Admin đánh dấu, mới nhất hay nhiều lượt nộp). Tạo sớm `IHomeQueries` / `IHomeFeaturedReadStore` / `FeaturedProblemDto` + đăng ký DI + unit/integration test riêng khi tiêu chí còn có thể đổi là vi phạm YAGNI.
2. **Giữ trọn phạm vi thay đổi ở tầng Web:** Domain, Application, Infrastructure và `BRIK.Tests` không phải sửa một dòng nào.
3. **Tái sử dụng đúng luật đọc công khai:** `ProblemQueries` + `ProblemReadStore` (`BRIK.Infrastructure/Persistence/ReadStores/ProblemReadStore.cs:114-115,190-214`) đã sẵn sàng `AsNoTracking()`, chỉ lấy bài `ProblemStatus.Published`, không nạp đề bài hay test ẩn (BR-19), và tính sẵn `AcceptanceRate` theo BR-10 (loại bỏ `SubmissionKind.Run`).

### Đánh đổi thực tế (nên biết rõ)
1. **Chi phí truy vấn phụ:** Mỗi lần gọi `ProblemReadStore.SearchAsync` (`ProblemReadStore.cs:43-56`) thực hiện **2 câu SQL** (`CountAsync` + `ProjectListRows(...).ToListAsync`). Do `LoadAsync` lặp 3 độ khó (`Easy`, `Medium`, `Hard`) và cộng thêm 3 câu truy vấn trong `EfStatsReadStore.GetSiteStatsAsync` (`EfStatsReadStore.cs:30-50`), một lần tải trang chủ hiện chạy **9 SQL round-trip tuần tự** — trong đó `3 × CountAsync` bị bỏ qua `Total` (vì số bài mỗi độ khó đã lấy từ `SiteStatsDto`), đồng thời projection vẫn tính thêm `Tags` và `IsSolved`/`IsAttempted` (khi người dùng đã đăng nhập) dù giao diện trang chủ không hiển thị các cột này.
2. **Thứ tự bài nổi bật ngầm định là theo `Id` tăng dần:** `ProblemReadStore.ProjectListRows` (`ProblemReadStore.cs:190`) sắp xếp `OrderBy(p => p.Id)`, tức 3 bài đầu tiên theo thứ tự tạo/seed cho mỗi độ khó.
3. **Điểm kích hoạt để tách sau này:** Chỉ nên thêm method chuyên biệt (ví dụ `GetFeaturedByDifficultyAsync` trên `IProblemReadStore` / `IStatsReadStore`, hoặc cache theo thời gian ngắn) **khi** chốt Q-17 với tiêu chí sắp xếp khác `Id` hoặc khi đo đạc cho thấy tải trang chủ bị chậm do lưu lượng lớn.

### Về an toàn async & EF6 concurrency
- `Default.aspx.cs:104-113` `await` tuần tự từng truy vấn (`GetSiteStatsAsync` rồi từng lần `SearchAsync` trong `foreach`).
- Trong `App_Start/DependencyConfig.cs:17-18` và `BRIK.Infrastructure/DependencyInjection.cs:26`, `AppDbContext` được đăng ký **Scoped** (1 instance cho mỗi HTTP request), dùng chung cho cả `EfStatsReadStore` và `ProblemReadStore`. Vì EF6 `DbContext` **không hỗ trợ** hai tác vụ bất đồng bộ chạy song song trên cùng một instance, **không được** "tối ưu" vòng lặp này bằng `Task.WhenAll` (sẽ ném `NotSupportedException: A second operation started on this context before a previous asynchronous operation completed`). Cách viết tuần tự hiện tại là đúng và an toàn với EF6.

## 4. Điểm thiết kế tốt (điểm cộng)

1. **Ranh giới layer sạch và tận dụng đúng composition root hiện có:** `Default.aspx.cs` chỉ phụ thuộc interface tầng Application (`ICurrentUser`, `IStatsService`, `IProblemQueries`), tái sử dụng `TierItem` ở `ViewModels/` đồng bộ với `StatItem` (`ViewModels/StatItem.cs`), không cần sửa `DependencyConfig.cs` vì `IProblemQueries` đã được đăng ký sẵn (`App_Start/DependencyConfig.cs:37`).
2. **An toàn XSS và URL traversal theo thiết kế:** Tiêu đề bài (`Item.Title`) được encode bằng `<%#: %>` ở cả nội dung hiển thị lẫn thuộc tính `title="..."` (`Default.aspx:202`); liên kết chi tiết bài và liên kết lọc độ khó đi qua `ResolveUrl` + `HttpUtility.UrlEncode` + `<%#: %>` (`Default.aspx:201,209`, `Default.aspx.cs:82-90`).
3. **Binding null-safe ở nested Repeater:** `rptTiers_ItemDataBound` kiểm tra `ListItemType`, ép kiểu an toàn `as TierItem`, kiểm tra `FindControl`, và fallback `tier.Problems ?? Array.Empty<ProblemListItemDto>()` (`Default.aspx.cs:65-80`).
4. **CSS BEM gọn, xử lý tràn tiêu đề và tương thích mobile:** `Content/css/landing.css:850-891` bổ sung đúng các phần tử BEM `.tier__list`, `.tier__problem`, `.tier__problem-title`, `.tier__rate`, giữ vùng bấm tối thiểu `44px`, cắt gọn tiêu đề dài bằng `text-overflow: ellipsis` (`min-width: 0`) mà không làm bóp nghẹt nhãn tỉ lệ AC (`flex-shrink: 0`).

## 5. Phát hiện (Cao → Thấp)

Không có phát hiện mức **Cao**: không vi phạm ranh giới layer, không lộ dữ liệu ẩn/draft, không có lỗ hổng XSS hay xung đột EF6 trong luồng GET.

### [Trung bình] M-1: `Default.aspx:189,198` + `Default.aspx.cs:59-62`: `EnableViewState="false"` kết hợp với `if (!IsPostBack)` làm mất khối "Kho bài tập" khi `AuthModal` postback lỗi

```xml
<%-- Default.aspx:103 (không tắt ViewState) --%>
<asp:Repeater ID="rptStats" runat="server" ItemType="BRIK.ViewModels.StatItem">

<%-- Default.aspx:189,198 (tắt ViewState) --%>
<asp:Repeater ID="rptTiers" runat="server" ItemType="BRIK.ViewModels.TierItem" OnItemDataBound="rptTiers_ItemDataBound" EnableViewState="false">
    ...
    <asp:Repeater ID="rptTierProblems" runat="server" ItemType="BRIK.Application.Problems.ProblemListItemDto" EnableViewState="false">
```

```csharp
// Default.aspx.cs:59-62
if (!IsPostBack)
{
    RegisterAsyncTask(new PageAsyncTask(LoadAsync));
}
```

- **Vi phạm:** Không đồng nhất giữa `rptStats` và `rptTiers` trong vòng đời ViewState của Web Forms.
- **Hậu quả:** `Site.Master:193` gắn `AuthModal` lên mọi trang `Async="true"` (`AuthModal.ascx.cs:69`), và `Default.aspx:227` có nút mở modal đăng ký (`data-auth-modal="register"`). Khi khách mở modal trên trang chủ và gửi thông tin đăng nhập/đăng ký bị lỗi từ server (ví dụ sai mật khẩu ở `LoginForm.ascx.cs:109-114` hoặc trùng email ở `RegisterForm.ascx.cs:97-102`), Web Forms postback ngay về `Default.aspx` với `IsPostBack == true` và mở lại modal kèm thông báo lỗi (`AuthModal.ascx:30-46`). Lúc này `LoadAsync` không chạy, `rptStats` vẫn sống nhờ ViewState, còn `rptTiers` và `rptTierProblems` (vì `EnableViewState="false"`) có `Items.Count == 0` nên toàn bộ 3 thẻ Easy/Medium/Hard trong `<div class="tiers">` bị render **rỗng hoàn toàn** phía sau modal và biến mất khi người dùng đóng modal.
- **Đề xuất (chọn một trong hai, khuyến nghị Phương án A theo KISS):**
  - **Phương án A (khuyến nghị):** Bỏ `EnableViewState="false"` trên cả `rptTiers` (`Default.aspx:189`) và `rptTierProblems` (`Default.aspx:198`), đồng bộ với `rptStats` (`Default.aspx:103`). ViewState cho 3 tier × 3 bài rất nhỏ và tránh phải chạy lại 4 lần gọi service / 9 truy vấn DB mỗi khi người dùng nhập sai mật khẩu trong modal.
  - **Phương án B (nếu chủ đích giữ `EnableViewState="false"` như `Problems/Detail.aspx:32,48`):** Chuyển việc gọi `RegisterAsyncTask(new PageAsyncTask(LoadAsync))` sang `Page_PreRender` (hoặc luôn đăng ký như `Problems/Detail.aspx.cs:111`), đồng thời thêm guard `if (Response.IsRequestBeingRedirected) return;` ở đầu `LoadAsync`:
    ```csharp
    // Nếu giữ EnableViewState="false" trên rptTiers (C# 7.3)
    protected void Page_PreRender(object sender, EventArgs e)
    {
        RegisterAsyncTask(new PageAsyncTask(LoadAsync));
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        if (Response.IsRequestBeingRedirected) return;
        // ... nạp dữ liệu và DataBind()
    }
    ```
    *Lưu ý khi dùng Phương án B:* Vì `LoginUserAsync` được đăng ký ở `btnLogin_Click` (trước `Page_PreRender`), `PageAsyncTaskManager` chạy `LoginUserAsync` xong rồi mới tới `LoadAsync` — vừa đảm bảo tuần tự cho EF6 `AppDbContext`, vừa bỏ qua 9 truy vấn DB khi đăng nhập thành công (đã redirect). Tuy nhiên Phương án A vẫn đơn giản và ít truy vấn DB hơn khi đăng nhập thất bại.

### [Thấp] L-1: `Default.aspx.cs:134-145`: `CountFor` dùng `default` âm thầm ánh xạ mọi giá trị lạ về `EasyProblems`

```csharp
private static int CountFor(SiteStatsDto stats, Difficulty difficulty)
{
    switch (difficulty)
    {
        case Difficulty.Hard:
            return stats.HardProblems;
        case Difficulty.Medium:
            return stats.MediumProblems;
        default:
            return stats.EasyProblems;
    }
}
```

- **Vi phạm:** Phòng thủ yếu / thiếu nhất quán với `GetTierSummary` ngay bên dưới (`Default.aspx.cs:147-160`), nơi đã tách rõ `case Difficulty.Easy:`.
- **Hậu quả:** Hiện `TierOrder` cố định 3 giá trị `{ Easy, Medium, Hard }` nên chưa xảy ra lỗi. Nếu sau này mở rộng `Difficulty` mà quên cập nhật `CountFor`, số lượng bài của độ khó mới sẽ âm thầm lấy nhầm `stats.EasyProblems` (nhận diện sai số liệu nhưng không báo lỗi).
- **Đề xuất:** Khai báo tường minh `case Difficulty.Easy:` và `default: return 0;` (hoặc `throw new ArgumentOutOfRangeException("difficulty")`). Ngoài ra, nếu muốn `LoadAsync` (`:102-132`, 29 dòng thân) gọn hơn dưới ngưỡng tham khảo 30 dòng, có thể tách phần tạo `new TierItem { ... }` thành helper `BuildTier`, nhưng chưa bắt buộc.

### [Thấp] L-2: `Default.aspx.cs:92-95` vs `Problems/Default.aspx:118` & `Account/Profile.aspx.cs:150`: Định dạng `AcceptanceRate` không đồng nhất giữa các trang

- `Default.aspx.cs:94` format `rate.ToString("0.0%", CultureInfo.CurrentCulture)` (luôn có 1 chữ số thập phân, ví dụ `50.0%`).
- `Problems/Default.aspx:118` format `Item.AcceptanceRate.ToString("0.#%")` (bỏ `.0`, ví dụ `50%`), tương tự `Account/Profile.aspx.cs:150` dùng `"0.#"` + `"%"`.
- **Hậu quả:** Cùng một bài toán có thể hiển thị `50.0%` trên trang chủ nhưng `50%` ở trang danh sách bài tập.
- **Đề xuất (tùy chọn):** Thống nhất chuỗi format (ví dụ `"0.#%"` nếu muốn đồng bộ với `Problems/Default.aspx` và F-12 AC1 `"25%"`). Không cần tách class helper riêng vì phạm vi nhỏ.

### [Thấp] L-3: `Default.aspx.cs:82-85`: Dùng `HttpUtility.UrlEncode` khác nhẹ với `Uri.EscapeDataString` ở `Problems/Default.aspx:112`

- `Default.aspx.cs:84` dùng `HttpUtility.UrlEncode(slug ?? string.Empty)`, trong khi `Problems/Default.aspx:112` và `Problems/Default.aspx.cs:365` dùng `Uri.EscapeDataString(...)`.
- **Hậu quả:** Với `Slug` hợp lệ (`^[a-z0-9]+(?:-[a-z0-9]+)*$`), kết quả giống hệt nhau; chỉ khác ở việc encode dấu cách thành `+` thay vì `%20` nếu có dữ liệu lạ.
- **Đề xuất (tùy chọn):** Đổi sang `Uri.EscapeDataString` để thống nhất quy ước toàn web.

### [Thấp] L-4: `Default.aspx.cs:26-31`: `TierOrder` là `static readonly Difficulty[]` (mảng có phần tử mutable ở mức ngôn ngữ)

- `private static readonly Difficulty[] TierOrder = { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard };` chỉ ngăn gán lại tham chiếu `TierOrder`, không ngăn gán `TierOrder[0] = ...`.
- **Hậu quả:** Không có rủi ro thực tế vì field là `private` và chỉ được đọc trong `foreach` (`Default.aspx.cs:107`).
- **Đề xuất (tùy chọn):** Dùng `private static readonly IReadOnlyList<Difficulty> TierOrder = Array.AsReadOnly(new[] { Difficulty.Easy, Difficulty.Medium, Difficulty.Hard });` nếu muốn thể hiện tính bất biến rõ hơn.

## 6. Ghi chú (không trừ điểm)

- **Lặp `switch (difficulty)` nhẹ giữa các file UI:** `Default.aspx.cs:134-160` và `Controls/DifficultyBadge.ascx.cs:10-40` cùng ánh xạ trên enum `Difficulty`, nhưng mỗi nơi phục vụ một mục đích trình bày khác nhau (số lượng/mô tả ngắn trên landing card vs CSS class/label của badge). Không nên ép gộp vào `DifficultyBadge` hoặc tạo Strategy vì vi phạm YAGNI.
- **`Points = (int)difficulty` (`Default.aspx.cs:120`):** Tận dụng trực tiếp trọng số BR-13 gắn trên enum `Difficulty` (`BRIK.Domain/Enums/Difficulty.cs:3`), giống cách `EfAccountProfileReadStore.cs:138-140` đang làm. Nếu trọng số điểm từng thay đổi khác với giá trị enum (1/2/3), cần đưa thành một method quy đổi ở Domain/Application để tránh lệch giữa trang chủ và bảng điểm.
- **Trạng thái rỗng khi một độ khó có 0 bài Published:** Khi `result.Items` rỗng, `<ul class="tier__list"></ul>` (`Default.aspx:197-208`) render rỗng (hợp lệ HTML5, `.tier__all` vẫn căn đáy nhờ `margin-top: auto` trong `Content/css/landing.css:898`). Có thể cân nhắc ẩn `<ul>` hoặc thêm dòng chú thích nhỏ nếu muốn UX rõ hơn khi DB mới khởi tạo.
- **Kiểm thử:** Project `BRIK.Tests` không tham chiếu project Web (`CLAUDE.md`), nên cần kiểm tra thủ công thêm kịch bản: mở `/` khi chưa đăng nhập → mở modal Đăng nhập → nhập sai mật khẩu → xác nhận khối Kho bài tập vẫn hiển thị đầy đủ (sau khi xử lý M-1).

## 7. Tóm tắt

| Mức | Số lượng | Mã |
|---|---|---|
| Cao | 0 | Không có |
| Trung bình | 1 | M-1 (`EnableViewState="false"` + `if (!IsPostBack)` làm mất `rptTiers` khi `AuthModal` postback lỗi) |
| Thấp | 4 | L-1 (`CountFor` fallback `EasyProblems`), L-2 (format `0.0%` vs `0.#%`), L-3 (`UrlEncode` vs `EscapeDataString`), L-4 (`Difficulty[]` vs `IReadOnlyList`) |

**Khuyến nghị:** Xử lý **M-1** (nên chọn Phương án A: bỏ `EnableViewState="false"` trên `rptTiers` và `rptTierProblems` cho đồng bộ với `rptStats`) trước khi commit/merge; L-1..L-4 sửa nhanh tùy chọn nếu thuận tiện.
