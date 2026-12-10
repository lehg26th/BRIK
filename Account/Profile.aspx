<%@ Page Title="Hồ sơ cá nhân" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Profile.aspx.cs" Inherits="BRIK.Account.Profile" %>
<%@ Import Namespace="System.Globalization" %>
<%@ Import Namespace="BRIK.Common" %>
<%@ Import Namespace="BRIK.Domain.Enums" %>
<%@ Register Src="~/Controls/SubmissionHistoryTable.ascx" TagPrefix="uc" TagName="SubmissionHistoryTable" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/breadcrumb.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/submissions-table.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/profile.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div id="profilePageWrapper" runat="server" class="profile-page-wrapper" data-active-tab="overview">
        <nav class="brik-breadcrumb" aria-label="Đường dẫn">
            <ol class="brik-breadcrumb__list">
                <li><a href="~/" runat="server">Trang chủ</a></li>
                <li aria-current="page">Hồ sơ cá nhân</li>
            </ol>
        </nav>

        <header class="profile-page-header">
            <h1 id="profileTitle" class="profile-page-title">Hồ sơ cá nhân</h1>
            <p class="profile-page-lead">Quản lý thông tin tài khoản, tiến độ giải bài tập và thống kê nộp bài của bạn.</p>
        </header>

        <div class="profile-layout-grid">
            <aside class="profile-sidebar-card" aria-label="Thông tin tài khoản">
                <div class="profile-id-section">
                    <div class="profile-id-header">
                        <div class="profile-avatar-outer">
                            <div class="profile-big-avatar" aria-hidden="true">
                                <asp:Literal ID="litAvatarInitial" runat="server" Mode="Encode" />
                            </div>
                            <span class="profile-verified-badge" title="Tài khoản đang hoạt động" aria-hidden="true"></span>
                        </div>

                        <div class="profile-id-details">
                            <h2 class="profile-user-name"><asp:Literal ID="litUserName" runat="server" Mode="Encode" /></h2>
                            <div class="profile-user-handle"><asp:Literal ID="litEmail" runat="server" Mode="Encode" /></div>
                            <div class="profile-rank-badge">
                                <i data-lucide="trophy" aria-hidden="true"></i>
                                <span>Hạng <asp:Literal ID="litRank" runat="server" Mode="Encode" Text="--" /></span>
                            </div>
                        </div>
                    </div>

                    <a class="profile-btn-edit js-profile-tab-link" href="#settings" data-profile-tab="settings">
                        <i data-lucide="edit-3" aria-hidden="true"></i>
                        <span>Chỉnh sửa hồ sơ</span>
                    </a>
                </div>

                <div class="profile-sidebar-divider"></div>

                <div class="profile-meta-list">
                    <div class="profile-meta-item">
                        <i data-lucide="calendar" aria-hidden="true"></i>
                        <span>Gia nhập: <asp:Literal ID="litCreatedAt" runat="server" Mode="Encode" /></span>
                    </div>
                    <div class="profile-meta-item">
                        <i data-lucide="shield-check" aria-hidden="true"></i>
                        <span class="profile-meta-role">Vai trò: <span class="profile-role-badge"><asp:Literal ID="litRoleShort" runat="server" Mode="Encode" /></span></span>
                    </div>
                </div>

                <div class="profile-sidebar-divider"></div>

                <div class="profile-lang-box">
                    <div class="profile-sidebar-subtitle">Ngôn ngữ giải bài</div>
                    <div class="profile-lang-list">
                        <div class="profile-lang-row">
                            <span class="profile-lang-name">
                                <span class="profile-lang-icon profile-lang-icon--cpp" aria-hidden="true"></span>
                                <span>C++</span>
                            </span>
                            <span class="profile-lang-val"><asp:Literal ID="litCppCount" runat="server" Mode="Encode" Text="0" /> <span class="profile-lang-unit">bài</span></span>
                        </div>
                        <div class="profile-lang-row">
                            <span class="profile-lang-name">
                                <img class="profile-lang-icon" src="<%: ResolveUrl("~/Content/images/lang/python.svg") %>" width="16" height="16" alt="" />
                                <span>Python</span>
                            </span>
                            <span class="profile-lang-val"><asp:Literal ID="litPythonCount" runat="server" Mode="Encode" Text="0" /> <span class="profile-lang-unit">bài</span></span>
                        </div>
                        <div class="profile-lang-row">
                            <span class="profile-lang-name">
                                <span class="profile-lang-icon profile-lang-icon--cs" aria-hidden="true"></span>
                                <span>C#</span>
                            </span>
                            <span class="profile-lang-val"><asp:Literal ID="litCSharpCount" runat="server" Mode="Encode" Text="0" /> <span class="profile-lang-unit">bài</span></span>
                        </div>
                    </div>
                </div>

                <div class="profile-sidebar-divider"></div>

                <div class="profile-skills-box">
                    <div class="profile-sidebar-subtitle">Kỹ năng thuật toán</div>
                    <asp:Repeater ID="rptSkills" runat="server" Visible="false"
                        ItemType="BRIK.Application.Accounts.ProfileSkillDto">
                        <HeaderTemplate>
                            <ul class="profile-skill-list">
                        </HeaderTemplate>
                        <ItemTemplate>
                            <li>
                                <a href="<%#: ResolveUrl("~/Problems/?tag=" + Uri.EscapeDataString(Item.TagName ?? string.Empty)) %>"
                                   class="profile-skill-chip"
                                   title="<%#: "Xem bài tập chủ đề " + (Item.TagName ?? string.Empty) %>">
                                    <span class="profile-skill-name"><%#: Item.TagName %></span>
                                    <span class="profile-skill-count">x<%#: Item.SolvedCount.ToString("N0", CultureInfo.CurrentCulture) %></span>
                                </a>
                            </li>
                        </ItemTemplate>
                        <FooterTemplate>
                            </ul>
                        </FooterTemplate>
                    </asp:Repeater>
                    <asp:PlaceHolder ID="phNoSkills" runat="server">
                        <p class="profile-t37-hint">Giải bài toán đầu tiên để mở khóa kỹ năng.</p>
                    </asp:PlaceHolder>
                </div>
            </aside>

            <section class="profile-main-content" aria-labelledby="profileTitle">
                <nav class="profile-segmented-nav" aria-label="Điều hướng hồ sơ">
                    <a id="lnkTabOverview" runat="server" href="#overview" class="profile-segmented-btn is-active js-profile-tab-link" data-profile-tab="overview" aria-current="page">
                        <i data-lucide="layout-grid" aria-hidden="true"></i>
                        <span>Tổng quan</span>
                    </a>
                    <a id="lnkTabSubmissions" runat="server" href="#submissions" class="profile-segmented-btn js-profile-tab-link" data-profile-tab="submissions">
                        <i data-lucide="history" aria-hidden="true"></i>
                        <span>Lịch sử nộp bài</span>
                    </a>
                    <a id="lnkTabSettings" runat="server" href="#settings" class="profile-segmented-btn js-profile-tab-link" data-profile-tab="settings">
                        <i data-lucide="sliders" aria-hidden="true"></i>
                        <span>Cài đặt tài khoản</span>
                    </a>
                </nav>

                <div id="tabOverview" runat="server" class="profile-tab-pane is-active" data-profile-pane="overview">
                    <div class="profile-stack">
                        <div class="profile-card">
                            <div class="profile-card-header">
                                <h2 class="profile-card-title">Tiến độ giải bài toán</h2>
                                <span class="profile-card-subtitle brik-meta-badge">
                                    Đã giải: <strong><asp:Literal ID="litSolvedCountCenter" runat="server" Mode="Encode" Text="0" /></strong> / <asp:Literal ID="litTotalProblems" runat="server" Mode="Encode" Text="0" /> bài
                                    (Tỉ lệ AC: <strong><asp:Literal ID="litAcceptanceRate" runat="server" Mode="Encode" Text="0%" /></strong>)
                                </span>
                            </div>

                            <div class="lc-compact-bars-grid">
                                <div class="lc-compact-bar-item">
                                    <div class="lc-bar-header">
                                        <span class="lc-bar-title lc-bar-title--easy">
                                            <span class="lc-dot lc-dot--easy" aria-hidden="true"></span>
                                            Easy
                                        </span>
                                        <span class="lc-bar-count">
                                            <strong><asp:Literal ID="litEasySolved" runat="server" Mode="Encode" Text="0" /></strong> / <asp:Literal ID="litEasyTotal" runat="server" Mode="Encode" Text="0" />
                                        </span>
                                    </div>
                                    <div class="lc-track">
                                        <div class="lc-fill lc-fill--easy" id="barEasy" runat="server"></div>
                                    </div>
                                </div>

                                <div class="lc-compact-bar-item">
                                    <div class="lc-bar-header">
                                        <span class="lc-bar-title lc-bar-title--med">
                                            <span class="lc-dot lc-dot--med" aria-hidden="true"></span>
                                            Medium
                                        </span>
                                        <span class="lc-bar-count">
                                            <strong><asp:Literal ID="litMediumSolved" runat="server" Mode="Encode" Text="0" /></strong> / <asp:Literal ID="litMediumTotal" runat="server" Mode="Encode" Text="0" />
                                        </span>
                                    </div>
                                    <div class="lc-track">
                                        <div class="lc-fill lc-fill--med" id="barMedium" runat="server"></div>
                                    </div>
                                </div>

                                <div class="lc-compact-bar-item">
                                    <div class="lc-bar-header">
                                        <span class="lc-bar-title lc-bar-title--hard">
                                            <span class="lc-dot lc-dot--hard" aria-hidden="true"></span>
                                            Hard
                                        </span>
                                        <span class="lc-bar-count">
                                            <strong><asp:Literal ID="litHardSolved" runat="server" Mode="Encode" Text="0" /></strong> / <asp:Literal ID="litHardTotal" runat="server" Mode="Encode" Text="0" />
                                        </span>
                                    </div>
                                    <div class="lc-track">
                                        <div class="lc-fill lc-fill--hard" id="barHard" runat="server"></div>
                                    </div>
                                </div>
                            </div>
                        </div>

                        <div class="profile-card">
                            <div class="profile-card-header">
                                <h2 class="profile-card-title">Tổng quan bài nộp</h2>
                                <span class="profile-card-subtitle brik-meta-badge">
                                    Chuỗi dài nhất: <strong><asp:Literal ID="litLongestStreak" runat="server" Mode="Encode" Text="0" /> ngày</strong>
                                </span>
                            </div>

                            <div class="pf-stats-kpis">
                                <div class="pf-kpi-box">
                                    <div class="pf-kpi-val"><asp:Literal ID="litTotalSubmissions" runat="server" Mode="Encode" Text="0" /></div>
                                    <div class="pf-kpi-lbl">Lượt nộp</div>
                                </div>
                                <div class="pf-kpi-box">
                                    <div class="pf-kpi-val pf-kpi-val--ac"><asp:Literal ID="litAcceptedSubmissions" runat="server" Mode="Encode" Text="0" /></div>
                                    <div class="pf-kpi-lbl">Accepted</div>
                                </div>
                                <div class="pf-kpi-box">
                                    <div class="pf-kpi-val"><asp:Literal ID="litOverviewAcRate" runat="server" Mode="Encode" Text="0%" /></div>
                                    <div class="pf-kpi-lbl">Tỉ lệ AC</div>
                                </div>
                                <div class="pf-kpi-box">
                                    <div class="pf-kpi-val"><asp:Literal ID="litOverviewPoints" runat="server" Mode="Encode" Text="0" /></div>
                                    <div class="pf-kpi-lbl">Tổng điểm</div>
                                </div>
                            </div>

                            <div class="pf-verdict-wrap">
                                <div class="pf-verdict-bar" aria-label="Phân bố verdict bài nộp">
                                    <div class="pf-vb-seg pf-vb-seg--ac" id="vbAc" runat="server"></div>
                                    <div class="pf-vb-seg pf-vb-seg--wa" id="vbWa" runat="server"></div>
                                    <div class="pf-vb-seg pf-vb-seg--tle" id="vbTle" runat="server"></div>
                                    <div class="pf-vb-seg pf-vb-seg--other" id="vbOther" runat="server"></div>
                                </div>
                                <div class="pf-verdict-legend">
                                    <span class="pf-vl-item"><span class="pf-vl-dot pf-vl-dot--ac" aria-hidden="true"></span>AC <strong><asp:Literal ID="litVbAc" runat="server" Mode="Encode" Text="0" /></strong></span>
                                    <span class="pf-vl-item"><span class="pf-vl-dot pf-vl-dot--wa" aria-hidden="true"></span>WA <strong><asp:Literal ID="litVbWa" runat="server" Mode="Encode" Text="0" /></strong></span>
                                    <span class="pf-vl-item"><span class="pf-vl-dot pf-vl-dot--tle" aria-hidden="true"></span>TLE <strong><asp:Literal ID="litVbTle" runat="server" Mode="Encode" Text="0" /></strong></span>
                                    <span class="pf-vl-item"><span class="pf-vl-dot pf-vl-dot--other" aria-hidden="true"></span>Khác <strong><asp:Literal ID="litVbOther" runat="server" Mode="Encode" Text="0" /></strong></span>
                                </div>
                            </div>
                        </div>

                        <div class="profile-card" data-slot="t37-activity">
                            <div class="profile-card-header">
                                <h2 class="profile-card-title">Bài nộp gần đây</h2>
                                <a href="#submissions" class="pf-card-action js-profile-tab-link" data-profile-tab="submissions">
                                    <span>Xem tất cả</span>
                                    <i data-lucide="arrow-up-right" aria-hidden="true"></i>
                                </a>
                            </div>

                            <asp:Repeater ID="rptRecentSubmissions" runat="server"
                                ItemType="BRIK.Application.Submissions.UserSubmissionItemDto">
                                <HeaderTemplate>
                                    <div class="pf-recent-list">
                                </HeaderTemplate>
                                <ItemTemplate>
                                    <div class="pf-recent-item">
                                        <div class="pf-recent-main">
                                            <a href="<%#: ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(Item.ProblemSlug ?? string.Empty)) %>"
                                               class="sub-prob-link pf-recent-title" title="<%#: Item.ProblemTitle %>">
                                                <%#: Item.ProblemTitle %>
                                            </a>
                                            <div class="pf-recent-meta">
                                                <span class="sub-lang-pill"><%#: SubmissionDisplay.FormatLanguage(Item.Language) %></span>
                                                <span class="sub-runtime-val <%#: Item.RuntimeMs.HasValue ? string.Empty : "d-none" %>"><%#: SubmissionDisplay.FormatRuntime(Item.RuntimeMs) %></span>
                                                <span class="sub-date-val"><%#: SubmissionDisplay.FormatTimestamp(Item.CreatedAt) %></span>
                                            </div>
                                        </div>
                                        <div class="pf-recent-actions">
                                            <span class="verdict-pill verdict--<%#: SubmissionDisplay.GetVerdictState(Item.Status, Item.Verdict) %>">
                                                <span class="verdict-dot" aria-hidden="true"></span>
                                                <span><%#: SubmissionDisplay.FormatVerdict(Item.Status, Item.Verdict) %></span>
                                            </span>
                                            <a href="<%#: ResolveUrl("~/Submissions/Detail.aspx?id=" + Item.Id.ToString(CultureInfo.InvariantCulture) + "&from=profile") %>"
                                               class="pf-recent-detail-link" title="Chi tiết bài nộp" aria-label="Chi tiết bài nộp">
                                                <i data-lucide="chevron-right" aria-hidden="true"></i>
                                            </a>
                                        </div>
                                    </div>
                                </ItemTemplate>
                                <FooterTemplate>
                                    </div>
                                </FooterTemplate>
                            </asp:Repeater>

                            <asp:Panel ID="pnlNoRecentSubmissions" runat="server" Visible="false" CssClass="pf-recent-empty">
                                <p>Bạn chưa có bài nộp nào. Hãy thử giải một bài Easy đầu tiên để bắt đầu chuỗi ngày luyện tập!</p>
                                <a href="~/Problems/?difficulty=Easy" runat="server" class="pf-empty-cta">
                                    <i data-lucide="code-2" aria-hidden="true"></i>
                                    <span>Luyện tập ngay</span>
                                </a>
                            </asp:Panel>
                        </div>
                    </div>
                </div>

                <div id="tabSubmissions" runat="server" class="profile-tab-pane" data-profile-pane="submissions">
                    <uc:SubmissionHistoryTable
                        ID="ucSubmissionHistory"
                        runat="server"
                        DetailFrom="profile"
                        HeaderTitle="Lịch sử nộp bài"
                        HeaderSubtitle="Theo dõi các lần nộp bài gần đây của bạn."
                        EmptyDescription="Bạn chưa nộp lời giải nào cho các bài tập. Hãy thử sức ngay với kho bài toán của BRIK!"
                        OnRefreshRequested="ucSubmissionHistory_RefreshRequested" />
                </div>

                <div id="tabSettings" runat="server" class="profile-tab-pane" data-profile-pane="settings">
                    <div class="profile-stack">
                        <div class="profile-card profile-settings-card">
                            <div class="profile-settings-head">
                                <h2 class="profile-settings-title">Thông tin tài khoản</h2>
                                <p class="profile-settings-desc">Cập nhật tên đăng nhập, email liên hệ và xem thông tin định danh trên hệ thống BRIK.</p>
                            </div>

                            <div class="brik-auth-form-host" data-enter-submit="true">
                                <asp:Panel ID="pnlProfileError" runat="server" Visible="false" CssClass="brik-auth-alert alert alert-danger" role="alert">
                                    <asp:Literal ID="litProfileError" runat="server" Mode="Encode" />
                                </asp:Panel>

                                <asp:ValidationSummary ID="vsUpdateProfile" runat="server" ValidationGroup="ProfileUpdateInfo" DisplayMode="BulletList" CssClass="brik-auth-alert alert alert-danger" role="alert" />

                                <div class="profile-settings-grid">
                                    <div class="profile-field-group">
                                        <label class="profile-field-label" for="<%: txtUserName.ClientID %>">
                                            Tên đăng nhập <span class="profile-required-mark" aria-hidden="true">*</span>
                                        </label>
                                        <div class="profile-input-wrap">
                                            <i data-lucide="user" class="profile-input-icon" aria-hidden="true"></i>
                                            <asp:TextBox ID="txtUserName" runat="server" CssClass="brik-auth-input profile-settings-input" MaxLength="50" autocomplete="username" placeholder="Nhập tên đăng nhập" />
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvUserName" runat="server" ValidationGroup="ProfileUpdateInfo" ControlToValidate="txtUserName" Display="None" ErrorMessage="Vui lòng nhập tên đăng nhập." />
                                        <asp:RegularExpressionValidator ID="revUserName" runat="server" ValidationGroup="ProfileUpdateInfo" ControlToValidate="txtUserName" Display="None" ErrorMessage="Tên đăng nhập phải dài 3–50 ký tự, chỉ gồm chữ cái, số, '_' hoặc '-'." />
                                    </div>

                                    <div class="profile-field-group">
                                        <label class="profile-field-label" for="<%: txtEmail.ClientID %>">
                                            Email <span class="profile-required-mark" aria-hidden="true">*</span>
                                        </label>
                                        <div class="profile-input-wrap">
                                            <i data-lucide="mail" class="profile-input-icon" aria-hidden="true"></i>
                                            <asp:TextBox ID="txtEmail" runat="server" CssClass="brik-auth-input profile-settings-input" TextMode="Email" MaxLength="256" autocomplete="email" placeholder="Nhập địa chỉ email" />
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvEmail" runat="server" ValidationGroup="ProfileUpdateInfo" ControlToValidate="txtEmail" Display="None" ErrorMessage="Vui lòng nhập email." />
                                        <asp:RegularExpressionValidator ID="revEmail" runat="server" ValidationGroup="ProfileUpdateInfo" ControlToValidate="txtEmail" Display="None" ErrorMessage="Địa chỉ email không hợp lệ." />
                                    </div>

                                    <div class="profile-field-group">
                                        <span class="profile-field-label">Vai trò</span>
                                        <div class="profile-readonly-field">
                                            <i data-lucide="shield-check" class="profile-input-icon" aria-hidden="true"></i>
                                            <span class="profile-readonly-value"><asp:Literal ID="litSettingsRole" runat="server" Mode="Encode" /></span>
                                        </div>
                                    </div>

                                    <div class="profile-field-group">
                                        <span class="profile-field-label">Ngày gia nhập</span>
                                        <div class="profile-readonly-field">
                                            <i data-lucide="calendar" class="profile-input-icon" aria-hidden="true"></i>
                                            <span class="profile-readonly-value"><asp:Literal ID="litSettingsCreatedAt" runat="server" Mode="Encode" /></span>
                                        </div>
                                    </div>
                                </div>

                                <div class="profile-field-group">
                                    <label class="profile-field-label" for="<%: txtProfilePassword.ClientID %>">
                                        Mật khẩu hiện tại để xác nhận <span class="profile-required-mark" aria-hidden="true">*</span>
                                    </label>
                                    <div class="brik-auth-password">
                                        <i data-lucide="lock" class="profile-input-icon" aria-hidden="true"></i>
                                        <asp:TextBox ID="txtProfilePassword" runat="server" CssClass="brik-auth-input brik-auth-input--password profile-settings-input" TextMode="Password" ValidateRequestMode="Disabled" MaxLength="128" autocomplete="current-password" placeholder="Nhập mật khẩu hiện tại để lưu thay đổi" />
                                        <button
                                            type="button"
                                            class="brik-auth-pw-toggle js-pw-toggle"
                                            aria-pressed="false"
                                            aria-label="Hiện mật khẩu"
                                            title="Hiện mật khẩu"
                                            data-label-show="Hiện mật khẩu"
                                            data-label-hide="Ẩn mật khẩu">
                                            <i data-lucide="eye" class="brik-pw-icon-show" aria-hidden="true"></i>
                                            <i data-lucide="eye-off" class="brik-pw-icon-hide" aria-hidden="true"></i>
                                        </button>
                                    </div>
                                    <asp:RequiredFieldValidator ID="rfvProfilePassword" runat="server" ValidationGroup="ProfileUpdateInfo" ControlToValidate="txtProfilePassword" Display="None" ErrorMessage="Vui lòng nhập mật khẩu hiện tại để xác nhận." />
                                </div>

                                <span class="profile-submit-wrap">
                                    <i data-lucide="save" aria-hidden="true"></i>
                                    <asp:Button ID="btnUpdateProfile" runat="server" Text="Lưu thay đổi" CssClass="profile-submit-btn brik-auth-submit" ValidationGroup="ProfileUpdateInfo" OnClick="btnUpdateProfile_Click" />
                                </span>
                            </div>
                        </div>

                        <div class="profile-card profile-settings-card">
                            <div class="profile-settings-head">
                                <h2 class="profile-settings-title">Đổi mật khẩu</h2>
                                <p class="profile-settings-desc">Cập nhật định kỳ để bảo vệ an toàn cho tài khoản của bạn.</p>
                            </div>

                            <div class="brik-auth-form-host" data-enter-submit="true">
                                <asp:Panel ID="pnlPasswordError" runat="server" Visible="false" CssClass="brik-auth-alert alert alert-danger" role="alert">
                                    <asp:Literal ID="litPasswordError" runat="server" Mode="Encode" />
                                </asp:Panel>

                                <asp:ValidationSummary ID="vsChangePassword" runat="server" ValidationGroup="ProfileChangePassword" DisplayMode="BulletList" CssClass="brik-auth-alert alert alert-danger" role="alert" />

                                <div class="profile-field-group">
                                    <label class="profile-field-label" for="<%: txtCurrentPassword.ClientID %>">
                                        Mật khẩu hiện tại <span class="profile-required-mark" aria-hidden="true">*</span>
                                    </label>
                                    <div class="brik-auth-password">
                                        <i data-lucide="lock" class="profile-input-icon" aria-hidden="true"></i>
                                        <asp:TextBox ID="txtCurrentPassword" runat="server" CssClass="brik-auth-input brik-auth-input--password profile-settings-input" TextMode="Password" ValidateRequestMode="Disabled" MaxLength="128" autocomplete="current-password" placeholder="Nhập mật khẩu hiện tại" />
                                        <button
                                            type="button"
                                            class="brik-auth-pw-toggle js-pw-toggle"
                                            aria-pressed="false"
                                            aria-label="Hiện mật khẩu"
                                            title="Hiện mật khẩu"
                                            data-label-show="Hiện mật khẩu"
                                            data-label-hide="Ẩn mật khẩu">
                                            <i data-lucide="eye" class="brik-pw-icon-show" aria-hidden="true"></i>
                                            <i data-lucide="eye-off" class="brik-pw-icon-hide" aria-hidden="true"></i>
                                        </button>
                                    </div>
                                    <asp:RequiredFieldValidator ID="rfvCurrentPassword" runat="server" ValidationGroup="ProfileChangePassword" ControlToValidate="txtCurrentPassword" Display="None" ErrorMessage="Vui lòng nhập mật khẩu hiện tại." />
                                </div>

                                <div class="profile-settings-grid">
                                    <div class="profile-field-group">
                                        <label class="profile-field-label" for="<%: txtNewPassword.ClientID %>">
                                            Mật khẩu mới <span class="profile-required-mark" aria-hidden="true">*</span>
                                        </label>
                                        <div class="brik-auth-password">
                                            <i data-lucide="key-round" class="profile-input-icon" aria-hidden="true"></i>
                                            <asp:TextBox ID="txtNewPassword" runat="server" CssClass="brik-auth-input brik-auth-input--password profile-settings-input" TextMode="Password" ValidateRequestMode="Disabled" MaxLength="128" autocomplete="new-password" placeholder="Nhập mật khẩu mới" />
                                            <button
                                                type="button"
                                                class="brik-auth-pw-toggle js-pw-toggle"
                                                aria-pressed="false"
                                                aria-label="Hiện mật khẩu"
                                                title="Hiện mật khẩu"
                                                data-label-show="Hiện mật khẩu"
                                                data-label-hide="Ẩn mật khẩu">
                                                <i data-lucide="eye" class="brik-pw-icon-show" aria-hidden="true"></i>
                                                <i data-lucide="eye-off" class="brik-pw-icon-hide" aria-hidden="true"></i>
                                            </button>
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvNewPassword" runat="server" ValidationGroup="ProfileChangePassword" ControlToValidate="txtNewPassword" Display="None" ErrorMessage="Vui lòng nhập mật khẩu mới." />
                                        <asp:RegularExpressionValidator ID="revNewPassword" runat="server" ValidationGroup="ProfileChangePassword" ControlToValidate="txtNewPassword" Display="None" ErrorMessage="Mật khẩu phải có từ 8 đến 128 ký tự." />
                                    </div>

                                    <div class="profile-field-group">
                                        <label class="profile-field-label" for="<%: txtConfirmNewPassword.ClientID %>">
                                            Xác nhận mật khẩu mới <span class="profile-required-mark" aria-hidden="true">*</span>
                                        </label>
                                        <div class="brik-auth-password">
                                            <i data-lucide="shield-check" class="profile-input-icon" aria-hidden="true"></i>
                                            <asp:TextBox ID="txtConfirmNewPassword" runat="server" CssClass="brik-auth-input brik-auth-input--password profile-settings-input" TextMode="Password" ValidateRequestMode="Disabled" MaxLength="128" autocomplete="new-password" placeholder="Nhập lại mật khẩu mới" />
                                            <button
                                                type="button"
                                                class="brik-auth-pw-toggle js-pw-toggle"
                                                aria-pressed="false"
                                                aria-label="Hiện mật khẩu"
                                                title="Hiện mật khẩu"
                                                data-label-show="Hiện mật khẩu"
                                                data-label-hide="Ẩn mật khẩu">
                                                <i data-lucide="eye" class="brik-pw-icon-show" aria-hidden="true"></i>
                                                <i data-lucide="eye-off" class="brik-pw-icon-hide" aria-hidden="true"></i>
                                            </button>
                                        </div>
                                        <asp:RequiredFieldValidator ID="rfvConfirmNewPassword" runat="server" ValidationGroup="ProfileChangePassword" ControlToValidate="txtConfirmNewPassword" Display="None" ErrorMessage="Vui lòng xác nhận mật khẩu mới." />
                                        <asp:CompareValidator ID="cvConfirmNewPassword" runat="server" ValidationGroup="ProfileChangePassword" ControlToValidate="txtConfirmNewPassword" ControlToCompare="txtNewPassword" Operator="Equal" Display="None" ErrorMessage="Mật khẩu xác nhận không khớp." />
                                    </div>
                                </div>

                                <div class="profile-pw-rules">
                                    <div class="profile-pw-rules-item">
                                        <i data-lucide="check" aria-hidden="true"></i>
                                        <span>Độ dài từ 8 đến 128 ký tự</span>
                                    </div>
                                    <div class="profile-pw-rules-item">
                                        <i data-lucide="check" aria-hidden="true"></i>
                                        <span>Mật khẩu xác nhận phải trùng khớp với mật khẩu mới</span>
                                    </div>
                                    <div class="profile-pw-rules-item">
                                        <i data-lucide="check" aria-hidden="true"></i>
                                        <span>Nên kết hợp chữ cái, số hoặc ký tự đặc biệt để tăng độ bảo mật</span>
                                    </div>
                                </div>

                                <span class="profile-submit-wrap">
                                    <i data-lucide="refresh-cw" aria-hidden="true"></i>
                                    <asp:Button ID="btnChangePassword" runat="server" Text="Cập nhật mật khẩu" CssClass="profile-submit-btn brik-auth-submit" ValidationGroup="ProfileChangePassword" OnClick="btnChangePassword_Click" />
                                </span>
                            </div>
                        </div>
                    </div>
                </div>
            </section>
        </div>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: Asset.Url("~/Scripts/submissions-table.js") %>"></script>
    <script src="<%: Asset.Url("~/Scripts/profile.js") %>"></script>
</asp:Content>
