<%@ Page Title="Quản lý Tags" Language="C#" MasterPageFile="~/Admin/Admin.Master" AutoEventWireup="true" CodeBehind="Tags.aspx.cs" Inherits="BRIK.Admin.Tags" Async="true" %>
<%@ Import Namespace="BRIK.Common" %>
<%@ Import Namespace="BRIK.Domain.Entities" %>
<%@ Register Assembly="BRIK" Namespace="BRIK.Common" TagPrefix="brik" %>

<asp:Content ContentPlaceHolderID="AdminHead" runat="server">
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminContent" runat="server">
    <div class="adm-form-page" data-adm-page="tags">
        <div class="adm-page-header">
            <div class="adm-page-title-wrap">
                <h1 class="adm-page-title">Quản lý Tags</h1>
                <p class="adm-page-sub">Tạo, đổi tên và xóa các chủ đề thuật toán gắn với bài toán.</p>
            </div>
            <div class="adm-page-actions">
                <a href="<%: ResolveUrl("~/Admin/Problems.aspx") %>" class="adm-btn-secondary">
                    <i data-lucide="arrow-left" aria-hidden="true"></i>
                    <span>Về danh sách bài toán</span>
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

        <!-- Card 1: Add / Rename Tag Form -->
        <asp:Panel ID="pnlTagFormPanel" runat="server" DefaultButton="btnSaveTag" CssClass="adm-form-card">
            <div class="adm-form-card__header">
                <h2 class="adm-form-card__title">
                    <asp:Literal ID="litFormTitle" runat="server" Mode="Encode" Text="Thêm Tag Mới" />
                </h2>
                <div class="adm-form-card__hints">
                    <span class="adm-form-card__chip">Tối đa <%: Tag.MaxNameLength %> ký tự</span>
                    <span class="adm-form-card__chip">Tên duy nhất</span>
                </div>
            </div>

            <div class="adm-tag-form-row">
                <div class="adm-form-group adm-tag-name-group">
                    <label class="adm-form-label" for="<%: txtTagName.ClientID %>">
                        <span>Tên tag <span class="adm-required" aria-hidden="true">*</span></span>
                        <span class="adm-form-label__hint">Ví dụ: Array, Dynamic Programming, Graph</span>
                    </label>
                    <asp:TextBox
                        ID="txtTagName"
                        runat="server"
                        CssClass="adm-input"
                        MaxLength="50"
                        placeholder="Nhập tên tag" />
                    <asp:RequiredFieldValidator
                        ID="rfvTagName"
                        runat="server"
                        ValidationGroup="AdminTag"
                        ControlToValidate="txtTagName"
                        Display="Dynamic"
                        CssClass="brik-field-error"
                        SetFocusOnError="true"
                        ErrorMessage="Vui lòng nhập tên tag." />
                    <asp:Label ID="lblNameError" runat="server" CssClass="brik-field-error" Visible="false" />
                </div>

                <div class="adm-tag-form-actions">
                    <brik:SubmitButton
                        ID="btnSaveTag"
                        runat="server"
                        ValidationGroup="AdminTag"
                        CssClass="adm-btn-primary"
                        OnClick="BtnSave_Click"
                        data-brik-once="true">
                        <i id="icoSaveTag" runat="server" data-lucide="plus" aria-hidden="true"></i>
                        <span><asp:Literal ID="litSaveBtnText" runat="server" Mode="Encode" Text="Thêm Tag" /></span>
                    </brik:SubmitButton>
                    <asp:LinkButton
                        ID="btnCancelEdit"
                        runat="server"
                        Visible="false"
                        CausesValidation="false"
                        CssClass="adm-btn-secondary"
                        OnClick="BtnCancelEdit_Click">
                        <i data-lucide="x" aria-hidden="true"></i>
                        <span>Hủy sửa</span>
                    </asp:LinkButton>
                </div>
            </div>
        </asp:Panel>

        <!-- Card 2: Tag Search & List Table -->
        <div class="adm-table-wrap">
            <div class="adm-tc-table-header adm-tags-table-header">
                <div class="adm-tags-header-left">
                    <h2 class="adm-form-card__title">Danh sách Tags</h2>
                    <span id="tagCountBadge" class="adm-count-badge"></span>
                </div>
                <div class="adm-tags-search-wrap">
                    <div class="adm-search-wrap">
                        <i data-lucide="search" class="adm-search-icon" aria-hidden="true"></i>
                        <input type="text" id="txtSearchTags" class="adm-search-input" placeholder="Tìm nhanh theo ID hoặc tên tag" aria-label="Tìm nhanh theo ID hoặc tên tag" />
                    </div>
                    <button type="button" class="adm-refresh-btn" data-adm-refresh="true" title="Làm mới dữ liệu" aria-label="Làm mới dữ liệu">
                        <i data-lucide="rotate-cw" aria-hidden="true"></i>
                    </button>
                </div>
            </div>

            <div class="adm-table-scroll">
                <asp:Repeater
                    ID="rptTags"
                    runat="server"
                    ItemType="BRIK.Application.Admin.AdminTagListItemDto"
                    OnItemDataBound="RptTags_ItemDataBound"
                    OnItemCommand="RptTags_ItemCommand">
                    <HeaderTemplate>
                        <table class="adm-table" id="tblTags">
                            <thead>
                                <tr>
                                    <th class="adm-col-center" style="width: 72px;">#ID</th>
                                    <th>Tên tag</th>
                                    <th style="width: 170px;">Số bài đang gắn</th>
                                    <th style="width: 164px;">Ngày tạo</th>
                                    <th style="width: 220px; min-width: 200px;">Thao tác</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr
                            class="adm-tag-row"
                            data-id="<%#: Item.Id %>"
                            data-name="<%#: (Item.Name ?? string.Empty).ToLowerInvariant() %>">
                            <td class="adm-id-cell">#<%#: Item.Id %></td>
                            <td>
                                <span class="adm-tag-pill">
                                    <i data-lucide="tag" aria-hidden="true"></i>
                                    <span><%#: Item.Name %></span>
                                </span>
                            </td>
                            <td class="adm-cases-cell">
                                <%#: Item.ProblemCount %> bài toán
                            </td>
                            <td class="adm-date-cell">
                                <%#: SubmissionDisplay.FormatTimestamp(Item.CreatedAt) %>
                            </td>
                            <td>
                                <div class="adm-actions-cell">
                                    <asp:LinkButton
                                        ID="btnEditTag"
                                        runat="server"
                                        CausesValidation="false"
                                        CommandName="EditTag"
                                        CommandArgument='<%#: Item.Id %>'
                                        CssClass="adm-btn-chip"
                                        ToolTip="Đổi tên tag">
                                        <i data-lucide="edit-3" aria-hidden="true"></i>
                                        <span>Sửa tên</span>
                                    </asp:LinkButton>
                                    <button
                                        type="button"
                                        id="btnOpenDeleteTag"
                                        runat="server"
                                        class="adm-btn-chip adm-btn-chip--danger"
                                        title="Xóa tag">
                                        <i data-lucide="trash-2" aria-hidden="true"></i>
                                        <span>Xóa</span>
                                    </button>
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

            <asp:Panel ID="pnlNoTags" runat="server" Visible="false" CssClass="adm-empty-state">
                <i data-lucide="tags" class="adm-empty-state__icon" aria-hidden="true"></i>
                <h3 class="adm-empty-state__title">Chưa có tag nào</h3>
                <p class="adm-empty-state__desc">Hãy nhập tên tag ở khung phía trên để tạo chủ đề thuật toán đầu tiên.</p>
            </asp:Panel>

            <div id="tagNoMatch" class="adm-empty-state" style="display: none;">
                <i data-lucide="search-x" class="adm-empty-state__icon" aria-hidden="true"></i>
                <h3 class="adm-empty-state__title">Không tìm thấy tag phù hợp</h3>
                <p class="adm-empty-state__desc">Thử thay đổi từ khóa tìm kiếm khác.</p>
            </div>

            <div id="tagPager" class="adm-pager" style="display: none;"></div>
        </div>
    </div>

    <div id="admDeleteTagModal" class="brik-modal" hidden>
        <div
            class="brik-modal__dialog adm-deletetag-dialog"
            role="dialog"
            aria-modal="true"
            aria-labelledby="admDeleteTagTitle"
            aria-describedby="admDeleteTagDesc"
            tabindex="-1">
            <asp:HiddenField ID="hdnDeleteTagId" runat="server" />
            <button
                type="button"
                class="brik-modal__close"
                data-adm-deletetag-close="true"
                aria-label="Đóng"
                title="Đóng">
                <i data-lucide="x" aria-hidden="true"></i>
            </button>

            <div class="adm-templock-modal__header">
                <h2 id="admDeleteTagTitle" class="adm-templock-modal__title">Xác nhận xóa tag</h2>
                <p id="admDeleteTagDesc" class="adm-templock-modal__sub">
                    Bạn có chắc chắn muốn xóa tag <strong id="admDeleteTagTarget"></strong>?
                </p>
            </div>

            <div id="admDeleteTagWarning" class="adm-deletetag-warning" hidden>
                <div class="adm-deletetag-warning__head">
                    <i data-lucide="alert-triangle" aria-hidden="true"></i>
                    <span id="admDeleteTagWarningText"></span>
                </div>
                <ul id="admDeleteTagProblemList" class="adm-deletetag-warning__list"></ul>
            </div>

            <div class="adm-templock-modal__actions">
                <button type="button" class="adm-btn-secondary" data-adm-deletetag-close="true">Hủy</button>
                <brik:SubmitButton
                    ID="btnConfirmDeleteTag"
                    runat="server"
                    CausesValidation="false"
                    CssClass="adm-btn-danger"
                    OnClick="BtnConfirmDeleteTag_Click"
                    data-brik-once="true">
                    <i data-lucide="trash-2" aria-hidden="true"></i>
                    <span>Xóa tag</span>
                </brik:SubmitButton>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminScripts" runat="server">
</asp:Content>
