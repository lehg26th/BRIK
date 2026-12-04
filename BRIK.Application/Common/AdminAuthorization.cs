using BRIK.Application.Abstractions;

namespace BRIK.Application.Common
{
    /// <summary>
    /// Shared defense-in-depth Admin role guard for Application services (F-05 AC3, NF-25).
    /// Web.config &lt;location path="Admin"&gt; is layer 1; every Admin service calls this as layer 2.
    /// </summary>
    public static class AdminAuthorization
    {
        public static Result RequireAdmin(ICurrentUser currentUser)
        {
            if (currentUser != null && currentUser.IsAuthenticated && currentUser.IsAdmin)
            {
                return Result.Success();
            }

            return Result.Failure(Error.Forbidden());
        }
    }
}
