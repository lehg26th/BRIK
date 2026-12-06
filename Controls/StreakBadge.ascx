<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="StreakBadge.ascx.cs" Inherits="BRIK.Controls.StreakBadge" %>
<div class="dropdown brik-streak">
    <button
        type="button"
        class="dropdown-toggle <%: ButtonStateCssClass %>"
        data-bs-toggle="dropdown"
        data-bs-offset="0,8"
        aria-label="<%: ButtonAriaLabel %>"
        title="<%: ButtonAriaLabel %>"
        aria-expanded="false">
        <i data-lucide="flame" class="brik-streak-icon" aria-hidden="true"></i>
        <span class="brik-streak-count"><%: CurrentStreakText %></span>
        <asp:PlaceHolder ID="phGraceDot" runat="server" Visible="false">
            <span class="brik-streak-dot" aria-hidden="true"></span>
        </asp:PlaceHolder>
    </button>
    <div class="dropdown-menu dropdown-menu-end brik-streak-menu" role="region" aria-label="Chi tiết chuỗi làm bài">
        <div class="brik-streak-menu__header">
            <div class="brik-streak-menu__title-row">
                <span class="brik-streak-menu__title"><%: HeadlineText %></span>
                <span class="brik-streak-pill <%: StatusPillCssClass %>"><%: StatusLabel %></span>
            </div>
            <p class="brik-streak-menu__hint"><%: HintText %></p>
        </div>
        <div class="brik-streak-menu__footer">
            <a class="dropdown-item brik-streak-menu__action" href="<%: ActionUrl %>">
                <i data-lucide="<%: ActionIcon %>" aria-hidden="true"></i>
                <span><%: ActionText %></span>
            </a>
        </div>
    </div>
</div>
