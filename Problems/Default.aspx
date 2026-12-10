<%@ Page Title="Bài tập" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Default.aspx.cs" Inherits="BRIK.Problems.Default" %>
<%@ Import Namespace="BRIK.Common" %>
<%@ Register Src="~/Controls/DifficultyBadge.ascx" TagPrefix="uc" TagName="DifficultyBadge" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/problems-list.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <nav class="brik-breadcrumb" aria-label="Đường dẫn">
        <ol class="brik-breadcrumb__list">
            <li><a href="~/" runat="server">Trang chủ</a></li>
            <li aria-current="page">Bài tập</li>
        </ol>
    </nav>

    <header class="pl-header">
        <div>
            <h1 id="problemsTitle" class="page-title">Danh sách bài tập</h1>
            <p class="page-lead">Chọn bài phù hợp theo độ khó, chủ đề hoặc từ khóa để luyện tập.</p>
        </div>
        <p class="pl-summary">
            <asp:Literal ID="litSummary" runat="server" Mode="Encode" />
        </p>
    </header>

    <div class="pl-layout">
        <div class="pl-main card">
            <div class="pl-tag-bar">
                <a id="lnkAllQuickTag" runat="server" class="pl-quick-tag">Tất cả</a>
                <asp:Repeater ID="rptQuickTags" runat="server" EnableViewState="false" ItemType="BRIK.Problems.TagBadgeItem">
                    <ItemTemplate>
                        <a class='<%# "pl-quick-tag" + (IsTagActive(Item.Name) ? " is-active" : "") %>'
                           href='<%#: TopicToggleUrl(Item.Name) %>'>
                            <%#: Item.Name %>
                            <span class="pl-quick-tag__count"><%#: Item.Count %></span>
                        </a>
                    </ItemTemplate>
                </asp:Repeater>
            </div>

            <asp:Panel ID="pnlFilter" runat="server" DefaultButton="btnFilter" CssClass="pl-filters" role="search" aria-label="Lọc bài tập">
                <label class="pl-search">
                    <i data-lucide="search" class="pl-search__icon" aria-hidden="true"></i>
                    <span class="sr-only">Tìm theo tiêu đề</span>
                    <asp:TextBox ID="txtSearch" runat="server" CssClass="pl-search__input" MaxLength="100" ValidateRequestMode="Disabled" placeholder="Tìm theo tiêu đề" />
                </label>
                <asp:Button ID="btnFilter" runat="server" Text="Lọc" CssClass="sr-only" OnClick="Filter_Click" />

                <div class="pl-pills" role="group" aria-label="Độ khó">
                    <asp:LinkButton ID="btnDiffAll" runat="server" CssClass="pl-pill" CommandArgument="" OnCommand="Difficulty_Command" Text="Tất cả" />
                    <asp:LinkButton ID="btnDiffEasy" runat="server" CssClass="pl-pill" CommandArgument="Easy" OnCommand="Difficulty_Command" Text="Easy" />
                    <asp:LinkButton ID="btnDiffMedium" runat="server" CssClass="pl-pill" CommandArgument="Medium" OnCommand="Difficulty_Command" Text="Medium" />
                    <asp:LinkButton ID="btnDiffHard" runat="server" CssClass="pl-pill" CommandArgument="Hard" OnCommand="Difficulty_Command" Text="Hard" />
                </div>

                <div class="pl-filters__end">
                    <asp:Label runat="server" AssociatedControlID="ddlTag" CssClass="sr-only">Tag</asp:Label>
                    <asp:DropDownList ID="ddlTag" runat="server" CssClass="pl-select" AutoPostBack="true" OnSelectedIndexChanged="Filter_Click">
                        <asp:ListItem Value="" Text="Tất cả tag" />
                    </asp:DropDownList>

                    <asp:Label runat="server" AssociatedControlID="ddlStatus" CssClass="sr-only">Trạng thái</asp:Label>
                    <asp:DropDownList ID="ddlStatus" runat="server" CssClass="pl-select" AutoPostBack="true" OnSelectedIndexChanged="Filter_Click">
                        <asp:ListItem Value="" Text="Trạng thái" />
                        <asp:ListItem Value="Solved" Text="Đã giải" />
                        <asp:ListItem Value="Attempted" Text="Đã thử" />
                        <asp:ListItem Value="None" Text="Chưa thử" />
                    </asp:DropDownList>

                    <span class="pl-filters__divider" aria-hidden="true"></span>

                    <asp:LinkButton ID="btnPickOne" runat="server" CssClass="pl-icon-btn pl-icon-btn--accent" OnClick="btnPickOne_Click" OnPreRender="btnPickOne_PreRender" ToolTip="Chọn ngẫu nhiên 1 bài" aria-label="Chọn ngẫu nhiên 1 bài">
                        <i data-lucide="shuffle" class="pl-icon-btn__icon pl-icon-btn__icon--default" aria-hidden="true"></i>
                        <i data-lucide="loader-circle" class="pl-icon-btn__icon pl-icon-btn__icon--spinner icon-spin" aria-hidden="true"></i>
                        <span class="sr-only">Chọn ngẫu nhiên 1 bài</span>
                    </asp:LinkButton>
                    <a href="~/Problems/Default.aspx" runat="server" class="pl-icon-btn" title="Xóa bộ lọc" aria-label="Xóa bộ lọc" data-pl-refresh="true">
                        <i data-lucide="rotate-ccw" class="pl-icon-btn__icon" aria-hidden="true"></i>
                    </a>
                </div>
            </asp:Panel>

            <div class="pl-table-wrap">
                <asp:ListView ID="lvProblems" runat="server"
                    ItemType="BRIK.Application.Problems.ProblemListItemDto"
                    SelectMethod="GetProblems"
                    EnableViewState="false">
                    <LayoutTemplate>
                        <table class="pl-table">
                            <caption class="sr-only">Danh sách bài tập</caption>
                            <thead>
                                <tr>
                                    <th scope="col" class="pl-col-status">Trạng thái</th>
                                    <th scope="col">Tiêu đề</th>
                                    <th scope="col">Tag</th>
                                    <th scope="col" class="is-end">Tỉ lệ AC</th>
                                    <th scope="col" class="is-end">Độ khó</th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr runat="server" id="itemPlaceholder" />
                            </tbody>
                        </table>
                    </LayoutTemplate>
                    <ItemTemplate>
                        <tr>
                            <td class="pl-cell-status"><%# StatusIcon(Item.IsSolved, Item.IsAttempted) %></td>
                            <td>
                                <a class="pl-title"
                                   href="<%#: ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(Item.Slug ?? string.Empty)) %>">
                                    <%#: Item.Id %>. <%#: Item.Title %>
                                </a>
                                <span class="pl-slug"><%#: Item.Slug %></span>
                            </td>
                            <td class="pl-tags"><%# RenderTags(Item.Tags) %></td>
                            <td class="pl-ac is-end"><%#: Item.AcceptanceRate.ToString("0.#%") %></td>
                            <td class="is-end">
                                <uc:DifficultyBadge ID="ucDifficulty" runat="server" Difficulty="<%# Item.Difficulty %>" />
                            </td>
                        </tr>
                    </ItemTemplate>
                    <EmptyDataTemplate>
                        <div class="empty-state">
                            <i data-lucide="search-x" class="empty-state__icon" aria-hidden="true"></i>
                            <p class="empty-state__title">Không có bài nào.</p>
                            <p class="empty-state__desc">Không tìm thấy bài tập phù hợp với bộ lọc hiện tại.</p>
                        </div>
                    </EmptyDataTemplate>
                </asp:ListView>
            </div>

            <div class="pl-skeleton" data-pl-skeleton="true" hidden="hidden" aria-hidden="true">
                <table class="pl-table">
                    <thead>
                        <tr>
                            <th class="pl-col-status">Trạng thái</th>
                            <th>Tiêu đề</th>
                            <th>Tag</th>
                            <th class="is-end">Tỉ lệ AC</th>
                            <th class="is-end">Độ khó</th>
                        </tr>
                    </thead>
                    <tbody>
                        <tr>
                            <td class="pl-cell-status"><span class="brik-skel brik-skel--dot"></span></td>
                            <td><span class="brik-skel pl-skel-title"></span><span class="brik-skel pl-skel-slug"></span></td>
                            <td><span class="brik-skel pl-skel-tags"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-ac"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-badge"></span></td>
                        </tr>
                        <tr>
                            <td class="pl-cell-status"><span class="brik-skel brik-skel--dot"></span></td>
                            <td><span class="brik-skel pl-skel-title"></span><span class="brik-skel pl-skel-slug"></span></td>
                            <td><span class="brik-skel pl-skel-tags"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-ac"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-badge"></span></td>
                        </tr>
                        <tr>
                            <td class="pl-cell-status"><span class="brik-skel brik-skel--dot"></span></td>
                            <td><span class="brik-skel pl-skel-title"></span><span class="brik-skel pl-skel-slug"></span></td>
                            <td><span class="brik-skel pl-skel-tags"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-ac"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-badge"></span></td>
                        </tr>
                        <tr>
                            <td class="pl-cell-status"><span class="brik-skel brik-skel--dot"></span></td>
                            <td><span class="brik-skel pl-skel-title"></span><span class="brik-skel pl-skel-slug"></span></td>
                            <td><span class="brik-skel pl-skel-tags"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-ac"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-badge"></span></td>
                        </tr>
                        <tr>
                            <td class="pl-cell-status"><span class="brik-skel brik-skel--dot"></span></td>
                            <td><span class="brik-skel pl-skel-title"></span><span class="brik-skel pl-skel-slug"></span></td>
                            <td><span class="brik-skel pl-skel-tags"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-ac"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-badge"></span></td>
                        </tr>
                        <tr>
                            <td class="pl-cell-status"><span class="brik-skel brik-skel--dot"></span></td>
                            <td><span class="brik-skel pl-skel-title"></span><span class="brik-skel pl-skel-slug"></span></td>
                            <td><span class="brik-skel pl-skel-tags"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-ac"></span></td>
                            <td class="is-end"><span class="brik-skel pl-skel-badge"></span></td>
                        </tr>
                    </tbody>
                </table>
            </div>

            <asp:PlaceHolder ID="phPager" runat="server">
                <div id="divPager" runat="server" class="pl-pager">
                    <nav aria-label="Phân trang" class="pg">
                        <span class="pg__summary" aria-live="polite">
                            Hiển thị <b><asp:Literal ID="litPagerRange" runat="server" Mode="Encode" /></b> trên <b><asp:Literal ID="litPagerTotal" runat="server" Mode="Encode" /></b> bài tập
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
                                <asp:DataPager ID="pager" runat="server" PagedControlID="lvProblems" PageSize="10" QueryStringField="page">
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

        <aside class="pl-aside" aria-label="Tiến độ và chủ đề">
            <section class="card pl-panel" aria-labelledby="progress-title">
                <h2 id="progress-title" class="pl-panel__title">Tiến độ của bạn</h2>
                <p class="pl-progress__total">
                    <span class="pl-progress__num"><asp:Literal ID="litSolved" runat="server" Mode="Encode" /></span>
                    <span class="pl-progress__of"><asp:Literal ID="litSolvedOf" runat="server" Mode="Encode" /></span>
                </p>
                <p class="pl-progress__meta"><asp:Literal ID="litProgressMeta" runat="server" Mode="Encode" /></p>
                <ul class="pl-bars">
                    <asp:Repeater ID="rptProgress" runat="server" EnableViewState="false" ItemType="BRIK.Problems.DifficultyProgressItem">
                        <ItemTemplate>
                            <li class="pl-bar pl-bar--<%#: Item.CssKey %>">
                                <div class="pl-bar__head">
                                    <span class="pl-bar__name"><%#: Item.Label %></span>
                                    <span class="pl-bar__count"><%#: Item.Solved %> / <%#: Item.Total %></span>
                                </div>
                                <div class="pl-bar__track" aria-hidden="true">
                                    <span class="pl-bar__fill" style="width: <%#: Item.PercentWidth %>"></span>
                                </div>
                            </li>
                        </ItemTemplate>
                    </asp:Repeater>
                </ul>
            </section>

            <section class="card pl-panel" aria-labelledby="topics-title">
                <div class="pl-panel__head">
                    <h2 id="topics-title" class="pl-panel__title">Chủ đề</h2>
                    <span id="spnTopicCount" runat="server" class="pl-panel__meta">
                        <asp:Literal ID="litTopicCount" runat="server" Mode="Encode" />
                    </span>
                    <a id="lnkClearTopic" runat="server" class="pl-panel__action" visible="false">
                        <i data-lucide="x" class="pl-panel__action-icon" aria-hidden="true"></i>
                        <span>Xóa lọc</span>
                    </a>
                </div>
                <ul class="pl-topics">
                    <asp:Repeater ID="rptTopics" runat="server" EnableViewState="false" ItemType="BRIK.Problems.TagBadgeItem">
                        <ItemTemplate>
                            <li>
                                <a class='<%# "pl-topic" + (IsTagActive(Item.Name) ? " is-active" : "") %>'
                                   href='<%#: TopicToggleUrl(Item.Name) %>'><%#: Item.Name %><span class="pl-topic__count"><%#: Item.Count %></span></a>
                            </li>
                        </ItemTemplate>
                    </asp:Repeater>
                </ul>
            </section>
        </aside>
    </div>
