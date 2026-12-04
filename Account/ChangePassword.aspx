<%@ Page Title="Đổi mật khẩu" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" Async="true"
    CodeBehind="ChangePassword.aspx.cs" Inherits="BRIK.Account.ChangePassword" %>

<asp:Content ContentPlaceHolderID="MainContent" runat="server">
    <section class="brik-auth-page" aria-labelledby="changePasswordTitle">
        <div class="brik-auth-card">
            <header class="brik-auth-header">
                <h1 id="changePasswordTitle" class="brik-auth-title">Đổi mật khẩu</h1>
                <p class="brik-auth-sub">Nhập mật khẩu hiện tại và đặt mật khẩu mới tối thiểu 8 ký tự.</p>
            </header>

            <div class="brik-auth-form-host" data-enter-submit="true">
                <asp:Panel ID="pnlError" runat="server" Visible="false" CssClass="brik-auth-alert alert alert-danger" role="alert">
                    <asp:Literal ID="litError" runat="server" Mode="Encode" />
                </asp:Panel>

                <asp:ValidationSummary ID="vsChangePassword" runat="server" ValidationGroup="ChangePassword" DisplayMode="BulletList" CssClass="brik-auth-alert alert alert-danger" role="alert" />

                <div class="brik-auth-form">
                    <div class="brik-auth-field">
                        <label class="form-label" for="<%: txtCurrentPassword.ClientID %>">Mật khẩu hiện tại</label>
                        <div class="brik-auth-password">
                            <asp:TextBox ID="txtCurrentPassword" runat="server" CssClass="brik-auth-input brik-auth-input--password" TextMode="Password" ValidateRequestMode="Disabled" MaxLength="128" autocomplete="current-password" placeholder="Nhập mật khẩu hiện tại" />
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
                        <asp:RequiredFieldValidator ID="rfvCurrentPassword" runat="server" ValidationGroup="ChangePassword" ControlToValidate="txtCurrentPassword" Display="None" ErrorMessage="Vui lòng nhập mật khẩu hiện tại." />
                    </div>

                    <div class="brik-auth-field">
                        <label class="form-label" for="<%: txtNewPassword.ClientID %>">Mật khẩu mới</label>
                        <div class="brik-auth-password">
                            <asp:TextBox ID="txtNewPassword" runat="server" CssClass="brik-auth-input brik-auth-input--password" TextMode="Password" ValidateRequestMode="Disabled" MaxLength="128" autocomplete="new-password" placeholder="Tối thiểu 8 ký tự" />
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
                        <asp:RequiredFieldValidator ID="rfvNewPassword" runat="server" ValidationGroup="ChangePassword" ControlToValidate="txtNewPassword" Display="None" ErrorMessage="Vui lòng nhập mật khẩu mới." />
                        <asp:RegularExpressionValidator ID="revNewPassword" runat="server" ValidationGroup="ChangePassword" ControlToValidate="txtNewPassword" Display="None" ErrorMessage="Mật khẩu phải có từ 8 đến 128 ký tự." />
                    </div>

                    <div class="brik-auth-field">
                        <label class="form-label" for="<%: txtConfirmNewPassword.ClientID %>">Xác nhận mật khẩu mới</label>
                        <div class="brik-auth-password">
                            <asp:TextBox ID="txtConfirmNewPassword" runat="server" CssClass="brik-auth-input brik-auth-input--password" TextMode="Password" ValidateRequestMode="Disabled" MaxLength="128" autocomplete="new-password" placeholder="Nhập lại mật khẩu mới" />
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
                        <asp:RequiredFieldValidator ID="rfvConfirmNewPassword" runat="server" ValidationGroup="ChangePassword" ControlToValidate="txtConfirmNewPassword" Display="None" ErrorMessage="Vui lòng xác nhận mật khẩu mới." />
                        <asp:CompareValidator ID="cvConfirmNewPassword" runat="server" ValidationGroup="ChangePassword" ControlToValidate="txtConfirmNewPassword" ControlToCompare="txtNewPassword" Operator="Equal" Display="None" ErrorMessage="Mật khẩu xác nhận không khớp." />
                    </div>

                    <asp:Button ID="btnChangePassword" runat="server" Text="Đổi mật khẩu" CssClass="brik-auth-submit" ValidationGroup="ChangePassword" OnClick="btnChangePassword_Click" />
                </div>
            </div>

            <footer class="brik-auth-footer">
                <a class="brik-auth-link" href="~/Account/Profile.aspx" runat="server">Quay lại hồ sơ cá nhân</a>
            </footer>
        </div>
    </section>
</asp:Content>
