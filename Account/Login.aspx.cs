using System;
using System.Web.UI;
using BRIK.Application.Abstractions;
using BRIK.Common;
using BRIK.Security;

namespace BRIK.Account
{
    /// <summary>
    /// Stand-alone sign-in page (UC-02): Forms Authentication loginUrl and the no-JavaScript fallback of
    /// the header auth modal. The form itself is Controls/LoginForm.ascx.
    /// </summary>
    public partial class Login : Page
    {
        private const string AdminAccessDeniedMessage = "Bạn không có quyền truy cập khu vực quản trị.";

        private readonly ICurrentUser _currentUser;

        public Login(ICurrentUser currentUser)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            _currentUser = currentUser;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!_currentUser.IsAuthenticated)
            {
                return;
            }

            string returnUrl = Request.QueryString["ReturnUrl"];
            string target = FormsAuthHelper.SafeReturnUrl(returnUrl);

            // A signed-in non-Admin bounced from /Admin by <location path="Admin"> (F-05 AC2) goes home with
            // a warning toast instead of looping back to /Admin.
            if (!_currentUser.IsAdmin && FormsAuthHelper.IsAdminReturnUrl(returnUrl))
            {
                Flash.Set(Context, FlashType.Warning, AdminAccessDeniedMessage);
                target = "~/";
            }

            Response.Redirect(target, false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
