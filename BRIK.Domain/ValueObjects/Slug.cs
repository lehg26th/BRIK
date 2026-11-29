using System;
using BRIK.Domain.Common;

namespace BRIK.Domain.ValueObjects
{
    /// <summary>
    /// URL key of a problem: lower-case a-z, 0-9 and single '-' between segments, at most 100 chars (GĐ-06).
    /// Immutable, compared by value (ordinal).
    /// </summary>
    public sealed class Slug : IEquatable<Slug>
    {
        public const int MaxLength = 100;

        private Slug(string value)
        {
            Value = value;
        }

        public string Value { get; private set; }

        /// <summary>Trims and lower-cases <paramref name="raw"/>, then validates. Throws <see cref="DomainException"/>.</summary>
        public static Slug Create(string raw)
        {
            Slug slug;
            string error;
            if (!TryParse(raw, out slug, out error))
                throw new DomainException(DomainErrorCodes.SlugInvalid, error);
            return slug;
        }

        /// <summary>Non-throwing variant, e.g. for query-string input.</summary>
        public static bool TryCreate(string raw, out Slug slug)
        {
            string ignored;
            return TryParse(raw, out slug, out ignored);
        }

        private static bool TryParse(string raw, out Slug slug, out string error)
        {
            slug = null;
            if (string.IsNullOrWhiteSpace(raw))
            {
                error = "Slug is required.";
                return false;
            }

            var value = raw.Trim().ToLowerInvariant();
            if (value.Length > MaxLength)
            {
                error = "Slug must be at most " + MaxLength + " characters.";
                return false;
            }

            if (!IsWellFormed(value))
            {
                error = "Slug may contain only a-z, 0-9 and single '-' between words.";
                return false;
            }

            slug = new Slug(value);
            error = null;
            return true;
        }

        private static bool IsWellFormed(string value)
        {
            if (value[0] == '-' || value[value.Length - 1] == '-') return false;

            for (var i = 0; i < value.Length; i++)
            {
                var c = value[i];
                var isAllowed = (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-';
                if (!isAllowed) return false;
                if (c == '-' && value[i - 1] == '-') return false;
            }
            return true;
        }

        public bool Equals(Slug other)
        {
            return !ReferenceEquals(other, null) && string.Equals(Value, other.Value, StringComparison.Ordinal);
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as Slug);
        }

        public override int GetHashCode()
        {
            return StringComparer.Ordinal.GetHashCode(Value);
        }

        public override string ToString()
        {
            return Value;
        }

        public static bool operator ==(Slug left, Slug right)
        {
            return ReferenceEquals(left, null) ? ReferenceEquals(right, null) : left.Equals(right);
        }

        public static bool operator !=(Slug left, Slug right)
        {
            return !(left == right);
        }
    }
}
