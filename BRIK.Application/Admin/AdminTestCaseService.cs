using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Application.Problems.Signatures;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Interfaces;

namespace BRIK.Application.Admin
{
    /// <summary>
    /// Adds, updates, and deletes problem test cases for Admin (F-19, UC-12), enforcing Admin authorization,
    /// BR-03c verbatim non-blank checks, BR-17 published invariants, BR-18 unique Order, BR-25/Q-31 JSON format,
    /// and explicit EF6 orphan deletion via <see cref="IProblemRepository.DeleteTestCase"/>.
    /// </summary>
    public sealed class AdminTestCaseService : IAdminTestCaseService
    {
        private readonly ICurrentUser _currentUser;
        private readonly IProblemRepository _problems;
        private readonly FunctionSignatureParser _signatureParser;
        private readonly TestCaseFormatValidator _testCaseValidator;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClock _clock;

        public AdminTestCaseService(
            ICurrentUser currentUser,
            IProblemRepository problems,
            FunctionSignatureParser signatureParser,
            TestCaseFormatValidator testCaseValidator,
            IUnitOfWork unitOfWork,
            IClock clock)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (problems == null) throw new ArgumentNullException("problems");
            if (signatureParser == null) throw new ArgumentNullException("signatureParser");
            if (testCaseValidator == null) throw new ArgumentNullException("testCaseValidator");
            if (unitOfWork == null) throw new ArgumentNullException("unitOfWork");
            if (clock == null) throw new ArgumentNullException("clock");

            _currentUser = currentUser;
            _problems = problems;
            _signatureParser = signatureParser;
            _testCaseValidator = testCaseValidator;
            _unitOfWork = unitOfWork;
            _clock = clock;
        }

        public async Task<Result<int>> AddAsync(int problemId, SaveAdminTestCaseRequest request, CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return Result<int>.Failure(auth.Error);
            }

            if (problemId <= 0)
            {
                return Result<int>.Failure(Error.NotFound("Problem"));
            }

            Result basicCheck = ValidateBasicRequest(request);
            if (basicCheck.IsFailure)
            {
                return Result<int>.Failure(basicCheck.Error);
            }

            Problem problem = await _problems.GetForUpdateAsync(problemId, cancellationToken).ConfigureAwait(false);
            if (problem == null)
            {
                return Result<int>.Failure(Error.NotFound("Problem"));
            }

            Result formatCheck = ValidateAgainstSignature(problem, request);
            if (formatCheck.IsFailure)
            {
                return Result<int>.Failure(formatCheck.Error);
            }

            TestCase added;
            try
            {
                added = problem.AddTestCase(
                    request.Input,
                    request.ExpectedOutput,
                    request.IsHidden,
                    request.Order,
                    _clock.UtcNow);
            }
            catch (DomainException ex)
            {
                return Result<int>.Failure(DomainErrorMessages.ToError(ex));
            }

            Result saveResult = await SaveWithOrderConflictAsync(cancellationToken).ConfigureAwait(false);
            if (saveResult.IsFailure)
            {
                return Result<int>.Failure(saveResult.Error);
            }

            return Result<int>.Success(added.Id);
        }

        public async Task<Result> UpdateAsync(int problemId, int testCaseId, SaveAdminTestCaseRequest request, CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return auth;
            }

            if (problemId <= 0 || testCaseId <= 0)
            {
                return Result.Failure(Error.NotFound("TestCase"));
            }

            Result basicCheck = ValidateBasicRequest(request);
            if (basicCheck.IsFailure)
            {
                return basicCheck;
            }

            Problem problem = await _problems.GetForUpdateAsync(problemId, cancellationToken).ConfigureAwait(false);
            if (problem == null)
            {
                return Result.Failure(Error.NotFound("Problem"));
            }

            if (problem.FindTestCase(testCaseId) == null)
            {
                return Result.Failure(Error.NotFound("TestCase"));
            }

            Result formatCheck = ValidateAgainstSignature(problem, request);
            if (formatCheck.IsFailure)
            {
                return formatCheck;
            }

            try
            {
                problem.UpdateTestCase(
                    testCaseId,
                    request.Input,
                    request.ExpectedOutput,
                    request.IsHidden,
                    request.Order);
            }
            catch (DomainException ex)
            {
                return Result.Failure(DomainErrorMessages.ToError(ex));
            }

            return await SaveWithOrderConflictAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task<Result> DeleteAsync(int problemId, int testCaseId, CancellationToken cancellationToken)
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return auth;
            }

            if (problemId <= 0 || testCaseId <= 0)
            {
                return Result.Failure(Error.NotFound("TestCase"));
            }

            Problem problem = await _problems.GetForUpdateAsync(problemId, cancellationToken).ConfigureAwait(false);
            if (problem == null)
            {
                return Result.Failure(Error.NotFound("Problem"));
            }

            TestCase removed;
            try
            {
                removed = problem.RemoveTestCase(testCaseId);
            }
            catch (DomainException ex)
            {
                return Result.Failure(DomainErrorMessages.ToError(ex));
            }

            _problems.DeleteTestCase(removed);
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return Result.Success();
        }

        private static Result ValidateBasicRequest(SaveAdminTestCaseRequest request)
        {
            if (request == null)
            {
                return Result.Failure(Error.Validation(
                    AdminTestCaseErrorCodes.RequestRequired,
                    "Vui lòng nhập thông tin test case."));
            }

            if (request.Order < TestCase.MinOrder)
            {
                return Result.Failure(Error.Validation(
                    AdminTestCaseErrorCodes.OrderInvalid,
                    "Thứ tự test phải là số nguyên từ 1 trở lên."));
            }

            if (string.IsNullOrWhiteSpace(request.Input))
            {
                return Result.Failure(Error.Validation(
                    AdminTestCaseErrorCodes.InputRequired,
                    "Vui lòng nhập đầu vào (Input)."));
            }

            if (string.IsNullOrWhiteSpace(request.ExpectedOutput))
            {
                return Result.Failure(Error.Validation(
                    AdminTestCaseErrorCodes.ExpectedOutputRequired,
                    "Vui lòng nhập kết quả mong đợi (Expected Output)."));
            }

            return Result.Success();
        }

        private Result ValidateAgainstSignature(Problem problem, SaveAdminTestCaseRequest request)
        {
            Result<FunctionSignature> signatureResult = _signatureParser.Parse(problem.FunctionSignature);
            if (signatureResult.IsFailure)
            {
                return Result.Failure(Error.Validation(
                    AdminTestCaseErrorCodes.InvalidProblemSignature,
                    "Chữ ký hàm của bài toán hiện không hợp lệ: " + signatureResult.Error.Message));
            }

            Result inputResult = _testCaseValidator.ValidateInput(signatureResult.Value, request.Input);
            if (inputResult.IsFailure)
            {
                return inputResult;
            }

            return _testCaseValidator.ValidateExpectedOutput(signatureResult.Value, request.ExpectedOutput);
        }

        private async Task<Result> SaveWithOrderConflictAsync(CancellationToken cancellationToken)
        {
            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return Result.Success();
            }
            catch (UniqueConstraintViolationException)
            {
                return Result.Failure(Error.Conflict(
                    DomainErrorCodes.TestCaseOrderDuplicate,
                    DomainErrorMessages.GetMessage(DomainErrorCodes.TestCaseOrderDuplicate)));
            }
        }
    }
}
