using System;

namespace BRIK.Application.Common
{
    /// <summary>
    /// Thrown by <see cref="Abstractions.IUnitOfWork.SaveChangesAsync"/> when the database rejected the commit
    /// because a unique index/constraint was violated (e.g. two concurrent registrations with the same user name).
    /// Lets use cases map the race between "exists?" checks and the commit to a Conflict result
    /// without the Application layer knowing about EF or SqlClient.
    /// </summary>
    public sealed class UniqueConstraintViolationException : Exception
    {
        public UniqueConstraintViolationException(string message)
            : base(message)
        {
        }

        public UniqueConstraintViolationException(string message, Exception innerException)
            : base(message, innerException)
        {
        }
    }
}
