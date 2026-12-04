using System;
using System.Threading;
using System.Web;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using BRIK.Common;

[assembly: PreApplicationStartMethod(typeof(BRIK.App_Start.BreadcrumbStyleStartup), "Initialize")]

namespace BRIK.App_Start
{
    /// <summary>
    /// Attaches <c>~/Content/css/breadcrumb.css</c> to <see cref="BRIK.Problems.Detail"/> additively
    /// without modifying <c>Problems/Detail.aspx</c>, <c>Site.Master</c>, or existing CSS files.
    /// </summary>
    public static class BreadcrumbStyleStartup
    {
        private static int _initialized;

        public static void Initialize()
        {
            if (Interlocked.Exchange(ref _initialized, 1) == 1)
            {
                return;
            }

            HttpApplication.RegisterModule(typeof(BreadcrumbStyleModule));
        }

        internal sealed class BreadcrumbStyleModule : IHttpModule
        {
            public void Init(HttpApplication context)
            {
                if (context == null) return;

                context.PreRequestHandlerExecute += OnPreRequestHandlerExecute;
            }

            public void Dispose()
            {
            }

            private static void OnPreRequestHandlerExecute(object sender, EventArgs e)
            {
                var app = sender as HttpApplication;
                var ctx = app != null ? app.Context : HttpContext.Current;
                var page = ctx != null ? ctx.Handler as Page : null;
                if (page == null)
                {
                    return;
                }

                if (page is BRIK.Problems.Detail)
                {
                    page.PreRenderComplete += OnPagePreRenderComplete;
                }
            }

            private static void OnPagePreRenderComplete(object sender, EventArgs e)
            {
                var page = sender as Page;
                if (page == null || page.Header == null)
                {
                    return;
                }

                var link = new HtmlLink();
                link.Href = Asset.Url("~/Content/css/breadcrumb.css");
                link.Attributes["rel"] = "stylesheet";
                page.Header.Controls.Add(link);
            }
        }
    }
}
