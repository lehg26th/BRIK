using System;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using System.Web.Security;
using System.Web.UI;
using BRIK.Application.Accounts;
using BRIK.Application.Common;
using BRIK.Common;

namespace BRIK.Account
{
    /// <summary>
    /// Password change page for the signed-in user (F-07, GĐ-01).
    /// Two-layer validation: Web Forms validators + <see cref="IAccountProfileService.ChangePasswordAsync"/>.
    /// </summary>
    public partial class ChangePassword : Page
    {
        private const string SuccessMessage = "Đổi mật khẩu thành công.";

        private readonly IAccountProfileService _profileService;

        protected ChangePassword()
        {
        }

        public ChangePassword(IAccountProfileService profileService)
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

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ValidationDisplay.DisableNativeValidation(Page);
            ValidationDisplay.HighlightInvalidInputs(Page);
        }

        protected void btnChangePassword_Click(object sender, EventArgs e)
        {
            pnlError.Visible = false;
            litError.Text = string.Empty;

            if (!Page.IsValid)
            {
                return;
            }

            RegisterAsyncTask(new PageAsyncTask(ChangePasswordAsync));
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

                pnlError.Visible = true;
                litError.Text = result.Error.Message;
                return;
            }

            Flash.Set(Context, FlashType.Success, SuccessMessage);
            Response.Redirect(ResolveUrl("~/Account/Profile.aspx"), false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
