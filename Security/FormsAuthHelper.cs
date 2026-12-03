using System;
using System.Globalization;
using System.Security.Claims;
using System.Web;
using System.Web.Security;
using BRIK.Common;

namespace BRIK.Security
{
    /// <summary>
    /// Forms Authentication helper: issues tickets carrying UserId + Role, restores ClaimsPrincipal
    /// in Global.Application_PostAuthenticateRequest (so HttpCurrentUser and &lt;location&gt; work),
    /// validates local ReturnUrl (anti-open-redirect), and clears auth + session on sign-out.
    /// </summary>
    public static class FormsAuthHelper
    {
        private const int RememberDays = 14;
        private const int SessionMinutes = 30;

        public static void SignIn(HttpContext context, int userId, string userName, string role, bool rememberMe)
        {
            if (context == null) throw new ArgumentNullException("context");

            // Mitigate session fixation: clear any pre-login session before issuing the auth ticket.
            if (context.Session != null)
            {
                context.Session.Abandon();
                context.Items[Flash.SessionAbandonedItemKey] = true;
            }

            DateTime now = DateTime.UtcNow;
            DateTime expires = rememberMe ? now.AddDays(RememberDays) : now.AddMinutes(SessionMinutes);
            string userData = userId.ToString(CultureInfo.InvariantCulture) + "|" + (role ?? string.Empty);

            var ticket = new FormsAuthenticationTicket(
                2,
                userName,
                now,
                expires,
                rememberMe,
                userData,
                FormsAuthentication.FormsCookiePath);

            string encrypted = FormsAuthentication.Encrypt(ticket);
            var cookie = new HttpCookie(FormsAuthentication.FormsCookieName, encrypted)
            {
                HttpOnly = true,
                Secure = FormsAuthentication.RequireSSL && context.Request.IsSecureConnection,
                SameSite = SameSiteMode.Lax,
                Path = FormsAuthentication.FormsCookiePath
            };

            if (rememberMe)
            {
                cookie.Expires = expires;
            }

            context.Response.Cookies.Set(cookie);
        }

        public static void SignOut(HttpContext context)
        {
            if (context == null) return;

            FormsAuthentication.SignOut();

            if (context.Session != null)
            {
                context.Session.Clear();
                context.Session.Abandon();
                context.Items[Flash.SessionAbandonedItemKey] = true;
            }

            ExpireCookie(context, FormsAuthentication.FormsCookieName, FormsAuthentication.FormsCookiePath);
            ExpireCookie(context, "ASP.NET_SessionId", "/");
        }

        public static void RestorePrincipal(HttpContext context)
        {
            if (context == null || context.User == null || !context.User.Identity.IsAuthenticated)
            {
                return;
            }

            var formsIdentity = context.User.Identity as FormsIdentity;
            if (formsIdentity == null || formsIdentity.Ticket == null)
            {
                return;
            }

            string[] parts = (formsIdentity.Ticket.UserData ?? string.Empty).Split('|');
            if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
            {
                return;
            }

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, parts[0]),
                new Claim(ClaimTypes.Role, parts[1])
            };

            var principal = new ClaimsPrincipal(new ClaimsIdentity(formsIdentity, claims));
            context.User = principal;
        }

        public static string SafeReturnUrl(string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(returnUrl))
            {
                return "~/";
            }

            string trimmed = returnUrl.Trim();
            if (trimmed.StartsWith("/", StringComparison.Ordinal)
                && !trimmed.StartsWith("//", StringComparison.Ordinal)
                && !trimmed.StartsWith("/\\", StringComparison.Ordinal))
            {
                return trimmed;
            }

            return "~/";
        }

        private static void ExpireCookie(HttpContext context, string name, string path)
        {
            if (string.IsNullOrEmpty(name)) return;

            context.Response.Cookies.Set(new HttpCookie(name, string.Empty)
            {
                HttpOnly = true,
                Secure = context.Request != null && context.Request.IsSecureConnection,
                SameSite = SameSiteMode.Lax,
                Path = string.IsNullOrEmpty(path) ? "/" : path,
                Expires = DateTime.UtcNow.AddDays(-1)
            });
        }
    }
}
