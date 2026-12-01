using System;
using System.Diagnostics;
using System.Text;
using System.Web;
using System.Web.UI;

namespace BRIK.Common
{
    /// <summary>
    /// Safe diagnostic logging for unhandled web errors and 404s.
    /// Sanitizes values to prevent log injection and avoids logging sensitive request payloads.
    /// </summary>
    public static class ErrorLogger
    {
        public const int DefaultMaxLength = 240;
        private const int MessageMaxLength = 300;

        public static void LogUnhandled(string reference, HttpRequest request, Exception exception)
        {
            string safeRef = Sanitize(reference, 32);
            string method = request != null ? Sanitize(request.HttpMethod, 16) : "-";
            string path = request != null ? Sanitize(request.Path, DefaultMaxLength) : "-";
            Exception root = exception != null ? exception.GetBaseException() : null;
            string typeName = root != null ? root.GetType().FullName : "Unknown";
            string message = SafeMessage(root ?? exception);

            Trace.TraceError(
                "[BRIK] Error ref={0} method={1} path={2} type={3} msg={4}",
                safeRef,
                method,
                path,
                typeName,
                message);
        }

        public static void LogNotFound(HttpRequest request)
        {
            string method = request != null ? Sanitize(request.HttpMethod, 16) : "-";
            string path = request != null ? Sanitize(request.Path, DefaultMaxLength) : "-";

            Trace.TraceWarning("[BRIK] 404 method={0} path={1}", method, path);
        }

        public static void LogErrorPageFailure(string reference, Exception exception)
        {
            string safeRef = Sanitize(reference, 32);
            string typeName = exception != null ? exception.GetType().FullName : "Unknown";
            string message = SafeMessage(exception);

            Trace.TraceError(
                "[BRIK] ErrorPageFailure ref={0} type={1} msg={2}",
                safeRef,
                typeName,
                message);
        }

        public static string SafeMessage(Exception exception)
        {
            if (exception == null)
            {
                return string.Empty;
            }

            if (IsSensitiveException(exception))
            {
                return "[redacted]";
            }

            return Sanitize(exception.Message, MessageMaxLength);
        }

        public static string Sanitize(string value, int maxLength = DefaultMaxLength)
        {
            if (string.IsNullOrEmpty(value) || maxLength <= 0)
            {
                return string.Empty;
            }

            var sb = new StringBuilder(Math.Min(value.Length, maxLength));
            bool previousWasSpace = false;

            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                if (char.IsControl(ch) || ch == '\r' || ch == '\n')
                {
                    if (!previousWasSpace && sb.Length > 0)
                    {
                        sb.Append(' ');
                        previousWasSpace = true;
                    }
                    continue;
                }

                sb.Append(ch);
                previousWasSpace = ch == ' ';

                if (sb.Length >= maxLength)
                {
                    break;
                }
            }

            return sb.ToString().Trim();
        }

        private static bool IsSensitiveException(Exception exception)
        {
            for (Exception current = exception; current != null; current = current.InnerException)
            {
                if (current is HttpRequestValidationException || current is ViewStateException)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
