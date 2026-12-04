# Review OOP/SOLID: Toast / Flash notification (chế độ A)

- **Nhánh:** `feature/t24-profile-change-password-admin-auth` (thay đổi chưa commit)
- **Ngày:** 2026-12-04
- **Người review:** oop-reviewer
- **Phạm vi:** `Common/Flash.cs` (+ `FlashNotice.cs`, `FlashType.cs`, đọc làm nền), `Controls/FlashMessage.ascx(.cs)`, `Controls/LoginForm.ascx.cs`, `Controls/UserMenu.ascx.cs`, `Problems/Default.aspx(.cs)` (chỉ `btnPickOne`, `PickOneAsync`, `btnPickOne_PreRender` và script cuối trang), `Scripts/site.js` (phần toast, dòng 227-454, 1549, 1569-1570).
- **Đọc thêm để hiểu ngữ cảnh (không đánh giá):** `Security/FormsAuthHelper.cs`, `Controls/AuthModal.ascx(.cs)`, `Controls/LoginForm.ascx`, `BRIK.Application/Problems/ProblemQueries.cs`, `BRIK.Application/Common/PagedResult.cs`, `Site.Master`.
- **Ràng buộc:** hạn đóng băng tính năng 10/12, nên chỉ đề xuất thay đổi nhỏ, giữ nguyên hành vi và giải thích được trước hội đồng.

## 1. Kết quả `check-architecture.ps1`

```
WARN  [XSS] Problems\Default.aspx:120 unencoded data-binding <%# %> -> use <%#: %>
Architecture check PASSED (1 warning(s)).
```

**Passed, 1 warning.** Warning này đã có từ trước, không thuộc diff toast/flash. Dòng 120 là `Difficulty="<%# Item.Difficulty %>"`, tức gán một enum vào property của User Control, không xuất HTML, nên đây là **false positive**. Diff lần này còn sửa một chỗ đáng ghi nhận: `Problems/Default.aspx:219` đổi `<%= btnPickOne.ClientID %>` thành `<%: btnPickOne.ClientID %>`, đúng quy ước "cấm `<%= %>`".

## 2. Kiểm tra riêng cho Web Forms

| Tiêu chí | Kết quả | Bằng chứng |
|---|---|---|
| Code-behind chứa truy vấn EF | Không | `PickOneAsync` gọi `IProblemQueries.SearchAsync` (`Problems/Default.aspx.cs:360`), không đụng `DbContext` |
| Code-behind chứa nghiệp vụ | **Có, một phần nhỏ** | Luật "chọn ngẫu nhiên 1 bài khớp bộ lọc" nằm trong page (`Problems/Default.aspx.cs:361-364`). Xem M-1 |
| Bind entity lên control | Không | Dùng `ProblemListItemDto` (`Problems/Default.aspx.cs:364`) |
| `Session` dùng làm biến toàn cục | Không | `Flash` dùng Session như **TempData một lần**: `Set` ghi một key cố định, `Take` đọc rồi `Remove` ngay (`Common/Flash.cs:35`, `:61-65`) |
| `static` field trong page/control | Không có state mutable | `Flash` chỉ có `const` (`Common/Flash.cs:13-16`), không có field static nào giữ dữ liệu người dùng. Các message trong page/control đều là `const string` |
| Vi phạm ranh giới layer | Không | `Flash`/`FlashNotice`/`FlashType` nằm ở `BRIK/Common` (tầng Web), dùng `System.Web` là đúng chỗ. Application/Domain không biết gì về flash |
| Mã hóa output | Đạt | `<%: NoticeText %>` (`FlashMessage.ascx:5`), JS dùng `textContent` (`site.js:368`), message lấy từ `data-*` qua `getAttribute` (`Default.aspx:223`) |

## 3. Trả lời các câu hỏi của agent chính

### 3.1. Code-behind còn mỏng không? Có nên chuyển `PickOneAsync` xuống Application?

