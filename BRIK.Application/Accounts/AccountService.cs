using System;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Common;
using BRIK.Domain.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Interfaces;

namespace BRIK.Application.Accounts
{
    public sealed class AccountService : IAccountService
    {
        public const int MinUserNameLength = 3;
        public const int MinPasswordLength = 8;
        public const int MaxPasswordLength = 128;

        /// <summary>
        /// Password length rule message, built from the limits so it cannot drift;
        /// also used as the ErrorMessage of the client-side validator.
        /// </summary>
        public static readonly string PasswordLengthMessage = string.Format(
            CultureInfo.InvariantCulture,
            "Mật khẩu phải có từ {0} đến {1} ký tự.",
            MinPasswordLength,
            MaxPasswordLength);
        public const int MaxLoginAttemptsPerIp = 20;
        public static readonly TimeSpan LoginIpWindow = TimeSpan.FromMinutes(15);
        public const int MaxRegistrationsPerIp = 5;
        public static readonly TimeSpan RegisterIpWindow = TimeSpan.FromHours(1);

        private static readonly Regex UserNamePattern = new Regex(
            AccountInputPatterns.UserName,
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex EmailPattern = new Regex(
            AccountInputPatterns.Email,
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private readonly IUserRepository _users;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IRateLimiter _rateLimiter;
        private readonly IUnitOfWork _unitOfWork;
        private readonly IClock _clock;

        public AccountService(
            IUserRepository users,
            IPasswordHasher passwordHasher,
            IRateLimiter rateLimiter,
            IUnitOfWork unitOfWork,
            IClock clock)
        {
            if (users == null) throw new ArgumentNullException("users");
            if (passwordHasher == null) throw new ArgumentNullException("passwordHasher");
            if (rateLimiter == null) throw new ArgumentNullException("rateLimiter");
            if (unitOfWork == null) throw new ArgumentNullException("unitOfWork");
            if (clock == null) throw new ArgumentNullException("clock");

            _users = users;
            _passwordHasher = passwordHasher;
            _rateLimiter = rateLimiter;
            _unitOfWork = unitOfWork;
            _clock = clock;
        }

        public async Task<Result<int>> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
        {
            if (request == null)
            {
                return Result<int>.Failure(Error.Validation(
                    AccountErrorCodes.RequestRequired,
                    "Vui lòng nhập thông tin đăng ký."));
            }

            string userName;
            Error userNameError;
            if (!TryNormalizeValidUserName(request.UserName, out userName, out userNameError))
            {
                return Result<int>.Failure(userNameError);
            }

            string email;
            Error emailError;
            if (!TryNormalizeValidEmail(request.Email, out email, out emailError))
            {
                return Result<int>.Failure(emailError);
            }

            string rawPass = request.Password ?? string.Empty;
            if (rawPass.Length < MinPasswordLength || rawPass.Length > MaxPasswordLength)
            {
                return Result<int>.Failure(Error.Validation(
                    AccountErrorCodes.PasswordInvalid,
                    PasswordLengthMessage));
            }

            if (!string.Equals(rawPass, request.ConfirmPassword ?? string.Empty, StringComparison.Ordinal))
            {
                return Result<int>.Failure(Error.Validation(
                    AccountErrorCodes.PasswordMismatch,
                    "Mật khẩu xác nhận không khớp."));
            }

            // Counted only once the input is well-formed (typos do not burn a slot) and before any DB lookup
            // or PBKDF2 work; duplicate username/email attempts keep their slot to slow down enumeration.
            if (!_rateLimiter.TryAcquire(IpKey("register:ip:", request.IpAddress), MaxRegistrationsPerIp, RegisterIpWindow))
            {
                return Result<int>.Failure(Error.RateLimited(
                    AccountErrorCodes.RateLimited,
                    "Bạn đã đăng ký quá nhiều tài khoản. Vui lòng thử lại sau."));
            }

            if (await _users.ExistsByUserNameAsync(userName, cancellationToken).ConfigureAwait(false))
            {
                return Result<int>.Failure(Error.Conflict(
                    AccountErrorCodes.UserNameTaken,
                    "Tên đăng nhập đã được sử dụng."));
            }

            if (await _users.ExistsByEmailAsync(email, cancellationToken).ConfigureAwait(false))
            {
                return Result<int>.Failure(Error.Conflict(
                    AccountErrorCodes.EmailTaken,
                    "Email đã được đăng ký."));
            }

            string passwordHash = _passwordHasher.Hash(rawPass);

            User user;
            try
            {
                user = User.Register(userName, email, passwordHash, _clock.UtcNow);
            }
            catch (DomainException ex)
            {
                return Result<int>.Failure(Error.Validation(ex.Code, ex.Message));
            }

            _users.Add(user);
            try
            {
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (UniqueConstraintViolationException)
            {
                // Lost the race between the Exists checks above and the commit (concurrent/double submit):
                // the unique indexes on UserName/Email are the real guard.
                return Result<int>.Failure(Error.Conflict(
                    AccountErrorCodes.UserNameOrEmailTaken,
                    "Tên đăng nhập hoặc email đã được sử dụng."));
            }

            return Result<int>.Success(user.Id);
        }

        public async Task<Result<AuthenticatedUserDto>> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
        {
            string ipKey = IpKey("login:ip:", request != null ? request.IpAddress : null);

            // Check and count atomically before any expensive work (PBKDF2), so parallel requests cannot
            // exceed the limit. Failed attempts keep their slot; a successful sign-in gives it back below.
            if (!_rateLimiter.TryAcquire(ipKey, MaxLoginAttemptsPerIp, LoginIpWindow))
            {
                return Result<AuthenticatedUserDto>.Failure(Error.RateLimited(
                    AccountErrorCodes.RateLimited,
                    "Bạn đã thử đăng nhập quá nhiều lần. Vui lòng thử lại sau ít phút."));
            }

            if (request == null)
            {
                return Result<AuthenticatedUserDto>.Failure(InvalidCredentialsError());
            }

            string userName = (request.UserName ?? string.Empty).Trim();
            string rawPass = request.Password ?? string.Empty;
            if (userName.Length == 0 || rawPass.Length == 0)
            {
                return Result<AuthenticatedUserDto>.Failure(InvalidCredentialsError());
            }

            User user = await _users.GetByUserNameAsync(userName, cancellationToken).ConfigureAwait(false);
            if (user == null)
            {
                return Result<AuthenticatedUserDto>.Failure(InvalidCredentialsError());
            }

            DateTime now = _clock.UtcNow;
            if (!user.CanSignIn(now))
            {
                string lockMessage = user.IsLocked
                    ? "Tài khoản đã bị quản trị viên khóa."
                    : "Tài khoản đang tạm khóa 15 phút do đăng nhập sai nhiều lần. Vui lòng thử lại sau.";
                return Result<AuthenticatedUserDto>.Failure(Error.Validation(
                    AccountErrorCodes.AccountLocked,
                    lockMessage));
            }

            if (!_passwordHasher.Verify(rawPass, user.PasswordHash))
            {
                user.RegisterFailedLogin(now);
                await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);

                if (user.IsTemporarilyLocked(now))
                {
                    return Result<AuthenticatedUserDto>.Failure(Error.Validation(
                        AccountErrorCodes.AccountLocked,
                        "Bạn đã nhập sai mật khẩu 5 lần. Tài khoản tạm khóa 15 phút."));
                }

                return Result<AuthenticatedUserDto>.Failure(InvalidCredentialsError());
            }

            user.RegisterSuccessfulLogin();
            await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            _rateLimiter.Release(ipKey);

            return Result<AuthenticatedUserDto>.Success(
                new AuthenticatedUserDto(user.Id, user.UserName, user.Role, request.RememberMe));
        }

        private static string IpKey(string prefix, string ipAddress)
        {
            return prefix + (string.IsNullOrWhiteSpace(ipAddress) ? "unknown" : ipAddress.Trim());
        }

        internal static bool TryNormalizeValidUserName(string rawUserName, out string normalizedUserName, out Error error)
        {
            normalizedUserName = (rawUserName ?? string.Empty).Trim();
            if (!UserNamePattern.IsMatch(normalizedUserName))
            {
                error = Error.Validation(
                    AccountErrorCodes.UserNameInvalid,
                    "Tên đăng nhập phải dài 3–50 ký tự, chỉ gồm chữ cái, số, '_' hoặc '-'.");
                return false;
            }

            error = null;
            return true;
        }

        internal static bool TryNormalizeValidEmail(string rawEmail, out string normalizedEmail, out Error error)
        {
            normalizedEmail = (rawEmail ?? string.Empty).Trim().ToLowerInvariant();
            if (normalizedEmail.Length == 0 || normalizedEmail.Length > User.MaxEmailLength || !EmailPattern.IsMatch(normalizedEmail))
            {
                error = Error.Validation(
                    AccountErrorCodes.EmailInvalid,
                    "Địa chỉ email không hợp lệ.");
                return false;
            }

            error = null;
            return true;
        }

        private static Error InvalidCredentialsError()
        {
            return Error.Validation(
                AccountErrorCodes.InvalidCredentials,
                "Tên đăng nhập hoặc mật khẩu không đúng.");
        }
    }
}
