using System.Globalization;

namespace BRIK.Application.Accounts
{
    /// <summary>
    /// Regular expressions shared by the server-side checks in <see cref="AccountService"/> and the
    /// RegularExpressionValidators of the account pages, so client and server accept exactly the same input.
    /// Written in the common subset of .NET and JavaScript regex syntax.
    /// </summary>
    public static class AccountInputPatterns
    {
        /// <summary>3-50 letters, digits, '_' or '-'.</summary>
        public const string UserName = @"^[a-zA-Z0-9_-]{3,50}$";

        /// <summary>
        /// Sign-in user name as typed: same characters, surrounding whitespace allowed (trimmed by the service).
        /// The length is not enforced here so that old/short names never get a misleading message.
        /// </summary>
        public const string LoginUserName = @"^\s*[a-zA-Z0-9_-]{1,50}\s*$";

        /// <summary>
        /// local@domain.tld without whitespace and without the HTML-significant characters &lt; &gt; " ' &amp;,
        /// so such input gets a validation message instead of tripping ASP.NET request validation.
        /// </summary>
        public const string Email = @"^[^@\s<>""'&]+@[^@\s<>""'&]+\.[^@\s<>""'&]+$";

        /// <summary>
        /// Any characters, length from <see cref="AccountService.MinPasswordLength"/> to
        /// <see cref="AccountService.MaxPasswordLength"/> (same UTF-16 length check as the service).
        /// </summary>
        public static readonly string Password = string.Format(
            CultureInfo.InvariantCulture,
            "^.{{{0},{1}}}$",
            AccountService.MinPasswordLength,
            AccountService.MaxPasswordLength);
    }
}
