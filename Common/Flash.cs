using System;
using System.Text;
using System.Web;

namespace BRIK.Common
{
    /// <summary>
    /// One-time (TempData-style) flash notification helper.
    /// Prefers Session when available and falls back to an HttpOnly cookie.
    /// </summary>
    public static class Flash
    {
        public const int MaxLength = 500;
        public const string SessionKey = "BrikFlashNotice";
        public const string CookieName = "brik_flash";
        public const string SessionAbandonedItemKey = "BrikSessionAbandoned";

        public static void Set(HttpContext context, FlashType type, string message)
        {
            if (context == null)
            {
                return;
            }

            string normalized = NormalizeMessage(message);
            if (string.IsNullOrEmpty(normalized))
            {
                return;
            }

            var notice = new FlashNotice(type, normalized);
            bool sessionAbandoned = context.Items[SessionAbandonedItemKey] is bool abandoned && abandoned;
            if (context.Session != null && !sessionAbandoned)
            {
                context.Session[SessionKey] = notice;

                // Single slot: a cookie notice left by an earlier redirect (e.g. sign-in) must not
                // reappear one page after this newer notice.
                if (context.Request != null && context.Request.Cookies[CookieName] != null)
                {
                    ExpireCookie(context);
                }

                return;
            }

            if (context.Response != null)
            {
                var cookie = new HttpCookie(CookieName, SerializeCookie(notice.Type, notice.Message))
                {
                    HttpOnly = true,
                    Secure = context.Request != null && context.Request.IsSecureConnection,
                    SameSite = SameSiteMode.Lax,
                    Path = "/"
                };
                context.Response.Cookies.Set(cookie);
            }
        }

        public static FlashNotice Take(HttpContext context)
        {
            if (context == null)
            {
                return null;
            }

            if (context.Session != null)
            {
                FlashNotice sessionNotice = context.Session[SessionKey] as FlashNotice;
                if (sessionNotice != null)
                {
                    context.Session.Remove(SessionKey);
                    return sessionNotice;
                }
            }

            if (context.Request != null)
            {
                HttpCookie cookie = context.Request.Cookies[CookieName];
                if (cookie != null)
                {
                    ExpireCookie(context);
                    return ParseCookie(cookie.Value);
                }
            }

            return null;
        }

        public static string NormalizeMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                return string.Empty;
            }

            string trimmed = message.Trim();
            return trimmed.Length <= MaxLength ? trimmed : trimmed.Substring(0, MaxLength);
        }

        public static string SerializeCookie(FlashType type, string message)
        {
            string normalized = NormalizeMessage(message);
            string encoded = Convert.ToBase64String(Encoding.UTF8.GetBytes(normalized));
            return ((int)type).ToString() + "|" + encoded;
        }

        public static FlashNotice ParseCookie(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return null;
            }

            int sep = raw.IndexOf('|');
            if (sep <= 0 || sep >= raw.Length - 1)
            {
                return null;
            }

            int typeInt;
            if (!int.TryParse(raw.Substring(0, sep), out typeInt) || !Enum.IsDefined(typeof(FlashType), typeInt))
            {
                return null;
            }

            try
            {
                byte[] bytes = Convert.FromBase64String(raw.Substring(sep + 1));
                string message = NormalizeMessage(Encoding.UTF8.GetString(bytes));
                if (string.IsNullOrEmpty(message))
                {
                    return null;
                }

                return new FlashNotice((FlashType)typeInt, message);
            }
            catch (FormatException)
            {
                return null;
            }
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
