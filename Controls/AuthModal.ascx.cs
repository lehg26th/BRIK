using System;
using System.Web.UI;
using BRIK.Common;

namespace BRIK.Controls
{
    /// <summary>
    /// Sign-in / registration modal of Site.Master (UC-01, UC-02), shown to guests only.
    /// Hosts <see cref="LoginForm"/> and <see cref="RegisterForm"/>; Scripts/site.js opens it from the
    /// header links that carry data-auth-modal and re-opens it from data-auto-open after a postback.
    /// </summary>
    /// <remarks>
    /// Not rendered on /Account/* (the stand-alone pages are already there), on Error.aspx/NotFound.aspx
    /// (run through Server.Execute) and on pages that are not Async="true" (the forms submit through
    /// RegisterAsyncTask). Without JavaScript the header links simply navigate to the account pages.
    /// </remarks>
    public partial class AuthModal : UserControl
    {
        private const string LoginTab = "login";
        private const string RegisterTab = "register";
        private const string AccountFolder = "~/Account/";

        private bool _openLoginAfterRegister;

        /// <summary>
        /// Tab the modal must open on when the page loads: after a postback from the modal (the page is
        /// rendered again only when validation or the service failed) or right after a registration.
        /// Evaluated while rendering, i.e. after the async sign-in/registration task has run.
        /// </summary>
        protected string AutoOpenTab
        {
            get
            {
                if (ucRegisterForm.WasSubmitted)
                {
                    return RegisterTab;
                }

                if (ucLoginForm.WasSubmitted || _openLoginAfterRegister)
                {
                    return LoginTab;
                }

                return string.Empty;
            }
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            Visible = ShouldRender();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!Visible || IsPostBack)
            {
                return;
            }

            if (AuthModalSignal.TakeLoginTabRequest(Context))
            {
                _openLoginAfterRegister = true;
                ucLoginForm.ShowsFlashNotice = true;
            }
        }

        private bool ShouldRender()
        {
            if (!Page.IsAsync)
            {
                return false;
            }

            if (Context.User != null && Context.User.Identity != null && Context.User.Identity.IsAuthenticated)
            {
                return false;
            }

            string path = Request.AppRelativeCurrentExecutionFilePath ?? string.Empty;
            return !path.StartsWith(AccountFolder, StringComparison.OrdinalIgnoreCase)
                && !path.Equals(ErrorPages.ErrorPath, StringComparison.OrdinalIgnoreCase)
                && !path.Equals(ErrorPages.NotFoundPath, StringComparison.OrdinalIgnoreCase);
        }
    }
}
