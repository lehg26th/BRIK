using System;

namespace BRIK.Application.Common
{
    /// <summary>
    /// Outcome of a use case without a value. Services return failures instead of throwing
    /// for expected cases (validation, not found, forbidden...).
    /// </summary>
    public class Result
    {
        protected Result(bool isSuccess, Error error)
        {
            if (isSuccess && error != null) throw new ArgumentException("A successful result cannot carry an error.", "error");
            if (!isSuccess && error == null) throw new ArgumentNullException("error", "A failed result needs an error.");

            IsSuccess = isSuccess;
            Error = error;
        }

        public bool IsSuccess { get; private set; }

        public bool IsFailure
        {
            get { return !IsSuccess; }
        }

        /// <summary>Null when <see cref="IsSuccess"/>.</summary>
        public Error Error { get; private set; }

        private static readonly Result SuccessInstance = new Result(true, null);

        public static Result Success()
        {
            return SuccessInstance;
        }

        public static Result Failure(Error error)
        {
            return new Result(false, error);
        }
    }

    /// <summary>Outcome of a use case that produces a value (an id, a DTO...).</summary>
    public sealed class Result<T> : Result
    {
        private readonly T _value;

        private Result(T value)
            : base(true, null)
        {
            _value = value;
        }

        private Result(Error error)
            : base(false, error)
        {
        }

        /// <summary>Throws when the result is a failure: check <see cref="Result.IsSuccess"/> first.</summary>
        public T Value
        {
            get
            {
                if (!IsSuccess) throw new InvalidOperationException("A failed result has no value.");
                return _value;
            }
        }

        public static Result<T> Success(T value)
        {
            return new Result<T>(value);
        }

        public static new Result<T> Failure(Error error)
        {
            return new Result<T>(error);
        }
    }
}
