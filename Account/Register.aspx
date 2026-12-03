<%@ Page Title="Đăng ký tài khoản" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true" CodeBehind="Register.aspx.cs" Inherits="BRIK.Account.Register" %>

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

            <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="brik-auth-alert alert alert-danger" role="alert" data-autohide-ms="4500">
                <asp:Literal ID="litError" runat="server" Mode="Encode" />
            </asp:Panel>

            <asp:ValidationSummary ID="vsRegister" runat="server" ValidationGroup="Register" DisplayMode="BulletList" CssClass="brik-auth-alert alert alert-danger" data-autohide-ms="4500" />

            <div class="brik-auth-form">
                <div class="brik-auth-field">
                    <label class="form-label" for="<%: txtUserName.ClientID %>">Tên đăng nhập</label>
                    <asp:TextBox ID="txtUserName" runat="server" CssClass="brik-auth-input" MaxLength="50" autocomplete="username" placeholder="vd: coder_01" />
                    <asp:RequiredFieldValidator ID="rfvUserName" runat="server" ControlToValidate="txtUserName" ValidationGroup="Register" Display="None" ErrorMessage="Vui lòng nhập tên đăng nhập." />
                    <asp:RegularExpressionValidator ID="revUserName" runat="server" ControlToValidate="txtUserName" ValidationGroup="Register" ValidationExpression="^[a-zA-Z0-9_-]{3,50}$" Display="None" ErrorMessage="Tên đăng nhập dài 3–50 ký tự, chỉ gồm chữ cái, số, '_' hoặc '-'." />
                </div>

                <div class="brik-auth-field">
                    <label class="form-label" for="<%: txtEmail.ClientID %>">Email</label>
                    <asp:TextBox ID="txtEmail" runat="server" CssClass="brik-auth-input" TextMode="Email" MaxLength="256" autocomplete="email" placeholder="name@example.com" />
                    <asp:RequiredFieldValidator ID="rfvEmail" runat="server" ControlToValidate="txtEmail" ValidationGroup="Register" Display="None" ErrorMessage="Vui lòng nhập email." />
                    <asp:RegularExpressionValidator ID="revEmail" runat="server" ControlToValidate="txtEmail" ValidationGroup="Register" ValidationExpression="^[^@\s]+@[^@\s]+\.[^@\s]+$" Display="None" ErrorMessage="Địa chỉ email không hợp lệ." />
                </div>

                <div class="brik-auth-field">
                    <label class="form-label" for="<%: txtPassword.ClientID %>">Mật khẩu</label>
                    <div class="brik-auth-password">
                        <asp:TextBox ID="txtPassword" runat="server" CssClass="brik-auth-input brik-auth-input--password" TextMode="Password" MaxLength="128" autocomplete="new-password" placeholder="Tối thiểu 6 ký tự" />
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
                    <asp:RequiredFieldValidator ID="rfvPassword" runat="server" ControlToValidate="txtPassword" ValidationGroup="Register" Display="None" ErrorMessage="Vui lòng nhập mật khẩu." />
                    <asp:RegularExpressionValidator ID="revPassword" runat="server" ControlToValidate="txtPassword" ValidationGroup="Register" ValidationExpression="^.{6,128}$" Display="None" ErrorMessage="Mật khẩu phải có từ 6 đến 128 ký tự." />
                </div>

                <div class="brik-auth-field">
                    <label class="form-label" for="<%: txtConfirmPassword.ClientID %>">Xác nhận mật khẩu</label>
                    <div class="brik-auth-password">
                        <asp:TextBox ID="txtConfirmPassword" runat="server" CssClass="brik-auth-input brik-auth-input--password" TextMode="Password" MaxLength="128" autocomplete="new-password" placeholder="Nhập lại mật khẩu" />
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
                    <asp:RequiredFieldValidator ID="rfvConfirmPassword" runat="server" ControlToValidate="txtConfirmPassword" ValidationGroup="Register" Display="None" ErrorMessage="Vui lòng xác nhận mật khẩu." />
                    <asp:CompareValidator ID="cvConfirmPassword" runat="server" ControlToValidate="txtConfirmPassword" ControlToCompare="txtPassword" Operator="Equal" Type="String" ValidationGroup="Register" Display="None" ErrorMessage="Mật khẩu xác nhận không khớp." />
                </div>

                <asp:Button ID="btnRegister" runat="server" Text="Tạo tài khoản" CssClass="brik-auth-submit" ValidationGroup="Register" OnClick="btnRegister_Click" />
            </div>

            <footer class="brik-auth-footer">
                Đã có tài khoản?
                <a class="brik-auth-link" href="~/Account/Login.aspx" runat="server">Đăng nhập</a>
            </footer>
        </div>
    </section>
</asp:Content>
