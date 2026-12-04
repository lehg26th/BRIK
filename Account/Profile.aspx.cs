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
            litRank.Text = "--";
            litCreatedAt.Text = profile.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

            bool isAdmin = profile.Role == Role.Admin;
            litRoleText.Text = isAdmin ? "Quản trị viên" : "Thành viên";
            litRoleShort.Text = isAdmin ? "Admin" : "Member";

            string pointsText = FormatNumber(profile.TotalPoints);
            string solvedText = FormatNumber(profile.SolvedTotal);
            string acRateText = profile.AcceptanceRatePercent.ToString("0.#", CultureInfo.CurrentCulture) + "%";

            litPoints.Text = pointsText;
            litSolvedCount.Text = solvedText;
            litCppCount.Text = FormatNumber(profile.CppSolved);
            litPythonCount.Text = FormatNumber(profile.PythonSolved);
            litCSharpCount.Text = FormatNumber(profile.CSharpSolved);

            litSolvedCountCenter.Text = solvedText;
            litTotalProblems.Text = FormatNumber(profile.TotalProblems);
            litAcceptanceRate.Text = acRateText;

            litEasySolved.Text = FormatNumber(profile.EasySolved);
            litEasyTotal.Text = FormatNumber(profile.EasyTotal);
            litMediumSolved.Text = FormatNumber(profile.MediumSolved);
            litMediumTotal.Text = FormatNumber(profile.MediumTotal);
            litHardSolved.Text = FormatNumber(profile.HardSolved);
            litHardTotal.Text = FormatNumber(profile.HardTotal);

            SetBarWidth(barEasy, profile.EasySolved, profile.EasyTotal);
            SetBarWidth(barMedium, profile.MediumSolved, profile.MediumTotal);
            SetBarWidth(barHard, profile.HardSolved, profile.HardTotal);

            litTotalSubmissions.Text = FormatNumber(profile.TotalSubmissions);
            litAcceptedSubmissions.Text = FormatNumber(profile.AcceptedSubmissions);
            litOverviewAcRate.Text = acRateText;
            litOverviewPoints.Text = pointsText;

            litVbAc.Text = FormatNumber(profile.AcceptedSubmissions);
            litVbWa.Text = FormatNumber(profile.WrongAnswerSubmissions);
            litVbTle.Text = FormatNumber(profile.TimeLimitSubmissions);
            litVbOther.Text = FormatNumber(profile.OtherFailedSubmissions);

            SetBarWidth(vbAc, profile.AcceptedSubmissions, profile.TotalSubmissions);
            SetBarWidth(vbWa, profile.WrongAnswerSubmissions, profile.TotalSubmissions);
            SetBarWidth(vbTle, profile.TimeLimitSubmissions, profile.TotalSubmissions);
            SetBarWidth(vbOther, profile.OtherFailedSubmissions, profile.TotalSubmissions);
        }

        private static void SetBarWidth(HtmlGenericControl bar, int value, int total)
        {
            double pct = total <= 0 ? 0.0 : Math.Min(100.0, Math.Round(value * 100.0 / total, 1));
            bar.Style["width"] = pct.ToString("0.#", CultureInfo.InvariantCulture) + "%";
        }

        private static string FormatNumber(int value)
        {
            return value.ToString("N0", CultureInfo.CurrentCulture);
        }
    }
}
