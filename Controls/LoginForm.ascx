<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="LoginForm.ascx.cs" Inherits="BRIK.Controls.LoginForm" %>
<div class="brik-auth-form-host" data-enter-submit="true">
    <asp:Panel ID="pnlNotice" runat="server" Visible="false" EnableViewState="false" CssClass="brik-auth-alert alert alert-success" role="status" data-autohide-ms="4500">
        <asp:Literal ID="litNotice" runat="server" Mode="Encode" />
    </asp:Panel>

    <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="brik-auth-alert alert alert-danger" role="alert">
        <asp:Literal ID="litError" runat="server" Mode="Encode" />
    </asp:Panel>

    <asp:ValidationSummary ID="vsLogin" runat="server" DisplayMode="BulletList" CssClass="brik-auth-alert alert alert-danger" role="alert" />

    <div class="brik-auth-form">
        <div class="brik-auth-field">
            <label class="form-label" for="<%: txtUserName.ClientID %>">Tên đăng nhập</label>
            <asp:TextBox ID="txtUserName" runat="server" CssClass="brik-auth-input" MaxLength="50" autocomplete="username" placeholder="Nhập tên đăng nhập" />
            <asp:RequiredFieldValidator ID="rfvUserName" runat="server" ControlToValidate="txtUserName" Display="None" ErrorMessage="Vui lòng nhập tên đăng nhập." />
            <asp:RegularExpressionValidator ID="revUserName" runat="server" ControlToValidate="txtUserName" Display="None" ErrorMessage="Tên đăng nhập chỉ gồm chữ cái, số, '_' hoặc '-'." />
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
            <asp:RequiredFieldValidator ID="rfvPassword" runat="server" ControlToValidate="txtPassword" Display="None" ErrorMessage="Vui lòng nhập mật khẩu." />
        </div>

        <div class="brik-auth-row">
            <label class="brik-auth-check" for="<%: chkRememberMe.ClientID %>">
                <asp:CheckBox ID="chkRememberMe" runat="server" />
                <span>Ghi nhớ đăng nhập</span>
            </label>
        </div>

        <asp:Button ID="btnLogin" runat="server" Text="Đăng nhập" CssClass="brik-auth-submit" OnClick="btnLogin_Click" />
    </div>
</div>
