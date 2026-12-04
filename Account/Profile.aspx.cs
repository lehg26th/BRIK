using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using BRIK.Application.Accounts;
using BRIK.Application.Common;
using BRIK.Domain.Enums;

namespace BRIK.Account
{
    /// <summary>
    /// Signed-in user's own profile and personal statistics (F-06, F-33, GĐ-05).
    /// Ignores any query-string id/userId: ownership is enforced exclusively via <see cref="IAccountProfileService"/>.
    /// </summary>
    public partial class Profile : Page
    {
        private readonly IAccountProfileService _profileService;

        protected Profile()
        {
        }

        public Profile(IAccountProfileService profileService)
        {
            if (profileService == null) throw new ArgumentNullException("profileService");
            _profileService = profileService;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                RegisterAsyncTask(new PageAsyncTask(LoadProfileAsync));
            }
        }

        private async Task LoadProfileAsync(CancellationToken cancellationToken)
        {
            Result<UserProfileDto> result = await _profileService.GetCurrentProfileAsync(cancellationToken);
            if (result.IsFailure)
            {
                if (result.Error.Type == ErrorType.Forbidden)
                {
                    FormsAuthentication.RedirectToLoginPage();
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }

                throw new HttpException(404, "Profile not found.");
            }

            BindProfile(result.Value);
        }

        private void BindProfile(UserProfileDto profile)
        {
            string userName = profile.UserName ?? string.Empty;
            litAvatarInitial.Text = userName.Length > 0
                ? char.ToUpperInvariant(userName[0]).ToString()
                : "?";
            litUserName.Text = userName;
            litEmail.Text = profile.Email ?? string.Empty;
            litRole.Text = profile.Role == Role.Admin ? "Quản trị viên" : "Thành viên";
            litCreatedAt.Text = profile.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

            litTotalPoints.Text = FormatNumber(profile.TotalPoints);
            litSolvedTotal.Text = FormatNumber(profile.SolvedTotal);
            litTotalProblems.Text = FormatNumber(profile.TotalProblems);
            litTotalSubmissions.Text = FormatNumber(profile.TotalSubmissions);
            litAcceptedSubmissions.Text = FormatNumber(profile.AcceptedSubmissions);
            litAcceptanceRate.Text = profile.AcceptanceRatePercent.ToString("0.#", CultureInfo.CurrentCulture) + "%";

            litEasySolved.Text = FormatNumber(profile.EasySolved);
            litEasyTotal.Text = FormatNumber(profile.EasyTotal);
            litMediumSolved.Text = FormatNumber(profile.MediumSolved);
            litMediumTotal.Text = FormatNumber(profile.MediumTotal);
            litHardSolved.Text = FormatNumber(profile.HardSolved);
            litHardTotal.Text = FormatNumber(profile.HardTotal);

            SetBarWidth(barEasy, profile.EasySolved, profile.EasyTotal);
            SetBarWidth(barMedium, profile.MediumSolved, profile.MediumTotal);
            SetBarWidth(barHard, profile.HardSolved, profile.HardTotal);
        }

        private static void SetBarWidth(HtmlGenericControl bar, int solved, int total)
        {
            int pct = total <= 0 ? 0 : Math.Min(100, (int)Math.Round(solved * 100.0 / total));
            bar.Style["width"] = pct.ToString(CultureInfo.InvariantCulture) + "%";
        }

        private static string FormatNumber(int value)
        {
            return value.ToString("N0", CultureInfo.CurrentCulture);
        }
    }
}