</asp:Content>
<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <script>
        (function () {
            var btn = document.getElementById('<%: btnPickOne.ClientID %>');
            if (!btn) return;

            function toast(attribute, type) {
                var message = btn.getAttribute(attribute);
                if (message && window.BRIK && typeof window.BRIK.toast === 'function') {
                    window.BRIK.toast(message, type);
                }
            }

            btn.addEventListener('click', function (event) {
                if (btn.classList.contains('is-loading')) {
                    event.preventDefault();
                    return;
                }
                if (!document.querySelector('.pl-table')) {
                    event.preventDefault();
                    toast('data-toast-empty', 'warning');
                    return;
                }
                btn.classList.add('is-loading');
                btn.setAttribute('aria-busy', 'true');
                toast('data-toast-picking', 'info');
            });

            window.addEventListener('pageshow', function (event) {
                btn.classList.remove('is-loading');
                btn.removeAttribute('aria-busy');
                if (event.persisted && window.BRIK && typeof window.BRIK.dismissToasts === 'function') {
                    window.BRIK.dismissToasts();
                }
            });
        })();

        (function () {
            var KEY = 'brik-pl-refresh-toast';
            var MAX_AGE_MS = 15000;

            function showPendingToast() {
                var raw;
                try {
                    raw = window.sessionStorage.getItem(KEY);
                    if (raw) window.sessionStorage.removeItem(KEY);
                } catch (e) {
                    return;
                }
                if (!raw || !window.BRIK || typeof window.BRIK.toast !== 'function') return;
                var at = parseInt(raw, 10);
                if (!isNaN(at) && (Date.now() - at) <= MAX_AGE_MS) {
                    window.BRIK.toast('Đã làm mới danh sách bài tập.', 'success');
                }
            }

            if (window.BRIK && typeof window.BRIK.onReady === 'function') {
                window.BRIK.onReady(showPendingToast);
            } else {
                document.addEventListener('DOMContentLoaded', showPendingToast);
            }

            document.addEventListener('click', function (event) {
                var link = event.target && event.target.closest ? event.target.closest('[data-pl-refresh="true"]') : null;
                if (!link) return;
                try {
                    window.sessionStorage.setItem(KEY, String(Date.now()));
                } catch (e) {
                }
            });
        })();

        (function () {
            var input = document.getElementById('<%: txtSearch.ClientID %>');
            if (!input || typeof window.fetch !== 'function' || typeof window.DOMParser !== 'function') return;

            var DEBOUNCE_MS = 280;
            var SKELETON_DELAY_MS = 150;
            var skeleton = document.querySelector('[data-pl-skeleton="true"]');
            var skeletonTimer = null;
            var timerId = null;
            var isComposing = false;
            var activeController = null;
            var requestSeq = 0;
            var lastQuery = (input.value || '').trim();

            function buildSearchUrl(query) {
                var params = new window.URLSearchParams(window.location.search);
                if (query) {
                    params.set('q', query);
                } else {
                    params.delete('q');
                }
                params.delete('page');
                var qs = params.toString();
                return window.location.pathname + (qs ? '?' + qs : '');
            }

            function swapNode(cur, next) {
                if (cur && next && cur.parentNode) {
                    cur.parentNode.replaceChild(document.importNode(next, true), cur);
                }
            }

            function showSkeleton() {
                skeletonTimer = null;
                var wrap = document.querySelector('.pl-table-wrap');
                if (!skeleton || !wrap) return;
                wrap.hidden = true;
                skeleton.hidden = false;
            }

            function hideSkeleton() {
                if (skeletonTimer) {
                    window.clearTimeout(skeletonTimer);
                    skeletonTimer = null;
                }
                if (!skeleton) return;
                skeleton.hidden = true;
                var wrap = document.querySelector('.pl-table-wrap');
                if (wrap) wrap.hidden = false;
            }

            function syncPager(mainEl, nextDoc) {
                var curPager = mainEl ? mainEl.querySelector('.pl-pager') : null;
                var nextPager = nextDoc.querySelector('.pl-pager');
                if (!curPager) return;

                var visible = Boolean(nextPager && !nextPager.hasAttribute('hidden'));
                curPager.hidden = !visible;
                if (visible) {
                    swapNode(curPager.querySelector('.pg__summary'), nextPager.querySelector('.pg__summary'));
                    swapNode(curPager.querySelector('.pg__buttons'), nextPager.querySelector('.pg__buttons'));
                }
            }

            function runSearch(query) {
                if (query === lastQuery) return;
                if (activeController) {
                    activeController.abort();
                }

                var mySeq = ++requestSeq;
                var controller = typeof window.AbortController === 'function' ? new window.AbortController() : null;
                activeController = controller;
                var targetUrl = buildSearchUrl(query);
                var tableWrap = document.querySelector('.pl-table-wrap');
                if (tableWrap) tableWrap.setAttribute('aria-busy', 'true');
                if (skeletonTimer) window.clearTimeout(skeletonTimer);
                skeletonTimer = window.setTimeout(showSkeleton, SKELETON_DELAY_MS);

                window.fetch(targetUrl, {
                    credentials: 'same-origin',
                    signal: controller ? controller.signal : undefined
                }).then(function (res) {
                    if (!res.ok) throw new Error('HTTP ' + res.status);
                    return res.text();
                }).then(function (html) {
                    if (mySeq !== requestSeq) return;
                    var doc = new window.DOMParser().parseFromString(html, 'text/html');
                    var nextTableWrap = doc.querySelector('.pl-table-wrap');
                    if (!nextTableWrap) return;

                    lastQuery = query;
                    var mainEl = document.querySelector('.pl-main');
                    swapNode(document.querySelector('.pl-summary'), doc.querySelector('.pl-summary'));
                    swapNode(document.querySelector('.pl-tag-bar'), doc.querySelector('.pl-tag-bar'));
                    swapNode(tableWrap, nextTableWrap);
                    syncPager(mainEl, doc);
                    swapNode(document.querySelector('.pl-aside [aria-labelledby="topics-title"]'), doc.querySelector('.pl-aside [aria-labelledby="topics-title"]'));

                    if (window.history && typeof window.history.replaceState === 'function') {
                        window.history.replaceState(null, '', targetUrl);
                    }
                    var form = document.getElementById('MainForm');
                    if (form) form.action = targetUrl;

                    if (window.BRIK && typeof window.BRIK.renderIcons === 'function') {
                        window.BRIK.renderIcons();
                    }
                }).catch(function (err) {
                    if (err && err.name === 'AbortError') return;
                }).finally(function () {
                    if (mySeq === requestSeq) {
                        activeController = null;
                        hideSkeleton();
                        var curWrap = document.querySelector('.pl-table-wrap');
                        if (curWrap) curWrap.removeAttribute('aria-busy');
                    }
                });
            }

            function scheduleSearch() {
                if (timerId) window.clearTimeout(timerId);
                timerId = window.setTimeout(function () {
                    timerId = null;
                    runSearch((input.value || '').trim());
                }, DEBOUNCE_MS);
            }

            input.addEventListener('compositionstart', function () {
                isComposing = true;
            });
            input.addEventListener('compositionend', function () {
                isComposing = false;
                scheduleSearch();
            });
            input.addEventListener('input', function () {
                if (!isComposing) {
                    scheduleSearch();
                }
            });
            input.addEventListener('keydown', function (event) {
                if (event.key === 'Enter' || event.keyCode === 13) {
                    event.preventDefault();
                    if (timerId) {
                        window.clearTimeout(timerId);
                        timerId = null;
                    }
                    runSearch((input.value || '').trim());
                }
            });
        })();
    </script>
</asp:Content>
