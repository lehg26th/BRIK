using System;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Interfaces;

namespace BRIK.Application.Accounts
{
    /// <summary>
    /// Implements self-service profile lookup (F-06, F-33) and password change (F-07)
    /// strictly bound to <see cref="ICurrentUser"/> so user-supplied ids can never bypass ownership.
    /// </summary>
    public sealed class AccountProfileService : IAccountProfileService
    {
        private readonly ICurrentUser _currentUser;
        private readonly IUserRepository _users;
        private readonly IAccountProfileReadStore _profileReadStore;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IUnitOfWork _unitOfWork;

        public AccountProfileService(
            ICurrentUser currentUser,
            IUserRepository users,
            IAccountProfileReadStore profileReadStore,
            IPasswordHasher passwordHasher,
            IUnitOfWork unitOfWork)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (users == null) throw new ArgumentNullException("users");
            if (profileReadStore == null) throw new ArgumentNullException("profileReadStore");
            if (passwordHasher == null) throw new ArgumentNullException("passwordHasher");
            if (unitOfWork == null) throw new ArgumentNullException("unitOfWork");

            _currentUser = currentUser;
            _users = users;
            _profileReadStore = profileReadStore;
            _passwordHasher = passwordHasher;
            _unitOfWork = unitOfWork;
        }

        public async Task<Result<UserProfileDto>> GetCurrentProfileAsync(CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Result<UserProfileDto>.Failure(Error.Forbidden());
            }

            UserProfileDto profile = await _profileReadStore
                .GetProfileAsync(_currentUser.UserId.Value, cancellationToken)
                .ConfigureAwait(false);

            if (profile == null)
            {
                return Result<UserProfileDto>.Failure(Error.NotFound("User"));
            }

            return Result<UserProfileDto>.Success(profile);
        }

        public async Task<Result> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Result.Failure(Error.Forbidden());
            }

            if (request == null)
            {
                return Result.Failure(Error.Validation(
                    AccountErrorCodes.RequestRequired,
                    "Vui lòng nhập đầy đủ thông tin đổi mật khẩu."));
            }

            string currentPass = request.CurrentPassword ?? string.Empty;
            if (currentPass.Length == 0)
            {
                return Result.Failure(Error.Validation(
                    AccountErrorCodes.CurrentPasswordWrong,
                    "Mật khẩu hiện tại không đúng."));
            }

            string newPass = request.NewPassword ?? string.Empty;
            if (newPass.Length < AccountService.MinPasswordLength || newPass.Length > AccountService.MaxPasswordLength)
            {
                return Result.Failure(Error.Validation(
                    AccountErrorCodes.PasswordInvalid,
                    AccountService.PasswordLengthMessage));
            }

            if (!string.Equals(newPass, request.ConfirmNewPassword ?? string.Empty, StringComparison.Ordinal))
            {
                return Result.Failure(Error.Validation(
                    AccountErrorCodes.PasswordMismatch,
                    "Mật khẩu xác nhận không khớp."));
            }

            User user = await _users.GetByIdAsync(_currentUser.UserId.Value, cancellationToken).ConfigureAwait(false);
            if (user == null)
            {
                return Result.Failure(Error.NotFound("User"));
            }

            if (user.IsLocked)
            {
                return Result.Failure(Error.Forbidden());
            }

            if (!_passwordHasher.Verify(currentPass, user.PasswordHash))
            {
                return Result.Failure(Error.Validation(
                    AccountErrorCodes.CurrentPasswordWrong,
                    "Mật khẩu hiện tại không đúng."));
            }

            string newHash = _passwordHasher.Hash(newPass);
            try
            {
                user.ChangePassword(newHash);
            }
            catch (DomainException ex)
            {
                return Result.Failure(Error.Validation(ex.Code, ex.Message));
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            return Result.Success();
        }

        public Task<ActiveUserStateDto> GetActiveUserStateAsync(int userId, CancellationToken cancellationToken)
        {
            if (userId <= 0)
            {
                return Task.FromResult<ActiveUserStateDto>(null);
            }

            return _profileReadStore.GetActiveUserStateAsync(userId, cancellationToken);
        }
    }
}
