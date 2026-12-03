using System.Web;

namespace BRIK.Controls
{
    /// <summary>
    /// One-time signal, kept in Session across the redirect that follows a successful registration
    /// from the auth modal, telling the next page to open the modal on the sign-in tab and to show
    /// the success flash inside it (instead of the global flash bar).
    /// </summary>
    internal static class AuthModalSignal
    {
        private const string SessionKey = "BrikAuthModalOpenLogin";

        public static void RequestLoginTab(HttpContext context)
        {
            if (context == null || context.Session == null)
            {
                return;
            }

            context.Session[SessionKey] = true;
        }

        public static bool TakeLoginTabRequest(HttpContext context)
        {
            if (context == null || context.Session == null || context.Session[SessionKey] == null)
            {
                return false;
            }

            context.Session.Remove(SessionKey);
            return true;
        }
    }
}
