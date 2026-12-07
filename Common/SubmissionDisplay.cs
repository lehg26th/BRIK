using System;
using System.Globalization;
using BRIK.Application.Submissions;
using BRIK.Domain.Enums;

namespace BRIK.Common
{
    public static class SubmissionDisplay
    {
        private static readonly CultureInfo VietnameseCulture = CultureInfo.GetCultureInfo("vi-VN");

        public static string FormatLanguage(Language language)
        {
            switch (language)
            {
                case Language.CSharp:
                    return "C#";
                case Language.Cpp:
                    return "C++";
                case Language.Python:
                    return "Python";
                default:
                    return language.ToString();
            }
        }

        public static string FormatKind(SubmissionKind kind)
        {
            return kind == SubmissionKind.Submit ? "Nộp bài" : "Chạy thử";
        }

        public static string FormatStatus(SubmissionStatus status)
        {
            switch (status)
            {
                case SubmissionStatus.Pending:
                    return "Đang chờ chấm";
                case SubmissionStatus.Running:
                    return "Đang chấm";
                default:
                    return "Đã chấm";
            }
        }

        public static string FormatVerdict(SubmissionStatus status, Verdict? verdict)
        {
            if (status != SubmissionStatus.Completed)
            {
                return FormatStatus(status);
            }

            if (!verdict.HasValue)
            {
                return "Không có kết quả";
            }

            switch (verdict.Value)
            {
                case Domain.Enums.Verdict.Accepted:
                    return "Accepted";
                case Domain.Enums.Verdict.WrongAnswer:
                    return "Wrong Answer";
                case Domain.Enums.Verdict.TimeLimitExceeded:
                    return "Time Limit Exceeded";
                case Domain.Enums.Verdict.MemoryLimitExceeded:
                    return "Memory Limit Exceeded";
                case Domain.Enums.Verdict.RuntimeError:
                    return "Runtime Error";
                case Domain.Enums.Verdict.CompilationError:
                    return "Compilation Error";
                default:
                    return "Internal Error";
            }
        }

        public static string GetVerdictState(SubmissionStatus status, Verdict? verdict)
        {
            if (status != SubmissionStatus.Completed || !verdict.HasValue)
            {
                return "pending";
            }

            return verdict.Value == Domain.Enums.Verdict.Accepted ? "ac" : "wa";
        }

        public static string FormatRuntime(int? runtimeMs)
        {
            return runtimeMs.HasValue
                ? runtimeMs.Value.ToString(CultureInfo.InvariantCulture) + " ms"
                : "—";
        }

        public static string FormatRuntimeComparison(RuntimeComparisonDto comparison, Language language)
        {
            if (comparison == null)
            {
                return string.Empty;
            }

            if (comparison.IsFirstAcceptedInLanguage || !comparison.FasterThanPercent.HasValue)
            {
                return "Bài AC đầu tiên bằng " + FormatLanguage(language);
            }

            return "Nhanh hơn "
                + comparison.FasterThanPercent.Value.ToString("0.0", VietnameseCulture)
                + "%";
        }

        public static string FormatRuntimeValue(int? runtimeMs)
        {
            return runtimeMs.HasValue
                ? runtimeMs.Value.ToString(CultureInfo.InvariantCulture)
                : "—";
        }

        public static string FormatRuntimeUnit(int? runtimeMs)
        {
            return runtimeMs.HasValue ? " ms" : string.Empty;
        }

        public static string FormatTests(SubmissionStatus status, int passedTests, int totalTests)
        {
            return status == SubmissionStatus.Completed
                ? string.Format(CultureInfo.InvariantCulture, "{0} / {1}", passedTests, totalTests)
                : "—";
        }

        public static string FormatTestsPassed(SubmissionStatus status, int passedTests)
        {
            return status == SubmissionStatus.Completed
                ? passedTests.ToString(CultureInfo.InvariantCulture)
                : "—";
        }

        public static string FormatTestsTotalSuffix(SubmissionStatus status, int totalTests)
        {
            return status == SubmissionStatus.Completed
                ? " / " + totalTests.ToString(CultureInfo.InvariantCulture)
                : string.Empty;
        }

        public static string FormatTimestamp(DateTime utcTime, bool includeSeconds = false)
        {
            string pattern = includeSeconds ? "dd/MM/yyyy HH:mm:ss" : "dd/MM/yyyy HH:mm";
            return utcTime.ToLocalTime().ToString(pattern, CultureInfo.InvariantCulture);
        }
    }
}
