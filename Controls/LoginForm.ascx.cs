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
    /// Sign-in form (UC-02) shared by /Account/Login.aspx and the auth modal of Site.Master.
    /// The host page must be Async="true" because the submit runs through RegisterAsyncTask.
    /// </summary>
    /// <remarks>
    /// <see cref="IAccountService"/> arrives through the constructor (HttpRuntime.WebObjectActivator
    /// also builds user controls declared in markup, see App_Start\ScopedWebObjectActivator.cs).
    /// All validators, the summary and the button share <see cref="ValidationGroup"/>, so the form never
    /// blocks, and is never blocked by, the validators of the page that hosts it.
    /// </remarks>
    public partial class LoginForm : UserControl
    {
        public const string DefaultValidationGroup = "Login";
        private const string SuccessMessagePrefix = "Đăng nhập thành công. Chào mừng trở lại, ";

        private readonly IAccountService _accounts;
        private string _validationGroup = DefaultValidationGroup;

        public LoginForm(IAccountService accounts)
        {
            if (accounts == null) throw new ArgumentNullException("accounts");
            _accounts = accounts;
            ShowsFlashNotice = true;
        }

        /// <summary>Validation group of every validator/summary/button inside the form. Default "Login".</summary>
        public string ValidationGroup
        {
            get { return _validationGroup; }
            set { _validationGroup = string.IsNullOrWhiteSpace(value) ? DefaultValidationGroup : value.Trim(); }
        }

        /// <summary>Where to go after a successful sign-in.</summary>
        public AuthRedirectMode RedirectMode { get; set; }

        /// <summary>
        /// When true (default), a pending flash message is shown inside the form on an anonymous GET.
        /// Signed-in requests leave it to Site.Master's toast (e.g. the sign-in success notice).
        /// </summary>
        public bool ShowsFlashNotice { get; set; }

        /// <summary>True when this request is a postback raised by the form's submit button.</summary>
        public bool WasSubmitted { get; private set; }

        protected void Page_Init(object sender, EventArgs e)
        {
            Page.UnobtrusiveValidationMode = UnobtrusiveValidationMode.None;
            revUserName.ValidationExpression = AccountInputPatterns.LoginUserName;

            rfvUserName.ValidationGroup = _validationGroup;
            revUserName.ValidationGroup = _validationGroup;
            rfvPassword.ValidationGroup = _validationGroup;
            vsLogin.ValidationGroup = _validationGroup;
            btnLogin.ValidationGroup = _validationGroup;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack || !ShowsFlashNotice || Request.IsAuthenticated)
            {
                return;
            }

            FlashNotice notice = Flash.Take(Context);
            if (notice != null)
            {
                pnlNotice.Visible = true;
                litNotice.Text = notice.Message;
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ValidationDisplay.DisableNativeValidation(Page);
            ValidationDisplay.HighlightInvalidInputs(Page);
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            WasSubmitted = true;
            if (!Page.IsValid)
            {
                return;
            }

            Page.RegisterAsyncTask(new PageAsyncTask(LoginUserAsync));
        }

        private async Task LoginUserAsync(CancellationToken cancellationToken)
        {
            var request = new LoginRequest(
                txtUserName.Text,
                txtPassword.Text,
                chkRememberMe.Checked,
                Request.UserHostAddress);

            Result<AuthenticatedUserDto> result = await _accounts.LoginAsync(request, cancellationToken);
            if (result.IsFailure)
            {
                pnlError.Visible = true;
                litError.Text = result.Error.Message;
                return;
            }

            AuthenticatedUserDto user = result.Value;
            FormsAuthHelper.SignIn(Context, user.Id, user.UserName, user.Role.ToString(), user.RememberMe);
            Flash.Set(Context, FlashType.Success, SuccessMessagePrefix + user.UserName + "!");
            Response.Redirect(SuccessUrl(), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private string SuccessUrl()
        {
            string target = RedirectMode == AuthRedirectMode.CurrentPage
                ? Request.RawUrl
                : Request.QueryString["ReturnUrl"];
            return FormsAuthHelper.SafeReturnUrl(target);
        }
    }
}
