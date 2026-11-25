---
name: webforms-ui
description: Làm giao diện cho BRIK (ASP.NET Web Forms, .NET Framework 4.7.2) bằng Bootstrap 5 + CodeMirror 5 — Site.Master, layout trang, ánh xạ server control sang class Bootstrap (TextBox, Validator, GridView/ListView, DataPager, Button), User Control dùng lại (DifficultyBadge, VerdictBadge, CodeEditor, FlashMessage), trang làm bài chia đôi đề/editor, trang kết quả tự cập nhật (UpdatePanel + Timer), responsive 375px, accessibility, tương thích CSP. Dùng khi người dùng nói "giao diện", "UI", "layout", "CSS", "Bootstrap", "Site.Master", "master page", "trang đẹp hơn", "responsive", "editor", "CodeMirror", "badge", "navbar", "user control hiển thị".
---

# Giao diện Web Forms + Bootstrap 5 cho BRIK

Skill này chỉ lo **phần hiển thị**: markup `.aspx/.ascx/.Master`, `Content/site.css`, `Scripts/site.js`. Luồng dữ liệu (service, DTO, DI, Model Binding) theo skill `webforms-feature`. Encode và CSP theo skill `webforms-security`.

Tài nguyên:
- `references/ui-templates.md` – mẫu `Site.Master`, `site.css` (design token), `site.js`, các User Control, trang danh sách bài, trang làm bài, trang kết quả, form tài khoản, khai báo `BRIK.csproj`.

## Quyết định nền (đã chốt, đừng đổi khi chưa hỏi)

| Hạng mục | Lựa chọn | Lý do |
|---|---|---|
| CSS framework | **Bootstrap 5.3** cài qua **NuGet `bootstrap`** (packages.config) → file nằm thẳng trong `Content/` và `Scripts/` | README/SRS chốt Bootstrap 5. Dùng local để demo không cần mạng và CSP chỉ cần `'self'` |
| Editor | **CodeMirror 5** local trong `Content/lib/codemirror/`, `Scripts/lib/codemirror/` (mode `clike`, `python`) | SRS F-14. Bản 5 không cần bundler, chạy được với `<script>` thường |
| jQuery | **Không dùng** | Bootstrap 5 không cần. Đặt `ValidationSettings:UnobtrusiveValidationMode=None` trong `Web.config`, nếu không Validator sẽ đòi `ScriptResourceMapping` cho jQuery |
| JS | Một file `Scripts/site.js` + `Scripts/editor.js`, **không** viết `<script>` inline chứa dữ liệu | Hợp CSP; dữ liệu truyền qua `data-*` đã encode |
| Icon | Không thêm font icon. Dùng ký tự Unicode hoặc SVG inline nhỏ | Tránh thêm thư viện (KISS) |
| Ngôn ngữ giao diện | Tiếng Việt; tên verdict giữ tiếng Anh (Accepted, Wrong Answer…) và viết tắt AC/WA/TLE/MLE/RE/CE | Đúng thuật ngữ quen thuộc của người luyện code |
| Theme | Light mặc định; dark mode qua `data-bs-theme` là **Could**, chỉ làm khi còn thời gian | YAGNI |

Không copy giao diện, logo, màu thương hiệu của trang thương mại nào. BRIK có bảng màu riêng trong `site.css`.

## Bước 0 — Khảo sát

1. Đọc `Site.Master`, `Content/site.css`, `Scripts/site.js` và một trang cùng loại đã có. **Quy ước trong repo ưu tiên hơn template.**
2. Chưa có `Site.Master`/Bootstrap (giai đoạn 0): tạo theo `ui-templates.md` §1–§3, Bootstrap đã có qua NuGet (`Content/bootstrap.min.css`, `Scripts/bootstrap.bundle.min.js`); CodeMirror 5 tải vào `Content/lib/codemirror`, `Scripts/lib/codemirror`, khai báo trong `BRIK.csproj` (§10). **Hỏi người dùng trước khi tải** file từ mạng.
3. Kiểm tra User Control có sẵn trong `Controls/` trước khi viết markup lặp lại.

## Bước 1 — Bố cục trang

- Mọi trang dùng `MasterPageFile="~/Site.Master"`, đặt nội dung vào `MainContent`; tiêu đề trang qua `Title="..."` trong directive `<%@ Page %>`.
- Khung: `navbar` → `main.container` (`container-fluid` riêng cho trang làm bài) → `footer`. Một `h1` mỗi trang.
- Lưới: `row g-3` + `col-12 col-lg-*`. Thiết kế **mobile-first**: mặc định 1 cột, chia cột từ `lg`.
- NF-01: không có thanh cuộn ngang ở **375px** và **1366px**. Bảng luôn bọc `div.table-responsive`; `pre`/code dùng `overflow-auto`.
- Mẫu từng loại trang:

