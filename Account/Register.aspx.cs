using System;
using System.Threading;
using System.Threading.Tasks;
using System.Web.UI;
using BRIK.Application.Abstractions;
using BRIK.Application.Accounts;
using BRIK.Application.Common;
using BRIK.Common;

namespace BRIK.Account
{
    public partial class Register : Page
    {
        private readonly IAccountService _accounts;
        private readonly ICurrentUser _currentUser;

        public Register(IAccountService accounts, ICurrentUser currentUser)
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
            revUserName.ValidationExpression = AccountInputPatterns.UserName;
            revEmail.ValidationExpression = AccountInputPatterns.Email;
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            if (_currentUser.IsAuthenticated)
            {
                Response.Redirect("~/", false);
                Context.ApplicationInstance.CompleteRequest();
            }
        }

        protected void Page_PreRender(object sender, EventArgs e)
        {
            ValidationDisplay.HighlightInvalidInputs(this);
        }

        protected void btnRegister_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            RegisterAsyncTask(new PageAsyncTask(RegisterUserAsync));
        }

        private async Task RegisterUserAsync(CancellationToken cancellationToken)
        {
            var request = new RegisterRequest(
                txtUserName.Text,
                txtEmail.Text,
                txtPassword.Text,
                txtConfirmPassword.Text);

            Result<int> result = await _accounts.RegisterAsync(request, cancellationToken);
            if (result.IsFailure)
            {
                pnlError.Visible = true;
                litError.Text = result.Error.Message;
                return;
            }

            Flash.Set(Context, FlashType.Success, "Đăng ký tài khoản thành công. Bạn có thể đăng nhập ngay bây giờ.");
            Response.Redirect("~/Account/Login.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
