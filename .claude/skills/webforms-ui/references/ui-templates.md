# Mẫu giao diện BRIK (Web Forms + Bootstrap 5.3 + CodeMirror 5)

Tất cả mẫu là C# 7.3 / Web Forms 4.7.2. Tên DTO, enum, service chỉ là minh họa — **khớp với code thật trong repo** trước khi dùng. Enum giả định: `BRIK.Domain.Enums.Difficulty { Easy, Medium, Hard }`, `Verdict { Accepted, WrongAnswer, TimeLimitExceeded, MemoryLimitExceeded, RuntimeError, CompilationError }`.

---

## 1. `Site.Master`

```aspx
<%@ Master Language="C#" AutoEventWireup="true" CodeBehind="Site.Master.cs" Inherits="BRIK.SiteMaster" %>
<!DOCTYPE html>
<html lang="vi">
<head runat="server">
    <meta charset="utf-8" />
    <meta name="viewport" content="width=device-width, initial-scale=1" />
    <title><%: Page.Title %> · BRIK</title>
    <link href="~/Content/bootstrap.min.css" rel="stylesheet" runat="server" />
    <link href="~/Content/site.css" rel="stylesheet" runat="server" />
    <asp:ContentPlaceHolder ID="HeadContent" runat="server" />
</head>
<body class="d-flex flex-column min-vh-100">
    <form id="MainForm" runat="server" class="d-flex flex-column flex-grow-1">
        <asp:ScriptManager ID="ScriptManager" runat="server" EnablePartialRendering="true" />

        <a class="visually-hidden-focusable" href="#main">Bỏ qua tới nội dung</a>

        <nav class="navbar navbar-expand-lg brik-navbar" data-bs-theme="dark">
            <div class="container-fluid">
                <asp:HyperLink runat="server" NavigateUrl="~/" CssClass="navbar-brand fw-bold">BRIK</asp:HyperLink>
                <button class="navbar-toggler" type="button" data-bs-toggle="collapse" data-bs-target="#brik-nav"
                        aria-controls="brik-nav" aria-expanded="false" aria-label="Mở menu">
                    <span class="navbar-toggler-icon"></span>
                </button>
                <div class="collapse navbar-collapse" id="brik-nav">
                    <ul class="navbar-nav me-auto">
                        <li class="nav-item"><asp:HyperLink runat="server" NavigateUrl="~/Problems/" CssClass="nav-link">Bài tập</asp:HyperLink></li>
                        <li class="nav-item"><asp:HyperLink runat="server" NavigateUrl="~/Leaderboard.aspx" CssClass="nav-link">Xếp hạng</asp:HyperLink></li>
                        <asp:LoginView runat="server">
                            <LoggedInTemplate>
                                <li class="nav-item"><asp:HyperLink runat="server" NavigateUrl="~/Submissions/" CssClass="nav-link">Bài đã nộp</asp:HyperLink></li>
                            </LoggedInTemplate>
                            <RoleGroups>
                                <asp:RoleGroup Roles="Admin">
                                    <ContentTemplate>
                                        <li class="nav-item"><asp:HyperLink runat="server" NavigateUrl="~/Submissions/" CssClass="nav-link">Bài đã nộp</asp:HyperLink></li>
                                        <li class="nav-item"><asp:HyperLink runat="server" NavigateUrl="~/Admin/Problems.aspx" CssClass="nav-link">Quản trị</asp:HyperLink></li>
                                    </ContentTemplate>
                                </asp:RoleGroup>
                            </RoleGroups>
                        </asp:LoginView>
                    </ul>
                    <ul class="navbar-nav">
                        <asp:LoginView runat="server">
                            <AnonymousTemplate>
                                <li class="nav-item"><asp:HyperLink runat="server" NavigateUrl="~/Account/Login.aspx" CssClass="nav-link">Đăng nhập</asp:HyperLink></li>
                                <li class="nav-item"><asp:HyperLink runat="server" NavigateUrl="~/Account/Register.aspx" CssClass="btn btn-sm btn-light ms-lg-2">Đăng ký</asp:HyperLink></li>
                            </AnonymousTemplate>
                            <LoggedInTemplate>
                                <li class="nav-item"><asp:HyperLink runat="server" NavigateUrl="~/Account/Profile.aspx" CssClass="nav-link"><%: Context.User.Identity.Name %></asp:HyperLink></li>
                                <li class="nav-item">
                                    <%-- Đăng xuất bằng POST (LinkButton), không dùng link GET --%>
                                    <asp:LinkButton runat="server" OnClick="Logout_Click" CausesValidation="false" CssClass="nav-link">Đăng xuất</asp:LinkButton>
                                </li>
                            </LoggedInTemplate>
                        </asp:LoginView>
                    </ul>
                </div>
            </div>
        </nav>

        <main id="main" class="flex-grow-1 py-4">
            <asp:ContentPlaceHolder ID="FullWidthContent" runat="server" />
            <div class="container">
                <uc:FlashMessage runat="server" />
                <asp:ContentPlaceHolder ID="MainContent" runat="server" />
            </div>
        </main>

        <footer class="border-top py-3 text-body-secondary small">
            <div class="container">BRIK · Đồ án ASP.NET Web Forms</div>
        </footer>
    </form>
    <script src="<%: ResolveUrl("~/Scripts/bootstrap.bundle.min.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/site.js") %>"></script>
    <asp:ContentPlaceHolder ID="ScriptsContent" runat="server" />
</body>
</html>
```

