<%@ Page Title="Đăng ký tài khoản" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true" CodeBehind="Register.aspx.cs" Inherits="BRIK.Account.Register" %>
<%@ Register Src="~/Controls/RegisterForm.ascx" TagPrefix="uc" TagName="RegisterForm" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="brik-auth-page" aria-labelledby="registerTitle">
        <div class="brik-auth-card">
            <header class="brik-auth-header">
                <div class="brik-auth-logo">
                    <img class="app-logo__img app-logo__img--light brik-auth-logo-img" src="<%: ResolveUrl("~/Content/images/brik-logo.png") %>" width="84" height="28" alt="BRIK" />
                    <img class="app-logo__img app-logo__img--dark brik-auth-logo-img" src="<%: ResolveUrl("~/Content/images/brik-logo-white.png") %>" width="84" height="28" alt="BRIK" />
                </div>
                <h1 id="registerTitle" class="brik-auth-title">Tạo tài khoản</h1>
                <p class="brik-auth-sub">Đăng ký để nộp bài, theo dõi tiến độ và tham gia bảng xếp hạng.</p>
            </header>

            <uc:RegisterForm ID="ucRegisterForm" runat="server" RedirectMode="AccountPage" />

            <footer class="brik-auth-footer">
                Đã có tài khoản?
                <a class="brik-auth-link" href="~/Account/Login.aspx" runat="server">Đăng nhập</a>
            </footer>
        </div>
    </section>
</asp:Content>
