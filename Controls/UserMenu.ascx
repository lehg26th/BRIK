<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="UserMenu.ascx.cs" Inherits="BRIK.Controls.UserMenu" %>
<div class="dropdown brik-user">
    <button
        type="button"
        class="dropdown-toggle brik-user-btn"
        data-bs-toggle="dropdown"
        data-bs-offset="0,8"
        data-bs-auto-close="outside"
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
                <asp:LinkButton
                    ID="lnkSwitchAccount"
                    runat="server"
                    CssClass="brik-user-menu__switch-btn brik-user-menu__switch"
                    CausesValidation="false"
                    OnClick="lnkSwitchAccount_Click"
                    ToolTip="Chuyển tài khoản"
                    aria-label="Chuyển tài khoản">
                    <i data-lucide="arrow-left-right" aria-hidden="true"></i>
                </asp:LinkButton>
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
            <a class="dropdown-item" href="<%: ResolveUrl("~/Account/Profile.aspx") %>#submissions">
                <i data-lucide="code" aria-hidden="true"></i>
                <span>Bài nộp của tôi</span>
            </a>
        </li>
        <li>
            <a class="dropdown-item" href="<%: ResolveUrl("~/Account/Profile.aspx") %>#settings">
                <i data-lucide="settings" aria-hidden="true"></i>
                <span>Cài đặt tài khoản</span>
            </a>
        </li>
        <li class="brik-user-menu__theme">
            <button type="button" class="dropdown-item js-theme-toggle" aria-pressed="false">
                <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true" focusable="false">
                    <circle cx="12" cy="12" r="9" />
                    <path d="M12 3a9 9 0 0 1 0 18z" fill="currentColor" stroke="none" />
                </svg>
                <span>Giao diện tối</span>
                <span class="brik-switch" aria-hidden="true"></span>
            </button>
        </li>
        <asp:PlaceHolder ID="phAdmin" runat="server" Visible="false">
            <li><hr class="dropdown-divider" /></li>
            <li>
                <a class="dropdown-item" href="<%: AreaLinkUrl %>">
                    <i data-lucide="<%: AreaLinkIcon %>" aria-hidden="true"></i>
                    <span><%: AreaLinkText %></span>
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
