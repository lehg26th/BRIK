<%@ Page Title="Quản lý Người dùng" Language="C#" MasterPageFile="~/Admin/Admin.Master" AutoEventWireup="true" CodeBehind="Users.aspx.cs" Inherits="BRIK.Admin.Users" Async="true" %>
<%@ Import Namespace="BRIK.Application.Admin" %>
<%@ Import Namespace="BRIK.Common" %>
<%@ Import Namespace="BRIK.Domain.Enums" %>
<%@ Register Assembly="BRIK" Namespace="BRIK.Common" TagPrefix="brik" %>

<asp:Content ContentPlaceHolderID="AdminHead" runat="server">
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminContent" runat="server">
    <div class="adm-form-page" data-adm-page="users">
        <div class="adm-page-header">
            <div class="adm-page-title-wrap">
                <h1 class="adm-page-title">Quản lý Người dùng</h1>
                <p class="adm-page-sub">Quản lý vai trò và trạng thái khóa tài khoản trong hệ thống BRIK</p>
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
                    <input type="text" id="txtSearchUsers" class="adm-search-input" placeholder="Tìm theo ID, username hoặc email" aria-label="Tìm theo ID, username hoặc email" />
                </div>
                <button type="button" class="adm-refresh-btn" data-adm-refresh="true" title="Làm mới dữ liệu" aria-label="Làm mới dữ liệu">
                    <i data-lucide="rotate-cw" aria-hidden="true"></i>
                </button>
            </div>

            <div class="adm-filter-group">
                <span class="adm-filter-select">
                    <i data-lucide="list-filter" class="adm-filter-select__icon" aria-hidden="true"></i>
                    <select id="selUserRole" class="adm-select" aria-label="Lọc theo vai trò">
                        <option value="">Tất cả vai trò</option>
                        <option value="Admin">Admin</option>
                        <option value="User">User</option>
                    </select>
                </span>
                <span class="adm-filter-select">
                    <i data-lucide="list-filter" class="adm-filter-select__icon" aria-hidden="true"></i>
                    <select id="selUserStatus" class="adm-select" aria-label="Lọc theo trạng thái">
                        <option value="">Tất cả trạng thái</option>
                        <option value="Active">Hoạt động</option>
                        <option value="Locked">Đã khóa</option>
                        <option value="TempLocked">Tạm khóa</option>
                    </select>
                </span>
                <span id="userCountBadge" class="adm-count-badge"></span>
            </div>
        </div>

        <div class="adm-table-wrap">
            <div class="adm-table-scroll">
                <asp:Repeater
                    ID="rptUsers"
                    runat="server"
                    ItemType="BRIK.Application.Admin.AdminUserListItemDto"
                    OnItemDataBound="RptUsers_ItemDataBound"
                    OnItemCommand="RptUsers_ItemCommand">
                    <HeaderTemplate>
                        <table class="adm-table" id="tblUsers">
                            <thead>
                                <tr>
                                    <th class="adm-col-center" style="width: 64px;">#ID</th>
                                    <th style="min-width: 240px;">Tài khoản &amp; Email</th>
                                    <th style="width: 100px;">Vai trò</th>
                                    <th style="width: 124px;">Trạng thái</th>
                                    <th style="width: 132px;">Hoạt động</th>
                                    <th style="width: 140px;">Ngày tạo</th>
                                    <th>Thao tác</th>
                                </tr>
                            </thead>
                            <tbody>
                    </HeaderTemplate>
                    <ItemTemplate>
                        <tr
                            class="adm-user-row"
                            data-id="<%#: Item.Id %>"
                            data-username="<%#: (Item.UserName ?? string.Empty).ToLowerInvariant() %>"
                            data-email="<%#: (Item.Email ?? string.Empty).ToLowerInvariant() %>"
                            data-role="<%#: Item.Role %>"
                            data-status="<%#: GetStatusFilterValue(Item) %>">
                            <td class="adm-id-cell">#<%#: Item.Id %></td>
                            <td>
                                <div class="adm-user-name-row">
                                    <span class="adm-user-name"><%#: Item.UserName %></span>
                                    <asp:PlaceHolder ID="phSelfBadge" runat="server" Visible="false">
                                        <span class="badge-role badge-role--self">Bạn</span>
                                    </asp:PlaceHolder>
                                </div>
                                <div class="adm-user-email"><%#: Item.Email %></div>
                            </td>
                            <td>
                                <span class="badge-role <%#: Item.Role == Role.Admin ? "badge-role--admin" : "badge-role--user" %>">
                                    <i data-lucide="<%#: Item.Role == Role.Admin ? "shield-check" : "user" %>" aria-hidden="true"></i>
                                    <span><%#: Item.Role == Role.Admin ? "Admin" : "User" %></span>
                                </span>
                            </td>
                            <td>
                                <span class="badge-status <%#: GetStatusCssClass(Item) %>" title="<%#: GetStatusTooltip(Item) %>">
                                    <span><%#: GetStatusLabel(Item) %></span>
                                </span>
                            </td>
                            <td class="adm-cases-cell" title="Số bài đã giải / Lượt nộp bài">
                                <%#: Item.SolvedCount %> giải · <%#: Item.SubmissionCount %> nộp
                            </td>
                            <td class="adm-date-cell">
                                <%#: SubmissionDisplay.FormatTimestamp(Item.CreatedAt) %>
                            </td>
                            <td>
                                <div class="adm-actions-cell">
                                    <asp:LinkButton
                                        ID="btnToggleRole"
                                        runat="server"
                                        CausesValidation="false"
                                        CommandName='<%#: Item.Role == Role.Admin ? "DemoteToUser" : "PromoteToAdmin" %>'
                                        CommandArgument='<%#: Item.Id %>'
                                        CssClass="adm-btn-chip">
                                        <i data-lucide="<%#: Item.Role == Role.Admin ? "user-minus" : "user-plus" %>" aria-hidden="true"></i>
                                        <span><%#: Item.Role == Role.Admin ? "Hạ User" : "Nâng Admin" %></span>
                                    </asp:LinkButton>
                                    <div class="adm-action-dropdown">
                                        <button
                                            type="button"
                                            id="btnLockActionsToggle"
                                            runat="server"
                                            class="adm-btn-chip adm-action-dropdown__trigger"
                                            aria-haspopup="menu"
                                            aria-expanded="false">
                                            <i data-lucide="ellipsis" aria-hidden="true"></i>
                                        </button>
                                        <div
                                            class="adm-action-menu"
                                            id='<%#: "usrLockMenu_" + Item.Id %>'
                                            role="menu"
                                            aria-label='<%#: "Thao tác khóa cho " + Item.UserName %>'
                                            hidden>
                                            <button
                                                type="button"
                                                id="btnBeginTempLock"
                                                runat="server"
                                                role="menuitem"
                                                class="adm-action-menu__item">
                                                <i data-lucide="clock" aria-hidden="true"></i>
                                                <span>Tạm khóa</span>
                                            </button>
                                            <asp:LinkButton
                                                ID="btnClearTempLock"
                                                runat="server"
                                                Visible="false"
                                                CausesValidation="false"
                                                CommandName="UnlockUser"
                                                CommandArgument='<%#: Item.Id %>'
                                                CssClass="adm-action-menu__item"
                                                ToolTip="Gỡ khóa tạm thời do đăng nhập sai"
                                                role="menuitem">
                                                <i data-lucide="unlock" aria-hidden="true"></i>
                                                <span>Gỡ tạm khóa</span>
                                            </asp:LinkButton>
                                            <asp:LinkButton
                                                ID="btnToggleLock"
                                                runat="server"
                                                CausesValidation="false"
                                                CommandName='<%#: Item.IsLocked ? "UnlockUser" : "LockUser" %>'
                                                CommandArgument='<%#: Item.Id %>'
                                                CssClass='<%#: Item.IsLocked ? "adm-action-menu__item" : "adm-action-menu__item adm-action-menu__item--danger" %>'
                                                role="menuitem">
                                                <i data-lucide="<%#: Item.IsLocked ? "unlock" : "lock" %>" aria-hidden="true"></i>
                                                <span><%#: Item.IsLocked ? "Mở khóa" : "Khóa" %></span>
                                            </asp:LinkButton>
                                        </div>
                                    </div>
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

            <asp:Panel ID="pnlNoUsers" runat="server" Visible="false" CssClass="adm-empty-state">
                <i data-lucide="users" class="adm-empty-state__icon" aria-hidden="true"></i>
                <h2 class="adm-empty-state__title">Chưa có tài khoản nào</h2>
                <p class="adm-empty-state__desc">Hệ thống chưa ghi nhận tài khoản người dùng nào.</p>
            </asp:Panel>

            <div id="userNoMatch" class="adm-empty-state" style="display: none;">
                <i data-lucide="search-x" class="adm-empty-state__icon" aria-hidden="true"></i>
                <h2 class="adm-empty-state__title">Không tìm thấy tài khoản phù hợp</h2>
                <p class="adm-empty-state__desc">Thử thay đổi từ khóa tìm kiếm, vai trò hoặc trạng thái lọc.</p>
            </div>

            <div id="userPager" class="adm-pager" style="display: none;"></div>
        </div>
    </div>

    <div id="admTempLockModal" class="brik-modal" hidden>
        <div
            class="brik-modal__dialog adm-templock-dialog"
            role="dialog"
            aria-modal="true"
            aria-labelledby="admTempLockTitle"
            aria-describedby="admTempLockDesc"
            tabindex="-1">
            <asp:HiddenField ID="hdnTempLockUserId" runat="server" />
            <button
                type="button"
                class="brik-modal__close"
                data-adm-templock-close="true"
                aria-label="Đóng"
                title="Đóng">
                <i data-lucide="x" aria-hidden="true"></i>
            </button>

            <div class="adm-templock-modal__header">
                <h2 id="admTempLockTitle" class="adm-templock-modal__title">Tạm khóa tài khoản</h2>
                <p id="admTempLockDesc" class="adm-templock-modal__sub">
                    Chọn thời hạn tạm khóa cho <strong id="admTempLockTarget"></strong>. Tài khoản sẽ tự động mở khóa khi hết thời hạn đã chọn.
                </p>
            </div>

            <div class="adm-templock-modal__body">
                <div class="adm-form-group">
                    <div id="admTempLockDurationLabel" class="adm-form-label">
                        <span>Thời hạn tạm khóa</span>
                        <span class="adm-form-label__hint">Tính từ thời điểm xác nhận</span>
                    </div>
                    <asp:RadioButtonList
                        ID="rblTempLockDuration"
                        runat="server"
                        RepeatLayout="UnorderedList"
                        CssClass="adm-templock-options"
                        aria-labelledby="admTempLockDurationLabel">
                        <asp:ListItem Value="60" Text="1 giờ" />
                        <asp:ListItem Value="1440" Text="24 giờ" Selected="True" />
                        <asp:ListItem Value="10080" Text="7 ngày" />
                        <asp:ListItem Value="43200" Text="30 ngày" />
                    </asp:RadioButtonList>
                </div>
            </div>

            <div class="adm-templock-modal__actions">
                <button type="button" class="adm-btn-secondary" data-adm-templock-close="true">Hủy</button>
                <brik:SubmitButton
                    ID="btnConfirmTempLock"
                    runat="server"
                    CausesValidation="false"
                    CssClass="adm-btn-primary"
                    OnClick="BtnConfirmTempLock_Click"
                    data-brik-once="true">
                    <i data-lucide="clock" aria-hidden="true"></i>
                    <span>Xác nhận tạm khóa</span>
                </brik:SubmitButton>
            </div>
        </div>
    </div>
</asp:Content>

<asp:Content ContentPlaceHolderID="AdminScripts" runat="server">
</asp:Content>
