namespace BRIK.Controls
{
    /// <summary>
    /// Where <see cref="LoginForm"/> and <see cref="RegisterForm"/> send the user after a successful submit.
    /// </summary>
    public enum AuthRedirectMode
    {
        /// <summary>
        /// Stand-alone account pages: sign-in goes to the validated ReturnUrl,
        /// registration goes to /Account/Login.aspx.
        /// </summary>
        AccountPage = 0,

        /// <summary>
        /// Auth modal: the user stays on the page being viewed (Request.RawUrl, validated as a local URL).
        /// After registration the modal re-opens on the sign-in tab.
        /// </summary>
        CurrentPage = 1
    }
}
