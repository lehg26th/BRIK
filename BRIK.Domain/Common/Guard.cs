using System;

namespace BRIK.Domain.Common
{
    /// <summary>Small argument checks shared by entities; every failure is a <see cref="DomainException"/>.</summary>
    internal static class Guard
    {
        public static string RequiredTrimmed(string value, int maxLength, string field)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DomainException(DomainErrorCodes.Required, field + " is required.");

            var trimmed = value.Trim();
            if (trimmed.Length > maxLength)
                throw new DomainException(DomainErrorCodes.TooLong, field + " must be at most " + maxLength + " characters.");
            return trimmed;
        }

        public static string RequiredVerbatim(string value, int maxLength, string field)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DomainException(DomainErrorCodes.Required, field + " is required.");
            if (value.Length > maxLength)
                throw new DomainException(DomainErrorCodes.TooLong, field + " must be at most " + maxLength + " characters.");
            return value;
        }

        public static string RequiredVerbatim(string value, string field)
        {
            if (string.IsNullOrWhiteSpace(value))
                throw new DomainException(DomainErrorCodes.Required, field + " is required.");
            return value;
        }

        public static int InRange(int value, int min, int max, string field)
        {
            if (value < min || value > max)
                throw new DomainException(DomainErrorCodes.OutOfRange, field + " must be between " + min + " and " + max + ".");
            return value;
        }

        public static int PositiveId(int value, string field)
        {
            if (value <= 0)
                throw new DomainException(DomainErrorCodes.InvalidValue, field + " must be a positive id.");
            return value;
        }

        public static TEnum DefinedEnum<TEnum>(TEnum value, string field) where TEnum : struct
        {
            if (!Enum.IsDefined(typeof(TEnum), value))
                throw new DomainException(DomainErrorCodes.InvalidValue, field + " has an unsupported value.");
            return value;
        }
    }
}
