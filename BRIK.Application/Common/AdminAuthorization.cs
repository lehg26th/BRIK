using BRIK.Application.Abstractions;

namespace BRIK.Application.Common
{
    /// <summary>
    /// Defense-in-depth Admin role guard shared by Application services.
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
