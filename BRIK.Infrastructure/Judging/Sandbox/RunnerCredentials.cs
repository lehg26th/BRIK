using System;
using System.Collections.Specialized;
using System.Security;

namespace BRIK.Infrastructure.Judging.Sandbox
{
    /// <summary>
    /// Credentials of the low-privilege Windows account (brik-runner) that user code runs as.
    /// The password is kept only as a read-only SecureString and is never logged or printed.
    /// </summary>
    internal sealed class RunnerCredentials
    {
        internal const string UserKey = "Judge:RunnerUser";
        internal const string PasswordKey = "Judge:RunnerPassword";

        public RunnerCredentials(string userName, SecureString password)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new ArgumentException("Runner user name is required.", "userName");
            }

            if (password == null)
            {
                throw new ArgumentNullException("password");
            }

            UserName = userName;
            Password = password;
        }

        public string UserName { get; private set; }

        public SecureString Password { get; private set; }

        /// <summary>
        /// Reads Judge:RunnerUser / Judge:RunnerPassword (from the git-ignored secrets file).
        /// Returns null when either is missing: the caller then runs in DEMO MODE (current user,
        /// Job Object limits only) and must print a warning.
        /// </summary>
        public static RunnerCredentials FromAppSettings(NameValueCollection settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            var user = settings[UserKey];
            var password = settings[PasswordKey];
            if (string.IsNullOrWhiteSpace(user) || string.IsNullOrEmpty(password))
            {
                return null;
            }

            var secure = new SecureString();
            foreach (var c in password)
            {
                secure.AppendChar(c);
            }

            secure.MakeReadOnly();
            return new RunnerCredentials(user.Trim(), secure);
        }

        /// <summary>Never includes the password.</summary>
        public override string ToString()
        {
            return "RunnerCredentials(" + UserName + ")";
        }
    }
}
