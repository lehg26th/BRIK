using System;
using System.Web;

namespace BRIK.Common
{
    /// <summary>
    /// Stateless helper for classifying HTTP errors and rendering Error.aspx / NotFound.aspx
    /// without leaking stack traces or causing recursive error loops.
    /// </summary>
    public static class ErrorPages
    {
        public const string NotFoundPath = "~/NotFound.aspx";
        public const string ErrorPath = "~/Error.aspx";
        public const string ReferenceItemKey = "BrikErrorReference";

        public static string NewReference()
        {
            return Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
        }

        public static string GetReference(HttpContext context)
        {
            if (context == null)
            {
                return string.Empty;
            }

            return context.Items[ReferenceItemKey] as string ?? string.Empty;
        }

        /// <summary>
        /// 4xx code to answer with when <paramref name="exception"/> (or an inner exception) is a client error,
        /// otherwise 0. Request validation failures (e.g. "&lt;script" posted in a form field) are a client
        /// error: 400, not 500.
        /// </summary>
        public static int GetClientHttpCode(Exception exception)
        {
            for (Exception current = exception; current != null; current = current.InnerException)
            {
                if (current is HttpRequestValidationException)
                {
                    return 400;
                }

                HttpException httpEx = current as HttpException;
                if (httpEx != null)
                {
                    int code = httpEx.GetHttpCode();
                    if (code >= 400 && code < 500)
                    {
                        return code;
                    }
                }
            }

            return 0;
        }

        public static bool IsNotFound(Exception exception)
        {
            return GetClientHttpCode(exception) == 404;
        }

        /// <summary>Short label shown above the title of Error.aspx.</summary>
        public static string GetCodeLabel(int statusCode)
        {
            return statusCode == 400 ? "YÊU CẦU KHÔNG HỢP LỆ" : "LỖI HỆ THỐNG";
        }

        /// <summary>User-facing title for an error page (never contains exception details).</summary>
        public static string GetTitle(int statusCode)
        {
            if (statusCode == 404)
            {
                return "404 - Không tìm thấy trang";
            }

            return statusCode == 400
                ? "Dữ liệu gửi lên không hợp lệ"
                : "Không thể xử lý yêu cầu lúc này";
        }

        /// <summary>User-facing explanation for an error page (never contains exception details).</summary>
        public static string GetDescription(int statusCode)
        {
            if (statusCode == 404)
            {
                return "Trang hoặc tài nguyên bạn yêu cầu không tồn tại.";
            }

            return statusCode == 400
                ? "Yêu cầu chứa dữ liệu không được chấp nhận (ví dụ ký tự < hoặc > trong ô nhập). "
                  + "Vui lòng quay lại, kiểm tra thông tin đã nhập rồi thử lại."
                : "Đã có sự cố ngoài ý muốn khi xử lý trang này. Vui lòng thử lại sau hoặc quay về trang chủ.";
        }

        public static void Render(HttpContext context, int statusCode, string reference)
        {
            if (context == null)
            {
                return;
            }

            context.Items[ReferenceItemKey] = reference ?? string.Empty;
            context.Response.TrySkipIisCustomErrors = true;
            context.Response.StatusCode = statusCode;

            string targetPath = statusCode == 404 ? NotFoundPath : ErrorPath;
            string currentPath = context.Request != null
                ? context.Request.AppRelativeCurrentExecutionFilePath ?? string.Empty
                : string.Empty;

            if (currentPath.Equals(NotFoundPath, StringComparison.OrdinalIgnoreCase)
                || currentPath.Equals(ErrorPath, StringComparison.OrdinalIgnoreCase))
            {
                WritePlain(context, statusCode, reference);
                return;
            }

            try
            {
                context.Server.Execute(targetPath, false);
            }
            catch (Exception renderEx)
            {
                ErrorLogger.LogErrorPageFailure(reference, renderEx);
                context.Response.Clear();
                context.Response.TrySkipIisCustomErrors = true;
                context.Response.StatusCode = statusCode;
                WritePlain(context, statusCode, reference);
            }
        }

        private static void WritePlain(HttpContext context, int statusCode, string reference)
        {
            context.Response.ContentType = "text/html; charset=utf-8";

            string title = GetTitle(statusCode);
            string message = GetDescription(statusCode);

            string refLine = string.IsNullOrEmpty(reference)
                ? string.Empty
                : "<p>Mã tham chiếu: <code>" + HttpUtility.HtmlEncode(reference) + "</code></p>";

            context.Response.Write(
                "<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\" />"
                + "<title>" + HttpUtility.HtmlEncode(title) + "</title></head><body>"
                + "<h1>" + HttpUtility.HtmlEncode(title) + "</h1>"
                + "<p>" + HttpUtility.HtmlEncode(message) + "</p>"
                + refLine
                + "<p><a href=\"/\">Về trang chủ</a></p>"
                + "</body></html>");
        }
    }
}
