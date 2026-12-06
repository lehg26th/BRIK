using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Enums;
using BRIK.Domain.Interfaces;

namespace BRIK.Application.Admin
{
    /// <summary>
    /// Locks/unlocks user accounts and changes roles for Admin (F-42, Q-12, GĐ-18),
    /// preventing self-lock, self-role-change, and locking or demoting the last active Admin.
    /// </summary>
    public sealed class AdminUserService : IAdminUserService
    {
        public const int MaxTemporaryLockMinutes = 365 * 24 * 60;

        private const string UserNotFoundMessage = "Không tìm thấy tài khoản.";
        private const string CannotLockSelfMessage = "Không thể tự khóa tài khoản của chính mình.";
        private const string CannotUnlockSelfMessage = "Không thể tự mở khóa tài khoản của chính mình.";
        private const string CannotTempLockSelfMessage = "Không thể tự tạm khóa tài khoản của chính mình.";
        private const string CannotChangeOwnRoleMessage = "Không thể tự thay đổi vai trò của chính mình.";
        private const string LastActiveAdminMessage = "Không thể khóa hoặc hạ quyền Admin cuối cùng đang hoạt động.";
        private const string InvalidLockDurationMessage = "Thời hạn tạm khóa không hợp lệ.";

        private readonly ICurrentUser _currentUser;
        private readonly IUserRepository _users;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClock _clock;

        public AdminUserService(
            ICurrentUser currentUser,
            IUserRepository users,
            IUnitOfWork unitOfWork,
            IClock clock)
        {
            if (currentUser == null) throw new ArgumentNullException("currentUser");
            if (users == null) throw new ArgumentNullException("users");
            if (unitOfWork == null) throw new ArgumentNullException("unitOfWork");
            if (clock == null) throw new ArgumentNullException("clock");

            _currentUser = currentUser;
            _users = users;
            _unitOfWork = unitOfWork;
            _clock = clock;
        }

