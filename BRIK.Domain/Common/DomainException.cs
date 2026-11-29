using System;

namespace BRIK.Domain.Common
{
    /// <summary>
    /// Thrown when an operation would break a domain invariant.
    /// <see cref="Code"/> is a stable key (see <see cref="DomainErrorCodes"/>) that the
    /// Application layer maps to a user-facing (Vietnamese) message.
    /// </summary>
    public class DomainException : Exception
    {
        public DomainException(string message)
            : this(DomainErrorCodes.General, message)
        {
        }

        public DomainException(string code, string message)
            : base(message)
        {
            Code = string.IsNullOrEmpty(code) ? DomainErrorCodes.General : code;
        }

        /// <summary>Stable error key, e.g. "Problem.PublishRequiresTests".</summary>
        public string Code { get; private set; }
    }
}
