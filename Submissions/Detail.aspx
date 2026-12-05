<%@ Page Title="Chi tiết bài nộp" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Detail.aspx.cs" Inherits="BRIK.Submissions.Detail" %>
<%@ Import Namespace="BRIK.Common" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: BRIK.Common.Asset.Url("~/Content/css/breadcrumb.css") %>" />
    <link rel="stylesheet" href="<%: BRIK.Common.Asset.Url("~/Content/css/submission-detail.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="container py-4 submission-detail-page">
        <nav class="brik-breadcrumb mb-3" aria-label="Đường dẫn">
            <ol class="brik-breadcrumb__list">
                <li><a href="~/" runat="server">Trang chủ</a></li>
                <li><a href="~/Submissions/" runat="server">Lịch sử nộp</a></li>
                <li aria-current="page">Chi tiết bài nộp</li>
            </ol>
        </nav>

        <asp:UpdatePanel ID="upSubmission" runat="server" UpdateMode="Conditional">
            <ContentTemplate>
                <section class="submission-detail__card submission-detail__overview" aria-labelledby="submissionResultTitle">
                    <div class="submission-detail__heading">
                        <div>
                            <h1 id="submissionResultTitle" runat="server" class="submission-detail__title">
                                <asp:Literal ID="litVerdictHeading" runat="server" Mode="Encode" />
                            </h1>
                            <p class="submission-detail__meta">
                                Bài nộp #<asp:Literal ID="litId" runat="server" Mode="Encode" />
                                <span aria-hidden="true"> · </span>
                                <asp:Literal ID="litKind" runat="server" Mode="Encode" />
                            </p>
                        </div>
                    </div>

                    <div class="submission-detail__facts">
                        <div class="submission-detail__fact">
                            <span class="submission-detail__label">Bài tập</span>
                            <span class="submission-detail__value">#<asp:Literal ID="litProblemId" runat="server" Mode="Encode" /></span>
                        </div>
                        <div class="submission-detail__fact">
                            <span class="submission-detail__label">Loại nộp</span>
                            <span class="submission-detail__value"><asp:Literal ID="litKindFact" runat="server" Mode="Encode" /></span>
                        </div>
                        <div class="submission-detail__fact">
                            <span class="submission-detail__label">Ngôn ngữ</span>
                            <span class="submission-detail__value"><asp:Literal ID="litLanguage" runat="server" Mode="Encode" /></span>
                        </div>
                        <div class="submission-detail__fact">
                            <span class="submission-detail__label">Trạng thái</span>
                            <span class="submission-detail__value"><asp:Literal ID="litStatus" runat="server" Mode="Encode" /></span>
                        </div>
                    </div>

                    <asp:Panel ID="pnlResult" runat="server" CssClass="submission-detail__result">
                        <div class="submission-detail__result-grid">
                            <div class="submission-detail__result-item">
                                <span class="submission-detail__label">Kết quả</span>
                                <span class="submission-detail__value"><asp:Literal ID="litVerdict" runat="server" Mode="Encode" /></span>
                            </div>
                            <div class="submission-detail__result-item">
                                <span class="submission-detail__label">Test đã đạt</span>
                                <span class="submission-detail__value"><asp:Literal ID="litTests" runat="server" Mode="Encode" /></span>
                            </div>
                            <div class="submission-detail__result-item">
                                <span class="submission-detail__label">Thời gian chạy</span>
                                <span class="submission-detail__value"><asp:Literal ID="litRuntime" runat="server" Mode="Encode" /></span>
                            </div>
                        </div>
                        <asp:Panel ID="pnlCompileOutput" runat="server" Visible="false" CssClass="submission-detail__compile">
                            <div class="submission-detail__label mb-1">Thông báo biên dịch</div>
                            <pre><asp:Literal ID="litCompileOutput" runat="server" Mode="Encode" /></pre>
                        </asp:Panel>
                    </asp:Panel>
                </div>

                <asp:Timer ID="tmrRefresh" runat="server" Interval="3000" Enabled="true" OnTick="RefreshTimer_Tick" />
            </ContentTemplate>
            <Triggers>
                <asp:AsyncPostBackTrigger ControlID="tmrRefresh" EventName="Tick" />
            </Triggers>
        </asp:UpdatePanel>

        <section class="submission-detail__card submission-detail__source" aria-labelledby="sourceTitle">
            <div class="submission-detail__source-heading" id="sourceTitle">Mã nguồn đã nộp</div>
            <pre class="submission-detail__code"><asp:Literal ID="litSourceCode" runat="server" Mode="Encode" /></pre>
        </section>
    </div>
</asp:Content>
