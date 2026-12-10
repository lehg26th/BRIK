<%@ Page Title="Chi tiết bài tập" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Detail.aspx.cs" Inherits="BRIK.Problems.Detail" %>
<%@ MasterType VirtualPath="~/Site.Master" %>
<%@ Import Namespace="BRIK.Common" %>
<%@ Register Src="~/Controls/DifficultyBadge.ascx" TagPrefix="uc" TagName="DifficultyBadge" %>
<%@ Register Src="~/Controls/CodeEditor.ascx" TagPrefix="uc" TagName="CodeEditor" %>
<%@ Register Src="~/Controls/ProblemDiscussion.ascx" TagPrefix="uc" TagName="ProblemDiscussion" %>
<%@ Register Src="~/Controls/StreakBadge.ascx" TagPrefix="uc" TagName="StreakBadge" %>
<%@ Register Src="~/Controls/UserMenu.ascx" TagPrefix="uc" TagName="UserMenu" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: ResolveUrl("~/Content/lib/codemirror/codemirror.css") %>" />
    <link rel="stylesheet" href="<%: ResolveUrl("~/Content/lib/codemirror/theme/dracula.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/problem-detail.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/problem-discussion.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="ws" data-ws-slug="<%: Request.QueryString["slug"] ?? string.Empty %>">
        <header class="ws-header">
            <a class="ws-logo" href="~/" runat="server" aria-label="BRIK - Trang chủ">
                <img
                    class="app-logo__img app-logo__img--light ws-logo__img"
                    src="<%: Asset.Url("~/Content/images/brik-logo.png") %>"
                    width="83"
                    height="28"
                    alt="BRIK" />
                <img
                    class="app-logo__img app-logo__img--dark ws-logo__img"
                    src="<%: Asset.Url("~/Content/images/brik-logo-white.png") %>"
                    width="82"
                    height="28"
                    alt="BRIK" />
            </a>

            <span class="ws-header__divider" aria-hidden="true"></span>

            <nav class="ws-nav" aria-label="Điều hướng bài tập">
                <a
                    id="btnOpenProblemDrawer"
                    class="ws-nav__list"
                    href="<%: ResolveUrl("~/Problems/") %>"
                    role="button"
                    title="Danh sách bài tập"
                    aria-expanded="false"
                    aria-controls="wsProblemDrawer">
                    <i data-lucide="list" aria-hidden="true"></i>
                    <span class="ws-nav__text">Danh sách bài</span>
                </a>
                <span class="ws-nav__divider" aria-hidden="true"></span>
                <a id="btnPrevProblem" class="ws-nav__step is-disabled" role="link" aria-disabled="true" runat="server">
                    <i data-lucide="chevron-left" aria-hidden="true"></i>
                </a>
                <a id="btnNextProblem" class="ws-nav__step is-disabled" role="link" aria-disabled="true" runat="server">
                    <i data-lucide="chevron-right" aria-hidden="true"></i>
                </a>
                <a id="btnPickOneProblem" class="ws-nav__step ws-nav__pick" runat="server" ClientIDMode="Static" data-ws-pick-one="true" title="Chọn ngẫu nhiên 1 bài" aria-label="Chọn ngẫu nhiên 1 bài">
                    <i data-lucide="shuffle" class="ws-nav__pick-ico" aria-hidden="true"></i>
                    <i data-lucide="loader-circle" class="ws-nav__pick-spin pd-spin" aria-hidden="true"></i>
                </a>
            </nav>

            <span class="ws-spacer" aria-hidden="true"></span>

            <div class="ws-run">
                <asp:PlaceHolder ID="phSubmit" runat="server">
                    <asp:LinkButton
                        ID="btnRunSubmission"
                        runat="server"
                        CssClass="btn btn-sm ws-btn-run"
                        CausesValidation="false"
                        OnClick="RunSubmission_Click"
                        ToolTip="Chạy thử (Ctrl + Enter)">
                        <i data-lucide="play" aria-hidden="true"></i>
                        <span>Chạy thử</span>
                        <kbd class="pd-kbd">Ctrl ↵</kbd>
                    </asp:LinkButton>
                    <asp:LinkButton
                        ID="btnSubmitSubmission"
                        runat="server"
                        CssClass="btn btn-sm ws-btn-submit"
                        CausesValidation="false"
                        OnClick="SubmitSubmission_Click"
                        ToolTip="Nộp bài (Ctrl + Shift + Enter)">
                        <i data-lucide="cloud-upload" class="ws-submit__icon" aria-hidden="true"></i>
                        <span>Nộp bài</span>
                    </asp:LinkButton>
                </asp:PlaceHolder>
            </div>

            <span class="ws-spacer" aria-hidden="true"></span>

            <div class="hdr-actions">
                <button
                    type="button"
                    id="wsTimerOpen"
                    class="hdr-btn hdr-btn--icon ws-icon-btn"
                    title="Bấm giờ"
                    aria-label="Bấm giờ"
                    aria-controls="wsTimer"
                    aria-expanded="false">
                    <i data-lucide="alarm-clock" aria-hidden="true"></i>
                </button>
                <div id="wsTimer" class="ws-timer" role="group" aria-label="Đồng hồ bấm giờ" hidden="hidden">
                    <button type="button" id="wsTimerClose" class="ws-timer__btn" title="Ẩn đồng hồ" aria-label="Ẩn đồng hồ">
                        <i data-lucide="chevron-left" aria-hidden="true"></i>
                    </button>
                    <button
                        type="button"
                        id="wsTimerToggle"
                        class="ws-timer__btn"
                        aria-pressed="false"
                        data-label-start="Bắt đầu"
                        data-label-pause="Tạm dừng"
                        title="Bắt đầu"
                        aria-label="Bắt đầu">
                        <i data-lucide="play" id="wsTimerIcoPlay" aria-hidden="true"></i>
                        <i data-lucide="pause" id="wsTimerIcoPause" aria-hidden="true" hidden="hidden"></i>
                    </button>
                    <span id="wsTimerTime" class="ws-timer__time" role="timer">00:00:00</span>
                    <button type="button" id="wsTimerReset" class="ws-timer__btn" title="Đặt lại" aria-label="Đặt lại">
                        <i data-lucide="rotate-ccw" aria-hidden="true"></i>
                    </button>
                </div>

                <button
                    type="button"
                    class="theme-toggle js-theme-toggle"
                    aria-pressed="false"
                    aria-label="Chuyển sang giao diện tối"
                    title="Chuyển sang giao diện tối"
                    data-label-to-dark="Chuyển sang giao diện tối"
                    data-label-to-light="Chuyển sang giao diện sáng">
                    <i data-lucide="moon" class="brik-theme-icon-moon" aria-hidden="true"></i>
                    <i data-lucide="sun" class="brik-theme-icon-sun" aria-hidden="true"></i>
                </button>

                <asp:PlaceHolder ID="phWsGuest" runat="server">
                    <a id="lnkWsHeaderLogin" runat="server" class="ws-btn-login" data-auth-modal="login">Đăng nhập</a>
                </asp:PlaceHolder>
                <asp:PlaceHolder ID="phWsUser" runat="server" Visible="false">
                    <uc:StreakBadge ID="ucWsStreakBadge" runat="server" />
                    <uc:UserMenu ID="ucWsUserMenu" runat="server" />
                </asp:PlaceHolder>
            </div>
        </header>

        <asp:HiddenField ID="hfActiveLeftTab" runat="server" Value="desc" />
        <asp:HiddenField ID="hfActiveRightTab" runat="server" Value="case" />

        <div class="pd">
            <section class="pd-problem card" aria-labelledby="problemTitle">
                <div class="pd-tabs" role="tablist" aria-label="Thông tin bài toán">
                    <button
                        type="button"
                        class="tab-link is-active"
                        role="tab"
                        id="tabProblemDesc"
                        data-pd-left-tab="desc"
                        aria-selected="true"
                        aria-controls="paneProblemDesc">
                        <i data-lucide="file-text" class="pd-tab-icon--primary" aria-hidden="true"></i>
                        <span>Đề bài</span>
                    </button>
                    <button
                        type="button"
                        class="tab-link"
                        role="tab"
                        id="tabProblemDiscussions"
                        data-pd-left-tab="discussion"
                        aria-selected="false"
                        aria-controls="paneProblemDiscussions">
                        <i data-lucide="message-square" class="pd-tab-icon--warn" aria-hidden="true"></i>
                        <span>Thảo luận</span>
                    </button>
                </div>

                <div class="pd-problem__body" id="paneProblemDesc" role="tabpanel" aria-labelledby="tabProblemDesc">
                    <nav class="brik-breadcrumb" aria-label="Đường dẫn">
                        <ol class="brik-breadcrumb__list">
                            <li><a href="~/" runat="server">Trang chủ</a></li>
                            <li><a href="~/Problems/Default.aspx" runat="server">Bài tập</a></li>
                            <li aria-current="page"><asp:Literal ID="litBreadcrumbTitle" runat="server" Mode="Encode" /></li>
                        </ol>
                    </nav>

                    <h1 id="problemTitle" class="pd-title"><asp:Literal ID="litTitle" runat="server" Mode="Encode" /></h1>

                    <div class="pd-meta">
                        <uc:DifficultyBadge ID="ucDifficulty" runat="server" />
                        <asp:PlaceHolder ID="phStatusSolved" runat="server" Visible="false">
                            <span class="pd-status pd-status--solved">
                                <i data-lucide="check-circle-2" aria-hidden="true"></i>
                                <span>Đã giải</span>
                            </span>
                        </asp:PlaceHolder>
                        <asp:PlaceHolder ID="phStatusAttempted" runat="server" Visible="false">
                            <span class="pd-status pd-status--attempted" data-pd-header-attempted="true">
                                <i data-lucide="clock" aria-hidden="true"></i>
                                <span>Đã thử</span>
                            </span>
                        </asp:PlaceHolder>
                        <span id="pdLiveSolvedBadge" class="pd-status pd-status--solved" hidden="hidden">
                            <i data-lucide="check-circle-2" aria-hidden="true"></i>
                            <span>Đã giải</span>
                        </span>
                        <asp:Repeater ID="rptTags" runat="server" EnableViewState="false" ItemType="System.String">
                            <ItemTemplate>
                                <a class="pd-tag" href="<%#: ResolveUrl("~/Problems/?tag=" + Uri.EscapeDataString(Item ?? string.Empty)) %>"><%#: Item %></a>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:PlaceHolder ID="phAcceptanceRate" runat="server" Visible="false">
                            <span class="pd-meta__ac"><asp:Literal ID="litAcceptanceRate" runat="server" Mode="Encode" /></span>
                        </asp:PlaceHolder>
                        <span class="pd-meta__limits" title="Giới hạn thời gian / bộ nhớ">
                            <i data-lucide="clock" aria-hidden="true"></i>
                            <asp:Literal ID="litLimits" runat="server" Mode="Encode" />
                        </span>
                    </div>

                    <%-- Mode="PassThrough" is safe here ONLY because code-behind assigns nothing but
                         IMarkdownRenderer.RenderToSafeHtml(...): Markdig escapes raw HTML (DisableHtml) and
                         HtmlSanitizer then keeps a strict tag allowlist (no script/img/style/on*, http/https links only).
                         Never assign raw user/admin text to this control. --%>
                    <div class="problem-statement"><asp:Literal ID="litDescription" runat="server" Mode="PassThrough" /></div>

                    <h2 class="pd-h2">Test case mẫu</h2>
                    <asp:Repeater ID="rptSamples" runat="server" EnableViewState="false" ItemType="BRIK.Application.Problems.SampleTestDto">
                        <ItemTemplate>
                            <div class="pd-sample">
                                <div class="pd-sample__title">Ví dụ <%#: Container.ItemIndex + 1 %>:</div>
                                <pre class="pd-pre"><strong>Đầu vào:</strong> <%#: Item.Input %>