| Trang | Bố cục | Mẫu |
|---|---|---|
| Danh sách bài | Thanh lọc (`row` form inline) + bảng `ListView` + `DataPager` | §5 |
| Làm bài `Problems/Detail` | `container-fluid`, 2 cột `col-lg-5` đề / `col-lg-7` editor; mobile xếp dọc | §6 |
| Kết quả nộp bài | Card verdict lớn + bảng chi tiết, `UpdatePanel` + `Timer` | §7 |
| Form tài khoản | Card giữa trang `col-md-6 col-lg-4` | §8 |
| Admin | Bảng + nút hành động, form 2 cột `col-md-6` | §9 |

## Bước 2 — Ánh xạ server control → Bootstrap

| Control | Cách viết | Bẫy thường gặp |
|---|---|---|
| `TextBox` | `CssClass="form-control"`, kèm `<asp:Label AssociatedControlID="..." CssClass="form-label">` | Thiếu `AssociatedControlID` thì label không gắn input (a11y) |
| `DropDownList` | `CssClass="form-select"` | |
| `CheckBox` | Bọc `div.form-check`; set class cho input qua `InputAttributes["class"]="form-check-input"` trong code-behind, hoặc dùng `<input type="checkbox" runat="server" class="form-check-input">` | `CssClass` của `asp:CheckBox` gắn vào `<span>` bọc ngoài, không vào input |
| Validator | `Display="Dynamic" CssClass="invalid-feedback d-block" SetFocusOnError="true"` + `ValidationGroup` | Thiếu `d-block` thì không hiện vì `.invalid-feedback` mặc định ẩn |
| `ValidationSummary` | `CssClass="alert alert-danger" DisplayMode="BulletList"` | Đặt `HeaderText` ngắn, không lặp từng lỗi nếu đã hiện cạnh field |
| `Button` | `CssClass="btn btn-primary"`; nút phụ `btn-outline-secondary`; nguy hiểm `btn-danger` + `OnClientClick="return confirm('...')"` chỉ với chuỗi hằng | Không ghép dữ liệu người dùng vào `OnClientClick` |
| `LinkButton` | `CssClass="btn btn-link"` hoặc `dropdown-item` | Cần JS `__doPostBack`, không dùng cho điều hướng thuần, dùng `HyperLink` |
| `HyperLink` | `NavigateUrl` dùng `GetRouteUrl`/`ResolveUrl` + `HttpUtility.UrlEncode` cho tham số | |
| `GridView` | `CssClass="table table-hover align-middle" GridLines="None" UseAccessibleHeader="true"` + gán `HeaderRow.TableSection = TableRowSection.TableHeader` trong `PreRender` | Thiếu `TableSection` thì không có `<thead>`, Bootstrap tô sai |
| `ListView` | **Ưu tiên** cho danh sách: tự viết `<table class="table">`/card trong `LayoutTemplate` | Phải có `EmptyDataTemplate` |
| `DataPager` | Bọc trong `<nav aria-label="Phân trang" class="brik-pager">`, dùng `NumericPagerField`; hình nút do CSS `.brik-pager` (§2) | DataPager render `<a>`/`<span>` trần, không có `li` nên class `pagination` của Bootstrap không áp được; xem §5 |
| `Literal` | `Mode="Encode"` cho dữ liệu người dùng | `asp:Label.Text` **không** tự encode |

Dữ liệu trong template luôn là `<%#: Item.X %>` hoặc `<%: %>`. **Cấm** `<%= %>`, `<%# %>` (không có dấu `:`) với dữ liệu người dùng.

## Bước 3 — Thành phần dùng lại (User Control trong `Controls/`)

Phần UI xuất hiện ở ≥ 2 trang → làm User Control. Mỗi control có **property kiểu mạnh**, không đọc query string, không gọi service (trừ khi là control có dữ liệu riêng như `CommentList` — khi đó nhận service qua property do trang gán).

| Control | Property | Hiển thị |
|---|---|---|
| `DifficultyBadge.ascx` | `Difficulty` (enum) | `span.badge.brik-diff-easy/medium/hard`, chữ Dễ/Trung bình/Khó |
| `VerdictBadge.ascx` | `Verdict` (enum), `IsPending` | AC xanh, WA đỏ, TLE/MLE cam, RE/CE xám đậm, Pending có `spinner-border-sm` |
| `CodeEditor.ascx` | `Language`, `InitialCode`, `ReadOnly` | `textarea` + `HiddenField` để postback; JS ở `Scripts/editor.js` |
| `FlashMessage.ascx` | đọc/xóa `TempData` từ Session một lần | `alert alert-success/danger alert-dismissible` |
| `TagList.ascx` | `IEnumerable<string> Tags` | `span.badge.text-bg-light.border` |

Màu verdict và độ khó **chỉ định nghĩa một lần** trong `site.css` (class `brik-*`), không rải `style="color:..."` trong markup. Màu luôn đi kèm chữ (không chỉ dựa vào màu để phân biệt).

