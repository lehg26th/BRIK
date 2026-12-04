using System;
using System.Web.UI;

namespace BRIK.Account
{
    /// <summary>
    /// Legacy URL of the password change form (F-07). The form now lives in the settings tab of
    /// /Account/Profile.aspx, so this page only redirects there to keep old links working.
    /// </summary>
    public partial class ChangePassword : Page
    {
        private const string SettingsUrl = "~/Account/Profile.aspx";
        private const string SettingsFragment = "#settings";

        protected void Page_Load(object sender, EventArgs e)
        {
            Response.Redirect(ResolveUrl(SettingsUrl) + SettingsFragment, false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