Ghi chú:
- `<%@ Register %>` cho User Control nên đặt **một lần** trong `Web.config` (§10) thay vì từng trang.
- Trang làm bài dùng `FullWidthContent` (container-fluid), các trang khác dùng `MainContent`.
- Anti-XSRF / `ViewStateUserKey` đặt trong `Site.Master.cs` theo skill `webforms-security`.

## 2. `Content/site.css` (design token + thành phần)

```css
/* ===== Tokens ===== */
:root {
  --brik-brand: #3b5bdb;          /* màu chính BRIK */
  --brik-brand-dark: #2b3f99;
  --brik-easy: #2b8a3e;
  --brik-medium: #b35c00;
  --brik-hard: #c92a2a;
  --brik-ac: #2b8a3e;
  --brik-wa: #c92a2a;
  --brik-limit: #b35c00;           /* TLE, MLE */
  --brik-error: #495057;           /* RE, CE */
  --brik-code-font: Consolas, "Cascadia Mono", "Courier New", monospace;
  --bs-primary: var(--brik-brand);
  --bs-link-color: var(--brik-brand);
  --bs-link-hover-color: var(--brik-brand-dark);
}
.btn-primary { --bs-btn-bg: var(--brik-brand); --bs-btn-border-color: var(--brik-brand);
  --bs-btn-hover-bg: var(--brik-brand-dark); --bs-btn-hover-border-color: var(--brik-brand-dark); }

/* ===== Layout ===== */
.brik-navbar { background: #1f2a44; }
.brik-statement pre, .brik-statement code, .brik-code { font-family: var(--brik-code-font); }
.brik-statement pre { background: var(--bs-tertiary-bg); padding: .75rem; border-radius: .375rem; overflow: auto; }

/* ===== Badges (luôn kèm chữ, màu đạt tương phản AA trên nền trắng) ===== */
.brik-badge { display: inline-block; padding: .25em .6em; border-radius: 999px; font-size: .8rem; font-weight: 600; color: #fff; }
.brik-diff-easy   { background: var(--brik-easy); }
.brik-diff-medium { background: var(--brik-medium); }
.brik-diff-hard   { background: var(--brik-hard); }
.brik-verdict-ac    { background: var(--brik-ac); }
.brik-verdict-wa    { background: var(--brik-wa); }
.brik-verdict-limit { background: var(--brik-limit); }
.brik-verdict-error { background: var(--brik-error); }
.brik-verdict-pending { background: var(--bs-info-bg-subtle); color: var(--bs-info-text-emphasis); }

/* ===== DataPager: render <a>/<span> trần, tạo hình pagination bằng CSS ===== */
.brik-pager { display: flex; flex-wrap: wrap; gap: .25rem; justify-content: center; }
.brik-pager a, .brik-pager span {
  min-width: 2.25rem; padding: .375rem .75rem; text-align: center; text-decoration: none;
  border: 1px solid var(--bs-border-color); border-radius: .375rem; }
.brik-pager span { background: var(--brik-brand); border-color: var(--brik-brand); color: #fff; } /* trang hiện tại */
.brik-pager a:hover { background: var(--bs-tertiary-bg); }

/* ===== Editor ===== */
.brik-editor .CodeMirror { min-height: 360px; height: auto; border: 1px solid var(--bs-border-color);
  border-radius: .375rem; font-family: var(--brik-code-font); font-size: .9rem; }
@media (min-width: 992px) {
  .brik-workspace { height: calc(100vh - 140px); }
  .brik-workspace > .col-lg-5 { overflow-y: auto; height: 100%; }
  .brik-editor .CodeMirror { height: calc(100vh - 260px); }
}
```

