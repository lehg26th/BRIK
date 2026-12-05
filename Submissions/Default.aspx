<%@ Page Title="Lịch sử nộp bài" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Default.aspx.cs" Inherits="BRIK.Submissions.Default" %>
<%@ Import Namespace="BRIK.Common" %>
<%@ Register Src="~/Controls/SubmissionHistoryTable.ascx" TagPrefix="uc" TagName="SubmissionHistoryTable" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/breadcrumb.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/submissions-table.css") %>" />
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

        <asp:UpdatePanel ID="upStats" runat="server" UpdateMode="Conditional">
            <ContentTemplate>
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
            </ContentTemplate>
        </asp:UpdatePanel>

        <uc:SubmissionHistoryTable
            ID="ucSubmissionHistory"
            runat="server"
            DetailFrom="subs"
            HeaderTitle="Danh sách bài nộp gần đây"
            HeaderSubtitle="Theo dõi kết quả chấm, test case đạt và thời gian thực thi của từng lượt nộp."
            EmptyDescription="Bạn chưa nộp bài nào. Hãy bắt đầu giải quyết thử thách đầu tiên để kiểm tra trình độ!"
            OnRefreshRequested="ucSubmissionHistory_RefreshRequested" />
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="ScriptsContent" runat="server">
    <script src="<%: Asset.Url("~/Scripts/submissions-table.js") %>"></script>
</asp:Content>