## Bước 4 — Editor (CodeMirror 5)

- Markup: `textarea` ẩn chứa code ban đầu (đã HTML-encode bằng `<%: %>`), `HiddenField` `hfSource` nhận code khi submit. Theo `webforms-security` (`secure-setup.md` §8): **không** tắt `ValidateRequest` cho cả trang, chỉ đặt `ValidateRequestMode="Disabled"` trên riêng `hfSource`; JS chép `cm.getValue()` vào HiddenField trước postback; service giới hạn độ dài (64KB); hiển thị lại code luôn encode.
- Cấu hình trong `editor.js` qua `data-*` trên phần tử bọc: `data-language`, `data-readonly`, `data-target` (ClientID của HiddenField). Dùng `ClientIDMode="Static"` chỉ cho vài phần tử JS cần tìm, đặt tiền tố `brik-` để tránh trùng.
- Đổi ngôn ngữ: nếu code đã sửa thì `confirm()` trước khi thay bằng hàm mẫu (GĐ-30). Hàm mẫu 3 ngôn ngữ nằm trong `data-template-*` (đã encode) hoặc lấy lại qua postback — không ghép chuỗi JS.
- Chiều cao editor: `min-height: 360px`, trên `lg` dùng `height: calc(100vh - 220px)`; tab = 4 dấu cách; bật `lineNumbers`, `matchBrackets`, `indentUnit: 4`.

## Bước 5 — Trang tự cập nhật

- `ScriptManager` đặt **một lần** trong `Site.Master`. Trang kết quả dùng `UpdatePanel UpdateMode="Conditional"` + `asp:Timer Interval="1500"`; khi verdict cuối đã có thì `Timer.Enabled = false`.
- Vùng verdict có `aria-live="polite"` để screen reader đọc khi đổi.
- Không đặt editor CodeMirror trong `UpdatePanel` (postback một phần sẽ hủy instance).

## Bước 6 — Accessibility & chất lượng

- Mọi input có label; ảnh có `alt`; nút chỉ có icon có `aria-label` / `visually-hidden`.
- Tương phản chữ ≥ 4.5:1 (badge dùng `text-bg-*` của Bootstrap hoặc màu đã kiểm trong `site.css`).
- Thứ tự Tab hợp lý, không dùng `tabindex` dương; focus thấy rõ (không `outline: none`).
- `lang="vi"` trên `<html>`, `<meta name="viewport" content="width=device-width, initial-scale=1">`.
- Không dùng inline `style=""` và `onclick=""` tự viết (trừ `OnClientClick` hằng); đặt trong `site.css`/`site.js`.
- Ẩn/hiện theo quyền: dùng `Visible="false"` (không render) thay vì CSS `d-none` cho chức năng cần quyền. **Ẩn nút không thay thế kiểm tra quyền ở service.**

## Bước 7 — Xác minh

1. Khai báo mọi file mới (`.aspx/.ascx/.Master/.css/.js`, thư viện trong `lib/`) là `<Content Include>` trong `BRIK.csproj`; code-behind + designer là `<Compile>` + `<DependentUpon>`.
2. Build + `check-architecture.ps1` (xem skill `webforms-feature` Bước 7).
3. Markup chỉ compile khi mở trang: chạy `aspnet_compiler -v / -p . -errorstack` hoặc liệt kê trang cho người dùng mở trên IIS Express.
4. Thêm mục giao diện vào `docs/testing/manual-checklist-<feature>.md` (do `test-writer` ghi):
   - [ ] 375px và 1366px: không thanh cuộn ngang, navbar thu gọn được.
   - [ ] Chrome, Edge, Firefox: hiển thị giống nhau.
   - [ ] Chỉ dùng bàn phím: tới được mọi nút/field, thấy focus.
   - [ ] Validator hiện đúng cạnh field, `ValidationSummary` không lặp.
   - [ ] Nhập `<script>alert(1)</script>` vào mọi field text → hiện nguyên văn, không chạy.
   - [ ] DevTools Console: không có lỗi JS, không vi phạm CSP.

## Checklist hoàn thành

- [ ] Trang dùng `Site.Master`, có `Title`, một `h1`.
- [ ] Không `<%= %>`, không `Label.Text` gán dữ liệu người dùng, không `<script>` inline chứa dữ liệu.
- [ ] Không inline style; màu độ khó/verdict lấy từ class `brik-*`.
- [ ] Bảng bọc `table-responsive`; `ListView`/`GridView` có template rỗng.
- [ ] Validator có `Display="Dynamic"` + `ValidationGroup`; handler kiểm tra `Page.IsValid`.
- [ ] Phần lặp lại đã tách User Control.
- [ ] File mới đã khai báo trong `BRIK.csproj`; build + script kiến trúc PASS.