## 3. `Scripts/site.js` và `Web.config`

```js
// site.js — hành vi chung, không chứa dữ liệu server.
(function () {
  'use strict';
  // Nút submit: khóa sau lần bấm đầu để tránh nộp trùng (chỉ khi form hợp lệ phía client).
  document.addEventListener('submit', function (e) {
    if (typeof Page_IsValid !== 'undefined' && !Page_IsValid) return;
    var btn = document.activeElement;
    if (btn && btn.dataset && btn.dataset.brikOnce === 'true') {
      setTimeout(function () { btn.disabled = true; btn.classList.add('disabled'); }, 0);
    }
  }, true);
})();
```

`Web.config` (bổ sung, không ghi đè phần bảo mật):
```xml
<appSettings>
  <!-- Validator không cần jQuery -->
  <add key="ValidationSettings:UnobtrusiveValidationMode" value="None" />
</appSettings>
<system.web>
  <pages>
    <controls>
      <add tagPrefix="uc" tagName="DifficultyBadge" src="~/Controls/DifficultyBadge.ascx" />
      <add tagPrefix="uc" tagName="VerdictBadge"    src="~/Controls/VerdictBadge.ascx" />
      <add tagPrefix="uc" tagName="CodeEditor"      src="~/Controls/CodeEditor.ascx" />
      <add tagPrefix="uc" tagName="FlashMessage"    src="~/Controls/FlashMessage.ascx" />
      <add tagPrefix="uc" tagName="TagList"         src="~/Controls/TagList.ascx" />
    </controls>
  </pages>
</system.web>
```
CSP trong `webforms-security/references/secure-setup.md` (`script-src 'self' 'unsafe-inline'`) đã đủ cho thư viện local; `'unsafe-inline'` cần cho `__doPostBack` của Web Forms.

## 4. User Control

### 4.1 `Controls/DifficultyBadge.ascx`
```aspx
<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="DifficultyBadge.ascx.cs" Inherits="BRIK.Controls.DifficultyBadge" %>
<span class="brik-badge <%: CssClass %>"><%: Text %></span>
```
```csharp
using System.Web.UI;
using BRIK.Domain.Enums;

namespace BRIK.Controls
{
    public partial class DifficultyBadge : UserControl
    {
        public Difficulty Difficulty { get; set; }

        protected string CssClass
        {
            get
            {
                switch (Difficulty)
                {
                    case Difficulty.Easy: return "brik-diff-easy";
                    case Difficulty.Medium: return "brik-diff-medium";
                    default: return "brik-diff-hard";
                }
            }
        }

        protected string Text
        {
            get
            {
                switch (Difficulty)
                {
                    case Difficulty.Easy: return "Dễ";
                    case Difficulty.Medium: return "Trung bình";
                    default: return "Khó";
                }
            }
        }
    }
}
```
> Nếu Web phải tham chiếu Domain chỉ để lấy enum, cân nhắc DTO mang sẵn enum của Application hoặc chuỗi mã. Hỏi `oop-reviewer` nếu phân vân.