        public async Task<Result> SetLockAsync(int targetUserId, bool lockAccount, CancellationToken cancellationToken)
        {
            Result auth = RequireAdminActor();
            if (auth.IsFailure)
            {
                return auth;
            }

            if (targetUserId <= 0)
            {
                return UserNotFoundFailure();
            }

            if (targetUserId == _currentUser.UserId.Value)
            {
                return Result.Failure(Error.Validation(
                    AdminUserErrorCodes.CannotLockSelf,
                    lockAccount ? CannotLockSelfMessage : CannotUnlockSelfMessage));
            }

            User user = await _users.GetByIdAsync(targetUserId, cancellationToken).ConfigureAwait(false);
            if (user == null)
            {
                return UserNotFoundFailure();
            }

            DateTime now = _clock.UtcNow;
            if (lockAccount && user.Role == Role.Admin && user.CanSignIn(now))
            {
                Result guardResult = await EnsureNotLastActiveAdminAsync(now, cancellationToken).ConfigureAwait(false);
                if (guardResult.IsFailure)
                {
                    return guardResult;
                }
            }

            if (lockAccount)
            {
                user.Lock();
            }
            else
            {
                user.Unlock();
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            Trace.TraceInformation(
                "Admin action: actorUserId={0}, action={1}, targetUserId={2}",
                _currentUser.UserId.Value,
                lockAccount ? "LockUser" : "UnlockUser",
                user.Id);
            return Result.Success();
        }

        public async Task<Result> TemporaryLockAsync(int targetUserId, int durationMinutes, CancellationToken cancellationToken)
        {
            Result auth = RequireAdminActor();
            if (auth.IsFailure)
            {
                return auth;
            }

            if (targetUserId <= 0)
            {
                return UserNotFoundFailure();
            }

            if (targetUserId == _currentUser.UserId.Value)
            {
                return Result.Failure(Error.Validation(
                    AdminUserErrorCodes.CannotLockSelf,
                    CannotTempLockSelfMessage));
            }

            if (durationMinutes <= 0 || durationMinutes > MaxTemporaryLockMinutes)
            {
                return Result.Failure(Error.Validation(
                    AdminUserErrorCodes.InvalidLockDuration,
                    InvalidLockDurationMessage));
            }

            User user = await _users.GetByIdAsync(targetUserId, cancellationToken).ConfigureAwait(false);
            if (user == null)
            {
                return UserNotFoundFailure();
            }

            DateTime now = _clock.UtcNow;
            if (user.Role == Role.Admin && user.CanSignIn(now))
            {
                Result guardResult = await EnsureNotLastActiveAdminAsync(now, cancellationToken).ConfigureAwait(false);
                if (guardResult.IsFailure)
                {
                    return guardResult;
                }
            }

            try
            {
                user.TemporaryLock(now.AddMinutes(durationMinutes), now);
            }
            catch (DomainException ex)
            {
                return Result.Failure(DomainErrorMessages.ToError(ex));
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            Trace.TraceInformation(
                "Admin action: actorUserId={0}, action=TemporaryLock:{1}m, targetUserId={2}",
                _currentUser.UserId.Value,
                durationMinutes,
                user.Id);
            return Result.Success();
        }

        public async Task<Result> ChangeRoleAsync(int targetUserId, Role newRole, CancellationToken cancellationToken)
        {
            Result auth = RequireAdminActor();
            if (auth.IsFailure)
            {
                return auth;
            }

            if (targetUserId <= 0)
            {
                return UserNotFoundFailure();
            }

            if (targetUserId == _currentUser.UserId.Value)
            {
                return Result.Failure(Error.Validation(
                    AdminUserErrorCodes.CannotChangeOwnRole,
                    CannotChangeOwnRoleMessage));
            }

            if (!Enum.IsDefined(typeof(Role), newRole))
            {
                return Result.Failure(Error.Validation(
                    DomainErrorCodes.InvalidValue,
                    DomainErrorMessages.GetMessage(DomainErrorCodes.InvalidValue)));
            }

            User user = await _users.GetByIdAsync(targetUserId, cancellationToken).ConfigureAwait(false);
            if (user == null)
            {
                return UserNotFoundFailure();
            }

            DateTime now = _clock.UtcNow;
            if (user.Role == Role.Admin && user.CanSignIn(now) && newRole == Role.User)
            {
                Result guardResult = await EnsureNotLastActiveAdminAsync(now, cancellationToken).ConfigureAwait(false);
                if (guardResult.IsFailure)
                {
                    return guardResult;
                }
            }

            try
            {
                user.ChangeRole(newRole);
            }
            catch (DomainException ex)
            {
                return Result.Failure(DomainErrorMessages.ToError(ex));
            }

            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            Trace.TraceInformation(
                "Admin action: actorUserId={0}, action=ChangeRole:{1}, targetUserId={2}",
                _currentUser.UserId.Value,
                newRole,
                user.Id);
            return Result.Success();
        }

        private Result RequireAdminActor()
        {
            Result auth = AdminAuthorization.RequireAdmin(_currentUser);
            if (auth.IsFailure)
            {
                return auth;
            }

            if (!_currentUser.UserId.HasValue || _currentUser.UserId.Value <= 0)
            {
                return Result.Failure(Error.Forbidden());
            }

            return Result.Success();
        }

        private async Task<Result> EnsureNotLastActiveAdminAsync(DateTime nowUtc, CancellationToken cancellationToken)
        {
            int activeAdmins = await _users.CountActiveAdminsAsync(nowUtc, cancellationToken).ConfigureAwait(false);
            if (activeAdmins <= 1)
            {
                return Result.Failure(Error.Conflict(
                    AdminUserErrorCodes.LastActiveAdmin,
                    LastActiveAdminMessage));
            }

            return Result.Success();
        }

        private static Result UserNotFoundFailure()
        {
            return Result.Failure(new Error(
                ErrorType.NotFound,
                AdminUserErrorCodes.UserNotFound,
                UserNotFoundMessage));
        }
    }
}
