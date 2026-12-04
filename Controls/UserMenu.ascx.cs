using System;
using System.Web.UI;
using BRIK.Common;
using BRIK.Security;

namespace BRIK.Controls
{
    /// <summary>
    /// Account dropdown shown in the header for signed-in users: profile, submissions,
    /// admin link (Admin only) and sign-out (T21).
    /// </summary>
    public partial class UserMenu : UserControl
    {
        private const string SignedOutMessage = "Bạn đã đăng xuất.";

        /// <summary>User name to display. Rendered HTML-encoded.</summary>
        public string UserName { get; set; }

        /// <summary>Shows the admin link. Display-only: /Admin is protected by Web.config and services.</summary>
        public bool IsAdmin { get; set; }

        protected string Initial
        {
            get
            {
                return string.IsNullOrEmpty(UserName)
                    ? "?"
                    : char.ToUpperInvariant(UserName[0]).ToString();
            }
        }

        protected string RoleText
        {
            get { return IsAdmin ? "Quản trị viên" : "Thành viên BRIK"; }
        }

        protected override void OnPreRender(EventArgs e)
        {
            phAdmin.Visible = IsAdmin;
            base.OnPreRender(e);
        }

        protected void lnkLogout_Click(object sender, EventArgs e)
        {
            FormsAuthHelper.SignOut(Context);
            Flash.Set(Context, FlashType.Info, SignedOutMessage);
            Response.Redirect("~/", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