### 4.2 `Controls/VerdictBadge.ascx`
```aspx
<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="VerdictBadge.ascx.cs" Inherits="BRIK.Controls.VerdictBadge" %>
<span class="brik-badge <%: CssClass %>" title="<%: FullName %>">
    <% if (IsPending) { %><span class="spinner-border spinner-border-sm me-1" aria-hidden="true"></span><% } %>
    <%: IsPending ? "Đang chấm…" : FullName %>
</span>
```
```csharp
public partial class VerdictBadge : UserControl
{
    public Verdict? Verdict { get; set; }
    public bool IsPending { get { return !Verdict.HasValue; } }

    protected string CssClass
    {
        get
        {
            if (!Verdict.HasValue) return "brik-verdict-pending";
            switch (Verdict.Value)
            {
                case Domain.Enums.Verdict.Accepted: return "brik-verdict-ac";
                case Domain.Enums.Verdict.WrongAnswer: return "brik-verdict-wa";
                case Domain.Enums.Verdict.TimeLimitExceeded:
                case Domain.Enums.Verdict.MemoryLimitExceeded: return "brik-verdict-limit";
                default: return "brik-verdict-error";
            }
        }
    }

    protected string FullName
    {
        get
        {
            if (!Verdict.HasValue) return "Pending";
            switch (Verdict.Value)
            {
                case Domain.Enums.Verdict.Accepted: return "Accepted";
                case Domain.Enums.Verdict.WrongAnswer: return "Wrong Answer";
                case Domain.Enums.Verdict.TimeLimitExceeded: return "Time Limit Exceeded";
                case Domain.Enums.Verdict.MemoryLimitExceeded: return "Memory Limit Exceeded";
                case Domain.Enums.Verdict.RuntimeError: return "Runtime Error";
                default: return "Compilation Error";
            }
        }
    }
}
```

### 4.3 `Controls/CodeEditor.ascx`
```aspx
<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="CodeEditor.ascx.cs" Inherits="BRIK.Controls.CodeEditor" %>
<div class="brik-editor" data-brik-editor
     data-language="<%: Language %>" data-readonly="<%: ReadOnly ? "true" : "false" %>"
     data-target="<%: hfSource.ClientID %>">
    <label class="visually-hidden" for="<%: txtInitial.ClientID %>">Mã nguồn</label>
    <asp:TextBox ID="txtInitial" runat="server" TextMode="MultiLine" CssClass="d-none" EnableViewState="false" />
    <asp:HiddenField ID="hfSource" runat="server" ValidateRequestMode="Disabled" />
</div>
```
```csharp
public partial class CodeEditor : UserControl
{
    /// <summary>"csharp" | "python" | "cpp" — map sang mode CodeMirror trong editor.js.</summary>
    public string Language { get; set; }
    public bool ReadOnly { get; set; }

    /// <summary>Code ban đầu. TextBox tự HTML-encode khi render.</summary>
    public string InitialCode
    {
        get { return txtInitial.Text; }
        set { txtInitial.Text = value; }
    }

    /// <summary>Code người dùng gửi lên (đọc sau postback). Service vẫn kiểm tra độ dài.</summary>
    public string SubmittedCode { get { return hfSource.Value; } }
}
```
Trang dùng editor thêm vào `ScriptsContent`:
```aspx
<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link href="~/Content/lib/codemirror/codemirror.css" rel="stylesheet" runat="server" />
</asp:Content>
<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/codemirror.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/mode/clike/clike.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/mode/python/python.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/addon/edit/matchbrackets.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/editor.js") %>"></script>
</asp:Content>
```

