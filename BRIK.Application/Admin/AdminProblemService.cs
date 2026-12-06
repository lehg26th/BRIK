using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;
using BRIK.Domain.ValueObjects;

namespace BRIK.Application.Admin
{
    /// <summary>
    /// Creates, updates, publishes, and archives problems for Admin (F-17, F-18, UC-10, UC-11), enforcing Admin authorization,
    /// BR-24 signature rules, BR-01 slug uniqueness, BR-17 lifecycle rules, and Q-31 test compatibility when updating signatures.
    /// </summary>
    public sealed class AdminProblemService : IAdminProblemService
    {
        private const string SlugDuplicateMessage = "Slug đã tồn tại.";
        private const string ProblemNotFoundMessage = "Không tìm thấy bài toán.";

        private readonly ICurrentUser _currentUser;
        private readonly IProblemRepository _problems;
        private readonly ITagRepository _tags;
        private readonly FunctionSignatureParser _signatureParser;
        private readonly TestCaseFormatValidator _testCaseValidator;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClock _clock;

        public AdminProblemService(
            ICurrentUser currentUser,
            IProblemRepository problems,
            ITagRepository tags,
            FunctionSignatureParser signatureParser,
            TestCaseFormatValidator testCaseValidator,
            IUnitOfWork unitOfWork,
            IClock clock)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (problems == null) throw new ArgumentNullException("problems");
            if (tags == null) throw new ArgumentNullException("tags");
            if (signatureParser == null) throw new ArgumentNullException("signatureParser");
            if (testCaseValidator == null) throw new ArgumentNullException("testCaseValidator");
            if (unitOfWork == null) throw new ArgumentNullException("unitOfWork");
            if (clock == null) throw new ArgumentNullException("clock");

            _currentUser = currentUser;
            _problems = problems;
            _tags = tags;
            _signatureParser = signatureParser;
            _testCaseValidator = testCaseValidator;
            _unitOfWork = unitOfWork;
            _clock = clock;
        }

        public async Task<Result<int>> CreateAsync(SaveAdminProblemRequest request, CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<int>.Failure(auth.Error);
            }

            Result<PreparedInput> preparedResult =
                await ValidateAndPrepareAsync(request, null, cancellationToken).ConfigureAwait(false);
            if (preparedResult.IsFailure)
            {
                return Result<int>.Failure(preparedResult.Error);
            }

            PreparedInput prepared = preparedResult.Value;
            Problem problem;
            try
            {
                problem = Problem.Create(
                    prepared.Title,
                    prepared.Slug,
                    prepared.Description,
                    prepared.Difficulty,
                    prepared.TrimmedSignature,
                    prepared.TimeLimitMs,
                    prepared.MemoryLimitMb,
                    _clock.UtcNow);
                problem.SetTags(prepared.Tags);
            }
            catch (DomainException ex)
            {
                return Result<int>.Failure(DomainErrorMessages.ToError(ex));
            }

            _problems.Add(problem);

            Result saveResult = await SaveWithSlugConflictAsync(cancellationToken).ConfigureAwait(false);
            if (saveResult.IsFailure)
            {
                return Result<int>.Failure(saveResult.Error);
            }

