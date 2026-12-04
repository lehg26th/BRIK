<%@ Page Title="Hồ sơ cá nhân" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Profile.aspx.cs" Inherits="BRIK.Account.Profile" %>
<%@ Import Namespace="BRIK.Common" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/account-profile.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="brik-profile-page" aria-labelledby="profileTitle">
        <header class="brik-profile-header">
            <h1 id="profileTitle" class="brik-profile-title">Hồ sơ cá nhân</h1>
            <p class="brik-profile-lead">Thông tin tài khoản và tiến độ giải bài tập của riêng bạn.</p>
        </header>

        <div class="brik-profile-grid">
            <aside class="brik-profile-card" aria-label="Thông tin tài khoản">
                <div class="brik-profile-identity">
                    <span class="brik-profile-avatar" aria-hidden="true"><asp:Literal ID="litAvatarInitial" runat="server" Mode="Encode" /></span>
                    <div>
                        <h2 class="brik-profile-name"><asp:Literal ID="litUserName" runat="server" Mode="Encode" /></h2>
                        <div class="brik-profile-email"><asp:Literal ID="litEmail" runat="server" Mode="Encode" /></div>
                        <span class="brik-profile-role-badge"><asp:Literal ID="litRole" runat="server" Mode="Encode" /></span>
                    </div>
                </div>

                <dl class="brik-profile-meta">
                    <div class="brik-profile-meta__row">
                        <dt class="brik-profile-meta__label">Ngày tham gia</dt>
                        <dd class="brik-profile-meta__value mb-0"><asp:Literal ID="litCreatedAt" runat="server" Mode="Encode" /></dd>
                    </div>
                    <div class="brik-profile-meta__row">
                        <dt class="brik-profile-meta__label">Tổng bài nộp (Submit)</dt>
                        <dd class="brik-profile-meta__value mb-0"><asp:Literal ID="litTotalSubmissions" runat="server" Mode="Encode" /></dd>
                    </div>
                    <div class="brik-profile-meta__row">
                        <dt class="brik-profile-meta__label">Bài nộp đạt AC</dt>
                        <dd class="brik-profile-meta__value mb-0"><asp:Literal ID="litAcceptedSubmissions" runat="server" Mode="Encode" /></dd>
                    </div>
                </dl>

                <div class="brik-profile-actions">
                    <a class="brik-profile-action brik-profile-action--primary" href="~/Account/ChangePassword.aspx" runat="server">
                        <i data-lucide="key-round" aria-hidden="true"></i>
                        <span>Đổi mật khẩu</span>
                    </a>
                    <a class="brik-profile-action brik-profile-action--secondary" href="~/Problems/" runat="server">
                        <i data-lucide="code-2" aria-hidden="true"></i>
                        <span>Luyện bài tập</span>
                    </a>
                </div>
            </aside>

            <div class="brik-profile-main">
                <div class="brik-profile-kpis">
                    <div class="brik-kpi-card">
                        <div class="brik-kpi-card__label">Tổng điểm</div>
                        <div class="brik-kpi-card__value"><asp:Literal ID="litTotalPoints" runat="server" Mode="Encode" /></div>
                        <div class="brik-kpi-card__sub">Easy +1 · Medium +2 · Hard +3</div>
                    </div>
                    <div class="brik-kpi-card">
                        <div class="brik-kpi-card__label">Số bài đã giải</div>
                        <div class="brik-kpi-card__value"><asp:Literal ID="litSolvedTotal" runat="server" Mode="Encode" /></div>
                        <div class="brik-kpi-card__sub">trên tổng <asp:Literal ID="litTotalProblems" runat="server" Mode="Encode" /> bài công khai</div>
                    </div>
                    <div class="brik-kpi-card">
                        <div class="brik-kpi-card__label">Tỉ lệ AC cá nhân</div>
                        <div class="brik-kpi-card__value"><asp:Literal ID="litAcceptanceRate" runat="server" Mode="Encode" /></div>
                        <div class="brik-kpi-card__sub">Chỉ tính bài Submit đã chấm</div>
                    </div>
                </div>

                <div class="brik-profile-card">
                    <h2 class="brik-profile-section-title">Tiến độ theo độ khó</h2>
                    <div class="brik-diff-progress">
                        <div class="brik-diff-row">
                            <div class="brik-diff-row__head">
                                <span class="brik-diff-row__name brik-diff-row__name--easy">Easy (+1 điểm)</span>
                                <span class="brik-diff-row__count">
                                    <strong><asp:Literal ID="litEasySolved" runat="server" Mode="Encode" /></strong> / <asp:Literal ID="litEasyTotal" runat="server" Mode="Encode" />
                                </span>
                            </div>
                            <div class="brik-progress-track">
                                <div id="barEasy" runat="server" class="brik-progress-bar brik-progress-bar--easy"></div>
                            </div>
                        </div>

                        <div class="brik-diff-row">
                            <div class="brik-diff-row__head">
                                <span class="brik-diff-row__name brik-diff-row__name--medium">Medium (+2 điểm)</span>
                                <span class="brik-diff-row__count">
                                    <strong><asp:Literal ID="litMediumSolved" runat="server" Mode="Encode" /></strong> / <asp:Literal ID="litMediumTotal" runat="server" Mode="Encode" />
                                </span>
                            </div>
                            <div class="brik-progress-track">
                                <div id="barMedium" runat="server" class="brik-progress-bar brik-progress-bar--medium"></div>
                            </div>
                        </div>

                        <div class="brik-diff-row">
                            <div class="brik-diff-row__head">
                                <span class="brik-diff-row__name brik-diff-row__name--hard">Hard (+3 điểm)</span>
                                <span class="brik-diff-row__count">
                                    <strong><asp:Literal ID="litHardSolved" runat="server" Mode="Encode" /></strong> / <asp:Literal ID="litHardTotal" runat="server" Mode="Encode" />
                                </span>
                            </div>
                            <div class="brik-progress-track">
                                <div id="barHard" runat="server" class="brik-progress-bar brik-progress-bar--hard"></div>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    </section>
</asp:Content>