`Scripts/editor.js`:
```js
(function () {
  'use strict';
  var MODES = { csharp: 'text/x-csharp', cpp: 'text/x-c++src', python: 'python' };

  document.querySelectorAll('[data-brik-editor]').forEach(function (host) {
    var textarea = host.querySelector('textarea');
    var hidden = document.getElementById(host.dataset.target);
    var cm = CodeMirror.fromTextArea(textarea, {
      mode: MODES[host.dataset.language] || 'text/plain',
      lineNumbers: true, matchBrackets: true, indentUnit: 4, tabSize: 4,
      indentWithTabs: false, readOnly: host.dataset.readonly === 'true',
      extraKeys: { Tab: function (c) { c.replaceSelection('    '); } }
    });
    host.brikEditor = cm;
    host.brikDirty = false;
    cm.on('change', function () { host.brikDirty = true; });

    // Chép code vào HiddenField trước mọi postback của form.
    var form = host.closest('form');
    form.addEventListener('submit', function () { hidden.value = cm.getValue(); }, true);
    var original = window.__doPostBack;
    if (original && !window.__brikPatched) {
      window.__brikPatched = true;
      window.__doPostBack = function (t, a) {
        document.querySelectorAll('[data-brik-editor]').forEach(function (h) {
          document.getElementById(h.dataset.target).value = h.brikEditor.getValue();
        });
        return original(t, a);
      };
    }
  });
})();
```

### 4.4 `Controls/FlashMessage.ascx`
Hiện thông báo một lần sau redirect (PRG). Code-behind đọc `Session["Flash"]` (DTO `{ Kind, Message }`), **xóa ngay**, rồi render:
```aspx
<asp:PlaceHolder ID="phFlash" runat="server" Visible="false">
    <div class="alert alert-<%: Kind %> alert-dismissible fade show" role="status">
        <%: Message %>
        <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Đóng"></button>
    </div>
</asp:PlaceHolder>
```
`Kind` chỉ nhận giá trị từ whitelist (`success`, `danger`, `warning`, `info`) trong code-behind.

## 5. Danh sách bài `Problems/Default.aspx`

```aspx
<%@ Page Title="Bài tập" Language="C#" MasterPageFile="~/Site.Master" Async="true"
    AutoEventWireup="true" CodeBehind="Default.aspx.cs" Inherits="BRIK.Problems.Default" %>
<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <h1 class="h3 mb-3">Bài tập</h1>

    <div class="row g-2 align-items-end mb-3" role="search">
        <div class="col-12 col-md-5">
            <asp:Label runat="server" AssociatedControlID="txtSearch" CssClass="form-label">Tìm theo tiêu đề</asp:Label>
            <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control" MaxLength="100" />
        </div>
        <div class="col-6 col-md-3">
            <asp:Label runat="server" AssociatedControlID="ddlDifficulty" CssClass="form-label">Độ khó</asp:Label>
            <asp:DropDownList ID="ddlDifficulty" runat="server" CssClass="form-select">
                <asp:ListItem Value="">Tất cả</asp:ListItem>
                <asp:ListItem Value="Easy">Dễ</asp:ListItem>
                <asp:ListItem Value="Medium">Trung bình</asp:ListItem>
                <asp:ListItem Value="Hard">Khó</asp:ListItem>
            </asp:DropDownList>
        </div>
        <div class="col-6 col-md-2">
            <asp:Button ID="btnFilter" runat="server" Text="Lọc" CssClass="btn btn-primary w-100" OnClick="Filter_Click" CausesValidation="false" />
        </div>
    </div>

    <asp:ListView ID="lvProblems" runat="server" ItemType="BRIK.Application.Problems.Dtos.ProblemListItemDto"
        SelectMethod="GetProblems" DataKeyNames="Id">
        <LayoutTemplate>
            <div class="table-responsive">
                <table class="table table-hover align-middle">
                    <thead><tr>
                        <th scope="col" class="text-center" style="width:3rem"><span class="visually-hidden">Trạng thái</span></th>
                        <th scope="col">Tiêu đề</th>
                        <th scope="col">Độ khó</th>
                        <th scope="col" class="text-end d-none d-md-table-cell">Tỉ lệ AC</th>
                    </tr></thead>
                    <tbody><asp:PlaceHolder ID="itemPlaceholder" runat="server" /></tbody>
                </table>
            </div>
        </LayoutTemplate>
        <ItemTemplate>
            <tr>
                <td class="text-center"><%#: Item.IsSolved ? "✓" : (Item.IsAttempted ? "•" : "") %></td>
                <td><a href="<%#: GetRouteUrl("ProblemDetail", new { slug = Item.Slug }) %>"><%#: Item.Title %></a></td>
                <td><uc:DifficultyBadge runat="server" Difficulty="<%# Item.Difficulty %>" /></td>
                <td class="text-end d-none d-md-table-cell"><%#: Item.AcceptanceRate.ToString("0.0") %>%</td>
            </tr>
        </ItemTemplate>
        <EmptyDataTemplate>
            <div class="text-center text-body-secondary py-5">Không có bài nào khớp bộ lọc.</div>
        </EmptyDataTemplate>
    </asp:ListView>

    <asp:DataPager ID="pager" runat="server" PagedControlID="lvProblems" PageSize="20" QueryStringField="page">
        <Fields>
            <asp:NumericPagerField ButtonCount="5" PreviousPageText="‹" NextPageText="›" />
        </Fields>
    </asp:DataPager>
</asp:Content>
```
Bọc `DataPager` trong `<nav aria-label="Phân trang" class="brik-pager mt-3">…</nav>` (DataPager render `<a>`/`<span>` trần, CSS §2 tạo hình nút). Trạng thái ✓/• phải có `title` hoặc chữ `visually-hidden` ("Đã giải"/"Đã thử") để không chỉ dựa vào ký hiệu. `style="width:3rem"` nên chuyển thành class trong `site.css`.

