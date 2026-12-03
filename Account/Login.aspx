<%@ Page Title="Đăng nhập" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true" CodeBehind="Login.aspx.cs" Inherits="BRIK.Account.Login" %>
<%@ Register Src="~/Controls/LoginForm.ascx" TagPrefix="uc" TagName="LoginForm" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="brik-auth-page" aria-labelledby="loginTitle">
        <div class="brik-auth-card">
            <header class="brik-auth-header">
                <div class="brik-auth-logo">
                    <img class="app-logo__img app-logo__img--light brik-auth-logo-img" src="<%: ResolveUrl("~/Content/images/brik-logo.png") %>" width="84" height="28" alt="BRIK" />
                    <img class="app-logo__img app-logo__img--dark brik-auth-logo-img" src="<%: ResolveUrl("~/Content/images/brik-logo-white.png") %>" width="84" height="28" alt="BRIK" />
                </div>
                <h1 id="loginTitle" class="brik-auth-title">Đăng nhập</h1>
                <p class="brik-auth-sub">Tiếp tục luyện thuật toán và theo dõi bài nộp của bạn.</p>
            </header>

            <uc:LoginForm ID="ucLoginForm" runat="server" RedirectMode="AccountPage" />

            <footer class="brik-auth-footer">
                Chưa có tài khoản?
                <a class="brik-auth-link" href="~/Account/Register.aspx" runat="server">Đăng ký</a>
            </footer>
        </div>
    </section>
</asp:Content>
