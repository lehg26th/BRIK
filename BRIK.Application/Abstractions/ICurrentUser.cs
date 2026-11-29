namespace BRIK.Application.Abstractions
{
    /// <summary>
    /// The signed-in user of the current request, taken from the Forms Authentication ticket
    /// (web: HttpCurrentUser). Services use it for ownership/role checks; never trust ids from input.
    /// </summary>
    public interface ICurrentUser
    {
        bool IsAuthenticated { get; }

        /// <summary>Null for anonymous users.</summary>
        int? UserId { get; }

        /// <summary>Null for anonymous users.</summary>
        string UserName { get; }

        bool IsAdmin { get; }
    }
}
