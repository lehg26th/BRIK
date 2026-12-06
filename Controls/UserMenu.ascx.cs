using System;
using System.Web.UI;
using BRIK.Common;
using BRIK.Security;

namespace BRIK.Controls
{
    /// <summary>
    /// Account dropdown shown in the header for signed-in users: profile, submissions,
    /// admin link (Admin only) and sign-out (T21).
    /// </summary>
    public partial class UserMenu : UserControl
    {
        private const string SignedOutMessage = "Bạn đã đăng xuất.";
        private const string SwitchAccountMessage = "Đã đăng xuất. Vui lòng đăng nhập tài khoản khác.";

        /// <summary>User name to display. Rendered HTML-encoded.</summary>
        public string UserName { get; set; }

        /// <summary>Shows the admin link. Display-only: /Admin is protected by Web.config and services.</summary>
        public bool IsAdmin { get; set; }

        /// <summary>True inside the admin workspace so the switch item points back to BRIK.</summary>
        public bool IsAdminArea { get; set; }

        protected string AreaLinkUrl
        {
            get { return ResolveUrl(IsAdminArea ? "~/" : "~/Admin/Problems.aspx"); }
        }

        protected string AreaLinkIcon
        {
            get { return IsAdminArea ? "home" : "layout-grid"; }
        }

        protected string AreaLinkText
        {
            get { return IsAdminArea ? "Về trang BRIK" : "Trang quản trị"; }
        }

        protected string Initial
        {
            get
            {
                return string.IsNullOrEmpty(UserName)
                    ? "?"
                    : char.ToUpperInvariant(UserName[0]).ToString();
            }
        }

        protected string RoleText
        {
            get { return IsAdmin ? "Quản trị viên" : "Thành viên BRIK"; }
        }

        protected override void OnPreRender(EventArgs e)
        {
            phAdmin.Visible = IsAdmin;
            base.OnPreRender(e);
        }

        protected void lnkSwitchAccount_Click(object sender, EventArgs e)
        {
            SignOutAndRedirect(SwitchAccountMessage, openLoginModal: true);
        }

        protected void lnkLogout_Click(object sender, EventArgs e)
        {
            SignOutAndRedirect(SignedOutMessage, openLoginModal: false);
        }

        private void SignOutAndRedirect(string message, bool openLoginModal)
        {
            FormsAuthHelper.SignOut(Context);
            Flash.Set(Context, FlashType.Info, message);
            if (openLoginModal)
            {
                AuthModalSignal.RequestLoginTab(Context);
            }

            string target = openLoginModal ? ResolveSwitchTargetUrl() : ResolveUrl("~/");
            Response.Redirect(target, false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private string ResolveSwitchTargetUrl()
        {
            return AuthModalSignal.CanHostPublicAuthModal(Page, Request)
                ? FormsAuthHelper.SafeReturnUrl(Request.RawUrl)
                : ResolveUrl("~/");
        }
    }
}
