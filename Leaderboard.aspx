<%@ Page Title="Bảng xếp hạng" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Leaderboard.aspx.cs" Inherits="BRIK.Leaderboard" %>
<%@ Import Namespace="BRIK.Common" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/breadcrumb.css") %>" />
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/leaderboard.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <div class="lb-page">
        <nav class="brik-breadcrumb" aria-label="Đường dẫn">
            <ol class="brik-breadcrumb__list">
                <li><a href="~/" runat="server">Trang chủ</a></li>
                <li aria-current="page">Bảng xếp hạng</li>
            </ol>
        </nav>

        <header class="lb-header">
            <h1 id="leaderboardTitle" class="lb-title">Bảng xếp hạng</h1>
            <p class="lb-lead">
                Điểm = tổng các bài khác nhau đã Accepted:
                <span class="lb-weight lb-weight--easy">Easy 1</span> ·
                <span class="lb-weight lb-weight--medium">Medium 2</span> ·
                <span class="lb-weight lb-weight--hard">Hard 3</span>.
                Bằng điểm thì ai đạt điểm đó sớm hơn xếp trên.
            </p>
        </header>

        <asp:Panel ID="pnlMyRank" runat="server" Visible="false" CssClass="lb-my-rank" aria-label="Hạng cá nhân của bạn">
            <div class="lb-my-rank__info">
                <span class="lb-my-rank__label">Hạng của bạn</span>
                <span class="lb-my-rank__rank"><asp:Literal ID="litMyRank" runat="server" Mode="Encode" /></span>
                <span class="lb-my-rank__summary"><asp:Literal ID="litMySummary" runat="server" Mode="Encode" /></span>
            </div>
            <a id="lnkJumpToMyRank" runat="server" class="lb-my-rank__btn">Đến hạng của tôi</a>
        </asp:Panel>

        <div class="lb-card">
            <div class="lb-table-wrap">
                <asp:ListView ID="lvLeaderboard" runat="server"
                    ItemType="BRIK.Application.Leaderboard.LeaderboardEntryDto"
                    SelectMethod="GetLeaderboard"
                    EnableViewState="false">
                    <LayoutTemplate>
                        <table class="lb-table">
                            <caption class="sr-only">Bảng xếp hạng người dùng theo điểm</caption>
                            <thead>
                                <tr>
                                    <th scope="col" class="lb-col-rank">Hạng</th>
                                    <th scope="col">Người dùng</th>
                                    <th scope="col" class="is-num">Easy</th>
                                    <th scope="col" class="is-num">Medium</th>
                                    <th scope="col" class="is-num">Hard</th>
                                    <th scope="col" class="is-num lb-col-points">Điểm</th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr runat="server" id="itemPlaceholder" />
                            </tbody>
                        </table>
                    </LayoutTemplate>
                    <ItemTemplate>
                        <tr id="rank-<%#: Item.Rank %>" class="<%# RowCssClass(Item.UserId) %>">
                            <td class="lb-cell-rank"><%# RenderRankCell(Item.Rank) %></td>
                            <td class="lb-cell-user">
                                <span class="lb-user-name"><%#: Item.UserName %></span>
                                <span class="lb-user-handle">@<%#: Item.UserName %></span>
                            </td>
                            <td class="is-num lb-cell-count"><%#: Item.EasyCount %></td>
                            <td class="is-num lb-cell-count"><%#: Item.MediumCount %></td>
                            <td class="is-num lb-cell-count"><%#: Item.HardCount %></td>
                            <td class="is-num lb-cell-points"><%#: Item.TotalPoints %></td>
                        </tr>
                    </ItemTemplate>
                    <EmptyDataTemplate>
                        <div class="lb-empty">
                            <i data-lucide="trophy" class="lb-empty__icon" aria-hidden="true"></i>
                            <p class="lb-empty__title">Chưa có dữ liệu xếp hạng.</p>
                            <p class="lb-empty__desc">Bảng xếp hạng sẽ cập nhật khi có người dùng hoàn thành bài tập.</p>
                        </div>
                    </EmptyDataTemplate>
                </asp:ListView>
            </div>
        </div>

        <asp:PlaceHolder ID="phPager" runat="server">
            <div id="divPager" runat="server" class="lb-pager-card">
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
</asp:Content>