<strong>Đầu ra:</strong> <%#: Item.ExpectedOutput %></pre>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>
                    <asp:PlaceHolder ID="phNoSamples" runat="server" Visible="false">
                        <p class="pd-empty-note">Bài chưa có test case mẫu.</p>
                    </asp:PlaceHolder>

                    <h2 class="pd-h2">Giới hạn thực thi</h2>
                    <dl class="pd-limits">
                        <div class="pd-limits__item">
                            <dt>Thời gian chạy tối đa</dt>
                            <dd class="pd-mono"><asp:Literal ID="litTimeLimit" runat="server" Mode="Encode" /></dd>
                        </div>
                        <div class="pd-limits__item">
                            <dt>Bộ nhớ tối đa</dt>
                            <dd class="pd-mono"><asp:Literal ID="litMemoryLimit" runat="server" Mode="Encode" /></dd>
                        </div>
                    </dl>
                </div>

                <div class="pd-problem__body pd-problem__body--discussion" id="paneProblemDiscussions" role="tabpanel" aria-labelledby="tabProblemDiscussions" hidden="hidden">
                    <uc:ProblemDiscussion ID="ucDiscussion" runat="server" />
                </div>
            </section>

            <div
                id="pdResizerH"
                class="pd-resizer pd-resizer--h"
                role="separator"
                aria-orientation="vertical"
                aria-label="Kéo để thay đổi chiều rộng đề bài và trình soạn code"
                tabindex="0"
                title="Kéo để thay đổi kích thước (Nhấn đúp để đặt lại)"></div>

            <section class="pd-work" id="pdWorkPane" aria-label="Khu vực lập trình">
                <div class="pd-editor card" id="pdEditorPane">
                    <div class="pd-editor__tabs">
                        <div class="pd-editor__tab is-active">
                            <i data-lucide="code-2" class="pd-tab-icon--success" aria-hidden="true"></i>
                            <span>Code</span>
                        </div>
                        <div class="pd-editor__tab-actions">
                            <button
                                type="button"
                                id="btnEditorMaximize"
                                class="pd-editor__tab-btn"
                                title="Phóng to vùng code"
                                aria-label="Phóng to vùng code"
                                aria-pressed="false">
                                <i data-lucide="maximize" class="pd-editor__ico-max" aria-hidden="true"></i>
                                <i data-lucide="minimize-2" class="pd-editor__ico-min" aria-hidden="true"></i>
                            </button>
                            <button
                                type="button"
                                id="btnEditorCollapse"
                                class="pd-editor__tab-btn"
                                title="Thu gọn vùng code"
                                aria-label="Thu gọn vùng code"
                                aria-expanded="true">
                                <i data-lucide="chevron-up" class="pd-editor__ico-chevron" aria-hidden="true"></i>
                            </button>
                        </div>
                    </div>
                    <uc:CodeEditor ID="ucEditor" runat="server" />
                    <div class="pd-editor__foot">
                        <div class="pd-editor__shortcuts">
                            <span><kbd class="pd-kbd">Tab</kbd> Thụt lề</span>
                            <span><kbd class="pd-kbd">Ctrl ↵</kbd> Chạy thử</span>
                            <span><kbd class="pd-kbd">Ctrl ⇧ ↵</kbd> Nộp bài</span>
                        </div>
                    </div>
                </div>

                <div
                    id="pdResizerV"
                    class="pd-resizer pd-resizer--v"
                    role="separator"
                    aria-orientation="horizontal"
                    aria-label="Kéo để thay đổi chiều cao vùng code và test mẫu"
                    tabindex="0"
                    title="Kéo để thay đổi kích thước (Nhấn đúp để đặt lại)"></div>

                <div class="pd-panel card" id="pdPanelPane">
                    <div class="pd-tabs" role="tablist" aria-label="Test mẫu và kết quả">
                        <asp:Repeater ID="rptSampleCaseTabs" runat="server" EnableViewState="false" ItemType="BRIK.Application.Problems.SampleTestDto">
                            <ItemTemplate>
                                <button
                                    type="button"
                                    class="tab-link<%# Container.ItemIndex == 0 ? " is-active" : "" %>"
                                    role="tab"
                                    data-pd-case-tab="<%#: Container.ItemIndex %>"
                                    data-pd-case-order="<%#: Item.Order %>"
                                    aria-selected="<%# Container.ItemIndex == 0 ? "true" : "false" %>"
                                    aria-controls="paneSampleCases">
                                    <span>Test case <%#: Container.ItemIndex + 1 %></span>
                                </button>
                            </ItemTemplate>
                        </asp:Repeater>
                        <button
                            type="button"
                            class="tab-link"
                            role="tab"
                            id="tabPanelResult"
                            data-pd-result-tab="true"
                            aria-selected="false"
                            aria-controls="paneRunResult">
                            <i data-lucide="terminal" class="pd-tab-icon--success" aria-hidden="true"></i>
                            <span>Kết quả</span>
                            <span id="pdResultTabBadge" class="pd-tab-badge" hidden="hidden"></span>
                        </button>
                    </div>

                    <div class="pd-panel__body" id="paneSampleCases" role="tabpanel">
                        <div class="pd-panel__intro">
                            <p class="pd-panel__intro-desc">Đầu vào và kết quả mong đợi dùng khi bấm Chạy thử. Bài nộp chính thức còn được chấm thêm trên các test ẩn.</p>
                        </div>
                        <asp:Repeater ID="rptSampleCasePanels" runat="server" EnableViewState="false" ItemType="BRIK.Application.Problems.SampleTestDto">
                            <ItemTemplate>
                                <div class="pd-case-pane" data-pd-case-pane="<%#: Container.ItemIndex %>" <%# Container.ItemIndex == 0 ? "" : "hidden=\"hidden\"" %>>
                                    <div class="pd-io-grid pd-io-grid--2">
                                        <div>
                                            <div class="pd-io__label">Input</div>
                                            <pre class="pd-io"><%#: Item.Input %></pre>
                                        </div>
                                        <div>
                                            <div class="pd-io__label">Expected output</div>
                                            <pre class="pd-io"><%#: Item.ExpectedOutput %></pre>
                                        </div>
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                        <asp:PlaceHolder ID="phNoCasesPanel" runat="server" Visible="false">
                            <p class="pd-panel__idle">Bài tập này chưa có test case mẫu công khai.</p>
                        </asp:PlaceHolder>
                    </div>

                    <div class="pd-panel__body" id="paneRunResult" role="tabpanel" aria-labelledby="tabPanelResult" hidden="hidden">
                        <asp:Panel ID="pnlSubmissionResult" runat="server" Visible="false" CssClass="pd-result-card pd-result-card--pending" role="status" aria-live="polite">
                            <div class="pd-lc-head">
                                <div class="pd-lc-verdict-row">
                                    <span class="pd-result-icon-slot" aria-hidden="true">
                                        <i data-lucide="loader-circle" class="pd-ric pd-ric--pending pd-spin"></i>
                                    </span>
                                    <strong class="pd-lc-verdict" data-pd-verdict-badge="true"><asp:Literal ID="litResultBadge" runat="server" Mode="Encode" Text="Đang chờ chấm" /></strong>
                                    <span class="pd-lc-runtime" id="pdResultRuntimeChip" hidden="hidden"></span>
                                </div>
                                <div class="pd-lc-actions">
                                    <span class="pd-result-card__meta" data-pd-result-meta="true"><asp:Literal ID="litResultMeta" runat="server" Mode="Encode" /></span>
                                    <asp:HyperLink
                                        ID="lnkSubmissionDetail"
                                        runat="server"
                                        CssClass="pd-result-box__link"
                                        Visible="false">
                                        <span>Chi tiết</span>
                                        <i data-lucide="arrow-up-right" aria-hidden="true"></i>
                                    </asp:HyperLink>
                                </div>
                            </div>

                            <p class="pd-lc-subline" data-pd-result-msg="true"><asp:Literal ID="litSubmissionMessage" runat="server" Mode="Encode" /></p>

                            <div id="pdSubmitStats" class="pd-lc-metrics" hidden="hidden">
                                <div class="pd-lc-metric">
                                    <span class="pd-lc-metric__label">Test cases</span>
                                    <span class="pd-lc-metric__value pd-mono" id="pdResultTestsChip"></span>
                                </div>
                                <div class="pd-lc-metric" id="pdSubmitRuntimeMetric">
                                    <span class="pd-lc-metric__label">Runtime</span>
                                    <div class="pd-lc-metric__row">
                                        <span class="pd-lc-metric__value pd-mono" id="pdSubmitRuntimeVal"></span>
                                        <span class="pd-lc-metric__sub" id="pdResultPerfChip" hidden="hidden"></span>
                                    </div>
                                </div>
                            </div>

                            <div id="pdResultCases" class="pd-lc-cases" role="tablist" aria-label="Kết quả từng test mẫu" hidden="hidden"></div>

                            <div id="pdResultCaseDetail" class="pd-lc-case-detail" hidden="hidden">
                                <div class="pd-lc-case-bar">
                                    <span id="pdResultCaseTitle" class="pd-lc-case-title"></span>
                                    <span id="pdResultCaseVerdict" class="pd-lc-case-badge"></span>
                                </div>
                                <div class="pd-io-grid pd-io-grid--2">
                                    <div>
                                        <div class="pd-io__label">Input</div>
                                        <pre id="pdResultCaseInput" class="pd-io"></pre>
                                    </div>
                                    <div>
                                        <div class="pd-io__label">Expected</div>
                                        <pre id="pdResultCaseExpected" class="pd-io"></pre>
                                    </div>
                                </div>
                            </div>

                            <div id="pdResultDiag" class="pd-result-diag" hidden="hidden">
                                <div class="pd-result-diag__title">Chi tiết lỗi</div>
                                <pre id="pdResultDiagPre" class="pd-result-diag__pre"></pre>
                            </div>
                        </asp:Panel>
                        <asp:PlaceHolder ID="phResultIdle" runat="server">
                            <p class="pd-panel__idle">
                                Nhấn <strong>Chạy thử</strong> (<kbd class="pd-kbd">Ctrl ↵</kbd>) hoặc <strong>Nộp bài</strong> (<kbd class="pd-kbd">Ctrl ⇧ ↵</kbd>) trên thanh công cụ để tạo lượt chấm và xem kết quả chi tiết.
                            </p>
                        </asp:PlaceHolder>
                    </div>
                </div>
            </section>
        </div>

        <div id="wsProblemBackdrop" class="ws-drawer-backdrop" aria-hidden="true"></div>
        <aside id="wsProblemDrawer" class="ws-drawer" aria-hidden="true" aria-label="Danh sách bài tập">
            <div class="ws-drawer__header">
                <a href="<%: ResolveUrl("~/Problems/") %>" class="ws-drawer__title-link" title="Mở trang Danh sách bài tập đầy đủ">
                    <i data-lucide="list" class="ws-drawer__title-icon" aria-hidden="true"></i>
                    <span>Danh sách bài</span>
                    <span id="wsDrawerCount" class="ws-drawer__count"></span>
                    <i data-lucide="arrow-up-right" class="ws-drawer__ext-icon" aria-hidden="true"></i>
                </a>
                <button type="button" id="btnCloseProblemDrawer" class="ws-drawer__close" aria-label="Đóng danh sách bài">
                    <i data-lucide="x" aria-hidden="true"></i>
                </button>
            </div>

            <div class="ws-drawer__filters">
                <div class="ws-drawer__search-wrap">
                    <i data-lucide="search" class="ws-drawer__search-icon" aria-hidden="true"></i>
                    <input
                        type="search"
                        id="wsDrawerSearch"
                        class="ws-drawer__search-input"
                        placeholder="Tìm theo mã, tên hoặc tag..."
                        aria-label="Tìm bài tập"
                        autocomplete="off" />
                </div>
                <div class="ws-drawer__icon-select" id="wsDrawerDiffWrap" title="Lọc theo độ khó">
                    <i data-lucide="filter" aria-hidden="true"></i>
                    <select id="wsDrawerDiff" class="ws-drawer__native-select" aria-label="Lọc theo độ khó">
                        <option value="">Tất cả độ khó</option>
                        <option value="easy">Dễ (Easy)</option>
                        <option value="medium">Trung bình (Medium)</option>
                        <option value="hard">Khó (Hard)</option>
                    </select>
                </div>
                <div class="ws-drawer__icon-select" id="wsDrawerStatusWrap" title="Lọc theo trạng thái">
                    <i data-lucide="sliders-horizontal" aria-hidden="true"></i>
                    <select id="wsDrawerStatus" class="ws-drawer__native-select" aria-label="Lọc theo trạng thái">
                        <option value="">Tất cả trạng thái</option>
                        <option value="solved">Đã giải</option>
                        <option value="attempted">Đã thử</option>
                        <option value="none">Chưa thử</option>
                    </select>
                </div>
                <button type="button" id="btnResetDrawerFilter" class="ws-drawer__reset-btn" title="Xóa bộ lọc" aria-label="Xóa bộ lọc">
                    <i data-lucide="rotate-ccw" aria-hidden="true"></i>
                </button>
            </div>

            <div id="wsDrawerList" class="ws-drawer__list">
                <asp:Repeater ID="rptDrawerProblems" runat="server" EnableViewState="false" ItemType="BRIK.Application.Problems.ProblemListItemDto">
                    <ItemTemplate>
                        <a
                            href="<%#: ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(Item.Slug ?? string.Empty)) %>"
                            class="ws-drawer__item<%# IsCurrentProblem(Item.Slug) ? " is-current" : "" %>"
                            data-search="<%#: BuildDrawerSearchText(Item) %>"
                            data-diff="<%#: Item.Difficulty.ToString().ToLowerInvariant() %>"
                            data-status="<%#: GetDrawerStatusKey(Item) %>">
                            <div class="ws-drawer__item-left">
                                <i data-lucide="<%#: GetDrawerStatusIcon(Item) %>" class="ws-drawer__status ws-drawer__status--<%#: GetDrawerStatusKey(Item) %>" aria-hidden="true"></i>
                                <span class="ws-drawer__item-title"><%#: Item.Id %>. <%#: Item.Title %></span>
                            </div>
                            <div class="ws-drawer__item-right">
                                <span class="ws-drawer__item-ac"><%#: Item.AcceptanceRate.ToString("0.#%") %></span>
                                <span class="ws-drawer__item-diff ws-drawer__item-diff--<%#: Item.Difficulty.ToString().ToLowerInvariant() %>"
                                      title="<%#: GetDrawerDiffLabel(Item.Difficulty) %>">
                                    <%#: GetDrawerDiffShort(Item.Difficulty) %>
                                </span>
                            </div>
                        </a>
                    </ItemTemplate>
                </asp:Repeater>

                <asp:PlaceHolder ID="phDrawerEmpty" runat="server" Visible="false">
                    <div class="pd-drawer-empty">
                        <i data-lucide="inbox" class="pd-drawer-empty__icon" aria-hidden="true"></i>
                        <p class="pd-drawer-empty__title">Chưa có bài tập nào.</p>
                        <p class="pd-drawer-empty__desc">Chưa có bài tập nào được xuất bản.</p>
                    </div>
                </asp:PlaceHolder>
                <div id="wsDrawerEmpty" class="pd-drawer-empty" hidden="hidden">
                    <i data-lucide="search-x" class="pd-drawer-empty__icon" aria-hidden="true"></i>
                    <p class="pd-drawer-empty__title">Không có bài nào.</p>
                    <p class="pd-drawer-empty__desc">Không tìm thấy bài tập phù hợp với bộ lọc.</p>
                </div>
            </div>
        </aside>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/codemirror.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/mode/clike/clike.js") %>"></script>
    <script src="<%: ResolveUrl("~/Scripts/lib/codemirror/mode/python/python.js") %>"></script>
    <script src="<%: Asset.Url("~/Scripts/editor.js") %>"></script>
    <script src="<%: Asset.Url("~/Scripts/problem-detail.js") %>"></script>
</asp:Content>
