using System;
using System.Web;
using System.Web.UI;
using BRIK.Common;

namespace BRIK.Controls
{
    /// <summary>
    /// One-time signal across redirects telling the next public async page to open the auth modal
    /// on the sign-in tab and display any pending flash inside the modal. Falls back to an HttpOnly
    /// cookie when Session was abandoned (e.g. switch-account sign-out).
    /// </summary>
    internal static class AuthModalSignal
    {
        private const string SessionKey = "BrikAuthModalOpenLogin";
        private const string CookieName = "brik_auth_modal";

        public static void RequestLoginTab(HttpContext context)
        {
            if (context == null)
            {
                return;
            }

            bool sessionAbandoned = context.Items[Flash.SessionAbandonedItemKey] is bool abandoned && abandoned;
            if (context.Session != null && !sessionAbandoned)
            {
                context.Session[SessionKey] = true;
                if (context.Request != null && context.Request.Cookies[CookieName] != null)
                {
                    ExpireCookie(context);
                }
                return;
            }

            if (context.Response != null)
            {
                context.Response.Cookies.Set(new HttpCookie(CookieName, "1")
                {
                    HttpOnly = true,
                    Secure = context.Request != null && context.Request.IsSecureConnection,
                    SameSite = SameSiteMode.Lax,
                    Path = "/"
                });
            }
        }

        public static bool TakeLoginTabRequest(HttpContext context)
        {
            if (context == null)
            {
                return false;
            }

            if (context.Session != null && context.Session[SessionKey] != null)
            {
                context.Session.Remove(SessionKey);
                return true;
            }

            if (context.Request != null && context.Request.Cookies[CookieName] != null)
            {
                ExpireCookie(context);
                return true;
            }

            return false;
        }

        public static bool CanHostPublicAuthModal(Page page, HttpRequest request)
        {
            if (page == null || !page.IsAsync || request == null)
            {
                return false;
            }

            string path = request.AppRelativeCurrentExecutionFilePath ?? string.Empty;
            return !path.StartsWith("~/Admin/", StringComparison.OrdinalIgnoreCase)
                && !path.StartsWith("~/Submissions/", StringComparison.OrdinalIgnoreCase)
                && !path.StartsWith("~/Account/", StringComparison.OrdinalIgnoreCase)
                && !path.Equals(ErrorPages.ErrorPath, StringComparison.OrdinalIgnoreCase)
                && !path.Equals(ErrorPages.NotFoundPath, StringComparison.OrdinalIgnoreCase);
        }

        private static void ExpireCookie(HttpContext context)
        {
            if (context.Response == null)
            {
                return;
            }

            context.Response.Cookies.Set(new HttpCookie(CookieName, string.Empty)
            {
                HttpOnly = true,
                Secure = context.Request != null && context.Request.IsSecureConnection,
                SameSite = SameSiteMode.Lax,
                Path = "/",
                Expires = DateTime.UtcNow.AddDays(-1)
            });
        }
    }
}
