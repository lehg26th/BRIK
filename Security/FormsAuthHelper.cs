using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Claims;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Security;
using BRIK.Application.Abstractions;
using BRIK.Application.Accounts;
using BRIK.Common;

namespace BRIK.Security
{
    /// <summary>
    /// Forms Authentication helper: issues tickets carrying UserId + Role, restores ClaimsPrincipal
    /// in Global.Application_PostAuthenticateRequest (so HttpCurrentUser and &lt;location&gt; work),
    /// revokes sessions of admin-locked accounts, validates local ReturnUrl
    /// (anti-open-redirect), and clears auth + session on sign-out.
    /// </summary>
    public static class FormsAuthHelper
    {
        private const int RememberDays = 14;
        private const int SessionMinutes = 30;

        private static readonly HashSet<string> StaticAssetExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".css", ".js", ".map", ".png", ".jpg", ".jpeg", ".gif", ".svg", ".ico", ".webp",
            ".woff", ".woff2", ".ttf", ".eot", ".mp4", ".webm", ".axd"
        };

        public static void SignIn(HttpContext context, int userId, string userName, string role, bool rememberMe)
        {
            if (context == null) throw new ArgumentNullException("context");

            // Mitigate session fixation: clear any pre-login session before issuing the auth ticket.
            if (context.Session != null)
            {
                context.Session.Abandon();
                context.Items[Flash.SessionAbandonedItemKey] = true;
            }

            IssueAuthCookie(context, userId, userName, role, rememberMe);
        }

        /// <summary>
        /// Re-issues the encrypted Forms Authentication cookie with an updated identity (e.g. after a user name
        /// change) while keeping the existing persistence setting and active session intact.
        /// </summary>
        public static void RefreshIdentity(HttpContext context, int userId, string userName, string role)
        {
            if (context == null) throw new ArgumentNullException("context");

            FormsIdentity formsIdentity = context.User != null ? context.User.Identity as FormsIdentity : null;
            bool rememberMe = formsIdentity != null && formsIdentity.Ticket != null && formsIdentity.Ticket.IsPersistent;
            IssueAuthCookie(context, userId, userName, role, rememberMe);
        }

        private static void IssueAuthCookie(HttpContext context, int userId, string userName, string role, bool rememberMe)
        {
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
            StreakContext.Clear(context);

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
            FormsIdentity formsIdentity;
            int userId;
            string role;
            if (!TryParseTicket(context, out formsIdentity, out userId, out role))
            {
                return;
            }

            SetPrincipal(context, formsIdentity, userId, role);
        }

        /// <summary>
        /// Restores the ClaimsPrincipal and, for dynamic requests, checks the database to revoke
        /// sessions of accounts locked by an Admin and keep Role claims fresh.
        /// Takes <see cref="IAccountProfileReadStore"/> (never <see cref="ICurrentUser"/>) so the scoped
        /// <see cref="HttpCurrentUser"/> is only instantiated after <c>context.User</c> carries the claims.
        /// </summary>
        public static async Task RestoreAndValidatePrincipalAsync(HttpContext context, IAccountProfileReadStore profileReadStore)
        {
            FormsIdentity formsIdentity;
            int userId;
            string cookieRole;
            if (!TryParseTicket(context, out formsIdentity, out userId, out cookieRole))
            {
                return;
            }

            if (profileReadStore == null || IsStaticAssetRequest(context))
            {
                SetPrincipal(context, formsIdentity, userId, cookieRole);
                return;
            }

            ActiveUserStateDto state = await profileReadStore
                .GetActiveUserStateAsync(userId, CancellationToken.None);

            if (state == null || state.IsLocked)
            {
                StreakContext.Clear(context);
                ClearPrincipal(context);
                return;
            }

            StreakContext.Set(context, state.Streak);
            SetPrincipal(context, formsIdentity, state.UserId, state.Role.ToString());
        }

        /// <summary>Same-origin redirect target or "~/"; rules live in <see cref="ReturnUrlPolicy"/>.</summary>
        public static string SafeReturnUrl(string returnUrl)
        {
            return ReturnUrlPolicy.ToSafeLocalUrl(returnUrl);
        }

        /// <summary>
        /// True when <paramref name="returnUrl"/> resolves to a path under /Admin, even percent-encoded.
        /// Used by Login.aspx to avoid a redirect loop when an authenticated non-Admin is bounced from /Admin.
        /// </summary>
        public static bool IsAdminReturnUrl(string returnUrl)
        {
            return ReturnUrlPolicy.IsAdminPath(returnUrl);
        }

        private static bool TryParseTicket(HttpContext context, out FormsIdentity formsIdentity, out int userId, out string role)
        {
            formsIdentity = null;
            userId = 0;
            role = null;

            if (context == null || context.User == null || !context.User.Identity.IsAuthenticated)
            {
                return false;
            }

            formsIdentity = context.User.Identity as FormsIdentity;
            if (formsIdentity == null || formsIdentity.Ticket == null)
            {
                return false;
            }

            string[] parts = (formsIdentity.Ticket.UserData ?? string.Empty).Split('|');
            if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
            {
                return false;
            }

            if (!int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out userId) || userId <= 0)
            {
                return false;
            }

            role = parts[1];
            return true;
        }

        private static void SetPrincipal(HttpContext context, FormsIdentity formsIdentity, int userId, string role)
        {
            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId.ToString(CultureInfo.InvariantCulture)),
                new Claim(ClaimTypes.Role, role)
            };

            var principal = new ClaimsPrincipal(new ClaimsIdentity(formsIdentity, claims));
            context.User = principal;
        }

        private static void ClearPrincipal(HttpContext context)
        {
            SignOut(context);
            context.User = new GenericPrincipal(new GenericIdentity(string.Empty), Array.Empty<string>());
        }

        private static bool IsStaticAssetRequest(HttpContext context)
        {
            if (context == null || context.Request == null)
            {
                return false;
            }

            string path = context.Request.AppRelativeCurrentExecutionFilePath ?? string.Empty;
            string ext = Path.GetExtension(path);
            return !string.IsNullOrEmpty(ext) && StaticAssetExtensions.Contains(ext);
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
