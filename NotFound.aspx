<%@ Page Title="Không tìm thấy trang" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="NotFound.aspx.cs" Inherits="BRIK.NotFoundPage" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="brik-error-page" aria-labelledby="notFoundTitle">
        <div class="brik-error-card">
            <div class="brik-error-icon brik-error-icon--muted" aria-hidden="true">
                <i data-lucide="file-question"></i>
            </div>
            <p class="brik-error-code">404</p>
            <h1 id="notFoundTitle" class="brik-error-title">Không tìm thấy trang</h1>
            <p class="brik-error-desc">
                Đường dẫn bạn truy cập không tồn tại, đã bị xóa hoặc bạn không có quyền xem tài nguyên này.
            </p>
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
