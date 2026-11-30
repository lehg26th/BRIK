using System;
using System.Web.UI;

namespace BRIK
{
    /// <summary>
    /// Home page. Content is static for now: there is no statistics/problem query service yet.
    /// TODO(T12/T37): inject the problem/statistics services via the constructor (DI from T08),
    /// load featured problems and site stats with RegisterAsyncTask and bind them (F-15).
    /// </summary>
    public partial class _Default : Page
    {
        protected void Page_Init(object sender, EventArgs e)
        {
            // Dark, grid-background look of the home page (landing.css is linked in HeadContent).
            Master.UseLandingLayout();
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // "Create account" call-to-action only makes sense for guests.
            phCtaRegister.Visible = !Master.IsSignedIn;
        }
    }
}
