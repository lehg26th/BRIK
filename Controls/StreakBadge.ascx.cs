using System;
using System.Globalization;
using System.Web.UI;
using BRIK.Application.Accounts;

namespace BRIK.Controls
{
    /// <summary>
    /// Compact header streak badge with dropdown breakdown (Current, Grace/Active/Broken, Best record).
    /// Displays only for signed-in users inside <see cref="SiteMaster"/>.
    /// </summary>
    public partial class StreakBadge : UserControl
    {
        public StreakSummaryDto Streak { get; set; }

        protected string CurrentStreakText
        {
            get { return SafeStreak.CurrentStreakDays.ToString(CultureInfo.InvariantCulture); }
        }

        protected string ButtonStateCssClass
        {
            get
            {
                switch (SafeStreak.Status)
                {
                    case StreakStatus.Active:
                        return "brik-streak-btn brik-streak-btn--active";
                    case StreakStatus.GracePeriod:
                        return "brik-streak-btn brik-streak-btn--grace";
                    default:
                        return "brik-streak-btn brik-streak-btn--broken";
                }
            }
        }

        protected string ButtonAriaLabel
        {
            get
            {
                int days = SafeStreak.CurrentStreakDays;
                switch (SafeStreak.Status)
                {
                    case StreakStatus.Active:
                        return string.Format(CultureInfo.InvariantCulture, "Chuỗi làm bài: {0} ngày (hôm nay đã hoàn thành)", days);
                    case StreakStatus.GracePeriod:
                        return string.Format(CultureInfo.InvariantCulture, "Chuỗi làm bài: {0} ngày (hôm nay chưa nộp bài)", days);
                    default:
                        return "Chuỗi làm bài: 0 ngày";
                }
            }
        }

        protected string HeadlineText
        {
            get
            {
                int days = SafeStreak.CurrentStreakDays;
                return days > 0
                    ? string.Format(CultureInfo.InvariantCulture, "Chuỗi {0} ngày", days)
                    : "Chưa có chuỗi hiện tại";
            }
        }

        protected string StatusLabel
        {
            get
            {
                switch (SafeStreak.Status)
                {
                    case StreakStatus.Active:
                        return "Đã giữ hôm nay";
                    case StreakStatus.GracePeriod:
                        return "Chờ hôm nay";
                    default:
                        return "0 ngày";
                }
            }
        }

        protected string StatusPillCssClass
        {
            get
            {
                switch (SafeStreak.Status)
                {
                    case StreakStatus.Active:
                        return "brik-streak-pill--active";
                    case StreakStatus.GracePeriod:
                        return "brik-streak-pill--grace";
                    default:
                        return "brik-streak-pill--broken";
                }
            }
        }

        protected string HintText
        {
            get
            {
                StreakSummaryDto s = SafeStreak;
                switch (s.Status)
                {
                    case StreakStatus.Active:
                        return "Bạn đã nộp bài trong hôm nay. Chuỗi ngày liên tiếp đã được ghi nhận.";
                    case StreakStatus.GracePeriod:
                        return string.Format(
                            CultureInfo.InvariantCulture,
                            "Hôm nay bạn chưa nộp bài. Nộp 1 bài trước cuối ngày để nâng chuỗi lên {0} ngày.",
                            s.CurrentStreakDays + 1);
                    default:
                        return s.BestStreakDays > 0
                            ? "Chuỗi trước đã ngắt. Nộp 1 bài hôm nay để bắt đầu lại chuỗi mới."
                            : "Nộp bài tập đầu tiên để khởi động chuỗi luyện tập mỗi ngày.";
                }
            }
        }

        protected string ActionUrl
        {
            get { return ResolveUrl(SafeStreak.IsActiveToday ? "~/Account/Profile.aspx" : "~/Problems/?pick=1"); }
        }

        protected string ActionIcon
        {
            get { return SafeStreak.IsActiveToday ? "user" : "code"; }
        }

        protected string ActionText
        {
            get { return SafeStreak.IsActiveToday ? "Xem hồ sơ cá nhân" : "Làm bài giữ chuỗi"; }
        }

        private StreakSummaryDto SafeStreak
        {
            get { return Streak ?? StreakSummaryDto.Empty; }
        }

        protected override void OnPreRender(EventArgs e)
        {
            phGraceDot.Visible = SafeStreak.Status == StreakStatus.GracePeriod;
            base.OnPreRender(e);
        }
    }
}
