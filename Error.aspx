<%@ Page Title="Đã xảy ra lỗi" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Error.aspx.cs" Inherits="BRIK.ErrorPage" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="brik-error-page" aria-labelledby="errorTitle">
        <div class="brik-error-card">
            <div class="brik-error-icon brik-error-icon--danger" aria-hidden="true">
                <i data-lucide="alert-triangle"></i>
            </div>
            <p class="brik-error-code">LỖI HỆ THỐNG</p>
            <h1 id="errorTitle" class="brik-error-title">Không thể xử lý yêu cầu lúc này</h1>
            <p class="brik-error-desc">
                Đã có sự cố ngoài ý muốn khi xử lý trang này. Vui lòng thử lại sau hoặc quay về trang chủ.
            </p>
            <% if (!string.IsNullOrEmpty(ReferenceCode)) { %>
            <p class="brik-error-ref">
                Mã tham chiếu: <code><%: ReferenceCode %></code>
            </p>
            <% } %>
            <div class="brik-error-actions">
                <a class="btn btn-primary" href="~/" runat="server">
                    <i data-lucide="home" aria-hidden="true"></i>
                    <span>Về trang chủ</span>
                </a>
                <a class="btn brik-btn-soft" href="~/Problems/" runat="server">
                    <i data-lucide="code-2" aria-hidden="true"></i>
                    <span>Danh sách bài tập</span>
                </a>
            </div>
        </div>
    </section>
</asp:Content>
