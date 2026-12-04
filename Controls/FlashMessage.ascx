<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="FlashMessage.ascx.cs" Inherits="BRIK.Controls.FlashMessage" %>
<% if (HasNotice) { %>
<div class="brik-flash <%: AlertCssClass %> alert alert-dismissible" role="<%: AriaRole %>" data-autohide-ms="4500" data-brik-toast="<%: ToastType %>">
    <div class="brik-flash__inner">
        <span class="brik-flash__text"><%: NoticeText %></span>
        <button type="button" class="btn-close" data-bs-dismiss="alert" aria-label="Đóng thông báo"></button>
    </div>
</div>
<% } %>
