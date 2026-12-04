<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="UserMenu.ascx.cs" Inherits="BRIK.Controls.UserMenu" %>
<div class="dropdown brik-user">
    <button
        type="button"
        class="dropdown-toggle brik-user-btn"
        data-bs-toggle="dropdown"
        data-bs-offset="0,8"
        aria-expanded="false">
        <span class="brik-user-avatar" aria-hidden="true"><%: Initial %></span>
        <span class="brik-user-name"><%: UserName %></span>
        <span class="visually-hidden">: mở menu tài khoản</span>
        <i data-lucide="chevron-down" class="brik-user-chevron" aria-hidden="true"></i>
    </button>
    <ul class="dropdown-menu dropdown-menu-end brik-user-menu">
        <li>
            <div class="dropdown-header brik-user-menu__header">
                <span class="brik-user-menu__avatar" aria-hidden="true"><%: Initial %></span>
                <div class="brik-user-menu__info">
                    <div class="brik-user-menu__name"><%: UserName %></div>
                    <div class="brik-user-menu__role"><%: RoleText %></div>
                </div>
            </div>
        </li>
        <li><hr class="dropdown-divider" /></li>
        <li>
            <a class="dropdown-item" href="<%: ResolveUrl("~/Account/Profile.aspx") %>">
                <i data-lucide="user" aria-hidden="true"></i>
                <span>Hồ sơ cá nhân</span>
            </a>
        </li>
        <li>
            <a class="dropdown-item" href="<%: ResolveUrl("~/Account/ChangePassword.aspx") %>">
                <i data-lucide="key-round" aria-hidden="true"></i>
                <span>Đổi mật khẩu</span>
            </a>
        </li>
        <li>
            <a class="dropdown-item" href="<%: ResolveUrl("~/Submissions/") %>">
                <i data-lucide="code" aria-hidden="true"></i>
                <span>Lịch sử nộp bài</span>
            </a>
        </li>
        <asp:PlaceHolder ID="phAdmin" runat="server" Visible="false">
            <li>
                <a class="dropdown-item" href="<%: ResolveUrl("~/Admin/Problems.aspx") %>">
                    <i data-lucide="layout-grid" aria-hidden="true"></i>
                    <span>Trang quản trị</span>
                </a>
            </li>
        </asp:PlaceHolder>
        <li><hr class="dropdown-divider" /></li>
        <li>
            <asp:LinkButton ID="lnkLogout" runat="server" CssClass="dropdown-item brik-user-menu__logout" CausesValidation="false" OnClick="lnkLogout_Click">
                <i data-lucide="log-out" aria-hidden="true"></i>
                <span>Đăng xuất</span>
            </asp:LinkButton>
        </li>
    </ul>
</div>
