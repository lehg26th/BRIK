using System;
using System.Collections.Generic;
using BRIK.Domain.Common;

namespace BRIK.Application.Common
{
    /// <summary>
    /// Translates <see cref="DomainErrorCodes"/> into Vietnamese user messages (SRS 3.5.2, "Mã lỗi Domain")
    /// and <see cref="DomainException"/> into <see cref="Error"/>. Raw codes and the English exception
    /// message are never shown to users.
    /// </summary>
    public static class DomainErrorMessages
    {
        /// <summary>Used for unknown codes and for errors the user cannot cause (programming/worker errors).</summary>
        public const string FallbackMessage = "Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.";

        private static readonly Dictionary<string, string> Messages = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { DomainErrorCodes.General, FallbackMessage },

            // Field rules: Validation Controls catch these first; this is the last safety net.
            { DomainErrorCodes.Required, "Vui lòng nhập đầy đủ các trường bắt buộc." },
            { DomainErrorCodes.TooLong, "Dữ liệu nhập vượt quá độ dài cho phép." },
            { DomainErrorCodes.OutOfRange, "Giá trị nằm ngoài khoảng cho phép." },
            { DomainErrorCodes.InvalidValue, "Giá trị không hợp lệ." },

            { DomainErrorCodes.SlugInvalid, "Slug chỉ gồm a-z, 0-9 và dấu - đơn ở giữa (tối đa 100 ký tự)." },
            { DomainErrorCodes.EmailInvalid, "Email không hợp lệ." },

            { DomainErrorCodes.ProblemInvalidTransition, "Không thể chuyển trạng thái bài toán." },
            { DomainErrorCodes.ProblemPublishRequiresTests, "Bài cần ít nhất 1 test mẫu và 1 test ẩn để xuất bản." },
            { DomainErrorCodes.ProblemPublishedRequiresTests, "Bài đã xuất bản cần ít nhất 1 test mẫu và 1 test ẩn." },
            { DomainErrorCodes.TestCaseOrderDuplicate, "Thứ tự test đã tồn tại." },
            { DomainErrorCodes.TestCaseNotFound, "Không tìm thấy test." },
            { DomainErrorCodes.TagNotPersisted, FallbackMessage },

            { DomainErrorCodes.SubmissionInvalidTransition, FallbackMessage },
            { DomainErrorCodes.SubmissionInvalidResult, FallbackMessage },

            { DomainErrorCodes.CommentReplyDepth, "Chỉ trả lời được bình luận gốc." },
            { DomainErrorCodes.CommentDeleted, "Bình luận đã bị xóa." },
            { DomainErrorCodes.CommentNotAuthor, "Bạn không có quyền thực hiện thao tác này." }
        };

        /// <summary>Vietnamese message for <paramref name="code"/>; <see cref="FallbackMessage"/> when unknown.</summary>
        public static string GetMessage(string code)
        {
            string message;
            return code != null && Messages.TryGetValue(code, out message) ? message : FallbackMessage;
        }

        /// <summary>True when <paramref name="code"/> has a dedicated entry (used by tests to keep the table complete).</summary>
        public static bool IsMapped(string code)
        {
            return code != null && Messages.ContainsKey(code);
        }

        /// <summary>
        /// Converts a domain rule violation into an <see cref="Error"/>. Code is kept as-is.
        /// Type: TestCase.NotFound → NotFound, Comment.NotAuthor → Forbidden (both end as 404, NF-24);
        /// everything else → Validation.
        /// </summary>
        public static Error ToError(DomainException exception)
        {
            if (exception == null) throw new ArgumentNullException("exception");

            var code = exception.Code;
            return new Error(GetErrorType(code), code, GetMessage(code));
        }

        private static ErrorType GetErrorType(string code)
        {
            if (code == DomainErrorCodes.TestCaseNotFound) return ErrorType.NotFound;
            if (code == DomainErrorCodes.CommentNotAuthor) return ErrorType.Forbidden;
            return ErrorType.Validation;
        }
    }
}
