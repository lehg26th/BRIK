<%@ Page Title="Bài tập" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="Default.aspx.cs" Inherits="BRIK.Problems.Default" %>
<%@ Import Namespace="BRIK.Common" %>
<%@ Register Src="~/Controls/DifficultyBadge.ascx" TagPrefix="uc" TagName="DifficultyBadge" %>

<asp:Content ContentPlaceHolderID="HeadContent" runat="server">
    <link rel="stylesheet" href="<%: Asset.Url("~/Content/css/problems-list.css") %>" />
</asp:Content>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="brik-problems-page" aria-labelledby="problemsTitle">
        <header class="brik-problems-header">
            <div>
                <h1 id="problemsTitle" class="brik-problems-title">Danh sách bài tập</h1>
                <p class="brik-problems-sub">Chọn bài phù hợp theo độ khó, chủ đề hoặc từ khóa để luyện tập.</p>
            </div>
            <p class="brik-problems-count">
                <asp:Literal ID="litSummary" runat="server" Mode="Encode" />
            </p>
        </header>

        <%-- Bộ lọc: độ khó, tag, tìm tiêu đề (F-10) --%>
        <asp:Panel ID="pnlFilter" runat="server" DefaultButton="btnFilter" CssClass="brik-filter-card">
            <div class="row g-2 align-items-end">
                <div class="col-12 col-sm-6 col-lg-3">
                    <asp:Label runat="server" AssociatedControlID="ddlDifficulty" CssClass="form-label brik-filter-label">Độ khó</asp:Label>
                    <asp:DropDownList ID="ddlDifficulty" runat="server" CssClass="form-select form-select-sm">
                        <asp:ListItem Value="" Text="Tất cả độ khó" />
                        <asp:ListItem Value="Easy" Text="Easy (Dễ)" />
                        <asp:ListItem Value="Medium" Text="Medium (Trung bình)" />
                        <asp:ListItem Value="Hard" Text="Hard (Khó)" />
                    </asp:DropDownList>
                </div>
                <div class="col-12 col-sm-6 col-lg-3">
                    <asp:Label runat="server" AssociatedControlID="ddlTag" CssClass="form-label brik-filter-label">Tag</asp:Label>
                    <asp:DropDownList ID="ddlTag" runat="server" CssClass="form-select form-select-sm">
                        <asp:ListItem Value="" Text="Tất cả tag" />
                    </asp:DropDownList>
                </div>
                <div class="col-12 col-lg-4">
                    <asp:Label runat="server" AssociatedControlID="txtSearch" CssClass="form-label brik-filter-label">Tìm theo tiêu đề</asp:Label>
                    <asp:TextBox ID="txtSearch" runat="server" CssClass="form-control form-control-sm" placeholder="Nhập từ khóa tiêu đề..." MaxLength="100" />
                </div>
                <div class="col-12 col-lg-2 d-flex gap-2">
                    <asp:Button ID="btnFilter" runat="server" Text="Lọc" CssClass="btn btn-primary btn-sm flex-grow-1" OnClick="Filter_Click" />
                    <a href="~/Problems/Default.aspx" runat="server" class="btn btn-outline-secondary btn-sm">Xóa</a>
                </div>
            </div>
        </asp:Panel>

        <%-- Danh sách bài dùng Model Binding (SelectMethod) + DataPager 20 bài/trang (F-10, F-11, F-12, NF-09) --%>
        <div class="brik-problems-card <%: IsAuthenticatedUser ? "" : "brik-hide-status" %>">
            <div class="table-responsive">
                <asp:ListView ID="lvProblems" runat="server"
                    ItemType="BRIK.Application.Problems.ProblemListItemDto"
                    SelectMethod="GetProblems"
                    EnableViewState="false">
                    <LayoutTemplate>
                        <table class="table brik-problems-table align-middle mb-0">
                            <thead>
                                <tr>
                                    <th scope="col" class="brik-col-status text-center">Trạng thái</th>
                                    <th scope="col">Tiêu đề</th>
                                    <th scope="col" class="brik-col-diff">Độ khó</th>
                                    <th scope="col" class="d-none d-md-table-cell">Tag</th>
                                    <th scope="col" class="brik-col-rate text-end">Tỉ lệ AC</th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr runat="server" id="itemPlaceholder" />
                            </tbody>
                        </table>
                    </LayoutTemplate>
                    <ItemTemplate>
                        <tr>
                            <td class="text-center brik-col-status">
                                <asp:PlaceHolder runat="server" Visible="<%# Item.IsSolved %>">
                                    <span class="brik-status brik-status--solved" title="Đã giải">
                                        <i data-lucide="circle-check" aria-hidden="true"></i>
                                        <span class="sr-only">Đã giải</span>
                                    </span>
                                </asp:PlaceHolder>
                                <asp:PlaceHolder runat="server" Visible="<%# !Item.IsSolved && Item.IsAttempted %>">
                                    <span class="brik-status brik-status--attempted" title="Đã thử">
                                        <i data-lucide="circle-dot" aria-hidden="true"></i>
                                        <span class="sr-only">Đã thử</span>
                                    </span>
                                </asp:PlaceHolder>
                                <asp:PlaceHolder runat="server" Visible="<%# !Item.IsSolved && !Item.IsAttempted %>">
                                    <span class="brik-status brik-status--none" title="Chưa thử">
                                        <span aria-hidden="true">—</span>
                                        <span class="sr-only">Chưa thử</span>
                                    </span>
                                </asp:PlaceHolder>
                            </td>
                            <td>
                                <a class="brik-problem-link"
                                   href="<%#: ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(Item.Slug ?? string.Empty)) %>">
                                    <%#: Item.Title %>
                                </a>
                            </td>
                            <td>
                                <uc:DifficultyBadge ID="ucDifficulty" runat="server" Difficulty="<%# Item.Difficulty %>" />
                            </td>
                            <td class="d-none d-md-table-cell">
                                <div class="brik-tag-list">
                                    <asp:Repeater runat="server" DataSource="<%# Item.Tags %>">
                                        <ItemTemplate>
                                            <a class="brik-tag-chip"
                                               href="<%#: ResolveUrl("~/Problems/Default.aspx?tag=" + Uri.EscapeDataString((string)Container.DataItem)) %>"><%#: Container.DataItem %></a>
                                        </ItemTemplate>
                                    </asp:Repeater>
                                    <asp:PlaceHolder runat="server" Visible="<%# Item.Tags == null || Item.Tags.Count == 0 %>">
                                        <span class="text-body-secondary">—</span>
                                    </asp:PlaceHolder>
                                </div>
                            </td>
                            <td class="text-end brik-rate-cell">
                                <%#: Item.AcceptanceRate.ToString("0.#%") %>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <EmptyDataTemplate>
                        <div class="brik-empty-state">
                            <p class="brik-empty-state__title">Không có bài nào.</p>
                            <p class="brik-empty-state__desc">Không tìm thấy bài tập phù hợp với bộ lọc hiện tại.</p>
                        </div>
                    </EmptyDataTemplate>
                </asp:ListView>
            </div>
        </div>

        <asp:PlaceHolder ID="phPager" runat="server">
            <nav aria-label="Phân trang" class="brik-pager-nav">
                <asp:DataPager ID="pager" runat="server" PagedControlID="lvProblems" PageSize="20" QueryStringField="page">
                    <Fields>
                        <asp:NextPreviousPagerField ButtonType="Link" ShowFirstPageButton="true" ShowNextPageButton="false"
                            RenderDisabledButtonsAsLabels="true"
                            FirstPageText="Đầu" PreviousPageText="Trước"
                            ButtonCssClass="brik-pager-btn" />
                        <asp:NumericPagerField ButtonType="Link" ButtonCount="5"
                            NumericButtonCssClass="brik-pager-btn"
                            CurrentPageLabelCssClass="brik-pager-btn brik-pager-btn--active"
                            NextPreviousButtonCssClass="brik-pager-btn" />
                        <asp:NextPreviousPagerField ButtonType="Link" ShowLastPageButton="true" ShowPreviousPageButton="false"
                            RenderDisabledButtonsAsLabels="true"
                            NextPageText="Sau" LastPageText="Cuối"
                            ButtonCssClass="brik-pager-btn" />
                    </Fields>
                </asp:DataPager>
            </nav>
        </asp:PlaceHolder>
    </section>
</asp:Content>
