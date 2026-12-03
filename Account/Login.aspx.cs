using System;
using System.Web.UI;
using BRIK.Application.Abstractions;
using BRIK.Security;

namespace BRIK.Account
{
    /// <summary>
    /// Stand-alone sign-in page (UC-02): Forms Authentication loginUrl and the no-JavaScript fallback of
    /// the header auth modal. The form itself is Controls/LoginForm.ascx.
    /// </summary>
    public partial class Login : Page
    {
        private readonly ICurrentUser _currentUser;

        public Login(ICurrentUser currentUser)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            _currentUser = currentUser;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (_currentUser.IsAuthenticated)
            {
                Response.Redirect(FormsAuthHelper.SafeReturnUrl(Request.QueryString["ReturnUrl"]), false);
                Context.ApplicationInstance.CompleteRequest();
            }
        }
    }
}