Phần lớn code-behind vẫn mỏng: `btnPickOne_Click` chỉ có 1 dòng (`Default.aspx.cs:228-231`), `btnPickOne_PreRender` chỉ gán 2 attribute (`:233-237`), và `UserMenu`/`LoginForm` mỗi nơi chỉ thêm 1 dòng `Flash.Set`.

`PickOneAsync` (`:352-374`, khoảng 22 dòng) **nên chuyển phần chọn bài xuống Application**. Lý do chính không nằm ở cái `if` hay ở `new Random()`. Lý do là **luật chọn hiện đang sai một cách âm thầm** và không test được. Chi tiết ở M-1. Phần còn lại vẫn để ở page vì là việc của UI: đọc filter từ control, đặt flash, redirect.

### 3.2. `Flash` là static class dùng `HttpContext`: chấp nhận được hay cần abstraction?

**Chấp nhận được, giữ nguyên dạng static.** Lý do:

- Flash là chuyện thuần UI (thông báo sau PRG). Application **không** nên đặt flash, mà trả `Result<T>` để page tự quyết định hiển thị gì. Như vậy không có consumer nào ngoài tầng Web cần interface `IFlashService`.
- `BRIK.Tests` không tham chiếu project Web, nên interface cũng không làm page test được hơn.
- `Flash` không giữ state static, nhận `HttpContext` qua **tham số** thay vì dùng `HttpContext.Current` (`Common/Flash.cs:18`, `:52`). Phụ thuộc vì vậy hiển thị rõ ở chữ ký method. Đây là "pure static helper", không phải Singleton trá hình.
- Nếu thêm `IFlashService` + DI chỉ cho 7 chỗ gọi thì đó là pattern "cho có", vi phạm YAGNI.

Khi bảo vệ đồ án có thể trình bày ngắn gọn: *"Flash là helper thuần tầng trình bày, không có state dùng chung, phụ thuộc truyền qua tham số. Nhóm cố ý không tạo interface vì không có consumer thứ hai và không có nhu cầu thay thế (YAGNI)."*

Còn hai điểm nhỏ về đóng gói nên chỉnh, xem L-3.

### 3.3. Ánh xạ `FlashType` sang chuỗi bị lặp: có nên gom lại?

**Nên gom, nhưng chỉ bằng một method `switch` duy nhất. Không dùng Strategy/polymorphism.** Enum có 4 giá trị cố định, nên tạo class cho từng loại là quá tay. Xem L-1. Gom lại còn cho phép sửa luôn L-2 (LoginForm bỏ qua `FlashType`).

### 3.4. API JS toast có rõ ràng, dễ tái sử dụng không?

**Rõ và đủ nhỏ.** Phần public chỉ gồm 2 hàm `BRIK.toast(message, type, options)` và `BRIK.dismissToasts()` (`site.js:1569-1570`). Hàm `toast` trả về phần tử để caller tự xử lý tiếp nếu cần. Hành vi mặc định hợp lý: chuẩn hóa type và chấp nhận alias `danger` (`:239-245`), chống trùng lặp bằng cách khởi động lại timer (`:407-412`), giữ tối đa 3 toast (`:415-417`), tạm dừng khi hover/focus (`:333-354`), tôn trọng `prefers-reduced-motion` (`:319`, `:423`). Có vài điểm nhỏ ở L-4 và L-5.

### 3.5. Có vi phạm ranh giới layer không?

**Không.** Xem bảng mục 2.

## 4. Điểm thiết kế tốt (điểm cộng)

