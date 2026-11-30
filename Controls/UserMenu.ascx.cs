using System;
using System.Web.UI;

namespace BRIK.Controls
{
    /// <summary>
    /// Account dropdown shown in the header for signed-in users: profile, submissions,
    /// admin link (Admin only) and a sign-out placeholder.
    /// </summary>
    /// <remarks>TODO(T21): sign-out (Forms ticket + session) belongs to the login task.</remarks>
    public partial class UserMenu : UserControl
    {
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
    }
}
