using System;
using System.Threading;
using System.Threading.Tasks;
using System.Web.UI;
using BRIK.Application.Accounts;
using BRIK.Application.Common;
using BRIK.Common;
using BRIK.Security;

namespace BRIK.Controls
{
    /// <summary>
    /// Registration form (UC-01) shared by /Account/Register.aspx and the auth modal of Site.Master.
    /// The host page must be Async="true" because the submit runs through RegisterAsyncTask.
    /// </summary>
    /// <remarks>
    /// <see cref="IAccountService"/> arrives through the constructor (HttpRuntime.WebObjectActivator).
    /// All validators, the summary and the button share <see cref="ValidationGroup"/>.
    /// </remarks>
    public partial class RegisterForm : UserControl
    {
        public const string DefaultValidationGroup = "Register";
        private const string SuccessMessage = "Đăng ký tài khoản thành công. Bạn có thể đăng nhập ngay bây giờ.";
        private const string LoginPageUrl = "~/Account/Login.aspx";

        private readonly IAccountService _accounts;
        private string _validationGroup = DefaultValidationGroup;

        public RegisterForm(IAccountService accounts)
        {
            if (accounts == null) throw new ArgumentNullException("accounts");
            _accounts = accounts;
        }

        /// <summary>Validation group of every validator/summary/button inside the form. Default "Register".</summary>
        public string ValidationGroup
        {
            get { return _validationGroup; }
            set { _validationGroup = string.IsNullOrWhiteSpace(value) ? DefaultValidationGroup : value.Trim(); }
        }

        /// <summary>
        /// Where to go after a successful registration: the sign-in page (stand-alone page) or back to the
        /// current page with the auth modal re-opened on the sign-in tab (modal).
        /// </summary>
        public AuthRedirectMode RedirectMode { get; set; }

        /// <summary>True when this request is a postback raised by the form's submit button.</summary>
        public bool WasSubmitted { get; private set; }

        protected void Page_Init(object sender, EventArgs e)
        {
            Page.UnobtrusiveValidationMode = UnobtrusiveValidationMode.None;
            revUserName.ValidationExpression = AccountInputPatterns.UserName;
            revEmail.ValidationExpression = AccountInputPatterns.Email;
            revPassword.ValidationExpression = AccountInputPatterns.Password;
            revPassword.ErrorMessage = AccountService.PasswordLengthMessage;

            rfvUserName.ValidationGroup = _validationGroup;
            revUserName.ValidationGroup = _validationGroup;
            rfvEmail.ValidationGroup = _validationGroup;
            revEmail.ValidationGroup = _validationGroup;
            rfvPassword.ValidationGroup = _validationGroup;
            revPassword.ValidationGroup = _validationGroup;
            rfvConfirmPassword.ValidationGroup = _validationGroup;
            cvConfirmPassword.ValidationGroup = _validationGroup;
            vsRegister.ValidationGroup = _validationGroup;
            btnRegister.ValidationGroup = _validationGroup;
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ValidationDisplay.DisableNativeValidation(Page);
            ValidationDisplay.HighlightInvalidInputs(Page);
        }

        protected void btnRegister_Click(object sender, EventArgs e)
        {
            WasSubmitted = true;
            if (!Page.IsValid)
            {
                return;
            }

            Page.RegisterAsyncTask(new PageAsyncTask(RegisterUserAsync));
        }

        private async Task RegisterUserAsync(CancellationToken cancellationToken)
        {
            var request = new RegisterRequest(
                txtUserName.Text,
                txtEmail.Text,
                txtPassword.Text,
                txtConfirmPassword.Text,
                Request.UserHostAddress);

            Result<int> result = await _accounts.RegisterAsync(request, cancellationToken);
            if (result.IsFailure)
            {
                pnlError.Visible = true;
                litError.Text = result.Error.Message;
                return;
            }

            Flash.Set(Context, FlashType.Success, SuccessMessage);

            string target = LoginPageUrl;
            if (RedirectMode == AuthRedirectMode.CurrentPage)
            {
                AuthModalSignal.RequestLoginTab(Context);
                target = FormsAuthHelper.SafeReturnUrl(Request.RawUrl);
            }

            Response.Redirect(target, false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
