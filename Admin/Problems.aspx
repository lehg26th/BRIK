<%@ Page Title="Danh sách bài toán" Language="C#" MasterPageFile="~/Admin/Admin.Master" AutoEventWireup="true" CodeBehind="Problems.aspx.cs" Inherits="BRIK.Admin.Problems" Async="true" %>
<%@ Import Namespace="BRIK.Application.Admin" %>
<%@ Import Namespace="BRIK.Domain.Enums" %>
<%@ Register Src="~/Controls/DifficultyBadge.ascx" TagPrefix="uc" TagName="DifficultyBadge" %>

<asp:Content ContentPlaceHolderID="AdminHead" runat="server">
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminContent" runat="server">
    <div data-adm-page="problems">
        <div class="adm-page-header">
            <div class="adm-page-title-wrap">
                <h1 class="adm-page-title">Danh sách bài toán</h1>
                <p class="adm-page-sub">Danh sách bài tập thuật toán trong hệ thống BRIK và trạng thái xuất bản</p>
            </div>
            <div class="adm-page-actions">
                <a href="<%: ResolveUrl("~/Admin/ProblemEdit.aspx") %>" class="adm-btn-primary">
                    <i data-lucide="plus" aria-hidden="true"></i>
                    <span>Thêm bài toán mới</span>
                </a>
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
                    <input type="text" id="txtSearchProblems" class="adm-search-input" placeholder="Tìm theo ID, tiêu đề hoặc slug" aria-label="Tìm theo ID, tiêu đề hoặc slug" />
                </div>
                <button type="button" class="adm-refresh-btn" data-adm-refresh="true" title="Làm mới dữ liệu" aria-label="Làm mới dữ liệu">
                    <i data-lucide="rotate-cw" aria-hidden="true"></i>
                </button>
            </div>

            <div class="adm-filter-group">
                <span class="adm-filter-select">
                    <i data-lucide="list-filter" class="adm-filter-select__icon" aria-hidden="true"></i>
                    <select id="selDifficulty" class="adm-select" aria-label="Lọc theo độ khó">
                        <option value="">Tất cả độ khó</option>
                        <option value="Easy">Dễ (Easy)</option>
                        <option value="Medium">Trung bình (Medium)</option>
                        <option value="Hard">Khó (Hard)</option>
                    </select>
                </span>
                <span class="adm-filter-select">
                    <i data-lucide="list-filter" class="adm-filter-select__icon" aria-hidden="true"></i>
                    <select id="selStatus" class="adm-select" aria-label="Lọc theo trạng thái">
                        <option value="">Tất cả trạng thái</option>
                        <option value="Published">Đã xuất bản</option>
                        <option value="Draft">Bản nháp</option>
                        <option value="Archived">Đã lưu trữ</option>
                    </select>
                </span>
                <span id="probCountBadge" class="adm-count-badge"></span>
            </div>
        </div>

        <div class="adm-table-wrap">
            <div class="adm-table-scroll">
                <asp:Repeater
                    ID="rptProblems"
                    runat="server"
                    ItemType="BRIK.Application.Admin.AdminProblemListItemDto"
                    OnItemDataBound="RptProblems_ItemDataBound"
                    OnItemCommand="RptProblems_ItemCommand">
                    <HeaderTemplate>
                        <table class="adm-table" id="tblProblems">
                            <thead>
                                <tr>
                                    <th class="adm-col-center" style="width: 72px;">#ID</th>
                                    <th>Tiêu đề &amp; Slug</th>
                                    <th style="width: 116px;">Độ khó</th>
                                    <th style="width: 156px;">Test Cases</th>
                                    <th style="width: 140px;">Trạng thái</th>
                                    <th style="width: 340px;">Thao tác</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr
                            class="adm-prob-row"
                            data-id="<%#: Item.Id %>"
                            data-title="<%#: (Item.Title ?? string.Empty).ToLowerInvariant() %>"
                            data-slug="<%#: (Item.Slug ?? string.Empty).ToLowerInvariant() %>"
                            data-diff="<%#: Item.Difficulty %>"
                            data-status="<%#: Item.Status %>">
                            <td class="adm-id-cell">#<%#: Item.Id %></td>
                            <td>
                                <a
                                    href="<%#: ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(Item.Slug ?? string.Empty)) %>"
                                    target="_blank"
                                    rel="noopener noreferrer"
                                    class="adm-prob-title"><%#: Item.Title %></a>
                                <code><%#: Item.Slug %></code>
                            </td>
                            <td>
                                <uc:DifficultyBadge ID="ucDifficulty" runat="server" />
                            </td>
                            <td class="adm-cases-cell" title="Test mẫu / Test ẩn">
                                <%#: Item.SampleTestCount %> mẫu · <%#: Item.HiddenTestCount %> ẩn
                            </td>
                            <td>
                                <span class="badge-status <%#: GetStatusCssClass(Item.Status) %>">
                                    <i data-lucide="<%#: GetStatusIconName(Item.Status) %>" aria-hidden="true"></i>
                                    <span><%#: GetStatusLabel(Item.Status) %></span>
                                </span>
                            </td>
                            <td>
                                <div class="adm-actions-cell">
                                    <a
                                        href="<%#: ResolveUrl("~/Problems/Detail.aspx?slug=" + Uri.EscapeDataString(Item.Slug ?? string.Empty)) %>"
                                        target="_blank"
                                        rel="noopener noreferrer"
                                        class="adm-btn-chip"
                                        title="Xem trang bài toán">
                                        <i data-lucide="external-link" aria-hidden="true"></i>
                                        <span>Xem</span>
                                    </a>
                                    <a
                                        href="<%#: ResolveUrl("~/Admin/ProblemEdit.aspx?id=" + Item.Id) %>"
                                        class="adm-btn-chip"
                                        title="Chỉnh sửa bài toán">
                                        <i data-lucide="edit-3" aria-hidden="true"></i>
                                        <span>Sửa</span>
                                    </a>
                                    <a
                                        href="<%#: ResolveUrl("~/Admin/TestCases.aspx?problemId=" + Item.Id) %>"
                                        class="adm-btn-chip"
                                        title="Quản lý Test cases">
                                        <i data-lucide="flask-conical" aria-hidden="true"></i>
                                        <span>Test cases</span>
                                    </a>
                                    <asp:LinkButton
                                        ID="btnTransitionStatus"
                                        runat="server"
                                        CausesValidation="false"
                                        CommandName='<%#: Item.Status == ProblemStatus.Published ? CommandArchiveProblem : CommandPublishProblem %>'
                                        CommandArgument='<%#: Item.Id %>'
                                        CssClass='<%#: Item.Status == ProblemStatus.Published ? "adm-btn-chip adm-btn-chip--danger" : "adm-btn-chip adm-btn-chip--publish" %>'>
                                        <i data-lucide="<%#: Item.Status == ProblemStatus.Published ? "archive" : "send" %>" aria-hidden="true"></i>
                                        <span><%#: Item.Status == ProblemStatus.Published ? "Lưu trữ" : "Xuất bản" %></span>
                                    </asp:LinkButton>
                                </div>
                            </td>
                        </tr>
                    </ItemTemplate>
                    <FooterTemplate>
                            </tbody>
                        </table>
                    </FooterTemplate>
                </asp:Repeater>
            </div>

            <asp:Panel ID="pnlNoProblems" runat="server" Visible="false" CssClass="adm-empty-state">
                <i data-lucide="file-question" class="adm-empty-state__icon" aria-hidden="true"></i>
                <h2 class="adm-empty-state__title">Chưa có bài toán nào</h2>
                <p class="adm-empty-state__desc">Hãy bấm nút "Thêm bài toán mới" ở góc trên bên phải để tạo bài toán đầu tiên.</p>
            </asp:Panel>

            <div id="probNoMatch" class="adm-empty-state" style="display: none;">
                <i data-lucide="search-x" class="adm-empty-state__icon" aria-hidden="true"></i>
                <h2 class="adm-empty-state__title">Không tìm thấy bài toán phù hợp</h2>
                <p class="adm-empty-state__desc">Thử thay đổi từ khóa tìm kiếm, độ khó hoặc trạng thái lọc.</p>
            </div>

            <div id="probPager" class="adm-pager" style="display: none;"></div>
        </div>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminScripts" runat="server">
</asp:Content>
