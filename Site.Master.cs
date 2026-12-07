using System;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using BRIK.Common;
using BRIK.Domain.Enums;
using BRIK.Security;

namespace BRIK
{
    /// <summary>
    /// The single master page: HTML shell, header with role-based navigation, footer,
    /// shared CSS/JS and anti-XSRF protection (NF-22).
    /// </summary>
    public partial class SiteMaster : MasterPage
    {
        private const string AntiXsrfTokenKey = "__AntiXsrfToken";
        private const string AntiXsrfUserNameKey = "__AntiXsrfUserName";
        private const string LandingCssClass = "brik-landing";
        private const string AdminCssClass = "brik-admin-shell";
        private const string WorkspaceCssClass = "brik-workspace-shell";
        private const string LandingTheme = "dark";
        private const string ActiveNavClass = "is-active";

        private string _antiXsrfTokenValue;
        private bool _landingLayout;
        private bool _adminLayout;
        private bool _workspaceLayout;

        /// <summary>True when the request carries an authenticated identity.</summary>
        /// <remarks>
        /// Display-only (navbar). Authorization is enforced by Web.config &lt;location&gt; rules
        /// and by Application services through ICurrentUser, never by hiding links.
        /// </remarks>
        public bool IsSignedIn
        {
            get
            {
                return Context.User != null
                    && Context.User.Identity != null
                    && Context.User.Identity.IsAuthenticated;
            }
        }

        /// <summary>True when the signed-in user has the Admin role (display-only).</summary>
        /// <remarks>
        /// TODO(T21): Forms Auth does not attach roles by itself; restore them from the ticket into
        /// Context.User in Global.asax Application_PostAuthenticateRequest, otherwise this is always false.
        /// </remarks>
        public bool IsAdmin
        {
            get { return IsSignedIn && Context.User.IsInRole(nameof(Role.Admin)); }
        }

        /// <summary>
        /// Switches the page to the home-page look: dark theme locked, transparent header over a grid
        /// background, no theme toggle. The page must also load Content/css/landing.css (HeadContent).
        /// </summary>
        public void UseLandingLayout()
        {
            _landingLayout = true;
            htmlRoot.Attributes["class"] = LandingCssClass;
            htmlRoot.Attributes["data-theme"] = LandingTheme;
            htmlRoot.Attributes["data-bs-theme"] = LandingTheme;
            htmlRoot.Attributes["data-theme-lock"] = "true";
        }

        /// <summary>
        /// Switches the page to the Admin workspace shell: hides the public header, footer, and
        /// guest auth modal, and marks the root element with <see cref="AdminCssClass"/>.
        /// The nested master page loads Content/css/admin.css and Scripts/admin.js.
        /// </summary>
        public void UseAdminLayout()
        {
            _adminLayout = true;
            htmlRoot.Attributes["class"] = AdminCssClass;
        }

        /// <summary>
        /// Switches the page to the Problem Workspace shell: hides the public header and footer
        /// while keeping the guest auth modal, flash toasts, and Anti-XSRF protection.
        /// </summary>
        public void UseWorkspaceLayout()
        {
            _workspaceLayout = true;
            htmlRoot.Attributes["class"] = WorkspaceCssClass;
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            // Anti-XSRF: Web Forms template pattern (ViewStateUserKey bound to a per-browser cookie).
            HttpCookie requestCookie = Request.Cookies[AntiXsrfTokenKey];
            Guid requestCookieGuidValue;
            if (requestCookie != null && Guid.TryParse(requestCookie.Value, out requestCookieGuidValue))
            {
                _antiXsrfTokenValue = requestCookie.Value;
            }
            else
            {
                _antiXsrfTokenValue = Guid.NewGuid().ToString("N");
                Response.Cookies.Set(new HttpCookie(AntiXsrfTokenKey, _antiXsrfTokenValue)
                {
                    HttpOnly = true,
                    Secure = Request.IsSecureConnection,
                    Path = "/",
                    SameSite = SameSiteMode.Lax
                });
            }

            Page.ViewStateUserKey = _antiXsrfTokenValue;
            Page.PreLoad += Master_Page_PreLoad;
        }

        protected void Master_Page_PreLoad(object sender, EventArgs e)
        {
            string userName = Context.User != null ? (Context.User.Identity.Name ?? string.Empty) : string.Empty;

            if (!IsPostBack)
            {
                ViewState[AntiXsrfTokenKey] = Page.ViewStateUserKey;
                ViewState[AntiXsrfUserNameKey] = userName;
            }
            else if ((string)ViewState[AntiXsrfTokenKey] != _antiXsrfTokenValue
                     || (string)ViewState[AntiXsrfUserNameKey] != userName)
            {
                throw new InvalidOperationException("Validation of Anti-XSRF token failed.");
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            bool signedIn = IsSignedIn;
            bool isAdmin = IsAdmin;

            phGuest.Visible = !signedIn;
            phFooterGuest.Visible = !signedIn;
            phUser.Visible = signedIn;
            phFooterUser.Visible = signedIn;
            phFooterMember.Visible = signedIn;
            phNavAdmin.Visible = isAdmin;

            if (signedIn)
            {
                ucStreakBadge.Streak = StreakContext.Get(Context);
                ucUserMenu.UserName = Context.User.Identity.Name;
                ucUserMenu.IsAdmin = isAdmin;
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            bool hidePublicShell = _adminLayout || _workspaceLayout;
            phPublicHeader.Visible = !hidePublicShell;
            phLandingFooter.Visible = !hidePublicShell && _landingLayout;
            phAppFooter.Visible = !hidePublicShell && !_landingLayout;
            ucAuthModal.Visible = !_adminLayout;

            // The landing layout locks the dark theme, so the toggle would do nothing there.
            phThemeToggle.Visible = !_landingLayout;

            if (hidePublicShell)
            {
                return;
            }

            string path = Request.AppRelativeCurrentExecutionFilePath ?? string.Empty;
            MarkActive(lnkNavHome, path.Equals("~/Default.aspx", StringComparison.OrdinalIgnoreCase));
            MarkActive(lnkNavProblems, StartsWith(path, "~/Problems/"));
            MarkActive(lnkNavLeaderboard, StartsWith(path, "~/Leaderboard.aspx"));
            MarkActive(lnkNavAdmin, StartsWith(path, "~/Admin/"));
        }

        protected void ScriptManager_AsyncPostBackError(object sender, AsyncPostBackErrorEventArgs e)
        {
            string reference = ErrorPages.NewReference();
            ErrorLogger.LogUnhandled(reference, Context != null ? Context.Request : null, e.Exception);
            ScriptManager.AsyncPostBackErrorMessage =
                "Đã xảy ra lỗi khi xử lý yêu cầu (mã: " + reference + "). Vui lòng thử lại.";
        }

        private static bool StartsWith(string path, string prefix)
        {
            return path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase);
        }

        private static void MarkActive(HtmlAnchor link, bool active)
        {
            if (!active)
            {
                return;
            }

            link.Attributes["class"] = (link.Attributes["class"] + " " + ActiveNavClass).Trim();
            link.Attributes["aria-current"] = "page";
        }
    }
}
