using System;
using System.Web.UI;
using BRIK.Common;

namespace BRIK
{
    public partial class ErrorPage : Page
    {
        protected string ReferenceCode { get; private set; } = string.Empty;

        protected void Page_Load(object sender, EventArgs e)
        {
            Response.TrySkipIisCustomErrors = true;
            if (Response.StatusCode < 400)
            {
                Response.StatusCode = 500;
            }

            ReferenceCode = ErrorPages.GetReference(Context);
        }
    }
}