## 6. Trang làm bài `Problems/Detail.aspx`

```aspx
<asp:Content ContentPlaceHolderID="FullWidthContent" runat="server">
  <div class="container-fluid">
    <div class="row g-3 brik-workspace">
        <section class="col-12 col-lg-5" aria-labelledby="problemTitle">
            <h1 id="problemTitle" class="h4"><asp:Literal ID="litTitle" runat="server" Mode="Encode" /></h1>
            <div class="mb-2 d-flex flex-wrap gap-2 align-items-center">
                <uc:DifficultyBadge ID="badge" runat="server" />
                <uc:TagList ID="tags" runat="server" />
                <span class="text-body-secondary small">
                    Thời gian: <asp:Literal ID="litTime" runat="server" Mode="Encode" /> ·
                    Bộ nhớ: <asp:Literal ID="litMemory" runat="server" Mode="Encode" />
                </span>
            </div>
            <ul class="nav nav-tabs" role="tablist">
                <li class="nav-item" role="presentation"><button class="nav-link active" data-bs-toggle="tab" data-bs-target="#tab-desc" type="button" role="tab">Đề bài</button></li>
                <li class="nav-item" role="presentation"><button class="nav-link" data-bs-toggle="tab" data-bs-target="#tab-comments" type="button" role="tab">Bình luận</button></li>
            </ul>
            <div class="tab-content pt-3">
                <div class="tab-pane fade show active brik-statement" id="tab-desc" role="tabpanel">
                    <%-- HTML đã sanitize từ Markdown: chỗ DUY NHẤT dùng PassThrough (xem webforms-security §6) --%>
                    <asp:Literal ID="litDescription" runat="server" Mode="PassThrough" />
                </div>
                <div class="tab-pane fade" id="tab-comments" role="tabpanel">
                    <uc:CommentList ID="comments" runat="server" />
                </div>
            </div>
        </section>

        <section class="col-12 col-lg-7 d-flex flex-column" aria-label="Soạn code">
            <div class="d-flex gap-2 mb-2 align-items-end">
                <div>
                    <asp:Label runat="server" AssociatedControlID="ddlLanguage" CssClass="form-label small mb-0">Ngôn ngữ</asp:Label>
                    <asp:DropDownList ID="ddlLanguage" runat="server" CssClass="form-select form-select-sm" AutoPostBack="true"
                        OnSelectedIndexChanged="Language_Changed" />
                </div>
            </div>
            <uc:CodeEditor ID="editor" runat="server" />
            <div class="d-flex justify-content-end gap-2 mt-2">
                <asp:Button ID="btnRun" runat="server" Text="Chạy thử" CssClass="btn btn-outline-secondary" OnClick="Run_Click" data-brik-once="true" />
                <asp:Button ID="btnSubmit" runat="server" Text="Nộp bài" CssClass="btn btn-primary" OnClick="Submit_Click" data-brik-once="true" />
            </div>
            <asp:PlaceHolder ID="phLoginHint" runat="server" Visible="false">
                <p class="text-body-secondary small mt-2">Đăng nhập để chạy thử và nộp bài.</p>
            </asp:PlaceHolder>
        </section>
    </div>
  </div>
</asp:Content>
```
Đổi ngôn ngữ khi code đã sửa (GĐ-30): `editor.js` gắn `change` lên dropdown, nếu `host.brikDirty` thì `confirm(...)`; hủy thì khôi phục lựa chọn cũ và `preventDefault`.

