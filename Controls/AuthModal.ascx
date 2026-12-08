<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="AuthModal.ascx.cs" Inherits="BRIK.Controls.AuthModal" %>
<%@ Register Src="~/Controls/LoginForm.ascx" TagPrefix="uc" TagName="LoginForm" %>
<%@ Register Src="~/Controls/RegisterForm.ascx" TagPrefix="uc" TagName="RegisterForm" %>
<div id="brikAuthModal" class="brik-modal" data-auto-open="<%: AutoOpenTab %>" hidden>
    <div class="brik-modal__dialog" role="dialog" aria-modal="true" aria-labelledby="brikAuthModalTitle" aria-describedby="brikAuthModalSub" tabindex="-1">
        <button type="button" class="brik-modal__close" data-auth-modal-close="true" aria-label="Đóng" title="Đóng">
            <i data-lucide="x" aria-hidden="true"></i>
        </button>

        <header class="brik-auth-header brik-modal__header">
            <div class="brik-auth-logo">
                <img class="app-logo__img app-logo__img--light brik-auth-logo-img" src="<%: ResolveUrl("~/Content/images/brik-logo.png") %>" width="84" height="28" alt="BRIK" />
                <img class="app-logo__img app-logo__img--dark brik-auth-logo-img" src="<%: ResolveUrl("~/Content/images/brik-logo-white.png") %>" width="84" height="28" alt="BRIK" />
            </div>
            <h2
                id="brikAuthModalTitle"
                class="brik-auth-title visually-hidden"
                data-text-login="Đăng nhập"
                data-text-register="Tạo tài khoản">Đăng nhập</h2>
            <p
                id="brikAuthModalSub"
                class="brik-auth-sub visually-hidden"
                data-text-login="Tiếp tục luyện thuật toán và theo dõi bài nộp của bạn."
                data-text-register="Đăng ký để nộp bài, theo dõi tiến độ và tham gia bảng xếp hạng.">Tiếp tục luyện thuật toán và theo dõi bài nộp của bạn.</p>
        </header>

        <div class="brik-modal__tabs" role="tablist" aria-label="Đăng nhập hoặc đăng ký">
            <button
                type="button"
                id="brikAuthTabLogin"
                class="brik-modal__tab is-active"
                role="tab"
                aria-selected="true"
                aria-controls="brikAuthPanelLogin"
                data-auth-tab="login">Đăng nhập</button>
            <button
                type="button"
                id="brikAuthTabRegister"
                class="brik-modal__tab"
                role="tab"
                aria-selected="false"
                aria-controls="brikAuthPanelRegister"
                tabindex="-1"
                data-auth-tab="register">Đăng ký</button>
        </div>

        <div id="brikAuthPanelLogin" class="brik-modal__panel" role="tabpanel" aria-labelledby="brikAuthTabLogin" data-auth-panel="login">
            <uc:LoginForm ID="ucLoginForm" runat="server" ValidationGroup="ModalLogin" RedirectMode="CurrentPage" ShowsFlashNotice="false" />
            <p class="brik-auth-footer brik-modal__footer">
                Chưa có tài khoản?
                <button type="button" class="brik-auth-link brik-modal__switch" data-auth-tab="register">Đăng ký</button>
            </p>
        </div>

        <div id="brikAuthPanelRegister" class="brik-modal__panel" role="tabpanel" aria-labelledby="brikAuthTabRegister" data-auth-panel="register" hidden>
            <uc:RegisterForm ID="ucRegisterForm" runat="server" ValidationGroup="ModalRegister" RedirectMode="CurrentPage" />
            <p class="brik-auth-footer brik-modal__footer">
                Đã có tài khoản?
                <button type="button" class="brik-auth-link brik-modal__switch" data-auth-tab="login">Đăng nhập</button>
            </p>
        </div>
    </div>
</div>