1. **Hiểu đúng vòng đời Web Forms và có ghi lại.** `FlashMessage` lấy notice ở `PreRenderComplete` chứ không ở `PreRender` (`FlashMessage.ascx.cs:91-105`), vì task `RegisterAsyncTask` chạy giữa hai sự kiện này. Control cũng bỏ qua response đang redirect (`:99-102`), nên notice còn nguyên tới trang đích. Nhờ vậy một cơ chế xử lý được cả hai trường hợp: PRG (đăng nhập, đăng xuất, đổi mật khẩu) và hiển thị ngay trong cùng response (`PickOneAsync` không tìm thấy bài, `Default.aspx.cs:373`). Lý do được ghi trong `<remarks>` (`:11-16`), dễ trình bày trước hội đồng.
2. **Flash đứng vững trước session fixation.** `FormsAuthHelper.SignIn/SignOut` gọi `Session.Abandon()` để chống session fixation. `Flash.Set` nhận ra trường hợp này và chuyển sang cookie (`Common/Flash.cs:32-49`). Cookie được đặt `HttpOnly`, `SameSite=Lax`, `Secure` theo kết nối, giới hạn 500 ký tự và mã hóa base64. `ParseCookie` kiểm tra `Enum.IsDefined` và bắt `FormatException` (`:100-134`), nên cookie bị sửa tay không làm vỡ trang. Bảo mật và tiện dụng cùng được giữ, không phải hy sinh bên nào.
3. **Progressive enhancement và composition.** `FlashMessage` là User Control gắn một lần trong `Site.Master:121`. Khi không có JS, người dùng vẫn thấy alert Bootstrap có thể đóng. Khi có JS, `initServerToasts` đổi alert thành toast (`site.js:442-454`). Message có **một nguồn sự thật** là `const` C#, và được đưa xuống client qua `data-toast-*` (`Default.aspx.cs:26-28`, `:233-237`). Script trong `Default.aspx:222-227` không hard-code chuỗi tiếng Việt. Ngoài ra, sự kiện `pageshow` với `event.persisted` dọn toast khi trang được khôi phục từ bfcache (`Default.aspx:244-250`), một chi tiết ít đồ án làm tới.
4. **API JS tối giản, an toàn XSS theo thiết kế.** Mọi nội dung đều đi qua `textContent` và `setAttribute`, không có `innerHTML` (`site.js:356-388`). Trang khác chỉ cần gọi `BRIK.toast('...', 'success')`.

## 5. Phát hiện (Cao → Thấp)

Không có phát hiện mức **Cao**: không vi phạm ranh giới layer, không phá invariant, không có kiểm tra quyền nằm ở code-behind.

### [Trung bình] M-1: `Problems/Default.aspx.cs:360-364`: luật "chọn ngẫu nhiên" nằm ở page, chỉ chọn trong 100 bài đầu và không test được

```csharp
var result = await _problems.SearchAsync(filter, 0, ProblemQueries.MaxPageSize, cancellationToken);
if (result.Items.Count > 0)
{
    var random = new Random();
    ProblemListItemDto picked = result.Items[random.Next(result.Items.Count)];
```

- **Vi phạm:** SRP và quy ước "code-behind mỏng" trong CLAUDE.md. Page tự quyết định *cách* chọn một bài trong tập kết quả, đây là luật của use case chứ không phải việc hiển thị.
- **Hậu quả:**
  1. **Sai âm thầm khi dữ liệu lớn:** page chỉ lấy `MaxPageSize = 100` bài đầu (`ProblemQueries.cs:17`). Khi có hơn 100 bài khớp bộ lọc, các bài từ thứ 101 trở đi **không bao giờ được chọn**. Lỗi này không gây exception nên khó phát hiện khi demo.
  2. Mỗi lần bấm phải tải 100 DTO (kèm tags, tỉ lệ AC) chỉ để lấy 1 bài.
  3. Không viết unit test được, vì `BRIK.Tests` không tham chiếu project Web.
  4. `new Random()` trên .NET Framework lấy seed từ `Environment.TickCount`, nên hai request trong cùng khoảng ~15 ms nhận cùng một kết quả. Ảnh hưởng nhỏ, nhưng **không được** "sửa" bằng cách đổi thành `static Random` trong page, vì `Random` không thread-safe và field static trong page bị chia sẻ giữa mọi request.
- **Đề xuất (khoảng 25 dòng và 3 test, làm kịp trước 10/12):** thêm 1 method vào `IProblemQueries` (từ 3 lên 4 method, vẫn dưới ngưỡng ISP). Method này dùng `PagedResult.Total` có sẵn để chọn chỉ số trên **toàn bộ** tập kết quả rồi lấy đúng 1 bài.

