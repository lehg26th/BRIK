using System;
using System.Web;

namespace BRIK
{
    /// <summary>
    /// Application events. Only wiring lives here: DI container (T08).
    /// TODO(T10): Application_Error + error pages. TODO(T21): Application_PostAuthenticateRequest (restore principal).
    /// </summary>
    public class Global : HttpApplication
    {
        protected void Application_Start(object sender, EventArgs e)
        {
            DependencyConfig.Register();
        }

        protected void Application_BeginRequest(object sender, EventArgs e)
        {
            DependencyConfig.BeginRequest(Context);
        }

        protected void Application_EndRequest(object sender, EventArgs e)
        {
            DependencyConfig.EndRequest(Context);
        }

        protected void Application_End(object sender, EventArgs e)
        {
            DependencyConfig.Shutdown();
        }
    }
}
