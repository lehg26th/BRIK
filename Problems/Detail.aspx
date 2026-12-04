<%@ Page Title="Chi tiết bài tập" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Detail.aspx.cs" Inherits="BRIK.Problems.Detail" %>
<%@ Import Namespace="BRIK.Common" %>
<%@ Register Src="~/Controls/DifficultyBadge.ascx" TagPrefix="uc" TagName="DifficultyBadge" %>
<%@ Register Src="~/Controls/CodeEditor.ascx" TagPrefix="uc" TagName="CodeEditor" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: ResolveUrl("~/Content/lib/codemirror/codemirror.css") %>" />
    <link rel="stylesheet" href="<%: ResolveUrl("~/Content/lib/codemirror/theme/dracula.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/problem-detail.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="container-fluid px-lg-4">
        <nav class="brik-breadcrumb" aria-label="Đường dẫn">
            <ol class="brik-breadcrumb__list">
                <li><a href="~/" runat="server">Trang chủ</a></li>
                <li><a href="~/Problems/Default.aspx" runat="server">Bài tập</a></li>
                <li aria-current="page"><asp:Literal ID="litBreadcrumbTitle" runat="server" Mode="Encode" /></li>
            </ol>
        </nav>

        <div class="brik-split-layout">

            <%-- Left pane: statement, sample tests, limits (F-13, F-20). Only sample tests reach this page. --%>
            <section class="brik-pane-left" aria-labelledby="problemTitle">
                <div class="brik-pane-card">
                    <h1 id="problemTitle" class="h4 fw-bold mb-2"><asp:Literal ID="litTitle" runat="server" Mode="Encode" /></h1>

                    <div class="brik-meta-bar">
                        <uc:DifficultyBadge ID="ucDifficulty" runat="server" />
                        <asp:Repeater ID="rptTags" runat="server" EnableViewState="false" ItemType="System.String">
                            <ItemTemplate>
                                <span class="brik-tag"><%#: Item %></span>
                            </ItemTemplate>
                        </asp:Repeater>
                        <span class="brik-limits ms-auto" title="Giới hạn thời gian / bộ nhớ">
                            <i data-lucide="clock" class="brik-limits__icon" aria-hidden="true"></i>
                            <asp:Literal ID="litLimits" runat="server" Mode="Encode" />
                        </span>
                    </div>

                    <h2 class="h6 fw-bold mt-3 mb-2">Đề bài</h2>
                    <%-- Markdown is not rendered yet (no Markdig/HtmlSanitizer): plain text, HTML-encoded, pre-wrap. --%>
                    <div class="problem-statement mb-3"><asp:Literal ID="litDescription" runat="server" Mode="Encode" /></div>

                    <h2 class="h6 fw-bold mt-4 mb-2">Ví dụ</h2>
                    <asp:Repeater ID="rptSamples" runat="server" EnableViewState="false" ItemType="BRIK.Application.Problems.SampleTestDto">
                        <ItemTemplate>
                            <div class="brik-sample-box">
                                <div class="fw-semibold text-primary mb-1">Ví dụ <%#: Container.ItemIndex + 1 %>:</div>
                                <div class="brik-sample-box__label">Input</div>
                                <pre><%#: Item.Input %></pre>
                                <div class="brik-sample-box__label">Expected output</div>
                                <pre><%#: Item.ExpectedOutput %></pre>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:PlaceHolder ID="phNoSamples" runat="server" Visible="false">
                        <p class="small text-muted">Bài chưa có ví dụ.</p>
                    </asp:PlaceHolder>
                </div>
            </section>

            <%-- Right pane: CodeMirror editor (F-14). Language switching is client-side (Scripts/editor.js). --%>
            <section class="brik-pane-right" aria-label="Khu vực lập trình">
                <div class="brik-editor-panel">
                    <uc:CodeEditor ID="ucEditor" runat="server" />
                    <%-- Run result console (T25) goes here; the cursor status lives inside the editor control. --%>

                    <div class="brik-editor-footer justify-content-end">
                        <div class="d-flex align-items-center gap-2">
                            <%-- Run/Submit arrive with SubmissionService (T25): rendered disabled, no handler. --%>
                            <span class="d-inline-block" tabindex="0" title="Sẽ có ở bản sau">
                                <button type="button" class="btn btn-sm btn-outline-secondary px-3" disabled="disabled">Chạy thử</button>
                            </span>
                            <asp:PlaceHolder ID="phSubmit" runat="server">
                                <span class="d-inline-block" tabindex="0" title="Sẽ có ở bản sau">
                                    <button type="button" class="btn btn-sm btn-primary px-3 fw-semibold" disabled="disabled">Nộp bài</button>
                                </span>
                            </asp:PlaceHolder>
                            <asp:PlaceHolder ID="phSignIn" runat="server" Visible="false">
                                <%-- Guests (GĐ-19): opens the sign-in modal of Site.Master; without JS it navigates to the login page. --%>
                                <a id="lnkSignIn" runat="server" class="btn btn-sm btn-primary px-3 fw-semibold" data-auth-modal="login">Đăng nhập để nộp bài</a>
                            </asp:PlaceHolder>
                        </div>
                    </div>
                </div>
            </section>

        </div>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/codemirror.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/mode/clike/clike.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/mode/python/python.js") %>"></script>
    <script src="<%: Asset.Url("~/Scripts/editor.js") %>"></script>
</asp:Content>
