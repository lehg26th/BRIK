using System;
using BRIK.Domain.Common;
using BRIK.Domain.Enums;
using BRIK.Domain.Events;

namespace BRIK.Domain.Entities
{
    /// <summary>
    /// One Run or Submit of source code. State machine (BR-08):
    /// Pending → Running (StartJudging), Running → Pending (Requeue), Running → Completed (Complete); Completed is terminal.
    /// "Problem must be Published" (BR-06) and rate limit (BR-07) are Application rules.
    /// </summary>
    public class Submission : BaseEntity
    {
        /// <summary>BR-04: 65,536 characters (string.Length, GĐ-29).</summary>
        public const int MaxSourceLength = 65536;

        /// <summary>BR-03: longer compiler output is truncated.</summary>
        public const int MaxCompileOutputLength = 4000;

        protected Submission() { }   // EF6

        public int UserId { get; private set; }
        public int ProblemId { get; private set; }
        public Language Language { get; private set; }
        public SubmissionKind Kind { get; private set; }
        public string SourceCode { get; private set; }
        public SubmissionStatus Status { get; private set; }
        public Verdict? Verdict { get; private set; }
        public int PassedTests { get; private set; }
        public int TotalTests { get; private set; }

        /// <summary>Max wall-clock time over executed tests (GĐ-12).</summary>
        public int? RuntimeMs { get; private set; }

        /// <summary>Order of the first failing test, only when it is a sample test (BR-12).</summary>
        public int? FailedSampleOrder { get; private set; }

        public string CompileOutput { get; private set; }
        public DateTime? JudgedAt { get; private set; }

        /// <summary>Optimistic concurrency token so only one worker claims a job (F-24).</summary>
        public byte[] RowVersion { get; private set; }

        public bool IsCompleted
        {
            get { return Status == SubmissionStatus.Completed; }
        }

        public bool IsAccepted
        {
            get { return Verdict == Enums.Verdict.Accepted; }
        }

        /// <summary>True for Submit: counted in statistics/score (BR-10).</summary>
        public bool CountsTowardStatistics
        {
            get { return Kind == SubmissionKind.Submit; }
        }

        /// <summary>Creates a Pending submission. Validates BR-04 and BR-05.</summary>
        public static Submission Create(int userId, int problemId, Language language, SubmissionKind kind,
                                        string sourceCode, DateTime now)
        {
            return new Submission
            {
                UserId = Guard.PositiveId(userId, "User"),
                ProblemId = Guard.PositiveId(problemId, "Problem"),
                Language = Guard.DefinedEnum(language, "Language"),
                Kind = Guard.DefinedEnum(kind, "Kind"),
                SourceCode = Guard.RequiredVerbatim(sourceCode, MaxSourceLength, "Source code"),
                Status = SubmissionStatus.Pending,
                CreatedAt = now
            };
        }

        /// <summary>Pending → Running (worker claim).</summary>
        public void StartJudging()
        {
            if (Status != SubmissionStatus.Pending)
                throw new DomainException(DomainErrorCodes.SubmissionInvalidTransition, "Only a pending submission can start judging.");
            Status = SubmissionStatus.Running;
        }

        /// <summary>Running → Pending; used only when the worker restarts with stuck jobs (F-31).</summary>
        public void Requeue()
        {
            if (Status != SubmissionStatus.Running)
                throw new DomainException(DomainErrorCodes.SubmissionInvalidTransition, "Only a running submission can be requeued.");
            Status = SubmissionStatus.Pending;
        }

        /// <summary>
        /// Running → Completed. Checks BR-09 (0 ≤ passed ≤ total, Accepted ⇔ passed = total) and BR-12;
        /// raises <see cref="SubmissionJudgedEvent"/> only for Submit (BR-10).
        /// </summary>
        public void Complete(Verdict verdict, int passedTests, int totalTests, int? runtimeMs,
                             int? failedSampleOrder, string compileOutput, DateTime now)
        {
            if (Status != SubmissionStatus.Running)
                throw new DomainException(DomainErrorCodes.SubmissionInvalidTransition, "Only a running submission can be completed.");

            Guard.DefinedEnum(verdict, "Verdict");
            EnsureResultIsConsistent(verdict, passedTests, totalTests, runtimeMs, failedSampleOrder);

            Verdict = verdict;
            PassedTests = passedTests;
            TotalTests = totalTests;
            RuntimeMs = runtimeMs;
            FailedSampleOrder = failedSampleOrder;
            CompileOutput = Truncate(compileOutput, MaxCompileOutputLength);
            Status = SubmissionStatus.Completed;
            JudgedAt = now;

            if (Kind == SubmissionKind.Submit)
                Raise(new SubmissionJudgedEvent(Id, UserId, ProblemId, verdict, now));
        }

        /// <summary>Ownership check used by services against ICurrentUser (IDOR, F-28).</summary>
        public bool IsOwnedBy(int userId)
        {
            return userId != 0 && UserId == userId;
        }

        private static void EnsureResultIsConsistent(Verdict verdict, int passed, int total, int? runtimeMs, int? failedSampleOrder)
        {
            if (total < 0 || passed < 0 || passed > total)
                throw InvalidResult("Passed tests must be between 0 and total tests.");
            if (runtimeMs.HasValue && runtimeMs.Value < 0)
                throw InvalidResult("Runtime cannot be negative.");
            if (failedSampleOrder.HasValue && failedSampleOrder.Value < TestCase.MinOrder)
                throw InvalidResult("Failed sample order must be positive.");

            switch (verdict)
            {
                case Enums.Verdict.Accepted:
                    if (total == 0 || passed != total) throw InvalidResult("Accepted requires every test to pass.");
                    if (failedSampleOrder.HasValue) throw InvalidResult("Accepted cannot have a failed test.");
                    break;

                case Enums.Verdict.WrongAnswer:
                case Enums.Verdict.TimeLimitExceeded:
                case Enums.Verdict.MemoryLimitExceeded:
                case Enums.Verdict.RuntimeError:
                    if (passed == total) throw InvalidResult("A failing verdict requires at least one failed test.");
                    break;

                case Enums.Verdict.CompilationError:
                    if (passed != 0) throw InvalidResult("Compilation error cannot pass any test.");
                    if (failedSampleOrder.HasValue) throw InvalidResult("Compilation error has no failed test.");
                    break;

                case Enums.Verdict.InternalError:
                    if (failedSampleOrder.HasValue) throw InvalidResult("Internal error has no failed test.");
                    break;
            }
        }

        private static DomainException InvalidResult(string message)
        {
            return new DomainException(DomainErrorCodes.SubmissionInvalidResult, message);
        }

        private static string Truncate(string value, int limit)
        {
            if (value == null || value.Length <= limit) return value;
            var lastIndex = limit - 1;
            var length = char.IsHighSurrogate(value[lastIndex]) ? lastIndex : limit;   // do not split a surrogate pair
            return value.Substring(0, length);
        }
    }
}
