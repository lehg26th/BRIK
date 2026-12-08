using System;
using System.Collections.Generic;

namespace BRIK.Application.Accounts
{
    /// <summary>
    /// Validates post-sign-in redirect targets (anti open redirect, audit T40 M1) and recognises /Admin
    /// targets regardless of percent-encoding (audit T40 L1). Pure string logic so it can be unit tested.
    /// </summary>
    public static class ReturnUrlPolicy
    {
        public const string FallbackUrl = "~/";

        private const int MaxUnescapePasses = 4;
        private const string AdminPath = "/Admin";

        private static readonly char[] PathTerminators = { '/', '?', '#' };
        private static readonly char[] QueryOrFragment = { '?', '#' };

        /// <summary>
        /// Returns the trimmed <paramref name="returnUrl"/> when it is a same-origin path ("/..."),
        /// otherwise <see cref="FallbackUrl"/>. Every percent-decoded form (up to a few passes) must also
        /// pass the checks, so encoded tabs, backslashes or a leading "//" cannot slip through.
        /// </summary>
        public static string ToSafeLocalUrl(string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(returnUrl))
            {
                return FallbackUrl;
            }

            string trimmed = returnUrl.Trim();
            string current = trimmed;
            for (int pass = 0; ; pass++)
            {
                if (!HasSafeLocalShape(current))
                {
                    return FallbackUrl;
                }

                string decoded = Uri.UnescapeDataString(current);
                if (string.Equals(decoded, current, StringComparison.Ordinal))
                {
                    break;
                }

                if (pass == MaxUnescapePasses)
                {
                    return FallbackUrl;
                }

                current = decoded;
            }

            return Uri.TryCreate(trimmed, UriKind.Relative, out _) ? trimmed : FallbackUrl;
        }

        /// <summary>
        /// True when the path of <paramref name="returnUrl"/> (query/fragment removed, percent-decoded until
        /// stable, dot segments resolved) is /Admin or lies under /Admin/, case-insensitively.
        /// </summary>
        public static bool IsAdminPath(string returnUrl)
        {
            if (string.IsNullOrWhiteSpace(returnUrl))
            {
                return false;
            }

            string path = returnUrl.Trim();
            int cut = path.IndexOfAny(QueryOrFragment);
            if (cut >= 0)
            {
                path = path.Substring(0, cut);
            }

            path = NormalizePath(UnescapeUntilStable(path));
            if (path == null)
            {
                return false;
            }

            return path.Equals(AdminPath, StringComparison.OrdinalIgnoreCase)
                || path.StartsWith(AdminPath + "/", StringComparison.OrdinalIgnoreCase);
        }

        private static bool HasSafeLocalShape(string url)
        {
            if (url.Length == 0 || url[0] != '/')
            {
                return false;
            }

            if (url.Length > 1 && (url[1] == '/' || url[1] == '\\'))
            {
                return false;
            }

            foreach (char c in url)
            {
                if (char.IsControl(c) || char.IsWhiteSpace(c) || c == '\\')
                {
                    return false;
                }
            }

            int firstSegmentEnd = url.IndexOfAny(PathTerminators, 1);
            int firstSegmentLength = (firstSegmentEnd < 0 ? url.Length : firstSegmentEnd) - 1;
            return url.IndexOf(':', 1, firstSegmentLength) < 0;
        }

        private static string UnescapeUntilStable(string value)
        {
            string current = value;
            for (int pass = 0; pass <= MaxUnescapePasses; pass++)
            {
                string decoded = Uri.UnescapeDataString(current);
                if (string.Equals(decoded, current, StringComparison.Ordinal))
                {
                    break;
                }

                current = decoded;
            }

            return current;
        }

        private static string NormalizePath(string path)
        {
            string unified = path.Replace('\\', '/');
            if (!unified.StartsWith("/", StringComparison.Ordinal))
            {
                return null;
            }

            var segments = new List<string>();
            foreach (string segment in unified.Split('/'))
            {
                if (segment.Length == 0 || segment == ".")
                {
                    continue;
                }

                if (segment == "..")
                {
                    if (segments.Count > 0)
                    {
                        segments.RemoveAt(segments.Count - 1);
                    }

                    continue;
                }

                segments.Add(segment);
            }

            return "/" + string.Join("/", segments);
        }
    }
}
