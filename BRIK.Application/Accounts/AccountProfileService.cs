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
    /// <summary>Bound to <see cref="ICurrentUser"/> so user-supplied ids can never bypass ownership.</summary>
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

        public async Task<Result<AuthenticatedUserDto>> UpdateProfileAsync(
            UpdateProfileRequest request,
            CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Result<AuthenticatedUserDto>.Failure(Error.Forbidden());
            }

            if (request == null)
            {
                return Result<AuthenticatedUserDto>.Failure(Error.Validation(
                    AccountErrorCodes.RequestRequired,
                    "Vui lòng nhập đầy đủ thông tin tài khoản."));
            }

            string userName;
            Error userNameError;
            if (!AccountService.TryNormalizeValidUserName(request.UserName, out userName, out userNameError))
            {
                return Result<AuthenticatedUserDto>.Failure(userNameError);
            }

            string email;
            Error emailError;
            if (!AccountService.TryNormalizeValidEmail(request.Email, out email, out emailError))
            {
                return Result<AuthenticatedUserDto>.Failure(emailError);
            }

            Result<User> authUserResult = await LoadVerifiedUserAsync(request.CurrentPassword, cancellationToken)
                .ConfigureAwait(false);
            if (authUserResult.IsFailure)
            {
                return Result<AuthenticatedUserDto>.Failure(authUserResult.Error);
            }

            User user = authUserResult.Value;

            bool userNameChanged = !string.Equals(user.UserName, userName, StringComparison.OrdinalIgnoreCase);
            if (userNameChanged && await _users.ExistsByUserNameAsync(userName, cancellationToken).ConfigureAwait(false))
            {
                return Result<AuthenticatedUserDto>.Failure(Error.Conflict(
                    AccountErrorCodes.UserNameTaken,
                    "Tên đăng nhập đã được sử dụng."));
            }

            bool emailChanged = !string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase);
            if (emailChanged && await _users.ExistsByEmailAsync(email, cancellationToken).ConfigureAwait(false))
            {
                return Result<AuthenticatedUserDto>.Failure(Error.Conflict(
                    AccountErrorCodes.EmailTaken,
                    "Email đã được đăng ký."));
            }

            if (!string.Equals(user.UserName, userName, StringComparison.Ordinal)
                || !string.Equals(user.Email, email, StringComparison.Ordinal))
            {
                try
                {
                    user.UpdateProfile(userName, email);
                }
                catch (DomainException ex)
                {
                    return Result<AuthenticatedUserDto>.Failure(Error.Validation(ex.Code, ex.Message));
                }

                try
                {
                    await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                }
                catch (UniqueConstraintViolationException)
                {
                    return Result<AuthenticatedUserDto>.Failure(Error.Conflict(
                        AccountErrorCodes.UserNameOrEmailTaken,
                        "Tên đăng nhập hoặc email đã được sử dụng."));
                }
            }

            return Result<AuthenticatedUserDto>.Success(
                new AuthenticatedUserDto(user.Id, user.UserName, user.Role, false));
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

            Result<User> authUserResult = await LoadVerifiedUserAsync(currentPass, cancellationToken)
                .ConfigureAwait(false);
            if (authUserResult.IsFailure)
            {
                return Result.Failure(authUserResult.Error);
            }

            User user = authUserResult.Value;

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

        private async Task<Result<User>> LoadVerifiedUserAsync(
            string currentPassword,
            CancellationToken cancellationToken)
        {
            User user = await _users.GetByIdAsync(_currentUser.UserId.Value, cancellationToken).ConfigureAwait(false);
            if (user == null)
            {
                return Result<User>.Failure(Error.NotFound("User"));
            }

            if (user.IsLocked)
            {
                return Result<User>.Failure(Error.Forbidden());
            }

            string rawCurrentPass = currentPassword ?? string.Empty;
            if (rawCurrentPass.Length == 0 || !_passwordHasher.Verify(rawCurrentPass, user.PasswordHash))
            {
                return Result<User>.Failure(Error.Validation(
                    AccountErrorCodes.CurrentPasswordWrong,
                    "Mật khẩu hiện tại không đúng."));
            }

            return Result<User>.Success(user);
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