## 7. Trang kết quả `Submissions/Detail.aspx`

```aspx
<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <h1 class="h4 mb-3">Kết quả nộp bài</h1>
    <asp:UpdatePanel ID="upResult" runat="server" UpdateMode="Conditional">
        <ContentTemplate>
            <asp:Timer ID="tmrPoll" runat="server" Interval="1500" OnTick="Poll_Tick" />
            <div class="card mb-3" aria-live="polite">
                <div class="card-body d-flex flex-wrap gap-3 align-items-center">
                    <uc:VerdictBadge ID="verdict" runat="server" />
                    <span>Thời gian chạy: <strong><asp:Literal ID="litRuntime" runat="server" Mode="Encode" /></strong></span>
                    <span>Bộ nhớ: <strong><asp:Literal ID="litMemory" runat="server" Mode="Encode" /></strong></span>
                    <span class="text-body-secondary">Nhanh hơn <asp:Literal ID="litBeats" runat="server" Mode="Encode" /> bài cùng ngôn ngữ</span>
                </div>
            </div>
            <asp:PlaceHolder ID="phFailedCase" runat="server" Visible="false">
                <%-- Chỉ hiện khi test sai là test MẪU; test ẩn không bao giờ hiện input/output --%>
                <div class="card border-danger mb-3"> … Input / Expected / Output trong <pre class="brik-code"> … </div>
            </asp:PlaceHolder>
        </ContentTemplate>
    </asp:UpdatePanel>
    <%-- Editor chỉ đọc ĐẶT NGOÀI UpdatePanel --%>
    <uc:CodeEditor ID="code" runat="server" ReadOnly="true" />
</asp:Content>
```
`Poll_Tick` gọi query service; khi có verdict cuối: `tmrPoll.Enabled = false;`.

## 8. Form tài khoản `Account/Login.aspx`

