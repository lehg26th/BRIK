using System;

namespace BRIK.Application.Problems.Signatures
{
    /// <summary>The 7 value types allowed by BR-24 for <c>params[].type</c> and <c>returns</c>. There is no void.</summary>
    public enum SignatureType
    {
        Int = 1,
        Long = 2,
        Double = 3,
        Bool = 4,
        String = 5,
        IntArray = 6,
        StringArray = 7
    }

    /// <summary>
    /// Two-way mapping between <see cref="SignatureType"/> and its BR-24 spelling (<c>"int[]"</c> ↔
    /// <see cref="SignatureType.IntArray"/>). Matching is ordinal: case-sensitive and not trimmed.
    /// </summary>
    public static class SignatureTypeNames
    {
        public const string Int = "int";
        public const string Long = "long";
        public const string Double = "double";
        public const string Bool = "bool";
        public const string String = "string";
        public const string IntArray = "int[]";
        public const string StringArray = "string[]";

        /// <summary>The BR-24 spelling, e.g. <c>"string[]"</c>.</summary>
        public static string ToName(SignatureType type)
        {
            switch (type)
            {
                case SignatureType.Int: return Int;
                case SignatureType.Long: return Long;
                case SignatureType.Double: return Double;
                case SignatureType.Bool: return Bool;
                case SignatureType.String: return String;
                case SignatureType.IntArray: return IntArray;
                case SignatureType.StringArray: return StringArray;
                default: throw new ArgumentOutOfRangeException("type", type, "Unknown signature type.");
            }
        }

        /// <summary>False for anything that is not exactly one of the 7 BR-24 names (e.g. "Int", " int", "float").</summary>
        public static bool TryParse(string name, out SignatureType type)
        {
            switch (name)
            {
                case Int: type = SignatureType.Int; return true;
                case Long: type = SignatureType.Long; return true;
                case Double: type = SignatureType.Double; return true;
                case Bool: type = SignatureType.Bool; return true;
                case String: type = SignatureType.String; return true;
                case IntArray: type = SignatureType.IntArray; return true;
                case StringArray: type = SignatureType.StringArray; return true;
                default: type = default(SignatureType); return false;
            }
        }

        /// <summary>True for <c>int[]</c> and <c>string[]</c>.</summary>
        public static bool IsArray(SignatureType type)
        {
            return type == SignatureType.IntArray || type == SignatureType.StringArray;
        }
    }
}
