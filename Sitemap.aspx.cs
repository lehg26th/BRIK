using System;
using System.Web.UI;
using BRIK.Domain.Enums;

namespace BRIK
{
    public partial class SitemapPage : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            bool signedIn = Request.IsAuthenticated;

            phGuestLinks.Visible = !signedIn;
            phMemberLinks.Visible = signedIn;
            phAdminGroup.Visible = signedIn && User.IsInRole(nameof(Role.Admin));
        }
    }
}
