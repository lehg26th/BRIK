using System;
using System.Web.UI;

namespace BRIK
{
    public partial class NotFoundPage : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            Response.TrySkipIisCustomErrors = true;
            Response.StatusCode = 404;
        }
    }
}
