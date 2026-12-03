using System;
using System.Web;
using BRIK.Common;
using BRIK.Security;

namespace BRIK
{
    /// <summary>
    /// Application events: DI container lifecycle (T08), global error handling (T10),
    /// and Forms Auth principal restoration (T21).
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

        protected void Application_PostAuthenticateRequest(object sender, EventArgs e)
        {
            FormsAuthHelper.RestorePrincipal(Context);
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            HttpContext ctx = HttpContext.Current;
            Exception ex = Server.GetLastError();
            if (ctx == null || ex == null)
            {
                return;
            }

            int clientCode = ErrorPages.GetClientHttpCode(ex);
            if (clientCode == 404)
            {
                ErrorLogger.LogNotFound(ctx.Request);
                Server.ClearError();
                ctx.Response.Clear();
                ErrorPages.Render(ctx, 404, string.Empty);
                return;
            }

            int statusCode = (clientCode >= 400 && clientCode < 500) ? clientCode : 500;
            string reference = ErrorPages.NewReference();
            ErrorLogger.LogUnhandled(reference, ctx.Request, ex);
            Server.ClearError();
            ctx.Response.Clear();
            ErrorPages.Render(ctx, statusCode, reference);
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