```csharp
// BRIK.Application/Problems/IProblemQueries.cs (đề xuất)
/// <summary>Random published problem matching the filter, or null when none matches.</summary>
Task<ProblemListItemDto> PickRandomAsync(ProblemFilter filter, CancellationToken cancellationToken);

// BRIK.Application/Problems/ProblemQueries.cs (đề xuất)
private static readonly Random Rng = new Random();
private static readonly object RngLock = new object();

public async Task<ProblemListItemDto> PickRandomAsync(ProblemFilter filter, CancellationToken cancellationToken)
{
    var normalizedFilter = filter ?? new ProblemFilter();
    var userId = GetAuthenticatedUserId();

    var first = await _readStore.SearchAsync(normalizedFilter, 0, 1, userId, cancellationToken);
    if (first.Total == 0 || first.Items.Count == 0)
        return null;

    int index;
    lock (RngLock) { index = Rng.Next(first.Total); }
    if (index == 0)
        return first.Items[0];

    var page = await _readStore.SearchAsync(normalizedFilter, index, 1, userId, cancellationToken);
    return page.Items.Count > 0 ? page.Items[0] : first.Items[0];
}
```

Trong service, `static Random` cộng `lock` là chấp nhận được vì nó không giữ dữ liệu của người dùng nào. Không cần thêm `IRandom`: test chỉ cần kiểm tra 3 trường hợp, (a) không có bài thì trả `null`, (b) có 1 bài thì trả đúng bài đó, (c) bài trả về luôn thuộc tập khớp filter. Nếu tạo interface chỉ để điều khiển seed thì là YAGNI.

Page sau khi sửa chỉ còn việc của UI:

```csharp
private async Task PickOneAsync(CancellationToken cancellationToken)
{
    var filter = new ProblemFilter(
        ProblemFilter.ParseDifficulty(SelectedDifficulty),
        ddlTag.SelectedValue,
        txtSearch.Text,
        ProblemFilter.ParseProgress(ddlStatus.SelectedValue));

    ProblemListItemDto picked = await _problems.PickRandomAsync(filter, cancellationToken);
    if (picked == null)
    {
        Flash.Set(Context, FlashType.Warning, PickOneEmptyMessage);
        return;
    }

    string name = string.IsNullOrWhiteSpace(picked.Title) ? picked.Slug : picked.Title;
    Flash.Set(Context, FlashType.Success, PickOneSuccessPrefix + name);
    Response.Redirect(ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(picked.Slug ?? string.Empty)), false);
    Context.ApplicationInstance.CompleteRequest();
}
```

Nếu không kịp sửa trước hạn đóng băng, cần ghi giới hạn "chỉ chọn trong 100 bài đầu" vào phần hạn chế của báo cáo. Với seed hiện tại (dưới 100 bài) thì demo không bị ảnh hưởng.

### [Thấp] L-1: `Controls/FlashMessage.ascx.cs:32-89` (+ `Scripts/site.js:239-245`, `:359`): ánh xạ `FlashType` sang chuỗi bị lặp ở 3 property

- **Vi phạm:** DRY, và nhẹ hơn là OCP. Có hai `switch` và một `if` trên cùng enum trong một class, còn JS lặp lại luật chọn `role` (`site.js:359` giống `AriaRole` ở `:82`).
- **Hậu quả:** khi thêm một loại (ví dụ đổi `Error` sang `alert-danger` theo cách khác) phải sửa 3 chỗ trong C#. Dễ sửa thiếu một chỗ, khiến class CSS và `data-brik-toast` lệch nhau.
- **Đề xuất:** dùng một `switch` duy nhất làm nguồn sự thật, hai property còn lại suy ra từ nó. Đặt method trong `Common` để `LoginForm` cũng dùng được (xem L-2). **Không** dùng Strategy hay class cho từng loại, vì enum 4 giá trị ổn định thì YAGNI.

