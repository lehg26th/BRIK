<%@ Page Title="Bảng xếp hạng" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Leaderboard.aspx.cs" Inherits="BRIK.Leaderboard" %>
<%@ Import Namespace="System.Globalization" %>
<%@ Import Namespace="BRIK.Common" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/problems-list.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/leaderboard.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <nav class="brik-breadcrumb" aria-label="Đường dẫn">
        <ol class="brik-breadcrumb__list">
            <li><a href="~/" runat="server">Trang chủ</a></li>
            <li aria-current="page">Bảng xếp hạng</li>
        </ol>
    </nav>

    <div class="pl-header">
        <div>
            <h1 id="leaderboardTitle" class="page-title">Bảng xếp hạng</h1>
            <p class="page-lead">Bảng xếp hạng thành viên tích lũy điểm qua các bài tập đã Accepted.</p>
        </div>
    </div>

    <div class="pl-layout">
        <div class="pl-main card">
            <asp:Panel ID="pnlFilter" runat="server" DefaultButton="btnFilter" CssClass="pl-filters lb-filters" role="search" aria-label="Tìm kiếm và lọc bảng xếp hạng">
                <label class="pl-search">
                    <i data-lucide="search" class="pl-search__icon" aria-hidden="true"></i>
                    <span class="sr-only">Tìm theo tên người dùng</span>
                    <asp:TextBox ID="txtSearch" runat="server" CssClass="pl-search__input" MaxLength="50" ValidateRequestMode="Disabled" placeholder="Tìm theo tên người dùng..." />
                </label>
                <asp:Button ID="btnFilter" runat="server" Text="Lọc" CssClass="sr-only" OnClick="Filter_Click" />

                <div class="pl-filters__end">
                    <asp:Label runat="server" AssociatedControlID="ddlDifficulty" CssClass="sr-only">Độ khó</asp:Label>
                    <asp:DropDownList ID="ddlDifficulty" runat="server" CssClass="pl-select" AutoPostBack="true" OnSelectedIndexChanged="Filter_Click" aria-label="Lọc theo độ khó đã giải">
                        <asp:ListItem Value="" Text="Tất cả độ khó" />
                        <asp:ListItem Value="Hard" Text="Có bài Hard" />
                        <asp:ListItem Value="Medium" Text="Có bài Medium" />
                        <asp:ListItem Value="Easy" Text="Có bài Easy" />
                    </asp:DropDownList>

                    <asp:Label runat="server" AssociatedControlID="ddlSort" CssClass="sr-only">Sắp xếp</asp:Label>
                    <asp:DropDownList ID="ddlSort" runat="server" CssClass="pl-select" AutoPostBack="true" OnSelectedIndexChanged="Filter_Click" aria-label="Sắp xếp bảng xếp hạng">
                        <asp:ListItem Value="" Text="Theo hạng" />
                        <asp:ListItem Value="points" Text="Điểm cao nhất" />
                        <asp:ListItem Value="solved" Text="Số bài đã giải" />
                        <asp:ListItem Value="hard" Text="Nhiều bài Hard" />
                    </asp:DropDownList>

                    <span class="pl-filters__divider" aria-hidden="true"></span>

                    <a id="lnkMyRankQuick" runat="server" class="pl-icon-btn pl-icon-btn--accent" data-lb-jump="true" title="Đến hạng của tôi" aria-label="Đến hạng của tôi">
                        <i data-lucide="crosshair" class="pl-icon-btn__icon" aria-hidden="true"></i>
                    </a>
                    <a href="~/Leaderboard.aspx" runat="server" class="pl-icon-btn" data-lb-refresh="true" title="Đặt lại bộ lọc" aria-label="Đặt lại bộ lọc">
                        <i data-lucide="rotate-ccw" class="pl-icon-btn__icon" aria-hidden="true"></i>
                    </a>
                </div>
            </asp:Panel>

            <div class="pl-table-wrap">
                <asp:ListView ID="lvLeaderboard" runat="server"
                    ItemType="BRIK.Application.Leaderboard.LeaderboardEntryDto"
                    SelectMethod="GetLeaderboard"
                    EnableViewState="false">
                    <LayoutTemplate>
                        <table class="pl-table lb-table" id="lbTable">
                            <caption class="sr-only">Bảng xếp hạng người dùng theo điểm</caption>
                            <thead>
                                <tr>
                                    <th scope="col" class="lb-col-rank">Hạng</th>
                                    <th scope="col">Người dùng</th>
                                    <th scope="col" class="is-end lb-col-points">Điểm</th>
                                    <th scope="col" class="is-end lb-col-solved">Đã giải</th>
                                    <th scope="col" class="is-end lb-col-diffs">Phân loại</th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr runat="server" id="itemPlaceholder" />
                            </tbody>
                        </table>
                    </LayoutTemplate>
                    <ItemTemplate>
                        <tr id="rank-<%#: Item.Rank %>" class="lb-row">
                            <td class="lb-col-rank">
                                <span class="<%#: GetRankCssClass(Item.Rank) %>" aria-label="Hạng <%#: Item.Rank.ToString(CultureInfo.InvariantCulture) %>"><%#: Item.Rank.ToString(CultureInfo.InvariantCulture) %></span>
                            </td>
                            <td>
                                <div class="lb-user-cell">
                                    <div class="lb-user-avatar" aria-hidden="true"><%#: GetAvatarInitial(Item.UserName) %></div>
                                    <div class="lb-user-info">
                                        <span class="lb-user-name"><%#: Item.UserName %></span>
                                        <span class="lb-user-subname">@<%#: Item.UserName %></span>
                                    </div>
                                </div>
                            </td>
                            <td class="is-end lb-col-points"><%#: Item.TotalPoints.ToString("N0", CultureInfo.CurrentCulture) %></td>
                            <td class="is-end lb-col-solved"><%#: (Item.EasyCount + Item.MediumCount + Item.HardCount).ToString("N0", CultureInfo.CurrentCulture) %></td>
                            <td class="is-end lb-col-diffs">
                                <div class="lb-diff-chips">
                                    <span class="lb-diff-chip lb-diff-chip--easy" title="Easy: <%#: Item.EasyCount %>"><%#: Item.EasyCount %> E</span>
                                    <span class="lb-diff-chip lb-diff-chip--med" title="Medium: <%#: Item.MediumCount %>"><%#: Item.MediumCount %> M</span>
                                    <span class="lb-diff-chip lb-diff-chip--hard" title="Hard: <%#: Item.HardCount %>"><%#: Item.HardCount %> H</span>
                                </div>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <EmptyDataTemplate>
                        <div class="empty-state">
                            <i data-lucide="<%: HasActiveFilter ? "search-x" : "trophy" %>" class="empty-state__icon" aria-hidden="true"></i>
                            <p class="empty-state__title"><%: HasActiveFilter ? "Không tìm thấy người dùng phù hợp" : "Chưa có dữ liệu xếp hạng." %></p>
                            <p class="empty-state__desc"><%: HasActiveFilter ? "Thử thay đổi từ khóa tìm kiếm hoặc bộ lọc hiện tại." : "Bảng xếp hạng sẽ cập nhật khi có thành viên hoàn thành bài tập." %></p>
                            <div class="<%: HasActiveFilter ? "d-none" : "empty-state__action" %>">
                                <a href="<%: ResolveUrl("~/Problems/") %>" class="btn btn-primary btn--sm">Giải bài tập</a>
                            </div>
                        </div>
                    </EmptyDataTemplate>
                </asp:ListView>
            </div>

            <asp:PlaceHolder ID="phPager" runat="server">
                <div id="divPager" runat="server" class="pl-pager">
                    <nav aria-label="Phân trang bảng xếp hạng" class="pg">
                        <span class="pg__summary" aria-live="polite">
                            Hiển thị <b><asp:Literal ID="litPagerRange" runat="server" Mode="Encode" /></b> trong <b><asp:Literal ID="litPagerTotal" runat="server" Mode="Encode" /></b> người
                        </span>
                        <div class="pg__controls">
                            <span class="pg__size">
                                <asp:Label runat="server" AssociatedControlID="ddlPageSize" CssClass="pg__size-label">Mỗi trang</asp:Label>
                                <asp:DropDownList ID="ddlPageSize" runat="server" CssClass="pg__size-select" AutoPostBack="true" OnSelectedIndexChanged="ddlPageSize_SelectedIndexChanged">
                                    <asp:ListItem Value="10" Text="10" Selected="True" />
                                    <asp:ListItem Value="20" Text="20" />
                                    <asp:ListItem Value="50" Text="50" />
                                </asp:DropDownList>
                            </span>
                            <div id="divPagerButtons" runat="server" class="pg__buttons">
                                <asp:DataPager ID="pager" runat="server" PagedControlID="lvLeaderboard" PageSize="10" QueryStringField="page">
                                    <Fields>
                                        <asp:TemplatePagerField>
                                            <PagerTemplate>
                                                <asp:Literal ID="litPagerButtons" runat="server" Mode="PassThrough" EnableViewState="false" />
                                            </PagerTemplate>
                                        </asp:TemplatePagerField>
                                    </Fields>
                                </asp:DataPager>
                            </div>
                        </div>
                    </nav>
                </div>
            </asp:PlaceHolder>
        </div>

        <aside class="pl-aside" aria-label="Thông tin cá nhân và thống kê">
            <section class="card pl-panel" aria-labelledby="my-standing-title">
                <h2 id="my-standing-title" class="pl-panel__title">Vị trí của bạn</h2>

                <asp:PlaceHolder ID="phMyRankAuth" runat="server" Visible="false">
                    <div class="lb-my-header">
                        <div class="lb-my-avatar" aria-hidden="true"><asp:Literal ID="litMyAvatarInitial" runat="server" Mode="Encode" /></div>
                        <div class="lb-my-info">
                            <span class="lb-my-name"><asp:Literal ID="litMyName" runat="server" Mode="Encode" /></span>
                            <span class="lb-my-role"><asp:Literal ID="litMyRole" runat="server" Mode="Encode" /></span>
                        </div>
                    </div>
                    <div class="lb-my-stats-grid">
                        <div>
                            <div class="lb-my-stat-val"><asp:Literal ID="litMyRank" runat="server" Mode="Encode" /></div>
                            <div class="lb-my-stat-lbl">Hạng</div>
                        </div>
                        <div>
                            <div class="lb-my-stat-val"><asp:Literal ID="litMyPoints" runat="server" Mode="Encode" /></div>
                            <div class="lb-my-stat-lbl">Điểm</div>
                        </div>
                        <div>
                            <div class="lb-my-stat-val"><asp:Literal ID="litMySolved" runat="server" Mode="Encode" /></div>
                            <div class="lb-my-stat-lbl">Đã giải</div>
                        </div>
                    </div>
                    <a id="lnkMyRankCta" runat="server" href="~/Problems/" class="lb-action-btn">Giải thêm bài</a>
                </asp:PlaceHolder>

                <asp:PlaceHolder ID="phMyRankGuest" runat="server" Visible="false">
                    <div class="lb-guest-box">
                        <p class="lb-guest-text">Đăng nhập để theo dõi thứ hạng cá nhân và số điểm tích lũy của bạn.</p>
                        <a href="~/Account/Login.aspx?ReturnUrl=%2fLeaderboard.aspx" runat="server" class="lb-action-btn" data-auth-modal="login">Đăng nhập để xem hạng</a>
                    </div>
                </asp:PlaceHolder>
            </section>

            <section class="card pl-panel" aria-labelledby="scoring-title">
                <h2 id="scoring-title" class="pl-panel__title">Quy tắc tính điểm</h2>
                <ul class="lb-rules-list">
                    <li class="lb-rule-item">
                        <span class="lb-rule-label">
                            <span class="lb-rule-dot lb-rule-dot--easy" aria-hidden="true"></span>
                            <span>Bài Easy</span>
                        </span>
                        <span class="lb-rule-pts">1 điểm / bài</span>
                    </li>
                    <li class="lb-rule-item">
                        <span class="lb-rule-label">
                            <span class="lb-rule-dot lb-rule-dot--med" aria-hidden="true"></span>
                            <span>Bài Medium</span>
                        </span>
                        <span class="lb-rule-pts">2 điểm / bài</span>
                    </li>
                    <li class="lb-rule-item">
                        <span class="lb-rule-label">
                            <span class="lb-rule-dot lb-rule-dot--hard" aria-hidden="true"></span>
                            <span>Bài Hard</span>
                        </span>
                        <span class="lb-rule-pts">3 điểm / bài</span>
                    </li>
                </ul>
                <p class="lb-rule-hint">Mỗi bài chỉ tính 1 lần ở lần Accepted đầu tiên. Bằng điểm thì ai đạt điểm đó sớm hơn sẽ xếp trên.</p>
            </section>

            <section class="card pl-panel" aria-labelledby="community-stats-title">
                <h2 id="community-stats-title" class="pl-panel__title">Thống kê cộng đồng</h2>
                <ul class="lb-stats-list">
                    <li class="lb-stats-item">
                        <span>Người dùng xếp hạng</span>
                        <span class="lb-stats-val"><asp:Literal ID="litStatRankedUsers" runat="server" Mode="Encode" Text="0" /></span>
                    </li>
                    <li class="lb-stats-item">
                        <span>Lượt nộp đã chấm</span>
                        <span class="lb-stats-val"><asp:Literal ID="litStatSubmissions" runat="server" Mode="Encode" Text="0" /></span>
                    </li>
                    <li class="lb-stats-item">
                        <span>Tổng số bài tập</span>
                        <span class="lb-stats-val"><asp:Literal ID="litStatTotalProblems" runat="server" Mode="Encode" Text="0" /></span>
                    </li>
                </ul>
            </section>
        </aside>
    </div>

    <script>
        (function () {
            var highlightTimer = null;

            function highlightRankRow(rankNum) {
                if (!rankNum) {
                    return;
                }

                var row = document.getElementById('rank-' + rankNum);
                if (!row) {
                    return;
                }

                if (highlightTimer) {
                    window.clearTimeout(highlightTimer);
                }

                var previous = document.querySelectorAll('.lb-row--highlight');
                for (var i = 0; i < previous.length; i++) {
                    previous[i].classList.remove('lb-row--highlight');
                }

                row.classList.add('lb-row--highlight');

                var rect = row.getBoundingClientRect();
                var topSafe = 76;
                var bottomSafe = window.innerHeight - 28;
                if ((rect.top < topSafe || rect.bottom > bottomSafe) && typeof row.scrollIntoView === 'function') {
                    row.scrollIntoView({ behavior: 'smooth', block: 'nearest' });
                }

                highlightTimer = window.setTimeout(function () {
                    row.classList.remove('lb-row--highlight');
                    highlightTimer = null;
                }, 3500);

                showFoundRankToast(rankNum);
            }

            function showFoundRankToast(rankNum) {
                var pageNum = 1;
                if (typeof window.URLSearchParams === 'function') {
                    var parsed = parseInt(new window.URLSearchParams(window.location.search).get('page') || '1', 10);
                    if (!isNaN(parsed) && parsed > 0) {
                        pageNum = parsed;
                    }
                }

                var msg = 'Vị trí của bạn: Hạng #' + rankNum + ' (trang ' + pageNum + ').';
                var fire = function () {
                    if (window.BRIK && typeof window.BRIK.toast === 'function') {
                        window.BRIK.toast(msg, 'success');
                    }
                };
                if (window.BRIK && typeof window.BRIK.toast === 'function') {
                    fire();
                } else if (window.BRIK && typeof window.BRIK.onReady === 'function') {
                    window.BRIK.onReady(fire);
                }
            }

            function getRequestedHighlightRank() {
                if (typeof window.URLSearchParams === 'function') {
                    var params = new window.URLSearchParams(window.location.search);
                    var qRank = params.get('highlight');
                    if (qRank && /^\d+$/.test(qRank)) {
                        return qRank;
                    }
                }

                var hash = window.location.hash || '';
                if (hash.indexOf('#rank-') === 0) {
                    return hash.substring(6);
                }

                return null;
            }

            function consumeHighlightQuery() {
                var rank = getRequestedHighlightRank();
                if (!rank) {
                    return;
                }

                highlightRankRow(rank);

                if (typeof window.URLSearchParams === 'function' && window.history && typeof window.history.replaceState === 'function') {
                    var params = new window.URLSearchParams(window.location.search);
                    if (params.has('highlight')) {
                        params.delete('highlight');
                        var qs = params.toString();
                        var cleanUrl = window.location.pathname + (qs ? '?' + qs : '') + (window.location.hash || '');
                        window.history.replaceState(null, '', cleanUrl);
                    }
                }
            }

            document.addEventListener('DOMContentLoaded', function () {
                consumeHighlightQuery();

                var unrankedBtn = document.querySelector('[data-lb-unranked="true"]');
                if (unrankedBtn) {
                    unrankedBtn.addEventListener('click', function (e) {
                        e.preventDefault();
                        if (window.BRIK && typeof window.BRIK.toast === 'function') {
                            window.BRIK.toast('Tài khoản quản trị không nằm trong bảng xếp hạng.', 'info');
                        }
                    });
                }

                var quickRankBtn = document.querySelector('[data-lb-jump="true"]');
                if (quickRankBtn && !quickRankBtn.getAttribute('data-lb-unranked') && !quickRankBtn.getAttribute('data-auth-modal')) {
                    quickRankBtn.addEventListener('click', function (e) {
                        var targetRank = quickRankBtn.getAttribute('data-lb-target-rank');
                        if (targetRank && document.getElementById('rank-' + targetRank)) {
                            e.preventDefault();
                            highlightRankRow(targetRank);
                        }
                    });
                }
            });

            window.addEventListener('hashchange', consumeHighlightQuery);

            var REFRESH_KEY = 'brik-lb-refresh-toast';
            var REFRESH_MAX_AGE_MS = 15000;

            function showPendingRefreshToast() {
                var raw;
                try {
                    raw = window.sessionStorage.getItem(REFRESH_KEY);
                    if (raw) {
                        window.sessionStorage.removeItem(REFRESH_KEY);
                    }
                } catch (e) {
                    return;
                }
                if (!raw || !window.BRIK || typeof window.BRIK.toast !== 'function') {
                    return;
                }
                var at = parseInt(raw, 10);
                if (!isNaN(at) && (Date.now() - at) <= REFRESH_MAX_AGE_MS) {
                    window.BRIK.toast('Đã làm mới bảng xếp hạng.', 'success');
                }
            }

            if (window.BRIK && typeof window.BRIK.onReady === 'function') {
                window.BRIK.onReady(showPendingRefreshToast);
            } else {
                document.addEventListener('DOMContentLoaded', showPendingRefreshToast);
            }

            document.addEventListener('click', function (event) {
                var link = event.target && event.target.closest ? event.target.closest('[data-lb-refresh="true"]') : null;
                if (!link) {
                    return;
                }
                try {
                    window.sessionStorage.setItem(REFRESH_KEY, String(Date.now()));
                } catch (e) {
                }
            });

            window.addEventListener('pageshow', function (event) {
                if (event.persisted && window.BRIK && typeof window.BRIK.dismissToasts === 'function') {
                    window.BRIK.dismissToasts();
                }
            });
        })();
    </script>
</asp:Content>