            return Result<int>.Success(problem.Id);
        }

        public async Task<Result> UpdateAsync(int id, SaveAdminProblemRequest request, CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return auth;
            }

            if (id <= 0)
            {
                return Result.Failure(Error.NotFound("Problem"));
            }

            Problem problem = await _problems.GetForUpdateAsync(id, cancellationToken).ConfigureAwait(false);
            if (problem == null)
            {
                return Result.Failure(Error.NotFound("Problem"));
            }

            Result<PreparedInput> preparedResult =
                await ValidateAndPrepareAsync(request, id, cancellationToken).ConfigureAwait(false);
            if (preparedResult.IsFailure)
            {
                return Result.Failure(preparedResult.Error);
            }

            PreparedInput prepared = preparedResult.Value;

            // Q-31: when the signature text changed and the problem already has tests, verify all
            // existing tests remain compatible before updating so Published problems never break at judge time.
            if (!string.Equals(problem.FunctionSignature, prepared.TrimmedSignature, StringComparison.Ordinal)
                && problem.TestCases.Count > 0)
            {
                Result compatibility = CheckExistingTestsCompatible(prepared.ParsedSignature, problem.TestCases);
                if (compatibility.IsFailure)
                {
                    return compatibility;
                }
            }

            try
            {
                problem.Update(
                    prepared.Title,
                    prepared.Slug,
                    prepared.Description,
                    prepared.Difficulty,
                    prepared.TrimmedSignature,
                    prepared.TimeLimitMs,
                    prepared.MemoryLimitMb);
                problem.SetTags(prepared.Tags);
            }
            catch (DomainException ex)
            {
                return Result.Failure(DomainErrorMessages.ToError(ex));
            }

            return await SaveWithSlugConflictAsync(cancellationToken).ConfigureAwait(false);
        }

        public Task<Result> PublishAsync(int id, CancellationToken cancellationToken)
        {
            return TransitionStatusAsync(id, p => p.Publish(), "PublishProblem", cancellationToken);
        }

        public Task<Result> ArchiveAsync(int id, CancellationToken cancellationToken)
        {
            return TransitionStatusAsync(id, p => p.Archive(), "ArchiveProblem", cancellationToken);
        }

        private async Task<Result> TransitionStatusAsync(
            int id,
            Action<Problem> transition,
            string traceAction,
            CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return auth;
            }

            if (id <= 0)
            {
                return ProblemNotFoundFailure();
            }

            Problem problem = await _problems.GetForUpdateAsync(id, cancellationToken).ConfigureAwait(false);
            if (problem == null)
            {
                return ProblemNotFoundFailure();
            }

            try
            {
                transition(problem);
            }
            catch (DomainException ex)
            {
                return Result.Failure(DomainErrorMessages.ToError(ex));
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            Trace.TraceInformation(
                "Admin action: actorUserId={0}, action={1}, problemId={2}",
                GetActorUserId(),
                traceAction,
                problem.Id);
            return Result.Success();
        }

        private int GetActorUserId()
        {
            return _currentUser.UserId.HasValue ? _currentUser.UserId.Value : 0;
        }

        private static Result ProblemNotFoundFailure()
        {
            return Result.Failure(new Error(ErrorType.NotFound, "Problem.NotFound", ProblemNotFoundMessage));
        }

        private async Task<Result<PreparedInput>> ValidateAndPrepareAsync(
            SaveAdminProblemRequest request,
            int? excludeProblemId,
            CancellationToken cancellationToken)
        {
            if (request == null)
            {
                return Result<PreparedInput>.Failure(Error.Validation(
                    AdminProblemErrorCodes.RequestRequired,
                    "Vui lòng nhập thông tin bài toán."));
            }

            string title = (request.Title ?? string.Empty).Trim();
            if (title.Length == 0)
            {
                return Result<PreparedInput>.Failure(Error.Validation(
                    AdminProblemErrorCodes.TitleRequired,
                    "Vui lòng nhập tiêu đề bài toán."));
            }
            if (title.Length > Problem.MaxTitleLength)
            {
                return Result<PreparedInput>.Failure(Error.Validation(
                    AdminProblemErrorCodes.TitleTooLong,
                    string.Format(CultureInfo.InvariantCulture, "Tiêu đề tối đa {0} ký tự.", Problem.MaxTitleLength)));
            }

            if (string.IsNullOrWhiteSpace(request.Description))
            {
                return Result<PreparedInput>.Failure(Error.Validation(
                    AdminProblemErrorCodes.DescriptionRequired,
                    "Vui lòng nhập mô tả đề bài."));
            }

            if (!Enum.IsDefined(typeof(Difficulty), request.Difficulty))
            {
                return Result<PreparedInput>.Failure(Error.Validation(
                    AdminProblemErrorCodes.DifficultyInvalid,
                    "Độ khó không hợp lệ."));
            }

            Slug slug;
            try
            {
                slug = Slug.Create(request.Slug);
            }
            catch (DomainException ex)
            {
                return Result<PreparedInput>.Failure(DomainErrorMessages.ToError(ex));
            }

            int timeLimitMs = request.TimeLimitMs ?? Problem.DefaultTimeLimitMs;
            if (timeLimitMs < Problem.MinTimeLimitMs || timeLimitMs > Problem.MaxTimeLimitMs)
            {
                return Result<PreparedInput>.Failure(Error.Validation(
                    AdminProblemErrorCodes.TimeLimitOutOfRange,
                    string.Format(CultureInfo.InvariantCulture, "Thời gian chạy phải từ {0} đến {1} ms.", Problem.MinTimeLimitMs, Problem.MaxTimeLimitMs)));
            }

            int memoryLimitMb = request.MemoryLimitMb ?? Problem.DefaultMemoryLimitMb;
            if (memoryLimitMb < Problem.MinMemoryLimitMb || memoryLimitMb > Problem.MaxMemoryLimitMb)
            {
                return Result<PreparedInput>.Failure(Error.Validation(
                    AdminProblemErrorCodes.MemoryLimitOutOfRange,
                    string.Format(CultureInfo.InvariantCulture, "Bộ nhớ tối đa phải từ {0} đến {1} MB.", Problem.MinMemoryLimitMb, Problem.MaxMemoryLimitMb)));
            }

            Result<FunctionSignature> signatureResult = _signatureParser.Parse(request.FunctionSignature);
            if (signatureResult.IsFailure)
            {
                return Result<PreparedInput>.Failure(signatureResult.Error);
            }

            IReadOnlyList<Tag> resolvedTags = Array.Empty<Tag>();
            List<int> distinctTagIds = (request.TagIds ?? Array.Empty<int>())
                .Where(tagId => tagId > 0)
                .Distinct()
                .ToList();
            if (distinctTagIds.Count > 0)
            {
                resolvedTags = await _tags.GetByIdsAsync(distinctTagIds, cancellationToken).ConfigureAwait(false);
                if (resolvedTags.Count != distinctTagIds.Count)
                {
                    return Result<PreparedInput>.Failure(Error.Validation(
                        AdminProblemErrorCodes.TagNotFound,
                        "Có chủ đề (tag) được chọn không tồn tại."));
                }
            }

            if (await _problems.ExistsBySlugAsync(slug, excludeProblemId, cancellationToken).ConfigureAwait(false))
            {
                return Result<PreparedInput>.Failure(Error.Conflict(
                    AdminProblemErrorCodes.SlugDuplicate,
                    SlugDuplicateMessage));
            }

            return Result<PreparedInput>.Success(new PreparedInput
            {
                Title = title,
                Slug = slug,
                Description = request.Description,
                Difficulty = request.Difficulty,
                TrimmedSignature = request.FunctionSignature.Trim(),
                ParsedSignature = signatureResult.Value,
                TimeLimitMs = timeLimitMs,
                MemoryLimitMb = memoryLimitMb,
                Tags = resolvedTags
            });
        }

        private Result CheckExistingTestsCompatible(FunctionSignature newSignature, IEnumerable<TestCase> existingTests)
        {
            foreach (TestCase testCase in existingTests)
            {
                Result inputResult = _testCaseValidator.ValidateInput(newSignature, testCase.Input);
                if (inputResult.IsFailure)
                {
                    return IncompatibleSignatureFailure(testCase.Order, inputResult.Error.Message);
                }

                Result expectedResult = _testCaseValidator.ValidateExpectedOutput(newSignature, testCase.ExpectedOutput);
                if (expectedResult.IsFailure)
                {
                    return IncompatibleSignatureFailure(testCase.Order, expectedResult.Error.Message);
                }
            }

            return Result.Success();
        }

        private static Result IncompatibleSignatureFailure(int testOrder, string reason)
        {
            return Result.Failure(Error.Validation(
                AdminProblemErrorCodes.SignatureIncompatibleWithTests,
                string.Format(
                    CultureInfo.InvariantCulture,
                    "Chữ ký hàm mới không tương thích với test case #{0}: {1}",
                    testOrder,
                    reason)));
        }

        private async Task<Result> SaveWithSlugConflictAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return Result.Success();
            }
            catch (UniqueConstraintViolationException)
            {
                return Result.Failure(Error.Conflict(
                    AdminProblemErrorCodes.SlugDuplicate,
                    SlugDuplicateMessage));
            }
        }

        private sealed class PreparedInput
        {
            public string Title { get; set; }
            public Slug Slug { get; set; }
            public string Description { get; set; }
            public Difficulty Difficulty { get; set; }
            public string TrimmedSignature { get; set; }
            public FunctionSignature ParsedSignature { get; set; }
            public int TimeLimitMs { get; set; }
            public int MemoryLimitMb { get; set; }
            public IReadOnlyList<Tag> Tags { get; set; }
        }
    }
}