```csharp
// BRIK/Common/FlashTypeExtensions.cs (đề xuất)
public static class FlashTypeExtensions
{
    /// <summary>Client key shared by CSS modifiers and BRIK.toast: success, info, warning, error.</summary>
    public static string ToKey(this FlashType type)
    {
        switch (type)
        {
            case FlashType.Success: return "success";
            case FlashType.Warning: return "warning";
            case FlashType.Error: return "error";
            default: return "info";
        }
    }

    public static string ToBootstrapAlertClass(this FlashType type)
    {
        return type == FlashType.Error ? "alert-danger" : "alert-" + type.ToKey();
    }

    public static bool IsUrgent(this FlashType type)
    {
        return type == FlashType.Error || type == FlashType.Warning;
    }
}

// FlashMessage.ascx.cs (đề xuất)
protected string ToastType { get { return _notice == null ? string.Empty : _notice.Type.ToKey(); } }
protected string AlertCssClass
{
    get { return _notice == null ? string.Empty : "brik-flash--" + _notice.Type.ToKey() + " " + _notice.Type.ToBootstrapAlertClass(); }
}
protected string AriaRole { get { return _notice != null && _notice.Type.IsUrgent() ? "alert" : "status"; } }
```

File mới phải khai báo `<Compile Include="Common\FlashTypeExtensions.cs" />` trong `BRIK.csproj`. Phần lặp ở JS (`site.js:359`) là bản sao có chủ đích cho trường hợp toast tạo từ client, có thể giữ nguyên.

### [Thấp] L-2: `Controls/LoginForm.ascx.cs:75-80` + `Controls/LoginForm.ascx:3`: consumer thứ hai của flash bỏ qua `FlashType`

- **Vi phạm:** LSP theo nghĩa rộng. Cùng một `FlashNotice` nhưng hai nơi hiển thị khác nhau về ngữ nghĩa: `pnlNotice` luôn là `alert-success` với `role="status"`, nên `notice.Type` bị bỏ qua.
- **Hậu quả:** trước đây chỉ có flash `Success` nên không ai thấy lỗi này. Diff lần này đưa vào `Info` (`UserMenu.ascx.cs:46`) và `Warning` (`Default.aspx.cs:373`). Nếu sau này một luồng redirect về `Login.aspx` mang flash Warning/Error, ví dụ "phiên hết hạn", thông báo sẽ hiện **màu xanh "thành công"**. Ngoài ra, việc ai lấy flash phụ thuộc thứ tự vòng đời (`LoginForm.Page_Load` chạy trước `FlashMessage.PreRenderComplete`). Điều này đúng nhưng ngầm định. Guard `Request.IsAuthenticated` mới thêm ở `:70` là một bản vá cho đúng hệ quả đó.
- **Đề xuất (3 dòng, sau khi có L-1):**

```csharp
FlashNotice notice = Flash.Take(Context);
if (notice != null)
{
    pnlNotice.Visible = true;
    pnlNotice.CssClass = "brik-auth-alert alert " + notice.Type.ToBootstrapAlertClass();
    pnlNotice.Attributes["role"] = notice.Type.IsUrgent() ? "alert" : "status";
    litNotice.Text = notice.Message;
}
```

### [Thấp] L-3: `Common/Flash.cs:16`, `:32` + `Security/FormsAuthHelper.cs:42`, `:85`: chi tiết nội bộ của `Flash` bị lộ ra, và `Take` có thể để lại cookie cũ