```aspx
<asp:Content ContentPlaceHolderID="MainContent" runat="server">
  <div class="row justify-content-center">
    <div class="col-12 col-md-6 col-lg-4">
      <div class="card shadow-sm"><div class="card-body p-4">
        <h1 class="h4 mb-3 text-center">Đăng nhập</h1>
        <asp:ValidationSummary runat="server" ValidationGroup="login" CssClass="alert alert-danger" ShowModelStateErrors="true" />

        <div class="mb-3">
            <asp:Label runat="server" AssociatedControlID="txtUserName" CssClass="form-label">Tên đăng nhập</asp:Label>
            <asp:TextBox ID="txtUserName" runat="server" CssClass="form-control" autocomplete="username" MaxLength="32" />
            <asp:RequiredFieldValidator runat="server" ControlToValidate="txtUserName" ValidationGroup="login"
                ErrorMessage="Nhập tên đăng nhập." Display="Dynamic" CssClass="invalid-feedback d-block" SetFocusOnError="true" />
        </div>
        <div class="mb-3">
            <asp:Label runat="server" AssociatedControlID="txtPassword" CssClass="form-label">Mật khẩu</asp:Label>
            <asp:TextBox ID="txtPassword" runat="server" TextMode="Password" CssClass="form-control" autocomplete="current-password" />
            <asp:RequiredFieldValidator runat="server" ControlToValidate="txtPassword" ValidationGroup="login"
                ErrorMessage="Nhập mật khẩu." Display="Dynamic" CssClass="invalid-feedback d-block" SetFocusOnError="true" />
        </div>
        <div class="form-check mb-3">
            <input type="checkbox" id="chkRemember" runat="server" class="form-check-input" />
            <label class="form-check-label" for="<%: chkRemember.ClientID %>">Ghi nhớ đăng nhập</label>
        </div>
        <asp:Button ID="btnLogin" runat="server" Text="Đăng nhập" ValidationGroup="login" CssClass="btn btn-primary w-100" OnClick="Login_Click" />
      </div></div>
    </div>
  </div>
</asp:Content>
```
Kể cả giá trị do server sinh như `ClientID` cũng viết bằng `<%: %>`, không dùng `<%= %>` (giữ quy tắc tuyệt đối, script kiến trúc không phải phân biệt). Lỗi đăng nhập hiện chung một câu ("Tên đăng nhập hoặc mật khẩu không đúng"), không nói field nào sai.

## 9. Admin

- Danh sách: giống §5, thêm cột hành động `text-end` với `btn btn-sm btn-outline-primary` (Sửa) và `btn btn-sm btn-outline-danger` (Xóa/Khóa, có `OnClientClick` confirm hằng).
- Form soạn bài: `row g-3`, field ngắn `col-md-6`, textarea Markdown `col-12` `rows="12"` font code; ô xem trước Markdown là tab thứ hai, render qua server (sanitize), không render bằng JS.
- Badge trạng thái bài: Draft `text-bg-secondary`, Published `text-bg-success`, Archived `text-bg-dark`.

## 10. Khai báo `BRIK.csproj`

```xml
<ItemGroup>
  <Content Include="Site.Master" />
  <Content Include="Content\site.css" />
  <Content Include="Scripts\site.js" />
  <Content Include="Scripts\editor.js" />
  <Content Include="Controls\DifficultyBadge.ascx" />
  <Content Include="Controls\VerdictBadge.ascx" />
  <Content Include="Controls\CodeEditor.ascx" />
  <Content Include="Controls\FlashMessage.ascx" />
  <!-- Thư viện: wildcard được, vì là file tĩnh cần publish -->
  <Content Include="Content\lib\**\*.*" />
  <Content Include="Scripts\lib\**\*.*" />
</ItemGroup>
<ItemGroup>
  <Compile Include="Site.Master.cs"><DependentUpon>Site.Master</DependentUpon><SubType>ASPXCodeBehind</SubType></Compile>
  <Compile Include="Site.Master.designer.cs"><DependentUpon>Site.Master</DependentUpon></Compile>
  <Compile Include="Controls\DifficultyBadge.ascx.cs"><DependentUpon>DifficultyBadge.ascx</DependentUpon><SubType>ASPXCodeBehind</SubType></Compile>
  <Compile Include="Controls\DifficultyBadge.ascx.designer.cs"><DependentUpon>DifficultyBadge.ascx</DependentUpon></Compile>
  <!-- … tương tự cho từng control/trang -->
</ItemGroup>
```
Bootstrap đến từ NuGet nên NuGet tự khai báo `Content\bootstrap*.css`, `Scripts\bootstrap*.js` — không thêm tay. Nguồn CodeMirror 5.65.x (`lib/codemirror.js`, `lib/codemirror.css`, `mode/clike`, `mode/python`, `addon/edit/matchbrackets.js`). Giữ nguyên file `LICENSE` của từng thư viện trong `lib/`.
