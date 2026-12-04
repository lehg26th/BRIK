<%@ Page Title="Hồ sơ cá nhân" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Profile.aspx.cs" Inherits="BRIK.Account.Profile" %>
<%@ Import Namespace="BRIK.Common" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/breadcrumb.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/profile.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="profile-page-wrapper">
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
            <%-- Left sidebar: identity, quick stats, solved by language, reserved T37 skills slot --%>
            <aside class="profile-sidebar-card" aria-label="Thông tin tài khoản">
                <div class="profile-id-section">
                    <div class="profile-id-header">
                        <div class="profile-avatar-outer">
                            <div class="profile-big-avatar" aria-hidden="true">
                                <asp:Literal ID="litAvatarInitial" runat="server" Mode="Encode" />
                            </div>
                            <span class="profile-verified-badge" title="Tài khoản đang hoạt động" aria-hidden="true">
                                <i data-lucide="check"></i>
                            </span>
                        </div>

                        <div class="profile-id-details">
                            <h2 class="profile-user-name"><asp:Literal ID="litUserName" runat="server" Mode="Encode" /></h2>
                            <div class="profile-user-handle"><asp:Literal ID="litEmail" runat="server" Mode="Encode" /></div>
                            <%-- T37 slot: live leaderboard rank replaces "--" once Leaderboard ranking lands. --%>
                            <div class="profile-rank-badge" data-slot="t37-rank">
                                <i data-lucide="trophy" aria-hidden="true"></i>
                                <span>Hạng <asp:Literal ID="litRank" runat="server" Mode="Encode" Text="--" /></span>
                            </div>
                        </div>
                    </div>

                    <a class="profile-btn-edit" href="~/Account/ChangePassword.aspx" runat="server">
                        <i data-lucide="key-round" aria-hidden="true"></i>
                        <span>Đổi mật khẩu</span>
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
                        <span>Vai trò: <asp:Literal ID="litRoleText" runat="server" Mode="Encode" /></span>
                    </div>
                </div>

                <div class="profile-sidebar-divider"></div>

                <div class="profile-quick-stats">
                    <div class="profile-stat-box">
                        <div class="profile-stat-val"><asp:Literal ID="litPoints" runat="server" Mode="Encode" Text="0" /></div>
                        <div class="profile-stat-lbl">Điểm</div>
                    </div>
                    <div class="profile-stat-box">
                        <div class="profile-stat-val"><asp:Literal ID="litSolvedCount" runat="server" Mode="Encode" Text="0" /></div>
                        <div class="profile-stat-lbl">Đã giải</div>
                    </div>
                    <div class="profile-stat-box">
                        <div class="profile-stat-role-wrap">
                            <span class="profile-stat-val--role"><asp:Literal ID="litRoleShort" runat="server" Mode="Encode" /></span>
                        </div>
                        <div class="profile-stat-lbl">Vai trò</div>
                    </div>
                </div>

                <div class="profile-sidebar-divider"></div>

                <div class="profile-lang-box">
                    <div class="profile-sidebar-subtitle">Ngôn ngữ giải bài</div>
                    <div class="profile-lang-list">
                        <div class="profile-lang-row">
                            <span class="profile-lang-name">
                                <span class="profile-lang-dot profile-lang-dot--cpp" aria-hidden="true"></span>
                                <span>C++17</span>
                            </span>
                            <span class="profile-lang-val"><asp:Literal ID="litCppCount" runat="server" Mode="Encode" Text="0" /> <span class="profile-lang-unit">bài</span></span>
                        </div>
                        <div class="profile-lang-row">
                            <span class="profile-lang-name">
                                <span class="profile-lang-dot profile-lang-dot--py" aria-hidden="true"></span>
                                <span>Python 3</span>
                            </span>
                            <span class="profile-lang-val"><asp:Literal ID="litPythonCount" runat="server" Mode="Encode" Text="0" /> <span class="profile-lang-unit">bài</span></span>
                        </div>
                        <div class="profile-lang-row">
                            <span class="profile-lang-name">
                                <span class="profile-lang-dot profile-lang-dot--cs" aria-hidden="true"></span>
                                <span>C#</span>
                            </span>
                            <span class="profile-lang-val"><asp:Literal ID="litCSharpCount" runat="server" Mode="Encode" Text="0" /> <span class="profile-lang-unit">bài</span></span>
                        </div>
                    </div>
                </div>

                <div class="profile-sidebar-divider"></div>

                <%-- T37 slot: algorithm skill tag breakdown --%>
                <div class="profile-skills-box" data-slot="t37-skills">
                    <div class="profile-sidebar-subtitle">Kỹ năng thuật toán</div>
                    <p class="profile-t37-hint">Thống kê kỹ năng theo chủ đề (Array, DP, Graph…) sẽ hiển thị sau khi hoàn thiện bảng xếp hạng &amp; thống kê nâng cao (T37).</p>
                </div>
            </aside>

            <%-- Right main column: segmented nav + progress bars + KPI/verdict + T31/T37 slot --%>
            <section class="profile-main-content" aria-labelledby="profileTitle">
                <nav class="profile-segmented-nav" aria-label="Điều hướng hồ sơ">
                    <a href="~/Account/Profile.aspx" runat="server" class="profile-segmented-btn is-active" aria-current="page">
                        <i data-lucide="layout-grid" aria-hidden="true"></i>
                        <span>Tổng quan</span>
                    </a>
                    <a href="~/Submissions/" runat="server" class="profile-segmented-btn">
                        <i data-lucide="history" aria-hidden="true"></i>
                        <span>Lịch sử nộp bài</span>
                    </a>
                    <a href="~/Account/ChangePassword.aspx" runat="server" class="profile-segmented-btn">
                        <i data-lucide="key-round" aria-hidden="true"></i>
                        <span>Đổi mật khẩu</span>
                    </a>
                </nav>

                <div class="profile-stack">
                    <%-- Card 1: Problem Solving Progress (Easy / Medium / Hard compact bars) --%>
                    <div class="profile-card">
                        <div class="profile-card-header">
                            <h2 class="profile-card-title">Tiến độ giải bài toán</h2>
                            <span class="profile-card-subtitle">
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

                    <%-- Card 2: Submission KPI + Verdict stacked bar --%>
                    <div class="profile-card">
                        <div class="profile-card-header">
                            <h2 class="profile-card-title">Tổng quan bài nộp</h2>
                            <span class="profile-card-subtitle">
                                Cách tính điểm: <strong>Easy +1 · Medium +2 · Hard +3</strong>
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

                    <%-- Card 3: Reserved slot for Recent Submissions (T31) & Advanced Stats / Rank (T37) --%>
                    <div class="profile-card" data-slot="t37-activity">
                        <div class="profile-card-header">
                            <h2 class="profile-card-title">Bài nộp gần đây &amp; Thống kê mở rộng</h2>
                            <a href="~/Problems/" runat="server" class="pf-card-action">
                                <span>Danh sách bài tập</span>
                                <i data-lucide="arrow-up-right" aria-hidden="true"></i>
                            </a>
                        </div>

                        <div class="pf-recent-empty">
                            <p>
                                Danh sách bài nộp gần đây (T31) cùng thứ hạng bảng xếp hạng &amp; thống kê kỹ năng theo tag (T37) sẽ được gắn trực tiếp vào khung này.
                            </p>
                            <a href="~/Problems/" runat="server" class="pf-empty-cta">
                                <i data-lucide="code-2" aria-hidden="true"></i>
                                <span>Bắt đầu luyện tập</span>
                            </a>
                        </div>
                    </div>
                </div>
            </section>
        </div>
    </div>
</asp:Content>
