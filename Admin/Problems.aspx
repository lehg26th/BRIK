<%@ Page Title="Quản trị bài tập" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Problems.aspx.cs" Inherits="BRIK.Admin.Problems" %>
<%@ Import Namespace="BRIK.Common" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/account-profile.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="brik-profile-page" aria-labelledby="adminProblemsTitle">
        <header class="brik-profile-header">
            <h1 id="adminProblemsTitle" class="brik-profile-title">Khu vực quản trị</h1>
            <p class="brik-profile-lead">Chỉ tài khoản vai trò Admin mới có quyền truy cập khu vực này (Web.config + kiểm tra tầng Application).</p>
        </header>

        <div class="brik-profile-kpis mb-4">
            <div class="brik-kpi-card">
                <div class="brik-kpi-card__label">Bài toán Published</div>
                <div class="brik-kpi-card__value"><asp:Literal ID="litPublishedProblems" runat="server" Mode="Encode" /></div>
                <div class="brik-kpi-card__sub"><asp:Literal ID="litDifficultyBreakdown" runat="server" Mode="Encode" /></div>
            </div>
            <div class="brik-kpi-card">
                <div class="brik-kpi-card__label">Bài nộp đã chấm</div>
                <div class="brik-kpi-card__value"><asp:Literal ID="litJudgedSubmissions" runat="server" Mode="Encode" /></div>
                <div class="brik-kpi-card__sub">Tổng Submit hoàn tất</div>
            </div>
            <div class="brik-kpi-card">
                <div class="brik-kpi-card__label">Người trên bảng xếp hạng</div>
                <div class="brik-kpi-card__value"><asp:Literal ID="litRankedUsers" runat="server" Mode="Encode" /></div>
                <div class="brik-kpi-card__sub">Tài khoản có ít nhất 1 bài AC</div>
            </div>
        </div>

        <div class="brik-admin-banner" role="status">
            <i data-lucide="shield-check" aria-hidden="true"></i>
            <div>
                <strong>Phân quyền khu vực /Admin đã được kích hoạt (T24).</strong>
                Các chức năng quản lý danh sách bài, tạo/sửa bài Draft và bộ test sẽ được bổ sung tại T27 / T30 / T34 / T36.
            </div>
        </div>
    </section>
</asp:Content>
