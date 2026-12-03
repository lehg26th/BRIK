<%@ Page Title="Đăng nhập" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true" CodeBehind="Login.aspx.cs" Inherits="BRIK.Account.Login" %>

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

            <asp:Panel ID="pnlNotice" runat="server" Visible="false" CssClass="brik-auth-alert alert alert-success" role="status" data-autohide-ms="4500">
                <asp:Literal ID="litNotice" runat="server" Mode="Encode" />
            </asp:Panel>

            <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="brik-auth-alert alert alert-danger" role="alert">
                <asp:Literal ID="litError" runat="server" Mode="Encode" />
            </asp:Panel>

            <asp:ValidationSummary ID="vsLogin" runat="server" ValidationGroup="Login" DisplayMode="BulletList" CssClass="brik-auth-alert alert alert-danger" role="alert" />

            <div class="brik-auth-form">
                <div class="brik-auth-field">
                    <label class="form-label" for="<%: txtUserName.ClientID %>">Tên đăng nhập</label>
                    <asp:TextBox ID="txtUserName" runat="server" CssClass="brik-auth-input" MaxLength="50" autocomplete="username" placeholder="vd: coder_01" />
                    <asp:RequiredFieldValidator ID="rfvUserName" runat="server" ControlToValidate="txtUserName" ValidationGroup="Login" Display="None" ErrorMessage="Vui lòng nhập tên đăng nhập." />
                    <asp:RegularExpressionValidator ID="revUserName" runat="server" ControlToValidate="txtUserName" ValidationGroup="Login" Display="None" ErrorMessage="Tên đăng nhập chỉ gồm chữ cái, số, '_' hoặc '-'." />
                </div>

                <div class="brik-auth-field">
                    <label class="form-label" for="<%: txtPassword.ClientID %>">Mật khẩu</label>
                    <div class="brik-auth-password">
                        <asp:TextBox ID="txtPassword" runat="server" CssClass="brik-auth-input brik-auth-input--password" TextMode="Password" ValidateRequestMode="Disabled" MaxLength="128" autocomplete="current-password" placeholder="Nhập mật khẩu" />
                        <button
                            type="button"
                            class="brik-auth-pw-toggle js-pw-toggle"
                            aria-pressed="false"
                            aria-label="Hiện mật khẩu"
                            title="Hiện mật khẩu"
                            data-label-show="Hiện mật khẩu"
                            data-label-hide="Ẩn mật khẩu">
                            <i data-lucide="eye" class="brik-pw-icon-show" aria-hidden="true"></i>
                            <i data-lucide="eye-off" class="brik-pw-icon-hide" aria-hidden="true"></i>
                        </button>
                    </div>
                    <asp:RequiredFieldValidator ID="rfvPassword" runat="server" ControlToValidate="txtPassword" ValidationGroup="Login" Display="None" ErrorMessage="Vui lòng nhập mật khẩu." />
                </div>

                <div class="brik-auth-row">
                    <label class="brik-auth-check" for="<%: chkRememberMe.ClientID %>">
                        <asp:CheckBox ID="chkRememberMe" runat="server" />
                        <span>Ghi nhớ đăng nhập</span>
                    </label>
                </div>

                <asp:Button ID="btnLogin" runat="server" Text="Đăng nhập" CssClass="brik-auth-submit" ValidationGroup="Login" OnClick="btnLogin_Click" />
            </div>

            <footer class="brik-auth-footer">
                Chưa có tài khoản?
                <a class="brik-auth-link" href="~/Account/Register.aspx" runat="server">Đăng ký</a>
            </footer>
        </div>
    </section>
</asp:Content>
