<%@ Page Title="Toàn bộ bài nộp" Language="C#" MasterPageFile="~/Admin/Admin.Master" AutoEventWireup="true" CodeBehind="Submissions.aspx.cs" Inherits="BRIK.Admin.Submissions" Async="true" %>
<%@ Import Namespace="System.Globalization" %>
<%@ Import Namespace="BRIK.Common" %>
<%@ Import Namespace="BRIK.Domain.Enums" %>

<asp:Content ContentPlaceHolderID="AdminHead" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/submissions-table.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminContent" runat="server">
    <div data-adm-page="submissions">
        <div class="adm-page-header">
            <div class="adm-page-title-wrap">
                <h1 class="adm-page-title">Toàn bộ bài nộp</h1>
                <p class="adm-page-sub">Theo dõi kết quả chấm bài, ngôn ngữ và mã nguồn của tất cả người dùng</p>
            </div>
        </div>

        <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="adm-alert adm-alert--danger" role="alert">
            <i data-lucide="circle-alert" class="adm-alert__icon" aria-hidden="true"></i>
            <span class="adm-alert__text"><asp:Literal ID="litError" runat="server" Mode="Encode" /></span>
            <button type="button" class="adm-alert__close" data-adm-alert-close="true" aria-label="Đóng thông báo" title="Đóng thông báo">
                <i data-lucide="x" aria-hidden="true"></i>
            </button>
        </asp:Panel>

        <div class="adm-toolbar">
            <div class="adm-toolbar__left">
                <div class="adm-search-wrap">
                    <i data-lucide="search" class="adm-search-icon" aria-hidden="true"></i>
                    <input
                        type="text"
                        id="txtSearchSubs"
                        class="adm-search-input"
                        placeholder="Tìm theo #ID, bài tập hoặc username"
                        aria-label="Tìm theo #ID, bài tập hoặc username" />
                </div>
                <button
                    type="button"
                    class="adm-refresh-btn"
                    data-adm-refresh="true"
                    title="Làm mới dữ liệu"
                    aria-label="Làm mới dữ liệu">
                    <i data-lucide="rotate-cw" aria-hidden="true"></i>
                </button>
            </div>

            <div class="adm-filter-group">
                <span class="adm-filter-select">
                    <i data-lucide="list-filter" class="adm-filter-select__icon" aria-hidden="true"></i>
                    <select id="selSubLang" class="adm-select" aria-label="Lọc theo ngôn ngữ">
                        <option value="">Tất cả ngôn ngữ</option>
                        <option value="CSharp">C#</option>
                        <option value="Cpp">C++</option>
                        <option value="Python">Python</option>
                    </select>
                </span>
                <span class="adm-filter-select">
                    <i data-lucide="list-filter" class="adm-filter-select__icon" aria-hidden="true"></i>
                    <select id="selSubVerdict" class="adm-select" aria-label="Lọc theo kết quả">
                        <option value="">Tất cả kết quả</option>
                        <option value="Accepted">Accepted</option>
                        <option value="WrongAnswer">Wrong Answer</option>
                        <option value="TimeLimitExceeded">Time Limit Exceeded</option>
                        <option value="MemoryLimitExceeded">Memory Limit Exceeded</option>
                        <option value="RuntimeError">Runtime Error</option>
                        <option value="CompilationError">Compilation Error</option>
                        <option value="InternalError">Internal Error</option>
                        <option value="Pending">Đang chờ / Đang chấm</option>
                    </select>
                </span>
                <span class="adm-filter-select">
                    <i data-lucide="list-filter" class="adm-filter-select__icon" aria-hidden="true"></i>
                    <select id="selSubKind" class="adm-select" aria-label="Lọc theo loại nộp">
                        <option value="">Tất cả loại</option>
                        <option value="Submit">Nộp bài</option>
                        <option value="Run">Chạy thử</option>
                    </select>
                </span>
                <span id="subCountBadge" class="adm-count-badge"></span>
            </div>
        </div>

        <div class="adm-table-wrap">
            <div class="adm-table-scroll">
                <asp:Repeater
                    ID="rptSubmissions"
                    runat="server"
                    EnableViewState="false"
                    ItemType="BRIK.Application.Admin.AdminSubmissionListItemDto">
                    <HeaderTemplate>
                        <table class="adm-table adm-sub-table" id="tblSubmissions">
                            <thead>
                                <tr>
                                    <th class="adm-col-center">#ID</th>
                                    <th>Bài tập</th>
                                    <th>Người dùng</th>
                                    <th>Loại</th>
                                    <th>Ngôn ngữ</th>
                                    <th>Kết quả</th>
                                    <th>Test cases</th>
                                    <th>Thời gian</th>
                                    <th>Thời điểm</th>
                                    <th style="text-align: right;">Thao tác</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr
                            class="adm-sub-row"
                            data-id="<%#: Item.Id %>"
                            data-title="<%#: (Item.ProblemTitle ?? string.Empty).ToLowerInvariant() %>"
                            data-user="<%#: (Item.UserName ?? string.Empty).ToLowerInvariant() %>"
                            data-lang="<%#: Item.Language %>"
                            data-verdict="<%#: GetVerdictFilterValue(Item) %>"
                            data-kind="<%#: Item.Kind %>">
                            <td class="adm-id-cell">#<%#: Item.Id.ToString(CultureInfo.InvariantCulture) %></td>
                            <td>
                                <a
                                    href="<%#: ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(Item.ProblemSlug ?? string.Empty)) %>"
                                    target="_blank"
                                    rel="noopener noreferrer"
                                    class="sub-prob-link"
                                    title="<%#: Item.ProblemTitle %>"><%#: Item.ProblemTitle %></a>
                            </td>
                            <td>
                                <span class="adm-sub-user" title="<%#: Item.UserName %>"><%#: Item.UserName %></span>
                            </td>
                            <td>
                                <span class="sub-kind-pill <%#: Item.Kind == SubmissionKind.Submit ? "sub-kind-pill--submit" : string.Empty %>">
                                    <%#: SubmissionDisplay.FormatKind(Item.Kind) %>
                                </span>
                            </td>
                            <td>
                                <span class="sub-lang-pill"><%#: SubmissionDisplay.FormatLanguage(Item.Language) %></span>
                            </td>
                            <td>
                                <span class="verdict-pill verdict--<%#: SubmissionDisplay.GetVerdictState(Item.Status, Item.Verdict) %>">
                                    <span class="verdict-dot" aria-hidden="true"></span>
                                    <span><%#: SubmissionDisplay.FormatVerdict(Item.Status, Item.Verdict) %></span>
                                </span>
                            </td>
                            <td>
                                <span class="sub-tests-val <%#: Item.Status == SubmissionStatus.Completed ? string.Empty : "sub-metric--empty" %>"><%#: SubmissionDisplay.FormatTestsPassed(Item.Status, Item.PassedTests) %><span class="sub-metric-muted"><%#: SubmissionDisplay.FormatTestsTotalSuffix(Item.Status, Item.TotalTests) %></span></span>
                            </td>
                            <td>
                                <span class="sub-runtime-val <%#: Item.RuntimeMs.HasValue ? string.Empty : "sub-metric--empty" %>"><%#: SubmissionDisplay.FormatRuntimeValue(Item.RuntimeMs) %><span class="sub-metric-muted"><%#: SubmissionDisplay.FormatRuntimeUnit(Item.RuntimeMs) %></span></span>
                            </td>
                            <td class="adm-date-cell">
                                <%#: SubmissionDisplay.FormatTimestamp(Item.CreatedAt) %>
                            </td>
                            <td style="text-align: right;">
                                <a
                                    href="<%#: ResolveUrl("~/Submissions/Detail.aspx?id=" + Item.Id.ToString(CultureInfo.InvariantCulture) + "&from=admin") %>"
                                    class="adm-btn-chip"
                                    title="Xem mã nguồn và chi tiết chấm bài">
                                    <i data-lucide="code-2" aria-hidden="true"></i>
                                    <span>Chi tiết</span>
                                </a>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
            </div>

            <asp:Panel ID="pnlNoSubmissions" runat="server" Visible="false" CssClass="adm-empty-state">
                <i data-lucide="inbox" class="adm-empty-state__icon" aria-hidden="true"></i>
                <h2 class="adm-empty-state__title">Chưa có bài nộp nào</h2>
                <p class="adm-empty-state__desc">Hệ thống chưa ghi nhận lượt nộp bài hay chạy thử nào.</p>
            </asp:Panel>

            <div id="subNoMatch" class="adm-empty-state" style="display: none;">
                <i data-lucide="search-x" class="adm-empty-state__icon" aria-hidden="true"></i>
                <h2 class="adm-empty-state__title">Không tìm thấy bài nộp phù hợp</h2>
                <p class="adm-empty-state__desc">Thử thay đổi từ khóa tìm kiếm hoặc bộ lọc hiện tại.</p>
            </div>

            <div id="subPager" class="adm-pager" style="display: none;"></div>
        </div>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminScripts" runat="server">
</asp:Content>
