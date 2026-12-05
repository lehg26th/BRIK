<%@ Page Title="Lịch sử nộp bài" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Default.aspx.cs" Inherits="BRIK.Submissions.Default" %>
<%@ Import Namespace="System.Globalization" %>
<%@ Import Namespace="BRIK.Common" %>
<%@ Import Namespace="BRIK.Domain.Enums" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/breadcrumb.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/submissions-list.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="subs-page">
        <nav class="brik-breadcrumb" aria-label="Đường dẫn">
            <ol class="brik-breadcrumb__list">
                <li><a href="~/" runat="server">Trang chủ</a></li>
                <li aria-current="page">Lịch sử nộp bài</li>
            </ol>
        </nav>

        <div class="subs-hero-header">
            <h1 class="subs-hero-title">Nhật ký và kết quả chấm code</h1>
            <p class="subs-hero-sub">Theo dõi toàn bộ quá trình nộp bài, trạng thái phán quyết từ hệ thống chấm tự động và hiệu suất thuật toán của bạn.</p>
        </div>

        <div class="subs-stats-grid">
            <div class="subs-stat-card">
                <div class="subs-stat-icon-wrap">
                    <i data-lucide="layers" aria-hidden="true"></i>
                </div>
                <div class="subs-stat-body">
                    <span class="subs-stat-label">Tổng bài nộp</span>
                    <span class="subs-stat-val"><%: TotalSubmissions %></span>
                </div>
            </div>

            <div class="subs-stat-card">
                <div class="subs-stat-icon-wrap subs-stat-icon-wrap--ac">
                    <i data-lucide="check-circle-2" aria-hidden="true"></i>
                </div>
                <div class="subs-stat-body">
                    <span class="subs-stat-label">Lời giải Accepted</span>
                    <span class="subs-stat-val subs-stat-val--ac"><%: AcceptedSubmissions %></span>
                </div>
            </div>

            <div class="subs-stat-card">
                <div class="subs-stat-icon-wrap subs-stat-icon-wrap--rate">
                    <i data-lucide="percent" aria-hidden="true"></i>
                </div>
                <div class="subs-stat-body">
                    <span class="subs-stat-label">Tỉ lệ chính xác</span>
                    <span class="subs-stat-val subs-stat-val--rate"><%: AcceptanceRate %></span>
                </div>
            </div>
        </div>

        <div class="subs-card">
            <div class="subs-card-header">
                <h2 class="subs-card-title">
                    <i data-lucide="history" aria-hidden="true"></i>
                    <span>Danh sách bài nộp gần đây</span>
                </h2>
                <span class="subs-card-count"><%: CardSummaryText %></span>
            </div>

            <asp:Repeater ID="rptSubmissions" runat="server" EnableViewState="false"
                ItemType="BRIK.Application.Submissions.UserSubmissionItemDto">
                <HeaderTemplate>
                    <div class="subs-table-wrap">
                        <table class="subs-table">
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
                </HeaderTemplate>
                <ItemTemplate>
                    <tr>
                        <td class="col-id">#<%#: Item.Id.ToString(CultureInfo.InvariantCulture) %></td>
                        <td>
                            <a href="<%#: ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(Item.ProblemSlug ?? string.Empty)) %>"
                               class="subs-prob-link" title="<%#: Item.ProblemTitle %>">
                                <%#: Item.ProblemTitle %>
                            </a>
                        </td>
                        <td>
                            <span class="subs-kind-badge <%#: Item.Kind == SubmissionKind.Submit ? "subs-kind-badge--submit" : string.Empty %>">
                                <%#: SubmissionDisplay.FormatKind(Item.Kind) %>
                            </span>
                        </td>
                        <td>
                            <span class="subs-lang-badge"><%#: SubmissionDisplay.FormatLanguage(Item.Language) %></span>
                        </td>
                        <td>
                            <span class="verdict-pill verdict--<%#: SubmissionDisplay.GetVerdictState(Item.Status, Item.Verdict) %>">
                                <span class="verdict-dot" aria-hidden="true"></span>
                                <span><%#: SubmissionDisplay.FormatVerdict(Item.Status, Item.Verdict) %></span>
                            </span>
                        </td>
                        <td class="col-metric">
                            <span class="subs-tests <%#: Item.Status == SubmissionStatus.Completed ? string.Empty : "subs-metric--empty" %>"><%#: SubmissionDisplay.FormatTestsPassed(Item.Status, Item.PassedTests) %><span class="subs-metric-muted"><%#: SubmissionDisplay.FormatTestsTotalSuffix(Item.Status, Item.TotalTests) %></span></span>
                        </td>
                        <td class="col-metric">
                            <span class="subs-runtime <%#: Item.RuntimeMs.HasValue ? string.Empty : "subs-metric--empty" %>"><%#: SubmissionDisplay.FormatRuntimeValue(Item.RuntimeMs) %><span class="subs-metric-muted"><%#: SubmissionDisplay.FormatRuntimeUnit(Item.RuntimeMs) %></span></span>
                        </td>
                        <td>
                            <span class="subs-time"><%#: SubmissionDisplay.FormatTimestamp(Item.CreatedAt) %></span>
                        </td>
                        <td class="col-actions">
                            <a href="<%#: ResolveUrl("~/Submissions/Detail.aspx?id=" + Item.Id.ToString(CultureInfo.InvariantCulture) + "&from=subs") %>"
                               class="subs-btn-view">
                                <span>Chi tiết</span>
                                <i data-lucide="chevron-right" aria-hidden="true"></i>
                            </a>
                        </td>
                    </tr>
                </ItemTemplate>
                <FooterTemplate>
                            </tbody>
                        </table>
                    </div>
                </FooterTemplate>
            </asp:Repeater>

            <asp:Panel ID="pnlNoData" runat="server" Visible="false" CssClass="subs-empty-state">
                <i data-lucide="code-2" class="subs-empty-state__icon" aria-hidden="true"></i>
                <h3 class="subs-empty-state__title">Chưa có bài nộp nào</h3>
                <p class="subs-empty-state__desc">Bạn chưa nộp bài nào. Hãy bắt đầu giải quyết thử thách đầu tiên để kiểm tra trình độ!</p>
                <div class="subs-empty-state__action">
                    <a href="~/Problems/" runat="server" class="subs-btn-primary">
                        <span>Khám phá bài tập ngay</span>
                        <i data-lucide="arrow-up-right" aria-hidden="true"></i>
                    </a>
                </div>
            </asp:Panel>
        </div>
    </div>
</asp:Content>
