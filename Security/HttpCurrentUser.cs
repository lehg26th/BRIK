using System.Globalization;
using System.Security.Claims;
using System.Security.Principal;
using System.Web;
using BRIK.Application.Abstractions;
using BRIK.Domain.Enums;

namespace BRIK.Security
{
    /// <summary>
    /// <see cref="ICurrentUser"/> for the web. The principal of the request is captured once, when the
    /// scoped instance is created inside the request, so the properties stay correct after an
    /// await ... ConfigureAwait(false) (where HttpContext.Current is null).
    /// Anonymous requests, and instances created outside a request, are a valid closed state:
    /// IsAuthenticated = false, UserId/UserName = null, IsAdmin = false.
    /// </summary>
    /// <remarks>
    /// The user id is read from the <see cref="ClaimTypes.NameIdentifier"/> claim, so the sign-in code
    /// only has to put that claim on the principal.
    /// TODO(T21): Forms Auth sign-in + Application_PostAuthenticateRequest must restore a principal that
    /// carries the NameIdentifier claim (user id) and the role (Admin) from the ticket, before any page
    /// or service resolves ICurrentUser.
    /// </remarks>
    internal sealed class HttpCurrentUser : ICurrentUser
    {
        private readonly IPrincipal _principal;

        /// <summary>Used by the DI container: captures the principal of the current request.</summary>
        public HttpCurrentUser()
            : this(HttpContext.Current != null ? new HttpContextWrapper(HttpContext.Current) : null)
        {
        }

        /// <summary>Captures the principal of <paramref name="context"/>; null means anonymous.</summary>
        internal HttpCurrentUser(HttpContextBase context)
            : this(context != null ? context.User : null)
        {
        }

        /// <summary>Wraps a principal directly; null means anonymous.</summary>
        internal HttpCurrentUser(IPrincipal principal)
        {
            _principal = principal;
        }

        public bool IsAuthenticated
        {
            get
            {
                return _principal != null
                    && _principal.Identity != null
                    && _principal.Identity.IsAuthenticated;
            }
        }

        public int? UserId
        {
            get
            {
                if (!IsAuthenticated) return null;

                var claims = _principal as ClaimsPrincipal;
                Claim claim = claims != null ? claims.FindFirst(ClaimTypes.NameIdentifier) : null;

                int id;
                if (claim != null
                    && int.TryParse(claim.Value, NumberStyles.None, CultureInfo.InvariantCulture, out id)
                    && id > 0)
                {
                    return id;
                }

                return null;
            }
        }

        public string UserName
        {
            get { return IsAuthenticated ? _principal.Identity.Name : null; }
        }

        public bool IsAdmin
        {
            get { return IsAuthenticated && _principal.IsInRole(nameof(Role.Admin)); }
        }
    }
}
