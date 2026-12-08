using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BRIK.Application.Abstractions;
using BRIK.Application.Accounts;
using BRIK.Application.Common;
using BRIK.Domain.Entities;
using BRIK.Domain.Interfaces;
using BRIK.Infrastructure.Security;
using Xunit;

namespace BRIK.Tests.Application.Accounts
{
    public sealed class AccountServiceRegisterRateLimitTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 7, 10, 0, 0, DateTimeKind.Utc);

        [Fact]
        public void Limits_AreFivePerHourPerIp()
        {
            Assert.Equal(5, AccountService.MaxRegistrationsPerIp);
            Assert.Equal(TimeSpan.FromHours(1), AccountService.RegisterIpWindow);
        }

        [Fact]
        public async Task RegisterAsync_FiveValidFromSameIp_SucceedAndSixthIsRateLimited()
        {
            var fx = new Fixture(new MemoryRateLimiter(new FakeClock(Now)));

            for (int i = 0; i < 5; i++)
            {
                var ok = await fx.RegisterAsync("user_" + i, "u" + i + "@example.com", "203.0.113.1");
                Assert.True(ok.IsSuccess);
            }

            var sixth = await fx.RegisterAsync("user_6", "u6@example.com", "203.0.113.1");

            Assert.True(sixth.IsFailure);
            Assert.Equal(ErrorType.RateLimited, sixth.Error.Type);
            Assert.Equal(AccountErrorCodes.RateLimited, sixth.Error.Code);
            Assert.Equal(5, fx.Users.Items.Count);
        }

        [Fact]
        public async Task RegisterAsync_WhenBlocked_TouchesNeitherRepositoryNorHasherNorDatabase()
        {
            var limiter = new RecordingRateLimiter { Allow = false };
            var fx = new Fixture(limiter);

            var result = await fx.RegisterAsync("user_1", "u1@example.com", "203.0.113.2");

            Assert.Equal(AccountErrorCodes.RateLimited, result.Error.Code);
            Assert.Equal(0, fx.Users.ExistsCalls);
            Assert.Equal(0, fx.Users.AddCalls);
            Assert.Equal(0, fx.Hasher.HashCount);
            Assert.Equal(0, fx.Uow.SaveCount);
        }

        [Theory]
        [InlineData("ab", "a@example.com", "12345678", "12345678")]
        [InlineData("coder_01", "not-an-email", "12345678", "12345678")]
        [InlineData("coder_01", "a@example.com", "1234567", "1234567")]
        [InlineData("coder_01", "a@example.com", "12345678", "87654321")]
        public async Task RegisterAsync_WithMalformedInput_DoesNotConsumeSlot(
            string userName, string email, string password, string confirm)
        {
            var limiter = new RecordingRateLimiter();
            var fx = new Fixture(limiter);

            var result = await fx.Service.RegisterAsync(
                new RegisterRequest(userName, email, password, confirm, "203.0.113.3"),
                CancellationToken.None);

            Assert.True(result.IsFailure);
            Assert.Empty(limiter.Acquired);
        }

        [Fact]
        public async Task RegisterAsync_WithNullRequest_DoesNotConsumeSlot()
        {
            var limiter = new RecordingRateLimiter();
            var fx = new Fixture(limiter);

            await fx.Service.RegisterAsync(null, CancellationToken.None);

            Assert.Empty(limiter.Acquired);
        }

        [Theory]
        [InlineData("taken_name", "new@example.com", AccountErrorCodes.UserNameTaken)]
        [InlineData("new_name", "taken@example.com", AccountErrorCodes.EmailTaken)]
        public async Task RegisterAsync_WithDuplicate_StillConsumesSlot(string userName, string email, string code)
        {
            var limiter = new RecordingRateLimiter();
            var fx = new Fixture(limiter);
            fx.Users.Add(User.Register("taken_name", "taken@example.com", "hash", Now));

            var result = await fx.RegisterAsync(userName, email, "203.0.113.4");

            Assert.Equal(code, result.Error.Code);
            Assert.Equal(1, limiter.Acquired.Count);
            Assert.Empty(limiter.Released);
        }

        [Fact]
        public async Task RegisterAsync_DuplicateAttempts_ExhaustSlotsAndGetBlocked()
        {
            var fx = new Fixture(new MemoryRateLimiter(new FakeClock(Now)));
            fx.Users.Add(User.Register("taken_name", "taken@example.com", "hash", Now));

            for (int i = 0; i < 5; i++)
            {
                var dup = await fx.RegisterAsync("taken_name", "x" + i + "@example.com", "203.0.113.5");
                Assert.Equal(AccountErrorCodes.UserNameTaken, dup.Error.Code);
            }

            var blocked = await fx.RegisterAsync("fresh_name", "fresh@example.com", "203.0.113.5");
            Assert.Equal(AccountErrorCodes.RateLimited, blocked.Error.Code);
        }

        [Fact]
        public async Task RegisterAsync_SuccessfulRegistration_NeverReleasesSlot()
        {
            var limiter = new RecordingRateLimiter();
            var fx = new Fixture(limiter);

            var result = await fx.RegisterAsync("user_1", "u1@example.com", "203.0.113.6");

            Assert.True(result.IsSuccess);
            Assert.Empty(limiter.Released);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public async Task RegisterAsync_WithBlankIp_UsesUnknownKey(string ip)
        {
            var limiter = new RecordingRateLimiter();
            var fx = new Fixture(limiter);

            await fx.RegisterAsync("user_1", "u1@example.com", ip);

            var call = Assert.Single(limiter.Acquired);
            Assert.Equal("register:ip:unknown", call.Key);
            Assert.Equal(AccountService.MaxRegistrationsPerIp, call.Limit);
            Assert.Equal(AccountService.RegisterIpWindow, call.Window);
        }

        [Fact]
        public async Task RegisterAsync_TrimsIpInKey()
        {
            var limiter = new RecordingRateLimiter();
            var fx = new Fixture(limiter);

            await fx.RegisterAsync("user_1", "u1@example.com", " 198.51.100.9 ");

            Assert.Equal("register:ip:198.51.100.9", Assert.Single(limiter.Acquired).Key);
        }

        [Fact]
        public async Task RegisterAsync_DifferentIps_AreCountedSeparately()
        {
            var fx = new Fixture(new MemoryRateLimiter(new FakeClock(Now)));

            for (int i = 0; i < 5; i++)
            {
                Assert.True((await fx.RegisterAsync("a_" + i, "a" + i + "@example.com", "203.0.113.10")).IsSuccess);
            }

            var blocked = await fx.RegisterAsync("a_x", "ax@example.com", "203.0.113.10");
            var otherIp = await fx.RegisterAsync("b_0", "b0@example.com", "203.0.113.11");

            Assert.Equal(AccountErrorCodes.RateLimited, blocked.Error.Code);
            Assert.True(otherIp.IsSuccess);
        }

        [Fact]
        public async Task RegisterAndLogin_UseSeparateKeysForSameIp()
        {
            var limiter = new RecordingRateLimiter();
            var fx = new Fixture(limiter);

            await fx.RegisterAsync("user_1", "u1@example.com", "203.0.113.12");
            await fx.Service.LoginAsync(
                new LoginRequest("user_1", "example-pass-1", false, "203.0.113.12"),
                CancellationToken.None);

            Assert.Equal("register:ip:203.0.113.12", limiter.Acquired[0].Key);
            Assert.Equal("login:ip:203.0.113.12", limiter.Acquired[1].Key);
        }

        [Fact]
        public async Task RegisterAsync_ExhaustedRegistrationQuota_DoesNotBlockLogin()
        {
            var fx = new Fixture(new MemoryRateLimiter(new FakeClock(Now)));
            for (int i = 0; i < 5; i++)
            {
                await fx.RegisterAsync("user_" + i, "u" + i + "@example.com", "203.0.113.13");
            }

            Assert.Equal(AccountErrorCodes.RateLimited,
                (await fx.RegisterAsync("user_9", "u9@example.com", "203.0.113.13")).Error.Code);

            var login = await fx.Service.LoginAsync(
                new LoginRequest("user_0", "example-pass-1", false, "203.0.113.13"),
                CancellationToken.None);
            Assert.True(login.IsSuccess);
        }

        private sealed class Fixture
        {
            public Fixture(IRateLimiter limiter)
            {
                Users = new FakeUsers();
                Hasher = new CountingHasher();
                Uow = new CountingUow();
                Service = new AccountService(Users, Hasher, limiter, Uow, new FakeClock(Now));
            }

            public FakeUsers Users { get; private set; }
            public CountingHasher Hasher { get; private set; }
            public CountingUow Uow { get; private set; }
            public AccountService Service { get; private set; }

            public Task<Result<int>> RegisterAsync(string userName, string email, string ip)
            {
                return Service.RegisterAsync(
                    new RegisterRequest(userName, email, "example-pass-1", "example-pass-1", ip),
                    CancellationToken.None);
            }
        }

        private sealed class AcquireCall
        {
            public string Key { get; set; }
            public int Limit { get; set; }
            public TimeSpan Window { get; set; }
        }

        private sealed class RecordingRateLimiter : IRateLimiter
        {
            public readonly List<AcquireCall> Acquired = new List<AcquireCall>();
            public readonly List<string> Released = new List<string>();
            public bool Allow { get; set; } = true;

            public bool TryAcquire(string key, int limit, TimeSpan window)
            {
                Acquired.Add(new AcquireCall { Key = key, Limit = limit, Window = window });
                return Allow;
            }

            public void Release(string key)
            {
                Released.Add(key);
            }
        }

        private sealed class FakeUsers : IUserRepository
        {
            public readonly List<User> Items = new List<User>();
            public int ExistsCalls { get; private set; }
            public int AddCalls { get; private set; }

            public Task<User> GetByIdAsync(int id, CancellationToken cancellationToken)
            {
                return Task.FromResult(Items.FirstOrDefault(u => u.Id == id));
            }

            public Task<User> GetByUserNameAsync(string userName, CancellationToken cancellationToken)
            {
                return Task.FromResult(Items.FirstOrDefault(
                    u => string.Equals(u.UserName, userName, StringComparison.OrdinalIgnoreCase)));
            }

            public Task<bool> ExistsByUserNameAsync(string userName, CancellationToken cancellationToken)
            {
                ExistsCalls++;
                return Task.FromResult(Items.Any(
                    u => string.Equals(u.UserName, userName, StringComparison.OrdinalIgnoreCase)));
            }

            public Task<bool> ExistsByEmailAsync(string email, CancellationToken cancellationToken)
            {
                ExistsCalls++;
                return Task.FromResult(Items.Any(
                    u => string.Equals(u.Email, email, StringComparison.OrdinalIgnoreCase)));
            }

            public Task<int> CountActiveAdminsAsync(DateTime nowUtc, CancellationToken cancellationToken)
            {
                return Task.FromResult(0);
            }

            public void Add(User user)
            {
                AddCalls++;
                Items.Add(user);
            }
        }

        private sealed class CountingHasher : IPasswordHasher
        {
            public int HashCount { get; private set; }

            public string Hash(string password)
            {
                HashCount++;
                return "HASHED:" + password;
            }

            public bool Verify(string password, string storedHash)
            {
                return storedHash == "HASHED:" + password;
            }
        }

        private sealed class CountingUow : IUnitOfWork
        {
            public int SaveCount { get; private set; }

            public Task<int> SaveChangesAsync(CancellationToken cancellationToken)
            {
                SaveCount++;
                return Task.FromResult(1);
            }
        }

        private sealed class FakeClock : IClock
        {
            public FakeClock(DateTime utcNow)
            {
                UtcNow = utcNow;
            }

            public DateTime UtcNow { get; set; }
        }
    }
}
