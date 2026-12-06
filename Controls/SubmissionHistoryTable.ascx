<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="SubmissionHistoryTable.ascx.cs" Inherits="BRIK.Controls.SubmissionHistoryTable" %>
<%@ Import Namespace="System.Globalization" %>
<%@ Import Namespace="BRIK.Common" %>
<%@ Import Namespace="BRIK.Domain.Enums" %>

<asp:UpdatePanel ID="upHistory" runat="server" UpdateMode="Conditional">
    <ContentTemplate>
        <div class="sub-table-card js-subs-widget">
    <div class="sub-table-header-bar">
        <div>
            <h2 class="sub-table-header-title"><%: HeaderTitle %></h2>
            <asp:PlaceHolder ID="phSubtitle" runat="server" Visible="false">
                <p class="sub-table-header-sub"><asp:Literal ID="litHeaderSubtitle" runat="server" Mode="Encode" /></p>
            </asp:PlaceHolder>
        </div>
        <span class="sub-table-header-count brik-meta-badge" data-subs-count><%: SummaryText %></span>
    </div>

    <asp:Panel ID="pnlTableContent" runat="server">
        <div class="sub-filter-bar" role="search" aria-label="Lọc lịch sử nộp bài">
            <label class="sub-search">
                <i data-lucide="search" class="sub-search__icon" aria-hidden="true"></i>
                <span class="sr-only">Tìm theo tên bài</span>
                <input type="text" class="sub-search__input" data-subs-search maxlength="100" placeholder="Tìm theo tên bài" aria-label="Tìm theo tên bài" />
            </label>

            <div class="sub-filter-controls">
                <select class="pl-select" data-subs-verdict aria-label="Lọc theo kết quả">
                    <option value="">Tất cả kết quả</option>
                    <option value="ac">Accepted</option>
                    <option value="pending">Đang chờ chấm</option>
                    <option value="wa">Chưa đạt</option>
                </select>
                <select class="pl-select" data-subs-lang aria-label="Lọc theo ngôn ngữ">
                    <option value="">Tất cả ngôn ngữ</option>
                    <option value="CSharp">C#</option>
                    <option value="Cpp">C++</option>
                    <option value="Python">Python</option>
                </select>
                <select class="pl-select" data-subs-kind aria-label="Lọc theo loại nộp">
                    <option value="">Tất cả loại</option>
                    <option value="Submit">Nộp bài</option>
                    <option value="Run">Chạy thử</option>
                </select>
                <button id="btnRefresh" type="button" runat="server" causesvalidation="false" onserverclick="BtnRefresh_Click"
                    class="sub-filter-reset" data-subs-refresh="true" title="Làm mới lịch sử và bộ lọc" aria-label="Làm mới lịch sử và bộ lọc">
                    <i data-lucide="rotate-cw" aria-hidden="true"></i>
                </button>
            </div>
        </div>

        <div class="sub-table-responsive" data-subs-table-wrap>
            <table class="sub-table">
                <thead>
                    <tr>
                        <th class="col-id">Mã</th>
                        <th>Bài tập</th>
                        <th>Loại</th>
                        <th>Ngôn ngữ</th>
                        <th>Kết quả</th>
                        <th class="col-metric">Test cases</th>
                        <th class="col-metric">Thời gian</th>
                        <th>Thời điểm</th>
                        <th class="col-actions">Thao tác</th>
                    </tr>
                </thead>
                <tbody>
                    <asp:Repeater ID="rptSubmissions" runat="server"
                        ItemType="BRIK.Application.Submissions.UserSubmissionItemDto">
                        <ItemTemplate>
                            <tr class="sub-row"
                                data-subs-row
                                data-title="<%#: (Item.ProblemTitle ?? string.Empty).ToLowerInvariant() %>"
                                data-verdict="<%#: SubmissionDisplay.GetVerdictState(Item.Status, Item.Verdict) %>"
                                data-lang="<%#: Item.Language %>"
                                data-kind="<%#: Item.Kind %>">
                                <td class="col-id">#<%#: Item.Id.ToString(CultureInfo.InvariantCulture) %></td>
                                <td>
                                    <a href="<%#: ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(Item.ProblemSlug ?? string.Empty)) %>"
                                       class="sub-prob-link" title="<%#: Item.ProblemTitle %>">
                                        <%#: Item.ProblemTitle %>
                                    </a>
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
                                <td class="col-metric">
                                    <span class="sub-tests-val <%#: Item.Status == SubmissionStatus.Completed ? string.Empty : "sub-metric--empty" %>"><%#: SubmissionDisplay.FormatTestsPassed(Item.Status, Item.PassedTests) %><span class="sub-metric-muted"><%#: SubmissionDisplay.FormatTestsTotalSuffix(Item.Status, Item.TotalTests) %></span></span>
                                </td>
                                <td class="col-metric">
                                    <span class="sub-runtime-val <%#: Item.RuntimeMs.HasValue ? string.Empty : "sub-metric--empty" %>"><%#: SubmissionDisplay.FormatRuntimeValue(Item.RuntimeMs) %><span class="sub-metric-muted"><%#: SubmissionDisplay.FormatRuntimeUnit(Item.RuntimeMs) %></span></span>
                                </td>
                                <td>
                                    <span class="sub-date-val"><%#: SubmissionDisplay.FormatTimestamp(Item.CreatedAt) %></span>
                                </td>
                                <td class="col-actions">
                                    <a href="<%#: BuildDetailUrl(Item.Id) %>" class="subs-btn-view">
                                        <span>Chi tiết</span>
                                        <i data-lucide="chevron-right" aria-hidden="true"></i>
                                    </a>
                                </td>
                            </tr>
                        </ItemTemplate>
                    </asp:Repeater>
                </tbody>
            </table>
        </div>

        <div class="sub-no-match" data-subs-no-match hidden>
            <i data-lucide="search-x" class="sub-no-match__icon" aria-hidden="true"></i>
            <p class="sub-no-match__title">Không có bài nộp nào phù hợp.</p>
            <p class="sub-no-match__desc">Không tìm thấy bài nộp phù hợp với từ khóa hoặc bộ lọc hiện tại.</p>
        </div>

        <div class="sub-pager-wrap" data-subs-pager>
            <nav aria-label="Phân trang" class="pg">
                <span class="pg__summary" aria-live="polite">
                    Hiển thị <b data-subs-range>1–1</b> trên <b data-subs-total>0</b> bài nộp
                </span>
                <div class="pg__controls">
                    <span class="pg__size">
                        <span class="pg__size-label">Mỗi trang</span>
                        <select class="pg__size-select" data-subs-size aria-label="Số dòng mỗi trang">
                            <option value="10" selected="selected">10</option>
                            <option value="20">20</option>
                            <option value="50">50</option>
                        </select>
                    </span>
                    <div class="pg__buttons" data-subs-buttons></div>
                </div>
            </nav>
        </div>
    </asp:Panel>

    <asp:Panel ID="pnlEmpty" runat="server" Visible="false" CssClass="sub-empty-state">
        <i data-lucide="code-2" class="sub-empty-state__icon" aria-hidden="true"></i>
        <h3 class="sub-empty-state__title">Chưa có bài nộp nào</h3>
        <p class="sub-empty-state__desc"><asp:Literal ID="litEmptyDescription" runat="server" Mode="Encode" /></p>
        <a href="~/Problems/" runat="server" class="sub-empty-cta">
            <span>Khám phá danh sách bài tập</span>
            <i data-lucide="arrow-up-right" aria-hidden="true"></i>
        </a>
    </asp:Panel>
        </div>
    </ContentTemplate>
    <Triggers>
        <asp:AsyncPostBackTrigger ControlID="btnRefresh" EventName="ServerClick" />
    </Triggers>
</asp:UpdatePanel>
