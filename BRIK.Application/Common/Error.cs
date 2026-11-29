using System;

namespace BRIK.Application.Common
{
    /// <summary>
    /// Category of a failed use case. The web layer decides how to show it:
    /// NotFound/Forbidden → HTTP 404 (do not reveal existence, NF-24); the others → message on the form.
    /// </summary>
    public enum ErrorType
    {
        Validation = 1,
        NotFound = 2,
        Forbidden = 3,
        Conflict = 4,
        RateLimited = 5
    }

    /// <summary>
    /// Expected failure of a use case. <see cref="Code"/> is a stable key (tests, logs);
    /// <see cref="Message"/> is the Vietnamese text shown to the user (always HTML-encoded on display).
    /// </summary>
    public sealed class Error
    {
        public Error(ErrorType type, string code, string message)
        {
            if (string.IsNullOrWhiteSpace(code)) throw new ArgumentException("Error code is required.", "code");
            if (string.IsNullOrWhiteSpace(message)) throw new ArgumentException("Error message is required.", "message");

            Type = type;
            Code = code;
            Message = message;
        }

        public ErrorType Type { get; private set; }
        public string Code { get; private set; }
        public string Message { get; private set; }

        public static Error Validation(string code, string message)
        {
            return new Error(ErrorType.Validation, code, message);
        }

        /// <summary>Not found (or not visible to the current user). <paramref name="what"/> e.g. "Problem".</summary>
        public static Error NotFound(string what)
        {
            return new Error(ErrorType.NotFound, what + ".NotFound", "Không tìm thấy dữ liệu yêu cầu.");
        }

        public static Error Forbidden()
        {
            return new Error(ErrorType.Forbidden, "Forbidden", "Bạn không có quyền thực hiện thao tác này.");
        }

        /// <summary>Uniqueness or state conflict, e.g. slug/user name already taken.</summary>
        public static Error Conflict(string code, string message)
        {
            return new Error(ErrorType.Conflict, code, message);
        }

        public static Error RateLimited(string code, string message)
        {
            return new Error(ErrorType.RateLimited, code, message);
        }

        public override string ToString()
        {
            return Type + " " + Code + ": " + Message;
        }
    }
}
