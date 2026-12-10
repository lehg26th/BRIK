using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using BRIK.Application.Accounts;
using BRIK.Application.Common;
using BRIK.Application.Leaderboard;
using BRIK.Application.Submissions;
using BRIK.Common;
using BRIK.Domain.Enums;
using BRIK.Security;

namespace BRIK.Account
{
    /// <summary>
    /// Signed-in user's own profile, personal statistics, inline account info edit,
    /// and password change. Ignores any query-string id/userId: ownership is enforced
    /// exclusively via <see cref="IAccountProfileService"/>.
    /// </summary>
    public partial class Profile : Page
    {
        private const string ProfileSuccessMessage = "Cập nhật thông tin tài khoản thành công.";
        private const string PasswordSuccessMessage = "Đổi mật khẩu thành công.";

        private readonly IAccountProfileService _profileService;
        private readonly SubmissionHistoryQueries _submissionQueries;
        private readonly ILeaderboardQueries _leaderboard;

        protected Profile()
        {
        }

        public Profile(
            IAccountProfileService profileService,
            SubmissionHistoryQueries submissionQueries,
            ILeaderboardQueries leaderboard)
        {
            if (profileService == null) throw new ArgumentNullException("profileService");
            if (submissionQueries == null) throw new ArgumentNullException("submissionQueries");
            if (leaderboard == null) throw new ArgumentNullException("leaderboard");
            _profileService = profileService;
            _submissionQueries = submissionQueries;
            _leaderboard = leaderboard;
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            Page.UnobtrusiveValidationMode = UnobtrusiveValidationMode.None;
            revUserName.ValidationExpression = AccountInputPatterns.UserName;
            revEmail.ValidationExpression = AccountInputPatterns.Email;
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

        protected void btnUpdateProfile_Click(object sender, EventArgs e)
        {
            ActivateTab("settings");
            pnlProfileError.Visible = false;
            litProfileError.Text = string.Empty;

            if (!Page.IsValid)
            {
                return;
            }

            RegisterAsyncTask(new PageAsyncTask(UpdateProfileAsync));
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

            UserRankSummaryDto rank = await _leaderboard.GetCurrentUserRankAsync(cancellationToken);
            litRank.Text = rank != null
                ? "#" + rank.Rank.ToString(CultureInfo.InvariantCulture)
                : "--";

            Result<SubmissionHistoryDto> historyResult = await _submissionQueries.GetMineAsync(
                SubmissionHistoryQueries.DefaultTake,
                cancellationToken);
            BindSubmissions(historyResult.IsSuccess
                ? historyResult.Value
                : new SubmissionHistoryDto(Array.Empty<UserSubmissionItemDto>()));
        }

        private async Task UpdateProfileAsync(CancellationToken cancellationToken)
        {
            var request = new UpdateProfileRequest(
                txtUserName.Text,
                txtEmail.Text,
                txtProfilePassword.Text);

            Result<AuthenticatedUserDto> result = await _profileService.UpdateProfileAsync(request, cancellationToken);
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

                pnlProfileError.Visible = true;
                litProfileError.Text = result.Error.Message;
                return;
            }

            AuthenticatedUserDto updated = result.Value;
            string currentIdentityName = Context.User != null && Context.User.Identity != null
                ? Context.User.Identity.Name
                : null;
            if (!string.Equals(currentIdentityName, updated.UserName, StringComparison.Ordinal))
            {
                FormsAuthHelper.RefreshIdentity(Context, updated.Id, updated.UserName, updated.Role.ToString());
            }

            Flash.Set(Context, FlashType.Success, ProfileSuccessMessage);
            Response.Redirect(ResolveUrl("~/Account/Profile.aspx") + "#settings", false);
            Context.ApplicationInstance.CompleteRequest();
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
            litCreatedAt.Text = createdAtText;
            litRoleShort.Text = isAdmin ? "Admin" : "Member";

            txtUserName.Text = userName;
            txtEmail.Text = email;
            litSettingsRole.Text = roleText;
            litSettingsCreatedAt.Text = createdAtText;

            string pointsText = FormatNumber(profile.TotalPoints);
            string solvedText = FormatNumber(profile.SolvedTotal);
            string acRateText = profile.AcceptanceRatePercent.ToString("0.#", CultureInfo.CurrentCulture) + "%";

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

            BindSkills(profile.Skills);
        }

        private void BindSkills(IReadOnlyList<ProfileSkillDto> skills)
        {
            bool hasSkills = skills != null && skills.Count > 0;
            rptSkills.Visible = hasSkills;
            phNoSkills.Visible = !hasSkills;
            if (hasSkills)
            {
                rptSkills.DataSource = skills;
                rptSkills.DataBind();
            }
        }

        protected void ucSubmissionHistory_RefreshRequested(object sender, EventArgs e)
        {
            RegisterAsyncTask(new PageAsyncTask(RefreshSubmissionsAsync));
        }

        private async Task RefreshSubmissionsAsync(CancellationToken cancellationToken)
        {
            Result<SubmissionHistoryDto> historyResult = await _submissionQueries.GetMineAsync(
                SubmissionHistoryQueries.DefaultTake,
                cancellationToken);
            if (historyResult.IsFailure && historyResult.Error.Type == ErrorType.Forbidden)
            {
                FormsAuthentication.RedirectToLoginPage();
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            BindSubmissions(historyResult.IsSuccess
                ? historyResult.Value
                : new SubmissionHistoryDto(Array.Empty<UserSubmissionItemDto>()));
        }

        private void BindSubmissions(SubmissionHistoryDto history)
        {
            bool hasItems = history.Items.Count > 0;
            rptRecentSubmissions.Visible = hasItems;
            pnlNoRecentSubmissions.Visible = !hasItems;
            if (hasItems)
            {
                rptRecentSubmissions.DataSource = history.Items.Take(5).ToList();
                rptRecentSubmissions.DataBind();
            }

            ucSubmissionHistory.BindData(history.Items);
        }

        private void ActivateTab(string tabName)
        {
            string target = string.Equals(tabName, "settings", StringComparison.OrdinalIgnoreCase)
                ? "settings"
                : (string.Equals(tabName, "submissions", StringComparison.OrdinalIgnoreCase) ? "submissions" : "overview");

            profilePageWrapper.Attributes["data-active-tab"] = target;
            SetTabState(lnkTabOverview, tabOverview, target == "overview");
            SetTabState(lnkTabSubmissions, tabSubmissions, target == "submissions");
            SetTabState(lnkTabSettings, tabSettings, target == "settings");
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
