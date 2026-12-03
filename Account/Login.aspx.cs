using System;
using System.Threading;
using System.Threading.Tasks;
using System.Web.UI;
using BRIK.Application.Abstractions;
using BRIK.Application.Accounts;
using BRIK.Application.Common;
using BRIK.Common;
using BRIK.Security;

namespace BRIK.Account
{
    public partial class Login : Page
    {
        private readonly IAccountService _accounts;
        private readonly ICurrentUser _currentUser;

        public Login(IAccountService accounts, ICurrentUser currentUser)
        {
            if (accounts == null) throw new ArgumentNullException("accounts");
            if (currentUser == null) throw new ArgumentNullException("currentUser");

            _accounts = accounts;
            _currentUser = currentUser;
        }

        protected void Page_Init(object sender, EventArgs e)
        {
            UnobtrusiveValidationMode = UnobtrusiveValidationMode.None;
            ValidationDisplay.DisableNativeValidation(this);
            revUserName.ValidationExpression = AccountInputPatterns.LoginUserName;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (_currentUser.IsAuthenticated)
            {
                Response.Redirect(FormsAuthHelper.SafeReturnUrl(Request.QueryString["ReturnUrl"]), false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                FlashNotice notice = Flash.Take(Context);
                if (notice != null)
                {
                    pnlNotice.Visible = true;
                    litNotice.Text = notice.Message;
                }
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ValidationDisplay.HighlightInvalidInputs(this);
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            RegisterAsyncTask(new PageAsyncTask(LoginUserAsync));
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
            Response.Redirect(FormsAuthHelper.SafeReturnUrl(Request.QueryString["ReturnUrl"]), false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
