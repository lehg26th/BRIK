<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="RegisterForm.ascx.cs" Inherits="BRIK.Controls.RegisterForm" %>
<div class="brik-auth-form-host" data-enter-submit="true">
    <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="brik-auth-alert alert alert-danger" role="alert">
        <asp:Literal ID="litError" runat="server" Mode="Encode" />
    </asp:Panel>

    <asp:ValidationSummary ID="vsRegister" runat="server" DisplayMode="BulletList" CssClass="brik-auth-alert alert alert-danger" role="alert" />

    <div class="brik-auth-form">
        <div class="brik-auth-field">
            <label class="form-label" for="<%: txtUserName.ClientID %>">Tên đăng nhập</label>
            <asp:TextBox ID="txtUserName" runat="server" CssClass="brik-auth-input" MaxLength="50" autocomplete="username" placeholder="vd: coder_01" />
            <asp:RequiredFieldValidator ID="rfvUserName" runat="server" ControlToValidate="txtUserName" Display="None" ErrorMessage="Vui lòng nhập tên đăng nhập." />
            <asp:RegularExpressionValidator ID="revUserName" runat="server" ControlToValidate="txtUserName" Display="None" ErrorMessage="Tên đăng nhập dài 3–50 ký tự, chỉ gồm chữ cái, số, '_' hoặc '-'." />
        </div>

        <div class="brik-auth-field">
            <label class="form-label" for="<%: txtEmail.ClientID %>">Email</label>
            <asp:TextBox ID="txtEmail" runat="server" CssClass="brik-auth-input" TextMode="Email" MaxLength="256" autocomplete="email" placeholder="name@example.com" />
            <asp:RequiredFieldValidator ID="rfvEmail" runat="server" ControlToValidate="txtEmail" Display="None" ErrorMessage="Vui lòng nhập email." />
            <asp:RegularExpressionValidator ID="revEmail" runat="server" ControlToValidate="txtEmail" Display="None" ErrorMessage="Địa chỉ email không hợp lệ." />
        </div>

        <div class="brik-auth-field">
            <label class="form-label" for="<%: txtPassword.ClientID %>">Mật khẩu</label>
            <div class="brik-auth-password">
                <asp:TextBox ID="txtPassword" runat="server" CssClass="brik-auth-input brik-auth-input--password" TextMode="Password" ValidateRequestMode="Disabled" MaxLength="128" autocomplete="new-password" placeholder="Tối thiểu 6 ký tự" />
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
            <asp:RegularExpressionValidator ID="revPassword" runat="server" ControlToValidate="txtPassword" ValidationExpression="^.{6,128}$" Display="None" ErrorMessage="Mật khẩu phải có từ 6 đến 128 ký tự." />
        </div>

        <div class="brik-auth-field">
            <label class="form-label" for="<%: txtConfirmPassword.ClientID %>">Xác nhận mật khẩu</label>
            <div class="brik-auth-password">
                <asp:TextBox ID="txtConfirmPassword" runat="server" CssClass="brik-auth-input brik-auth-input--password" TextMode="Password" ValidateRequestMode="Disabled" MaxLength="128" autocomplete="new-password" placeholder="Nhập lại mật khẩu" />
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
            <asp:RequiredFieldValidator ID="rfvConfirmPassword" runat="server" ControlToValidate="txtConfirmPassword" Display="None" ErrorMessage="Vui lòng xác nhận mật khẩu." />
            <asp:CompareValidator ID="cvConfirmPassword" runat="server" ControlToValidate="txtConfirmPassword" ControlToCompare="txtPassword" Operator="Equal" Type="String" Display="None" ErrorMessage="Mật khẩu xác nhận không khớp." />
        </div>

        <asp:Button ID="btnRegister" runat="server" Text="Tạo tài khoản" CssClass="brik-auth-submit" OnClick="btnRegister_Click" />
    </div>
</div>