- **Vi phạm:** đóng gói (Tell, don't ask).
  - `FormsAuthHelper` phải biết `Flash` dùng `context.Items[...] = true` để nhận biết session đã bị abandon. Đây là chi tiết cài đặt của `Flash` nhưng bị ghi từ một class khác.
  - `SerializeCookie`, `ParseCookie`, `NormalizeMessage` để `public` (`:82`, `:93`, `:100`) nhưng chỉ `Flash` dùng. Chúng cũng không có test, vì Tests không tham chiếu Web.
  - `Take` trả notice trong Session rồi `return` ngay (`:59-66`). Nếu đồng thời có cookie flash còn treo, cookie đó sẽ hiện ở trang **kế tiếp**. Trường hợp này hiếm (phải có chuỗi redirect lồng nhau ngay sau đăng nhập), nhưng đó là "flash ma" rất khó debug.
- **Hậu quả:** nếu đổi cách nhận biết session bị abandon thì phải sửa ở 3 nơi trong 2 class. Public API rộng hơn mức cần làm giảm tính đóng gói mà không đổi lại được lợi ích test nào.
- **Đề xuất:**

```csharp
// Common/Flash.cs (đề xuất)
private const string SessionAbandonedItemKey = "BrikSessionAbandoned";

/// <summary>Called right after Session.Abandon() so Set falls back to the cookie for this request.</summary>
public static void MarkSessionAbandoned(HttpContext context)
{
    if (context != null) context.Items[SessionAbandonedItemKey] = true;
}

// Take: luôn xóa cookie nếu có, kể cả khi đã lấy được notice từ Session
HttpCookie cookie = context.Request != null ? context.Request.Cookies[CookieName] : null;
if (cookie != null) ExpireCookie(context);
// ... rồi mới ưu tiên Session, sau đó tới cookie

// Security/FormsAuthHelper.cs:42, :85
Flash.MarkSessionAbandoned(context);
```

Đồng thời đổi `SerializeCookie`, `ParseCookie`, `NormalizeMessage` thành `private`.

### [Thấp] L-4: `Scripts/site.js:1549` + `Controls/FlashMessage.ascx:3`: `initServerToasts` phụ thuộc vị trí thẻ `<script>`, và có attribute không còn tác dụng

- **Vi phạm:** coupling ngầm (temporal coupling).
- **Hậu quả:**
  - `initServerToasts()` được gọi ngay khi script được đánh giá, không qua `onReady` (`site.js:1549`). Cách này chạy được vì `site.js` nằm cuối `<body>` (`Site.Master:193`), sau `FlashMessage` (`Site.Master:121`). Nếu sau này chuyển script lên `<head>` hoặc thêm `defer` theo thứ tự khác, `querySelectorAll` sẽ không tìm thấy phần tử nào và toast biến mất mà không báo lỗi. Gọi sớm có lý do hợp lý là tránh alert nháy lên trước khi thành toast, nhưng lý do này chưa được ghi lại ở đâu.
  - `data-autohide-ms="4500"` trên `FlashMessage.ascx:3` không còn tác dụng: khi có JS, phần tử bị gỡ trước khi `initAutoHideAlerts` (`site.js:1554`) chạy. Khi không có JS thì cũng không có gì đọc attribute này.
  - State của toast nằm rải trong 8 expando `_brikToast*` gắn trên phần tử DOM (`site.js:275-385`). Cách này chấp nhận được với ES5 thuần, nhưng gom vào một object `state` trong closure của `buildToast` sẽ dễ đọc hơn.
- **Đề xuất:** thêm một dòng chú thích JS ở `:1549`, ví dụ "chạy trước onReady để tránh alert nháy; yêu cầu site.js ở cuối body" (quy ước không comment chỉ áp dụng cho CSS/markup và JS do mình viết; nếu nhóm giữ quy ước đó cho cả file này thì ghi vào `docs/` thay vì comment). Xóa `data-autohide-ms` khỏi `FlashMessage.ascx:3`. Phần expando có thể để nguyên, không ưu tiên.

### [Thấp] L-5: `Scripts/site.js:256` + `:359`: live region lồng nhau

- **Vi phạm:** a11y, không phải OOP. Ghi lại vì ảnh hưởng tới API toast.
- **Hậu quả:** container `#brikToasts` có `aria-live="polite"`, trong khi mỗi toast con lại có `role="alert"` hoặc `role="status"`, bản thân chúng cũng là live region. Một số screen reader (NVDA và JAWS) có thể đọc thông báo **hai lần**. Ngoài ra container thường được tạo cùng lúc với toast đầu tiên (`:247-262`), nên live region của container chưa tồn tại sẵn khi nội dung được chèn vào.
- **Đề xuất:** bỏ `aria-live` trên container và giữ `role` trên từng toast, hoặc làm ngược lại (container có sẵn trong `Site.Master`, toast con không có `role`). Chọn một trong hai là đủ.

## 6. Ngoài phạm vi (ghi chú, không tính vào phát hiện)

- `Scripts/site.js:1`: diff thêm BOM UTF-8 (`EF BB BF`). Trình duyệt vẫn chạy được, nhưng diff có thêm một dòng nhiễu và có thể lệch với các file JS khác.
- `Problems/Default.aspx.cs` inject `ITagRepository` của Domain thẳng vào page, và `LoadAllPublishedAsync` (`:571`) lặp qua tất cả các trang trong code-behind. Cả hai có từ trước, không thuộc diff toast; nên xem lại ở một review riêng cho trang danh sách.
- `Problems/Default.aspx:117` `<%# RenderTags(Item.Tags) %>` xuất HTML mà không qua `<%#: %>`. Có từ trước, script không bắt được. Cần `security-auditor` xác nhận `RenderTags` đã encode từng tag.

## 7. Sơ đồ luồng flash (tham khảo cho báo cáo)

```mermaid
sequenceDiagram
    autonumber
    participant B as Browser
    participant P as Page / UserControl (code-behind)
    participant F as Flash (static helper)
    participant S as Session / Cookie brik_flash
    participant FM as FlashMessage.ascx (Site.Master)
    participant JS as site.js (BRIK.toast)

    Note over B,P: PRG: đăng nhập / đăng xuất / chọn ngẫu nhiên thành công
    B->>P: POST (postback)
    P->>F: Set(Context, type, message)
    alt Session còn dùng được
        F->>S: Session["BrikFlashNotice"] = notice
    else Session vừa Abandon (SignIn/SignOut)
        F->>S: Set-Cookie brik_flash (HttpOnly, Lax)
    end
    P-->>B: 302 Redirect
    Note over FM: response đang redirect nên không Take
    B->>FM: GET trang đích
    FM->>F: Take(Context) tại PreRenderComplete
    F->>S: đọc rồi xóa
    FM-->>B: div.brik-flash[data-brik-toast]
    B->>JS: initServerToasts()
    JS-->>B: gỡ alert, hiện toast (textContent)

    Note over B,P: Cùng response: chọn ngẫu nhiên không có bài
    B->>P: POST btnPickOne (PageAsyncTask)
    P->>F: Set(Warning, ...)
    FM->>F: Take tại PreRenderComplete (sau async task)
    FM-->>B: toast warning trong cùng response
```

```mermaid
classDiagram
    class Flash {
        <<static>>
        +Set(HttpContext, FlashType, string) void
        +Take(HttpContext) FlashNotice
        -ExpireCookie(HttpContext) void
    }
    class FlashNotice {
        <<sealed, Serializable>>
        +Type FlashType
        +Message string
    }
    class FlashType {
        <<enumeration>>
        Success
        Info
        Warning
        Error
    }
    class FlashMessage {
        <<UserControl>>
        #ToastType string
        #AlertCssClass string
        #AriaRole string
        -Page_PreRenderComplete()
    }
    class LoginForm {
        <<UserControl>>
        +ShowsFlashNotice bool
    }
    class FormsAuthHelper {
        <<static>>
        +SignIn(...)
        +SignOut(HttpContext)
    }
    Flash ..> FlashNotice : creates
    FlashNotice --> FlashType
    FlashMessage ..> Flash : Take
    LoginForm ..> Flash : Take / Set
    FormsAuthHelper ..> Flash : Items[SessionAbandonedItemKey] (L-3)
```

## 8. Tóm tắt

| Mức | Số lượng | Mã |
|---|---|---|
| Cao | 0 | |
| Trung bình | 1 | M-1 |
| Thấp | 5 | L-1, L-2, L-3, L-4, L-5 |

Thứ tự ưu tiên nếu còn thời gian trước 10/12: **M-1**, rồi **L-1 cùng L-2** (chung một file `FlashTypeExtensions`, khoảng 30 dòng), sau đó **L-3**. L-4 và L-5 là chỉnh nhỏ, làm lúc nào cũng được.
