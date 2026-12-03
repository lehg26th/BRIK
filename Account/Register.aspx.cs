using System;
using System.Web.UI;
using BRIK.Application.Abstractions;

namespace BRIK.Account
{
    /// <summary>
    /// Stand-alone registration page (UC-01) and the no-JavaScript fallback of the header auth modal.
    /// The form itself is Controls/RegisterForm.ascx.
    /// </summary>
    public partial class Register : Page
    {
        private readonly ICurrentUser _currentUser;

        public Register(ICurrentUser currentUser)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            _currentUser = currentUser;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (_currentUser.IsAuthenticated)
            {
                Response.Redirect("~/", false);
                Context.ApplicationInstance.CompleteRequest();
            }
        }
    }
}
