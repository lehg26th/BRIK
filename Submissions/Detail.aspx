<%@ Page Title="Chi tiết bài nộp" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Detail.aspx.cs" Inherits="BRIK.Submissions.Detail" %>
<%@ Import Namespace="BRIK.Common" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: ResolveUrl("~/Content/lib/codemirror/codemirror.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/breadcrumb.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/submission-detail.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="sub-detail-page">
        <nav class="brik-breadcrumb" aria-label="Đường dẫn">
            <ol class="brik-breadcrumb__list">
                <li><a href="~/" runat="server">Trang chủ</a></li>
                <asp:PlaceHolder ID="phBreadcrumbAdmin" runat="server" Visible="false">
                    <li><a href="~/Admin/" runat="server">Admin</a></li>
                </asp:PlaceHolder>
                <asp:PlaceHolder ID="phBreadcrumbProfile" runat="server" Visible="false">
                    <li><a href="~/Account/Profile.aspx" runat="server">Hồ sơ cá nhân</a></li>
                </asp:PlaceHolder>
                <li><a id="lnkBreadcrumbHistory" runat="server" href="~/Submissions/"><asp:Literal ID="litBreadcrumbHistory" runat="server" Mode="Encode" Text="Lịch sử nộp bài" /></a></li>
                <li aria-current="page">Chi tiết bài nộp</li>
            </ol>
        </nav>

        <asp:UpdatePanel ID="upSubmission" runat="server" UpdateMode="Conditional">
            <ContentTemplate>
                <div id="divBanner" runat="server" class="verdict-banner verdict-banner--pending">
                    <div class="verdict-banner-main">
                        <div class="verdict-icon-box" aria-hidden="true">
                            <i data-lucide="check-circle-2" class="v-ic v-ic--ac"></i>
                            <i data-lucide="clock" class="v-ic v-ic--pending"></i>
                            <i data-lucide="x-circle" class="v-ic v-ic--wa"></i>
                        </div>
                        <div class="verdict-banner-text">
                            <h1 class="verdict-title">
                                <asp:Literal ID="litVerdictTitle" runat="server" Mode="Encode" />
                            </h1>
                            <p class="verdict-sub">
                                <asp:Literal ID="litVerdictSub" runat="server" Mode="Encode" />
                            </p>
                        </div>
                    </div>
                    <div class="verdict-banner-actions">
                        <a id="lnkProblem" runat="server" class="btn-retry-problem">
                            <i data-lucide="rotate-ccw" aria-hidden="true"></i>
                            <span>Làm lại bài này</span>
                        </a>
                    </div>
                </div>

                <div class="detail-meta-grid">
                    <div class="detail-meta-card">
                        <div class="detail-meta-icon" aria-hidden="true">
                            <i data-lucide="file-code"></i>
                        </div>
                        <div class="detail-meta-body">
                            <span class="detail-meta-label">Bài tập</span>
                            <span class="detail-meta-val">
                                <a id="lnkProblemMeta" runat="server" class="detail-meta-link">
                                    <asp:Literal ID="litProblemTitle" runat="server" Mode="Encode" />
                                </a>
                            </span>
                        </div>
                    </div>

                    <div class="detail-meta-card">
                        <div class="detail-meta-icon" aria-hidden="true">
                            <i data-lucide="user"></i>
                        </div>
                        <div class="detail-meta-body">
                            <span class="detail-meta-label">Người nộp</span>
                            <span class="detail-meta-val"><asp:Literal ID="litUserName" runat="server" Mode="Encode" /></span>
                        </div>
                    </div>

                    <div class="detail-meta-card">
                        <div class="detail-meta-icon" aria-hidden="true">
                            <i data-lucide="terminal"></i>
                        </div>
                        <div class="detail-meta-body">
                            <span class="detail-meta-label">Ngôn ngữ</span>
                            <span class="detail-meta-val detail-meta-val--icon" id="metaLanguage" runat="server" ClientIDMode="Static">
                                <span id="langIconBadge" runat="server" class="detail-lang-icon" aria-hidden="true"></span>
                                <asp:Image ID="imgLangPython" runat="server" ImageUrl="~/Content/images/lang/python.svg" AlternateText="" CssClass="detail-lang-img" Visible="false" />
                            </span>
                        </div>
                    </div>

                    <div class="detail-meta-card">
                        <div class="detail-meta-icon" aria-hidden="true">
                            <i data-lucide="zap"></i>
                        </div>
                        <div class="detail-meta-body">
                            <span class="detail-meta-label">Thời gian chạy</span>
                            <span class="detail-meta-val detail-meta-val--code<%: RuntimeEmpty ? " is-empty" : string.Empty %>"><asp:Literal ID="litRuntime" runat="server" Mode="Encode" /></span>
                            <asp:PlaceHolder ID="phRuntimeComparison" runat="server" Visible="false">
                                <span class="detail-meta-sub"><asp:Literal ID="litRuntimeComparison" runat="server" Mode="Encode" /></span>
                            </asp:PlaceHolder>
                        </div>
                    </div>

                    <div class="detail-meta-card">
                        <div class="detail-meta-icon" aria-hidden="true">
                            <i data-lucide="check-check"></i>
                        </div>
                        <div class="detail-meta-body">
                            <span class="detail-meta-label">Kiểm thử đạt</span>
                            <span class="detail-meta-val detail-meta-val--code<%: TestsEmpty ? " is-empty" : string.Empty %>"><asp:Literal ID="litPassedTests" runat="server" Mode="Encode" /></span>
                        </div>
                    </div>

                    <div class="detail-meta-card">
                        <div class="detail-meta-icon" aria-hidden="true">
                            <i data-lucide="calendar"></i>
                        </div>
                        <div class="detail-meta-body">
                            <span class="detail-meta-label">Thời điểm nộp</span>
                            <span class="detail-meta-val"><asp:Literal ID="litSubmittedAt" runat="server" Mode="Encode" /></span>
                        </div>
                    </div>
                </div>

                <asp:Panel ID="pnlErrorOutput" runat="server" Visible="false">
                    <div class="err-console-box">
                        <div class="err-console-header">
                            <i data-lucide="alert-triangle" aria-hidden="true"></i>
                            <span>Thông báo lỗi hệ thống (Compiler / Runtime Diagnostic)</span>
                        </div>
                        <pre class="err-pre"><asp:Literal ID="litErrorOutput" runat="server" Mode="Encode" /></pre>
                    </div>
                </asp:Panel>

                <asp:Timer ID="tmrRefresh" runat="server" Interval="2000" Enabled="true" OnTick="RefreshTimer_Tick" />
            </ContentTemplate>
            <Triggers>
                <asp:AsyncPostBackTrigger ControlID="tmrRefresh" EventName="Tick" />
            </Triggers>
        </asp:UpdatePanel>

        <section class="code-studio-card" aria-labelledby="sourceTitle">
            <div class="code-studio-header">
                <div class="code-studio-title">
                    <i data-lucide="code-2" aria-hidden="true"></i>
                    <span id="sourceTitle">Mã nguồn đã nộp</span>
                    <span id="lineCountBadge" class="code-badge-lines">-- dòng</span>
                </div>
                <button type="button" id="btnCopyCode" class="btn-copy-code" title="Sao chép mã nguồn" aria-label="Sao chép mã nguồn">
                    <i data-lucide="copy" class="btn-copy-code__ico--copy" aria-hidden="true"></i>
                    <i data-lucide="check" class="btn-copy-code__ico--copied" aria-hidden="true"></i>
                </button>
            </div>
            <div class="code-editor-layout cm-s-default">
                <div class="code-gutter" id="codeGutter" aria-hidden="true"></div>
                <pre class="code-pre" id="codeSnippet"><asp:Literal ID="litSourceCode" runat="server" Mode="Encode" EnableViewState="false" /></pre>
            </div>
        </section>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/codemirror.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/mode/clike/clike.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/mode/python/python.js") %>"></script>
    <script src="<%: Asset.Url("~/Scripts/submission-detail.js") %>"></script>
</asp:Content>
