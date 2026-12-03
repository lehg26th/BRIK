using System;
using System.Web.UI;
using BRIK.Security;

namespace BRIK.Account
{
    public partial class Logout : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            FormsAuthHelper.SignOut(Context);
            Response.Redirect("~/", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
