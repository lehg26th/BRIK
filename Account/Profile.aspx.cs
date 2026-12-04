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
using BRIK.Common;
using BRIK.Domain.Enums;

namespace BRIK.Account
{
    /// <summary>
    /// Signed-in user's own profile, personal statistics (F-06, F-33, GĐ-05) and inline password change (F-07, GĐ-01).
    /// Ignores any query-string id/userId: ownership is enforced exclusively via <see cref="IAccountProfileService"/>.
    /// </summary>
    // TODO(T37): bind the leaderboard rank (data-slot="t37-rank", litRank shows "--" until then).
    // TODO(T37): fill the algorithm skill breakdown (data-slot="t37-skills").
    // TODO(T31): bind the recent submissions feed (data-slot="t37-activity", empty state until then).
    public partial class Profile : Page
    {
        private const string PasswordSuccessMessage = "Đổi mật khẩu thành công.";

        private readonly IAccountProfileService _profileService;

        protected Profile()
        {
        }

        public Profile(IAccountProfileService profileService)
        {
            if (profileService == null) throw new ArgumentNullException("profileService");
            _profileService = profileService;
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            Page.UnobtrusiveValidationMode = UnobtrusiveValidationMode.None;
            revNewPassword.ValidationExpression = AccountInputPatterns.Password;
            revNewPassword.ErrorMessage = AccountService.PasswordLengthMessage;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                RegisterAsyncTask(new PageAsyncTask(LoadProfileAsync));
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ValidationDisplay.DisableNativeValidation(Page);
            ValidationDisplay.HighlightInvalidInputs(Page);
        }

        protected void btnChangePassword_Click(object sender, EventArgs e)
        {
            ActivateTab("settings");
            pnlPasswordError.Visible = false;
            litPasswordError.Text = string.Empty;

            if (!Page.IsValid)
            {
                return;
            }

            RegisterAsyncTask(new PageAsyncTask(ChangePasswordAsync));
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

        private async Task ChangePasswordAsync(CancellationToken cancellationToken)
        {
            var request = new ChangePasswordRequest(
                txtCurrentPassword.Text,
                txtNewPassword.Text,
                txtConfirmNewPassword.Text);

            Result result = await _profileService.ChangePasswordAsync(request, cancellationToken);
            if (result.IsFailure)
            {
                if (result.Error.Type == ErrorType.Forbidden)
                {
                    FormsAuthentication.RedirectToLoginPage();
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }

                if (result.Error.Type == ErrorType.NotFound)
                {
                    throw new HttpException(404, "Account not found.");
                }

                pnlPasswordError.Visible = true;
                litPasswordError.Text = result.Error.Message;
                return;
            }

            Flash.Set(Context, FlashType.Success, PasswordSuccessMessage);
            Response.Redirect(ResolveUrl("~/Account/Profile.aspx") + "#settings", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private void BindProfile(UserProfileDto profile)
        {
            string userName = profile.UserName ?? string.Empty;
            string email = profile.Email ?? string.Empty;
            string createdAtText = profile.CreatedAt.ToLocalTime().ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

            bool isAdmin = profile.Role == Role.Admin;
            string roleText = isAdmin ? "Quản trị viên" : "Thành viên";

            litAvatarInitial.Text = userName.Length > 0
                ? char.ToUpperInvariant(userName[0]).ToString()
                : "?";
            litUserName.Text = userName;
            litEmail.Text = email;
            litRank.Text = "--";
            litCreatedAt.Text = createdAtText;
            litRoleText.Text = roleText;
            litRoleShort.Text = isAdmin ? "Admin" : "Member";

            litSettingsUserName.Text = userName;
            litSettingsEmail.Text = email;
            litSettingsRole.Text = roleText;
            litSettingsCreatedAt.Text = createdAtText;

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

            litLongestStreak.Text = FormatNumber(profile.BestStreakDays);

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

        private void ActivateTab(string tabName)
        {
            bool isSettings = string.Equals(tabName, "settings", StringComparison.OrdinalIgnoreCase);

            profilePageWrapper.Attributes["data-active-tab"] = isSettings ? "settings" : "overview";
            SetTabState(lnkTabOverview, tabOverview, !isSettings);
            SetTabState(lnkTabSettings, tabSettings, isSettings);
        }

        private static void SetTabState(HtmlAnchor link, HtmlGenericControl pane, bool isActive)
        {
            link.Attributes["class"] = isActive
                ? "profile-segmented-btn is-active js-profile-tab-link"
                : "profile-segmented-btn js-profile-tab-link";
            if (isActive)
            {
                link.Attributes["aria-current"] = "page";
            }
            else
            {
                link.Attributes.Remove("aria-current");
            }

            pane.Attributes["class"] = isActive
                ? "profile-tab-pane is-active"
                : "profile-tab-pane";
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
