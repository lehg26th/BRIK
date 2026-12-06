using System.Web;
using BRIK.Application.Accounts;

namespace BRIK.Security
{
    /// <summary>
    /// Request-scoped carrier (stored in <see cref="HttpContext.Items"/>) passing the user's
    /// daily-submission streak from <see cref="FormsAuthHelper"/> to <see cref="SiteMaster"/>
    /// without requiring child pages (including non-async error pages) to register async tasks.
    /// </summary>
    public static class StreakContext
    {
        private const string ItemsKey = "__brik_header_streak";

        public static void Set(HttpContext context, StreakSummaryDto streak)
        {
            if (context == null) return;
            context.Items[ItemsKey] = streak ?? StreakSummaryDto.Empty;
        }

        public static void Clear(HttpContext context)
        {
            if (context == null) return;
            context.Items.Remove(ItemsKey);
        }

        public static StreakSummaryDto Get(HttpContext context)
        {
            if (context == null) return StreakSummaryDto.Empty;
            var streak = context.Items[ItemsKey] as StreakSummaryDto;
            return streak ?? StreakSummaryDto.Empty;
        }
    }
}
